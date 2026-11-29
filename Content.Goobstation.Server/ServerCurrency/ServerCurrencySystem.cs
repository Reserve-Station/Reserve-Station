// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Common.CCVar;
using Content.Goobstation.Common.ServerCurrency;
using Content.Server._Reserve.Discord.AdminGuard; // Reserve edit: Reserve Red - AdminGuard
using Content.Server._Reserve.LenaApi; //Reserve
using Content.Server._RMC14.LinkAccount;
using Content.Server.GameTicking;
using Content.Server.Popups;
using Content.Shared.GameTicking; // Reserve edit: Reserve Red - AdminGuard
using Content.Shared.Humanoid;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.Popups;
using Content.Shared.Roles.Jobs;
using Content.Shared.Silicons.Borgs.Components;
using Robust.Server.Player;
using Robust.Shared.Configuration;
using Robust.Shared.Player;

namespace Content.Goobstation.Server.ServerCurrency
{
    /// <summary>
    /// Connects <see cref="ServerCurrencyManager"/> to the simulation state.
    /// </summary>
    public sealed partial class ServerCurrencySystem : EntitySystem
    {
        [Dependency] private ICommonCurrencyManager _currencyMan = default!;
        [Dependency] private PopupSystem _popupSystem = default!;
        [Dependency] private SharedMindSystem _mind = default!;
        [Dependency] private SharedJobSystem _jobs = default!;
        [Dependency] private IPlayerManager _players = default!;
        [Dependency] private IConfigurationManager _cfg = default!;
        // [Dependency] private LinkAccountManager _linkAccount = default!; // Reserve edit: Fix warnings
        [Dependency] private GameTicker _gameTicker = default!;
        [Dependency] private LenaApiManager _lenaApiManager = default!; //Reserve
        [Dependency] private IAdminGuardManager _adminGuard = default!; // Reserve edit: Reserve Red - AdminGuard

        private int _goobcoinsPerPlayer = 10;
        private int _goobcoinsNonAntagMultiplier = 1;
        private int _goobcoinsServerMultiplier = 1;
        private int _goobcoinsMinPlayers;
        private bool _goobcoinsUseLowPopMultiplier;
        private double _goobcoinsLowPopMultiplierStrength = 1.0;
        private bool _goobcoinsUseShortRoundPenalty = true;
        private int _goobcoinsShortRoundPenaltyTargetMinutes = 50;

        public override void Initialize()
        {
            base.Initialize();
            _currencyMan.BalanceChange += OnBalanceChange;
            SubscribeLocalEvent<RoundEndTextAppendEvent>(OnRoundEndText);
            SubscribeLocalEvent<RoundEndMessageEvent>(OnRoundEndMessage); // Reserve edit: Reserve Red - AdminGuard
            SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestartCleanup); // Reserve edit: Reserve Red - AdminGuard
            SubscribeNetworkEvent<PlayerBalanceRequestEvent>(OnBalanceRequest);
            Subs.CVar(_cfg, GoobCVars.GoobcoinsPerPlayer, value => _goobcoinsPerPlayer = value, true);
            Subs.CVar(_cfg, GoobCVars.GoobcoinNonAntagMultiplier, value => _goobcoinsNonAntagMultiplier = value, true);
            Subs.CVar(_cfg, GoobCVars.GoobcoinServerMultiplier, value => _goobcoinsServerMultiplier = value, true);
            Subs.CVar(_cfg, GoobCVars.GoobcoinMinPlayers, value => _goobcoinsMinPlayers = value, true);
            Subs.CVar(_cfg, GoobCVars.GoobcoinUseLowpopMultiplier, value => _goobcoinsUseLowPopMultiplier = value, true);
            Subs.CVar(_cfg, GoobCVars.GoobcoinLowpopMultiplierStrength, value => _goobcoinsLowPopMultiplierStrength = value, true);
            Subs.CVar(_cfg, GoobCVars.GoobcoinUseShortRoundPenalty, value => _goobcoinsUseShortRoundPenalty = value, true);
            Subs.CVar(_cfg, GoobCVars.GoobcoinShortRoundPenaltyTargetMinutes, value => _goobcoinsShortRoundPenaltyTargetMinutes = value, true);
        }

        public override void Shutdown()
        {
            base.Shutdown();
            _currencyMan.BalanceChange -= OnBalanceChange;
        }

        // Reserve edit start: Reserve Red - AdminGuard
        /// <summary>
        ///     Raised right after <see cref="RoundEndTextAppendEvent"/>, so shift pay and objective rewards
        ///     (ObjectivesSystem) are both done: the coin log gets them as one list.
        /// </summary>
        private void OnRoundEndMessage(RoundEndMessageEvent ev)
        {
            _adminGuard.RoundPayoutsDone(_gameTicker.RoundId);
        }

        /// <summary>
        ///     Normally empty by now. If something broke the scoreboard after the payouts, they're still logged
        ///     under the round they belong to, instead of being mixed into the next round's list.
        /// </summary>
        private void OnRoundRestartCleanup(RoundRestartCleanupEvent ev)
        {
            _adminGuard.RoundPayoutsDone(_gameTicker.RoundId);
        }

        private string? JobName(EntityUid mindId)
        {
            return _jobs.MindTryGetJobName(mindId, out var name) ? name : null;
        }
        // Reserve edit end: Reserve Red - AdminGuard

        private void OnRoundEndText(RoundEndTextAppendEvent ev)
        {
            if (_players.PlayerCount < _goobcoinsMinPlayers)
                return;

            var lowPopMultiplier = 1.0 - (_players.PlayerCount / (double)_players.MaxPlayers);

            var query = EntityQueryEnumerator<MindContainerComponent>();
            var roundId = _gameTicker.RoundId; // Reserve-LenaApi

            while (query.MoveNext(out var uid, out var mindContainer))
            {
                var isBorg = HasComp<BorgChassisComponent>(uid);
                if (!(HasComp<HumanoidAppearanceComponent>(uid)
                    || HasComp<BorgBrainComponent>(uid)
                    || isBorg))
                    continue;

                if (mindContainer.Mind.HasValue)
                {
                    var mind = Comp<MindComponent>(mindContainer.Mind.Value);
                    if (mind is not null
                        && (isBorg || !_mind.IsCharacterDeadIc(mind)) // Borgs count always as dead so I'll just throw them a bone and give them an exception.
                        && mind.OriginalOwnerUserId.HasValue
                        && _players.TryGetSessionById(mind.UserId, out var session))
                    {
                        int money = _goobcoinsPerPlayer;
                        if (session is not null)
                        {
                            money += _jobs.GetJobGoobcoins(session);
                            if (!_jobs.CanBeAntag(session))
                                money *= _goobcoinsNonAntagMultiplier;
                        }

                        if(_goobcoinsUseLowPopMultiplier)
                            money += (int)Math.Round(money * lowPopMultiplier * _goobcoinsLowPopMultiplierStrength);

                        if (_goobcoinsServerMultiplier != 1)
                            money *= _goobcoinsServerMultiplier;

                        // Reserve-LenaApi-Start
                        var user = _lenaApiManager.GetUser(mind.OriginalOwnerUserId.Value);
                        if (user != null && user.HasActiveSub(out _))
                            money *= 2;
                        // Reserve-LenaApi-End

                        if (_goobcoinsUseShortRoundPenalty)
                        {
                            var roundMinutesActual = _gameTicker.RoundDuration().TotalMinutes;
                            money = (int) (money * Math.Min(1, roundMinutesActual / _goobcoinsShortRoundPenaltyTargetMinutes));
                        }

                        // Reserve-LenaApi-Start
                        if (_lenaApiManager.IsIntegrationEnabled)
                        {
                            if (user != null &&
                                _lenaApiManager.Wrapper != null &&
                                _players.TryGetSessionById(mind.OriginalOwnerUserId, out var originalSession))
                            {
                                var balance = user.ReserveCoins;
                                ShowPopup(originalSession, balance, balance + money);
                                _adminGuard.RoundPayout(mind.OriginalOwnerUserId.Value, money, balance + money, JobName(mindContainer.Mind.Value), objective: false); // Reserve edit: Reserve Red - AdminGuard
                                _ = user.ModifyBalance(_lenaApiManager.Wrapper, money, 0, comment: $"РљРѕРЅРµС† СЂР°СѓРЅРґР° #{roundId}");
                            }
                        }
                        else
                        {
                            var after = _currencyMan.AddCurrency(mind.OriginalOwnerUserId.Value, money);
                            _adminGuard.RoundPayout(mind.OriginalOwnerUserId.Value, money, after, JobName(mindContainer.Mind.Value), objective: false); // Reserve edit: Reserve Red - AdminGuard
                        }
                        // Reserve-LenaApi-End
                    }
                }
            }
        }

        private void OnBalanceRequest(PlayerBalanceRequestEvent ev, EntitySessionEventArgs eventArgs)
        {
            var senderSession = eventArgs.SenderSession;
            var balance = _currencyMan.GetBalance(senderSession.UserId);
            RaiseNetworkEvent(new PlayerBalanceUpdateEvent(balance, balance), senderSession);

        }

        /// <summary>
        /// Calls event that when a player's balance is updated.
        /// Also handles popups
        /// </summary>
        private void OnBalanceChange(PlayerBalanceChangeEvent ev)
        {
            RaiseNetworkEvent(new PlayerBalanceUpdateEvent(ev.NewBalance, ev.OldBalance), ev.UserSes);

            if (ev.UserSes.AttachedEntity.HasValue)
            {
                // Reserve-LenaApi-Start
                // Code moved to ShowPopup()
                ShowPopup(ev.UserSes, ev.OldBalance, ev.NewBalance);
                // Reserve-LenaApi-End
            }
        }

        // Reserve-LenaApi-Start
        private void ShowPopup(ICommonSession session, int oldBalance, int newBalance)
        {
            if (session.AttachedEntity.HasValue)
            {
                var userEnt = session.AttachedEntity.Value;
                if (newBalance > oldBalance)
                    _popupSystem.PopupEntity("+" + _currencyMan.Stringify(newBalance - oldBalance), userEnt, userEnt, PopupType.Medium);
                else if (newBalance < oldBalance)
                    _popupSystem.PopupEntity("-" + _currencyMan.Stringify(oldBalance - newBalance), userEnt, userEnt, PopupType.MediumCaution);
                // I really wanted to do some fancy shit where we also display a little sprite next to the pop-up, but that gets pretty complex for such a simple interaction, so, you get this.
            }
        }
        // Reserve-LenaApi-End
    }
}
