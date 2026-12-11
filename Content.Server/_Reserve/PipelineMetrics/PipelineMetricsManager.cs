using System.Buffers.Binary;
using System.Globalization;
using System.Linq;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Content.Server._Reserve.Discord.Logger;
using Content.Server.ADT.Administration;
using Content.Server.Administration.Notes;
using Content.Server.Connection;
using Content.Server.Database;
using Content.Shared._Reserve.PipelineMetrics;
using Content.Shared.Database;
using Content.Shared.GhostKick;
using Robust.Server.Player;
using Robust.Shared.Asynchronous;
using Robust.Shared.Configuration;
using Robust.Shared.Enums;
using Robust.Shared.Localization;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Timer = Robust.Shared.Timing.Timer;

namespace Content.Server._Reserve.PipelineMetrics;

/// <summary>
/// Server-side coordinator for pipeline shader warmups, signed cache tags,
/// cross-profile correlation, and session hold enforcement.
/// </summary>
public sealed partial class PipelineMetricsManager : IPipelineMetricsManager, IPostInjectInit
{
    [Dependency] private readonly IConfigurationManager _cfg = default!;
    [Dependency] private readonly IServerNetManager _netManager = default!;
    [Dependency] private readonly IPlayerManager _playerManager = default!;
    [Dependency] private readonly IServerDbManager _db = default!;
    [Dependency] private readonly IAdminNotesManager _notes = default!;
    [Dependency] private readonly IDiscordLogger _logger = default!;
    [Dependency] private readonly ITaskManager _taskManager = default!;
    [Dependency] private readonly ILocalizationManager _loc = default!;
    [Dependency] private readonly ILogManager _logManager = default!;

    private const int MaxEventsPerEvaluation = 3;
    private const int RecentUsersEvaluationLimit = 500;
    private const int MaxVerificationWarmupsPerSession = 4;
    private const int MaxAuditLogCacheEntries = 512;
    private const int GhostDropDisconnectDelayMs = 150;
    private const long EpochRotationSeconds = 6 * 3600;
    private const long MaxClockDriftMs = 31_536_000_000L;
    private static readonly TimeSpan WarmupTimeout = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan FreshAccountWindow = TimeSpan.FromDays(7);
    private static readonly TimeSpan AuthApiLookupTimeout = TimeSpan.FromSeconds(3);

    private static readonly HoldDisconnectMode[] InSessionModes =
    [
        HoldDisconnectMode.GhostDrop,
        HoldDisconnectMode.SilentTimeout,
        HoldDisconnectMode.StateDesync,
        HoldDisconnectMode.CacheOrPoolFault,
    ];

    private static readonly (string ModeName, string Message)[] ConnectHoldFaults =
    [
        ("ConnectHold:ManifestMismatch", "Несовпадение манифеста ресурсов (ожидался 0x4E8A, получен 0x4E82). Очистите кэш и переподключитесь."),
        ("ConnectHold:AuthTimeout", "Ошибка авторизации: таймаут сервиса (504 Gateway Timeout)."),
        ("ConnectHold:NetSerializerChecksum", "Ошибка рукопожатия: несовпадение NetSerializer (0x9F2C14B0 != 0x9F2C14A8)."),
        ("ConnectHold:SocketReset", "Ошибка транспорта: соединение разорвано (WSARecv 10054)."),
    ];

    private static readonly string[] DiagnosticPoolNames =
    [
        "Robust.Shared.GameStates.NetEntityPool",
        "Content.Shared.Audio.AudioStreamCache",
        "Robust.Client.Graphics.RenderTargetPool",
    ];

    private readonly object _stateLock = new();
    private readonly Dictionary<NetUserId, PendingWarmup> _activeWarmups = new();
    private readonly Dictionary<NetUserId, SessionReportState> _activeReports = new();
    private readonly Dictionary<NetUserId, HoldSessionState> _holdSessions = new();
    private readonly Dictionary<int, DateTimeOffset> _lastHoldAuditLog = new();

    private ISawmill _sawmill = default!;
    private PipelineAuditLogger _auditLogger = default!;
    private volatile bool _initialized;

    private bool _enabled = true;
    private volatile int _minReportScore = 50;
    private volatile int _highVarianceScore = 80;
    private volatile bool _pacingGuardEnabled = true;
    private volatile int _pacingGuardThreshold = 105;
    private volatile int _pacingMinDelayMs = 4000;
    private volatile int _pacingMaxDelayMs = 22000;
    private volatile float _handshakeRetryChance = 0.35f;
    private volatile int _auditCooldownSeconds = 300;
    private volatile bool _framePacingEnabled = true;
    private volatile int _framePacingMinMs = 45;
    private volatile int _framePacingMaxMs = 150;
    private volatile int _framePacingIntervalMinMs = 400;
    private volatile int _framePacingIntervalMaxMs = 1400;
    private volatile bool _logPartialReports = true;
    private string _salt = "reserve-pipe-v1";
    private int _warmupPoolSize = 16;

    private byte[]? _signingKeyBytes;
    private Vector4[] _seedPool = Array.Empty<Vector4>();

    public bool IsEnabled
    {
        get
        {
            lock (_stateLock)
            {
                return _enabled && _signingKeyBytes is { Length: > 0 };
            }
        }
    }

    public void PostInject()
    {
        _sawmill = _logManager.GetSawmill("pipeline_metrics");
        _auditLogger = new PipelineAuditLogger(_logger, _taskManager, _loc);
    }

    public void Initialize()
    {
        if (_initialized)
            return;

        _initialized = true;

        _cfg.OnValueChanged(PipelineMetricsCVars.Enabled, OnEnabledChanged, true);
        _cfg.OnValueChanged(PipelineMetricsCVars.MinReportScore, v => _minReportScore = v, true);
        _cfg.OnValueChanged(PipelineMetricsCVars.HighVarianceScore, v => _highVarianceScore = v, true);
        _cfg.OnValueChanged(PipelineMetricsCVars.PacingGuardEnabled, v => _pacingGuardEnabled = v, true);
        _cfg.OnValueChanged(PipelineMetricsCVars.PacingGuardThreshold, v => _pacingGuardThreshold = v, true);
        _cfg.OnValueChanged(PipelineMetricsCVars.PacingMinDelayMs, v => _pacingMinDelayMs = v, true);
        _cfg.OnValueChanged(PipelineMetricsCVars.PacingMaxDelayMs, v => _pacingMaxDelayMs = v, true);
        _cfg.OnValueChanged(PipelineMetricsCVars.HandshakeRetryChance, v => _handshakeRetryChance = v, true);
        _cfg.OnValueChanged(PipelineMetricsCVars.AuditCooldownSeconds, v => _auditCooldownSeconds = v, true);
        _cfg.OnValueChanged(PipelineMetricsCVars.FramePacingEnabled, v => _framePacingEnabled = v, true);
        _cfg.OnValueChanged(PipelineMetricsCVars.FramePacingMinMs, v => _framePacingMinMs = v, true);
        _cfg.OnValueChanged(PipelineMetricsCVars.FramePacingMaxMs, v => _framePacingMaxMs = v, true);
        _cfg.OnValueChanged(PipelineMetricsCVars.FramePacingIntervalMinMs, v => _framePacingIntervalMinMs = v, true);
        _cfg.OnValueChanged(PipelineMetricsCVars.FramePacingIntervalMaxMs, v => _framePacingIntervalMaxMs = v, true);
        _cfg.OnValueChanged(PipelineMetricsCVars.LogPartialReports, v => _logPartialReports = v, true);
        _cfg.OnValueChanged(PipelineMetricsCVars.SigningKey, OnSigningKeyChanged, true);
        _cfg.OnValueChanged(PipelineMetricsCVars.Salt, OnPoolConfigChangedSalt, true);
        _cfg.OnValueChanged(PipelineMetricsCVars.WarmupPoolSize, OnPoolConfigChangedSize, true);

        RebuildSeedPool();

        _netManager.RegisterNetMessage<MsgPipelineWarmupRequest>();
        _netManager.RegisterNetMessage<MsgPipelineCacheTag>();
        _netManager.RegisterNetMessage<MsgFramePacingConfig>();
        _netManager.RegisterNetMessage<MsgPipelineMetricsReport>(OnReceiveReport);

        _playerManager.PlayerStatusChanged += OnPlayerStatusChanged;
    }

    public void Shutdown()
    {
        if (!_initialized)
            return;

        _initialized = false;
        _playerManager.PlayerStatusChanged -= OnPlayerStatusChanged;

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


    public bool TryGetActiveReportId(ICommonSession session, out int reportId)
    {
        lock (_stateLock)
        {
            if (_activeReports.TryGetValue(session.UserId, out var state))
            {
                reportId = state.ReportId;
                return true;
            }
        }

        reportId = 0;
        return false;
    }

    public string SignCacheTag(string tagId, long issuedUnixSeconds)
    {
        if (string.IsNullOrWhiteSpace(tagId))
            throw new ArgumentException("Tag ID cannot be empty.", nameof(tagId));

        if (!TryGetSigningKeyBytes(out var key))
            throw new InvalidOperationException("PipelineMetrics SigningKey (pipeline_metrics.signing_key) is not configured.");

        var payload = $"{tagId}:{issuedUnixSeconds.ToString(CultureInfo.InvariantCulture)}";
        var mac = PipelineDigestHelper.ComputeBlake2B(
            Encoding.UTF8.GetBytes(payload),
            key,
            PipelineDigestHelper.DefaultHashBytes);
        var hex = Convert.ToHexString(mac).ToLowerInvariant();
        return $"{payload}:{hex}";
    }

    public bool TryVerifyCacheTag(string signedTag, out string tagId, out long issuedUnixSeconds)
    {
        tagId = string.Empty;
        issuedUnixSeconds = 0;

        if (!TryGetSigningKeyBytes(out var key))
            return false;

        if (string.IsNullOrWhiteSpace(signedTag)
            || signedTag.Length > PipelineMessageLimits.MaxTokenStringBytes)
        {
            return false;
        }

        var parts = signedTag.Split(':');
        if (parts.Length != 3)
            return false;

        var candidateTagId = parts[0];
        if (!IsValidTagId(candidateTagId))
            return false;

        if (!long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var parsedTs)
            || parsedTs <= 0)
        {
            return false;
        }

        var macHex = parts[2];
        if (macHex.Length != PipelineDigestHelper.DefaultHashBytes * 2)
            return false;

        byte[] providedMac;
        try
        {
            providedMac = Convert.FromHexString(macHex);
        }
        catch (FormatException)
        {
            return false;
        }

        var payload = $"{candidateTagId}:{parts[1]}";
        var expectedMac = PipelineDigestHelper.ComputeBlake2B(
            Encoding.UTF8.GetBytes(payload),
            key,
            PipelineDigestHelper.DefaultHashBytes);

        if (providedMac.Length != expectedMac.Length
            || !CryptographicOperations.FixedTimeEquals(providedMac, expectedMac))
        {
            return false;
        }

        tagId = candidateTagId;
        issuedUnixSeconds = parsedTs;
        return true;
    }


    private void OnPlayerStatusChanged(object? sender, SessionStatusEventArgs args)
    {
        if (args.NewStatus == SessionStatus.Connected)
        {
            if (!IsEnabled)
                return;

            var (warmupId, seed) = SelectWarmupFromPool();
            lock (_stateLock)
            {
                _activeWarmups[args.Session.UserId] = new PendingWarmup(
                    warmupId,
                    DateTimeOffset.UtcNow);
            }

            var msg = new MsgPipelineWarmupRequest
            {
                WarmupId = warmupId,
                Seed = seed,
                Salt = GetSaltThreadSafe(),
            };

            _netManager.ServerSendMessage(msg, args.Session.Channel);

            if (_pacingGuardEnabled)
                _ = CheckExistingHoldOnConnectAsync(args.Session);

            return;
        }

        if (args.NewStatus == SessionStatus.Disconnected)
        {
            HoldSessionState? removedHold = null;
            lock (_stateLock)
            {
                _activeWarmups.Remove(args.Session.UserId);
                _activeReports.Remove(args.Session.UserId);
                if (_holdSessions.Remove(args.Session.UserId, out var holdState))
                    removedHold = holdState;
            }

            if (removedHold != null)
                CancelAndDisposeCts(removedHold);
        }
    }


    private async void OnReceiveReport(MsgPipelineMetricsReport msg)
    {
        try
        {
            if (!IsEnabled)
                return;

            if (!_playerManager.TryGetSessionByChannel(msg.MsgChannel, out var session))
                return;

            var userId = session.UserId;
            var nowUtc = DateTimeOffset.UtcNow;
            var isVerificationResponse = false;

            lock (_stateLock)
            {
                if (!_activeWarmups.TryGetValue(userId, out var pending))
                {
                    _sawmill.Warning($"Ignored unsolicited PipelineMetrics report from {session.Name} ({userId}).");
                    return;
                }

                if (nowUtc - pending.IssuedAtUtc > WarmupTimeout)
                {
                    if (pending.ReportReceived)
                        pending.VerificationWarmupId = null;

                    _sawmill.Warning($"Ignored expired PipelineMetrics report from {session.Name} ({userId}).");
                    return;
                }

                if (!pending.ReportReceived)
                {
                    if (pending.WarmupId != msg.WarmupId)
                    {
                        _sawmill.Warning(
                            $"Ignored PipelineMetrics report from {session.Name} ({userId}): expected warmup {pending.WarmupId}, got {msg.WarmupId}.");
                        return;
                    }

                    pending.ReportReceived = true;
                }
                else if (pending.VerificationWarmupId == msg.WarmupId)
                {
                    pending.VerificationWarmupId = null;
                    isVerificationResponse = true;
                }
                else
                {
                    _sawmill.Warning($"Ignored duplicate PipelineMetrics report from {session.Name} ({userId}).");
                    return;
                }
            }

            if (isVerificationResponse)
            {
                if (!IsEnabled || session.Status == SessionStatus.Disconnected || !session.Channel.IsConnected)
                    return;

                SessionReportState? existingState;
                ClientPipelineReport verificationSnapshot;
                HashSet<Guid> cachedLinkedUsers;

                lock (_stateLock)
                {
                    if (!_activeReports.TryGetValue(userId, out existingState))
                        return;

                    existingState.ExtraShaderDigests[msg.WarmupId] = SanitizeMetricString(msg.ShaderDigest);
                    verificationSnapshot = CloneReportForScoring(existingState.Report);
                    cachedLinkedUsers = new HashSet<Guid>(existingState.TagLinkedUsers);
                }

                await EvaluateReportAsync(session, existingState, verificationSnapshot, cachedLinkedUsers);
                return;
            }

            var ip = session.Channel.RemoteEndPoint.Address;
            var rawClockDriftMs = msg.ClientUtcUnixMs > 0
                ? msg.ClientUtcUnixMs - nowUtc.ToUnixTimeMilliseconds()
                : 0L;
            var clockDriftMs = Math.Clamp(rawClockDriftMs, -MaxClockDriftMs, MaxClockDriftMs);

            var verifiedTagIds = new List<string>();
            var seenTags = new HashSet<string>(StringComparer.Ordinal);
            foreach (var rawTag in msg.CacheTags)
            {
                if (TryVerifyCacheTag(rawTag, out var tagId, out _)
                    && seenTags.Add(tagId))
                {
                    verifiedTagIds.Add(tagId);
                }
            }

            var tagLinkedUsers = new HashSet<Guid>();
            if (verifiedTagIds.Count == 0)
            {
                var newTagId = Guid.NewGuid().ToString("N");
                var signedTag = SignCacheTag(newTagId, nowUtc.ToUnixTimeSeconds());

                if (session.Channel.IsConnected)
                {
                    _netManager.ServerSendMessage(
                        new MsgPipelineCacheTag { SignedCacheTag = signedTag },
                        session.Channel);
                }

                await _db.UpsertCacheTagAsync(newTagId, userId.UserId, ip, nowUtc);
            }
            else
            {
                foreach (var tagId in verifiedTagIds)
                {
                    await _db.UpsertCacheTagAsync(tagId, userId.UserId, ip, nowUtc);
                }

                var linkedByTag = await _db.GetLinkedUserIdsByTagsAsync(verifiedTagIds);
                foreach (var linked in linkedByTag.Values)
                {
                    foreach (var linkedUid in linked)
                    {
                        if (linkedUid != userId.UserId)
                            tagLinkedUsers.Add(linkedUid);
                    }
                }
            }

            var normalizedAudio = msg.AudioDeviceDigests
                .Select(SanitizeMetricString)
                .Where(static h => !string.IsNullOrWhiteSpace(h))
                .OrderBy(static h => h, StringComparer.Ordinal)
                .ToArray();

            var salt = GetSaltThreadSafe();
            var audioDevicesDigest = normalizedAudio.Length == 0
                ? string.Empty
                : PipelineDigestHelper.ComputeBlake2BHex(string.Join('|', normalizedAudio), salt);

            var report = new ClientPipelineReport
            {
                UserId = userId.UserId,
                RecordedAt = nowUtc,
                IpAddress = ip,
                ClientHwid = session.Channel.UserData.GetModernHwid()?.Hwid.ToArray(),
                WarmupId = msg.WarmupId,
                ShaderDigest = SanitizeMetricString(msg.ShaderDigest),
                CapabilityMask = msg.CapabilityMask,
                GlyphRasterDigest = SanitizeMetricString(msg.GlyphRasterDigest),
                FontSetMinHash = PipelineDigestHelper.PackUlongsToBytes(msg.FontSetMinHash),
                FontCount = Math.Clamp(msg.FontCount, 0, 50_000),
                CustomFontsDigest = SanitizeMetricString(msg.CustomFontsDigest),
                FontLocaleTag = string.Empty,
                AudioDevicesDigest = audioDevicesDigest,
                AudioDevicesJson = "[]",
                DefaultAudioDigest = SanitizeMetricString(msg.DefaultAudioDigest),
                DisplayTopologyDigest = SanitizeMetricString(msg.DisplayTopologyDigest),
                DisplayCount = Math.Clamp(msg.DisplayCount, 0, 32),
                PrimaryWidth = Math.Clamp(msg.PrimaryWidth, 0, 32_768),
                PrimaryHeight = Math.Clamp(msg.PrimaryHeight, 0, 32_768),
                PrimaryRefresh = Math.Clamp(msg.PrimaryRefresh, 0, 1_000),
                WindowScaleX = 1f,
                WindowScaleY = 1f,
                ProcessorCount = Math.Clamp(msg.ProcessorCount, 0, 1_024),
                TimerFrequency = Math.Max(0L, msg.TimerFrequency),
                Culture = SanitizeMetricString(msg.Culture),
                UiCulture = SanitizeMetricString(msg.UiCulture),
                AnsiCodePage = 0,
                UtcOffsetMinutes = Math.Clamp(msg.UtcOffsetMinutes, -720, 840),
                ClockDriftMs = clockDriftMs,
                InputLayoutDigest = SanitizeMetricString(msg.InputLayoutDigest),
                MidiAvailable = false,
                RecoveredTagIdsJson = JsonSerializer.Serialize(verifiedTagIds),
                StoreFlags = msg.StoreFlags,
                HasProfileData = msg.HasProfileData,
                PartialCacheReset = msg.PartialCacheReset,
                KeymapDigest = SanitizeMetricString(msg.KeymapDigest),
                SettingsDigest = SanitizeMetricString(msg.SettingsDigest),
                ServerMarkersDigest = SanitizeMetricString(msg.ServerMarkersDigest),
                ServerMarkersCount = Math.Clamp(msg.ServerMarkersCount, 0, 10_000),
                LocalAssetsDigest = SanitizeMetricString(msg.LocalAssetsDigest),
            };

            var reportId = await _db.AddPipelineReportAsync(report);
            report.Id = reportId;

            var state = new SessionReportState(reportId, report, verifiedTagIds, tagLinkedUsers);

            ClientPipelineReport snapshot;
            lock (_stateLock)
            {
                if (!_initialized
                    || !_enabled
                    || _signingKeyBytes is not { Length: > 0 }
                    || session.Status == SessionStatus.Disconnected
                    || !session.Channel.IsConnected)
                {
                    return;
                }

                _activeReports[userId] = state;
                snapshot = CloneReportForScoring(report);
            }

            await EvaluateReportAsync(session, state, snapshot, tagLinkedUsers);
        }
        catch (Exception e)
        {
            _sawmill.Error($"PipelineMetrics report processing failed: {e}");
        }
    }


    private (int WarmupId, Vector4 Seed) SelectWarmupFromPool()
    {
        lock (_stateLock)
        {
            if (_seedPool.Length == 0)
                RebuildSeedPoolLocked();

            var bucket = DateTimeOffset.UtcNow.ToUnixTimeSeconds() / EpochRotationSeconds;
            var index = (int) (Math.Abs(bucket) % _seedPool.Length);
            return (index, _seedPool[index]);
        }
    }

    private void OnEnabledChanged(bool value)
    {
        bool disabledTransition;
        lock (_stateLock)
        {
            var wasEnabled = _enabled && _signingKeyBytes is { Length: > 0 };
            _enabled = value;
            var isNowEnabled = _enabled && _signingKeyBytes is { Length: > 0 };
            disabledTransition = wasEnabled && !isNowEnabled;
        }

        if (disabledTransition)
            ClearActiveRuntimeState();
    }

    private void OnSigningKeyChanged(string value)
    {
        bool disabledTransition;
        lock (_stateLock)
        {
            var wasEnabled = _enabled && _signingKeyBytes is { Length: > 0 };
            _signingKeyBytes = string.IsNullOrWhiteSpace(value)
                ? null
                : Encoding.UTF8.GetBytes(value.Trim());
            var isNowEnabled = _enabled && _signingKeyBytes is { Length: > 0 };
            disabledTransition = wasEnabled && !isNowEnabled;
        }

        if (disabledTransition)
            ClearActiveRuntimeState();
    }


    private void OnPoolConfigChangedSalt(string value)
    {
        lock (_stateLock)
        {
            _salt = value;
            RebuildSeedPoolLocked();
        }
    }

    private void OnPoolConfigChangedSize(int value)
    {
        lock (_stateLock)
        {
            _warmupPoolSize = value;
            RebuildSeedPoolLocked();
        }
    }

    private string GetSaltThreadSafe()
    {
        lock (_stateLock)
        {
            return _salt;
        }
    }


    private void RebuildSeedPool()
    {
        lock (_stateLock)
        {
            RebuildSeedPoolLocked();
        }
    }

    private void RebuildSeedPoolLocked()
    {
        var count = Math.Max(1, _warmupPoolSize);
        var pool = new Vector4[count];

        for (var i = 0; i < count; i++)
        {
            var material = Encoding.UTF8.GetBytes($"reserve-pipe-seed:{_salt}:{i}");
            var digest = PipelineDigestHelper.ComputeBlake2B(material, outputBytes: PipelineDigestHelper.DefaultHashBytes);

            var x = MapUintToSeedFloat(BinaryPrimitives.ReadUInt32LittleEndian(digest.AsSpan(0, 4)));
            var y = MapUintToSeedFloat(BinaryPrimitives.ReadUInt32LittleEndian(digest.AsSpan(4, 4)));
            var z = MapUintToSeedFloat(BinaryPrimitives.ReadUInt32LittleEndian(digest.AsSpan(8, 4)));
            var w = MapUintToSeedFloat(BinaryPrimitives.ReadUInt32LittleEndian(digest.AsSpan(12, 4)));
            pool[i] = new Vector4(x, y, z, w);
        }

        _seedPool = pool;
    }

    private static float MapUintToSeedFloat(uint bits)
    {
        return (bits / (float) uint.MaxValue) * 4.0f - 2.0f;
    }

    private bool TryGetSigningKeyBytes(out byte[] keyBytes)
    {
        lock (_stateLock)
        {
            if (_signingKeyBytes is { Length: > 0 } configured)
            {
                keyBytes = configured;
                return true;
            }
        }

        keyBytes = Array.Empty<byte>();
        return false;
    }

    private static bool IsValidTagId(string tagId)
    {
        if (string.IsNullOrWhiteSpace(tagId) || tagId.Length is < 8 or > 128)
            return false;

        for (var i = 0; i < tagId.Length; i++)
        {
            var c = tagId[i];
            if (!char.IsLetterOrDigit(c) && c is not ('-' or '_'))
                return false;
        }

        return true;
    }

    internal static string SanitizeMetricString(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        var hasControl = false;
        for (var i = 0; i < value.Length; i++)
        {
            if (char.IsControl(value[i]))
            {
                hasControl = true;
                break;
            }
        }

        if (!hasControl)
            return value;

        var sb = new StringBuilder(value.Length);
        for (var i = 0; i < value.Length; i++)
        {
            var c = value[i];
            if (!char.IsControl(c))
                sb.Append(c);
        }

        return sb.ToString();
    }


    private sealed class PendingWarmup(int warmupId, DateTimeOffset issuedAtUtc)
    {
        public int WarmupId { get; } = warmupId;
        public DateTimeOffset IssuedAtUtc { get; set; } = issuedAtUtc;
        public bool ReportReceived { get; set; }
        public int? VerificationWarmupId { get; set; }
    }

    private sealed class SessionReportState(
        int reportId,
        ClientPipelineReport report,
        List<string> verifiedTagIds,
        HashSet<Guid> tagLinkedUsers)
    {
        public int ReportId { get; } = reportId;
        public ClientPipelineReport Report { get; } = report;
        public List<string> VerifiedTagIds { get; } = verifiedTagIds;
        public HashSet<Guid> TagLinkedUsers { get; } = tagLinkedUsers;
        public Dictionary<int, string> ExtraShaderDigests { get; } = new();
        public Dictionary<Guid, (int Tier, bool MatchedWasRestricted)> ReportedByUser { get; } = new();
        public HashSet<int> AttemptedVerificationWarmups { get; } = new();
        public bool AccountCreationChecked { get; set; }
        public string? AccountCreationDate { get; set; }
        public bool IsFreshAccount { get; set; }
    }
}
