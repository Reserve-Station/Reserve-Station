#if !PRIVATE_MODULE
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Content.Server._Reserve.Discord.Logger;
using Content.Server.Connection;
using Content.Server.Database;
using Content.Shared.Database;
using Robust.Shared.Asynchronous;
using Robust.Shared.Localization;
using Robust.Shared.Network;
using Robust.Shared.Player;

namespace Content.Server._Reserve.PipelineMetrics;

/// <summary>
/// Public-build stub of the enforcement part of <see cref="PipelineMetricsManager"/>.
/// Without the private module (see Private/ in .gitignore) correlation scoring and
/// session holds are disabled: every method here is a no-op. Warmup, cache-tag
/// signing and report ingestion in the main partial class still work, but reports
/// are not persisted (see the DB public stubs).
/// </summary>
public sealed partial class PipelineMetricsManager
{
    public bool IsSessionHoldActive(NetUserId userId)
    {
        return false;
    }

    public Task<(ConnectionDenyReason Reason, string Message)?> CheckHoldOnConnectAsync(NetConnectingArgs e)
    {
        return Task.FromResult<(ConnectionDenyReason Reason, string Message)?>(null);
    }

    public Task<ClientSessionHold> ApplyManualHoldAsync(
        Guid userId,
        string? targetUsername = null,
        string? reason = null,
        NetUserId? adminUserId = null,
        string? adminName = null)
    {
        return Task.FromResult(new ClientSessionHold
        {
            UserId = userId,
            MatchedUserId = Guid.Empty,
            CorrelationScore = _pacingGuardThreshold,
            SignalsJson = "[]",
            CreatedAt = DateTimeOffset.UtcNow,
        });
    }

    public Task<int> RevokeHoldAsync(
        Guid userId,
        string? targetUsername = null,
        NetUserId? adminUserId = null,
        string? adminName = null)
    {
        return Task.FromResult(0);
    }

    public void ClearSessionHold(NetUserId userId)
    {
        HoldSessionState? removed = null;
        lock (_stateLock)
        {
            if (_holdSessions.Remove(userId, out var existing))
                removed = existing;
        }

        if (removed != null)
            CancelAndDisposeCts(removed);
    }

    public void OnPlayerBanned(BanDef ban)
    {
    }

    private Task CheckExistingHoldOnConnectAsync(ICommonSession session)
    {
        return Task.CompletedTask;
    }

    private Task EvaluateReportAsync(
        ICommonSession session,
        SessionReportState state,
        ClientPipelineReport candidateSnapshot,
        HashSet<Guid> tagLinkedUsers)
    {
        return Task.CompletedTask;
    }

    private static ClientPipelineReport CloneReportForScoring(ClientPipelineReport source)
    {
        return new ClientPipelineReport
        {
            Id = source.Id,
            UserId = source.UserId,
            RecordedAt = source.RecordedAt,
            IpAddress = source.IpAddress,
            ClientHwid = source.ClientHwid,
            WarmupId = source.WarmupId,
            ShaderDigest = source.ShaderDigest,
            CapabilityMask = source.CapabilityMask,
            GlyphRasterDigest = source.GlyphRasterDigest,
            FontSetMinHash = source.FontSetMinHash,
            FontCount = source.FontCount,
            CustomFontsDigest = source.CustomFontsDigest,
            AudioDevicesDigest = source.AudioDevicesDigest,
            DefaultAudioDigest = source.DefaultAudioDigest,
            DisplayTopologyDigest = source.DisplayTopologyDigest,
            DisplayCount = source.DisplayCount,
            PrimaryWidth = source.PrimaryWidth,
            PrimaryHeight = source.PrimaryHeight,
            PrimaryRefresh = source.PrimaryRefresh,
            ProcessorCount = source.ProcessorCount,
            TimerFrequency = source.TimerFrequency,
            Culture = source.Culture,
            UiCulture = source.UiCulture,
            UtcOffsetMinutes = source.UtcOffsetMinutes,
            InputLayoutDigest = source.InputLayoutDigest,
            RecoveredTagIdsJson = source.RecoveredTagIdsJson,
            StoreFlags = source.StoreFlags,
            HasProfileData = source.HasProfileData,
            PartialCacheReset = source.PartialCacheReset,
            KeymapDigest = source.KeymapDigest,
            SettingsDigest = source.SettingsDigest,
            ServerMarkersDigest = source.ServerMarkersDigest,
            ServerMarkersCount = source.ServerMarkersCount,
            LocalAssetsDigest = source.LocalAssetsDigest,
        };
    }

    private static void CancelAndDisposeCts(HoldSessionState state)
    {
        if (state.FaultCts is not { } cts)
            return;

        try
        {
            cts.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // Already disposed.
        }
        finally
        {
            cts.Dispose();
            state.FaultCts = null;
        }
    }

    private void ClearActiveRuntimeState()
    {
        List<HoldSessionState> holdStates;
        lock (_stateLock)
        {
            _activeWarmups.Clear();
            _activeReports.Clear();
            _lastHoldAuditLog.Clear();
            holdStates = _holdSessions.Values.ToList();
            _holdSessions.Clear();
        }

        foreach (var state in holdStates)
        {
            CancelAndDisposeCts(state);
        }
    }

    private enum HoldDisconnectMode
    {
        GhostDrop,
        SilentTimeout,
        StateDesync,
        CacheOrPoolFault,
    }

    private sealed class HoldSessionState
    {
        public bool Active { get; set; }
        public bool FaultScheduled { get; set; }
        public CancellationTokenSource? FaultCts { get; set; }
    }
}

/// <summary>
/// Public-build stub: audit logging lives in the private module.
/// </summary>
internal sealed class PipelineAuditLogger
{
    public PipelineAuditLogger(IDiscordLogger logger, ITaskManager taskManager, ILocalizationManager loc)
    {
    }
}
#endif
