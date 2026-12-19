// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using System.Threading.Tasks;
using Content.Goobstation.Common.ServerCurrency;
using Content.Server._Reserve.Discord.AdminGuard;
using Content.Server._Reserve.LenaApi;
using Content.Server.GameTicking;
using Content.Server.Popups;
using Content.Shared.GameTicking;
using Content.Shared.Mind;
using Content.Shared.Popups;
using Content.Shared.Roles.Jobs;
using Robust.Server.Player;
using Robust.Shared.Network;

namespace Content.Server._Reserve.ServerCurrency;

/// <summary>
///     Reserve Red - AdminGuard: pays the coins earned at round end. Shift pay (ServerCurrencySystem) and objective
///     rewards (ObjectivesSystem) are only added up while the scoreboard is built; then each player is paid once,
///     to LenaApi when the integration is on and to the game's own balance otherwise, and the coin log gets
///     what was actually paid.
/// </summary>
public sealed partial class RoundCoinsSystem : EntitySystem
{
    [Dependency] private ICommonCurrencyManager _currency = default!;
    [Dependency] private LenaApiManager _lena = default!;
    [Dependency] private IAdminGuardManager _adminGuard = default!;
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private GameTicker _ticker = default!;
    [Dependency] private SharedJobSystem _jobs = default!;
    [Dependency] private PopupSystem _popup = default!;

    private readonly RoundPayouts _payouts = new();

    public override void Initialize()
    {
        base.Initialize();

        // Raised right after RoundEndTextAppendEvent, where both kinds of coins are added
        SubscribeLocalEvent<RoundEndMessageEvent>(_ => PayOut());
        // Normally nothing is left by now: only if something broke the scoreboard after the coins were added.
        // Still the old round's ID here, the next one is set after this event
        SubscribeLocalEvent<RoundRestartCleanupEvent>(_ => PayOut());
    }

    public void AddShiftPay(NetUserId player, int amount, EntityUid mindId)
    {
        // No mind (or a deleted one): no job name. Checked first, as MindTryGetJobName logs an error without a MindComponent
        var job = HasComp<MindComponent>(mindId) && _jobs.MindTryGetJobName(mindId, out var name) ? name : null;
        _payouts.Add(player, amount, objective: false, job, SessionName(player));
    }

    public void AddObjectiveReward(NetUserId player, int amount)
    {
        _payouts.Add(player, amount, objective: true, name: SessionName(player));
    }

    /// <summary>
    ///     Pays everything added since the last call and sends it to the coin log.
    /// </summary>
    public void PayOut()
    {
        var payouts = _payouts.Take();
        if (payouts.Count == 0)
            return;

        var roundId = _ticker.RoundId;

        if (_lena.IsIntegrationEnabled)
        {
            _ = PayViaLena(roundId, payouts);
            return;
        }

        foreach (var payout in payouts)
        {
            try
            {
                // The popup comes from ServerCurrencySystem, on the balance change
                payout.After = _currency.AddCurrency(payout.Player, payout.Total);
            }
            catch (Exception e)
            {
                Log.Error($"Round #{roundId}: {payout.Total} coins not paid to {payout.Player}: {e}");
            }
        }

        _adminGuard.RoundPayoutsDone(roundId, payouts);
    }

    private async Task PayViaLena(int roundId, List<RoundPayouts.Payout> payouts)
    {
        // One request per player at once, like before; the log waits for all of them
        await Task.WhenAll(payouts.Select(payout => PayViaLena(roundId, payout)));
        _adminGuard.RoundPayoutsDone(roundId, payouts);
    }

    private async Task PayViaLena(int roundId, RoundPayouts.Payout payout)
    {
        try
        {
            if (_lena.GetUser(payout.Player) is not { } user || _lena.Wrapper is not { } wrapper)
            {
                Log.Warning($"Round #{roundId}: {payout.Total} coins not paid to {payout.Player}: no LenaApi user");
                return;
            }

            var before = user.ReserveCoins;
            if (!await user.ModifyBalance(wrapper, payout.Total, 0, comment: $"Конец раунда #{roundId}"))
            {
                Log.Error($"Round #{roundId}: {payout.Total} coins not paid to {payout.Player}: LenaApi refused");
                return;
            }

            payout.After = before + payout.Total;

            if (_players.TryGetSessionById(payout.Player, out var session) && session.AttachedEntity is { } entity)
                _popup.PopupEntity("+" + _currency.Stringify(payout.Total), entity, entity, PopupType.Medium);
        }
        catch (Exception e)
        {
            Log.Error($"Round #{roundId}: paying {payout.Total} coins to {payout.Player} failed: {e}");
            return;
        }

        if (payout.After != null)
            await ReadBalance(payout);
    }

    /// <summary>
    ///     The edit's response isn't sure to carry the new balance, and the cached one may be old: read it back, so
    ///     the log shows the real one. Keeps the cached guess if that fails.
    /// </summary>
    private async Task ReadBalance(RoundPayouts.Payout payout)
    {
        try
        {
            var read = await _lena.GetUserFromApi(payout.Player.ToString());
            if (read is not { IsSuccess: true, Value: { } fresh })
                return;

            _lena.GetUser(payout.Player)?.UpdateFromUserRead(fresh);
            payout.After = fresh.ReserveCoins;
        }
        catch (Exception e)
        {
            Log.Warning($"Could not read the LenaApi balance of {payout.Player} after paying: {e}");
        }
    }

    private string? SessionName(NetUserId player)
    {
        return _players.TryGetSessionById(player, out var session) ? session.Name : null;
    }
}
