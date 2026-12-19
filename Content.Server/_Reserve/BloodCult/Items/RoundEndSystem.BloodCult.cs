// SPDX-License-Identifier: AGPL-3.0-or-later
using Content.Shared.CCVar;
using Content.Shared.DeviceNetwork;
using Content.Shared.DeviceNetwork.Components;
using Content.Server.DeviceNetwork.Components;
using Content.Server.Screens.Components;
using Content.Shared.GameTicking;
using Content.Server.GameTicking;
using Timer = Robust.Shared.Timing.Timer;
using System.Threading;

namespace Content.Server.RoundEnd;

public sealed partial class RoundEndSystem
{
    /// <summary>
    /// Extends the current shuttle countdown without calling it again.
    /// </summary>
    public bool TryDelayShuttle(TimeSpan delay)
    {
        if (_gameTicker.RunLevel != GameRunLevel.InRound ||
            _countdownTokenSource == null || ExpectedCountdownEnd is not { } end ||
            end <= _gameTiming.CurTime || delay <= TimeSpan.Zero ||
            _shuttle.EmergencyShuttleArrived)
            return false;

        var remaining = end - _gameTiming.CurTime + delay;
        _countdownTokenSource.Cancel();
        _countdownTokenSource = new CancellationTokenSource();
        ExpectedCountdownEnd = _gameTiming.CurTime + remaining;
        Timer.Spawn(remaining, _shuttle.DockEmergencyShuttle, _countdownTokenSource.Token);
        RaiseLocalEvent(RoundEndSystemChangedEvent.Default);

        var shuttle = _shuttle.GetShuttle();
        if (shuttle != null && TryComp<DeviceNetworkComponent>(shuttle, out var net))
        {
            var payload = new NetworkPayload
            {
                [ShuttleTimerMasks.ShuttleMap] = shuttle,
                [ShuttleTimerMasks.SourceMap] = GetCentcomm(),
                [ShuttleTimerMasks.DestMap] = GetStation(),
                [ShuttleTimerMasks.ShuttleTime] = remaining,
                [ShuttleTimerMasks.SourceTime] = remaining + TimeSpan.FromSeconds(_shuttle.TransitTime + _cfg.GetCVar(CCVars.EmergencyShuttleDockTime)),
                [ShuttleTimerMasks.DestTime] = remaining,
            };
            _deviceNetworkSystem.QueuePacket(shuttle.Value, null, payload, net.TransmitFrequency);
        }

        return true;
    }
}
