// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Common.ServerCurrency;
using Content.Goobstation.Shared.ServerCurrency;
using Content.Goobstation.Shared.ServerCurrency.UI;
using Content.Server._Reserve.Discord.AdminGuard; // Reserve edit: Reserve Red - AdminGuard
using Content.Server.Administration.Notes;
using Content.Server.EUI;
using Content.Shared.Eui;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;

namespace Content.Goobstation.Server.ServerCurrency.UI
{
    public sealed partial class CurrencyEui : BaseEui
    {
        [Dependency] private ICommonCurrencyManager _currencyMan = default!;
        [Dependency] private IAdminNotesManager _notesMan = default!;
        [Dependency] private IPrototypeManager _protoMan = default!;
        [Dependency] private IAdminGuardManager _adminGuard = default!; // Reserve edit: Reserve Red - AdminGuard
        [Dependency] private ILogManager _logManager = default!; // Reserve edit: Reserve Red - AdminGuard
        public CurrencyEui()
        {
            IoCManager.InjectDependencies(this);
        }

        public override void Opened()
        {
            StateDirty();
        }

        public override EuiStateBase GetNewState()
        {
            return new CurrencyEuiState();
        }


        public override void HandleMessage(EuiMessageBase msg)
        {
            base.HandleMessage(msg);
            switch (msg)
            {
                case CurrencyEuiMsg.Buy Buy:

                    BuyToken(Buy.TokenId, Player);
                    StateDirty();
                    break; //grrr fix formatting
            }
        }

        private async void BuyToken(ProtoId<TokenListingPrototype> tokenId, ICommonSession playerName)
        {
            var balance = _currencyMan.GetBalance(Player.UserId);

            if (!_protoMan.TryIndex<TokenListingPrototype>(tokenId, out var token))
                return;

            if (balance < token.Price)
                return;

            // Reserve edit start: Reserve Red - AdminGuard
            // Charged before awaiting the note, so a second click can't buy again with the same balance.
            var userId = Player.UserId;
            var after = _currencyMan.RemoveCurrency(userId, token.Price);

            try
            {
                await _notesMan.AddAdminRemark(Player, userId, 0,
                    Loc.GetString(token.AdminNote), 0, false, null);
            }
            catch (Exception e)
            {
                // The note is the token: without it the player would pay for nothing.
                // Logged too: if the note was saved before the error, the player got the token for free
                var refunded = _currencyMan.AddCurrency(userId, token.Price);
                _logManager.GetSawmill("currency.shop").Error($"Token {token.ID} for {userId} not given, coins returned: {e}");
                _adminGuard.TokenRefunded(userId, Loc.GetString(token.Label), token.Price, refunded);
                return;
            }

            _adminGuard.TokenBought(userId, Loc.GetString(token.Label), token.Price, after);
            // Reserve edit end: Reserve Red - AdminGuard
        }
    }
}
