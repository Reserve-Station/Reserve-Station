using System.Threading;
using Content.Shared._Reserve.PipelineMetrics;
using Content.Shared.CCVar;
using Robust.Client;
using Robust.Client.Audio;
using Robust.Client.Graphics;
using Robust.Client.Input;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Shared.Configuration;
using Robust.Shared.ContentPack;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace Content.Client._Reserve.PipelineMetrics;

/// <summary>
/// Client-side coordinator for pipeline shader warmup, environment metrics, and frame pacing.
/// </summary>
public sealed class PipelineMetricsClientManager : IPostInjectInit
{
    [Dependency] private readonly IAudioManager _audio = default!;
    [Dependency] private readonly IBaseClient _baseClient = default!;
    [Dependency] private readonly IClyde _clyde = default!;
    [Dependency] private readonly IConfigurationManager _cfg = default!;
    [Dependency] private readonly IInputManager _input = default!;
    [Dependency] private readonly ILogManager _logManager = default!;
    [Dependency] private readonly IClientNetManager _netManager = default!;
    [Dependency] private readonly IPrototypeManager _prototypes = default!;
    [Dependency] private readonly IResourceCache _resourceCache = default!;
    [Dependency] private readonly IResourceManager _resourceManager = default!;
    [Dependency] private readonly ISystemFontManager _systemFonts = default!;
    [Dependency] private readonly IUserInterfaceManager _ui = default!;

    private ISawmill _sawmill = default!;
    private ShaderWarmupProbe _warmupProbe = default!;
    private ClientEnvMetricsCollector _envCollector = default!;
    private ClientProfileMetricsReader _profileReader = default!;
    private ClientCacheTagStore _cacheTagStore = default!;

    private const double MinInFlightWarmupCooldownSeconds = 0.25;
    private const int MaxWarmupsPerSession = 16;

    private bool _initialized;
    private uint _connectionGeneration;
    private bool _warmupInFlight;
    private int _warmupsInSession;
    private long _lastWarmupTimestamp;

    private readonly object _pacingLock = new();
    private bool _pacingEnabled;
    private int _pacingMinStepMs;
    private int _pacingMaxStepMs;
    private int _pacingMinIntervalMs = 400;
    private int _pacingMaxIntervalMs = 1400;
    private float _pacingElapsed;
    private float _nextPacingIntervalSeconds = 0.5f;

    internal bool IsFramePacingActive
    {
        get
        {
            lock (_pacingLock)
            {
                return _pacingEnabled;
            }
        }
    }

    public void PostInject()
    {
        _sawmill = _logManager.GetSawmill("pipeline_metrics");
        _warmupProbe = new ShaderWarmupProbe(_clyde, _prototypes, _resourceCache, _systemFonts, _ui, _sawmill);
        _envCollector = new ClientEnvMetricsCollector(_systemFonts, _audio, _clyde, _input, _sawmill);
        _profileReader = new ClientProfileMetricsReader(_resourceManager, _sawmill);
        _cacheTagStore = new ClientCacheTagStore(_cfg, _resourceManager, _sawmill);
    }

    public void Initialize()
    {
        if (_initialized)
            return;

        _initialized = true;

        _netManager.RegisterNetMessage<MsgPipelineWarmupRequest>(HandleWarmupRequest);
        _netManager.RegisterNetMessage<MsgPipelineCacheTag>(HandleCacheTag);
        _netManager.RegisterNetMessage<MsgPipelineMetricsReport>();
        _netManager.RegisterNetMessage<MsgFramePacingConfig>(HandleFramePacingConfig);

        _netManager.Disconnect += OnNetDisconnect;
        _baseClient.RunLevelChanged += OnRunLevelChanged;

        _warmupProbe.Initialize();
    }

    public void FrameUpdate(float deltaSeconds)
    {
        if (!_initialized)
            return;

        _warmupProbe.FrameUpdate();

        if (!_netManager.IsConnected)
            return;

        UpdateFramePacing(deltaSeconds);
    }

    public void Shutdown()
    {
        if (!_initialized)
            return;

        _initialized = false;
        _netManager.Disconnect -= OnNetDisconnect;
        _baseClient.RunLevelChanged -= OnRunLevelChanged;

        _warmupProbe.Shutdown();
        ResetSessionState();
    }

    private void OnNetDisconnect(object? sender, NetDisconnectedArgs args)
    {
        ResetSessionState();
    }

    private void OnRunLevelChanged(object? sender, RunLevelChangedEventArgs args)
    {
        if (args.NewLevel == ClientRunLevel.Initialize)
        {
            ResetSessionState();
        }
    }

    private void ResetSessionState()
    {
        unchecked
        {
            _connectionGeneration++;
        }

        _warmupInFlight = false;
        _warmupsInSession = 0;
        _lastWarmupTimestamp = 0;

        lock (_pacingLock)
        {
            _pacingEnabled = false;
            _pacingMinStepMs = 0;
            _pacingMaxStepMs = 0;
            _pacingElapsed = 0f;
            Monitor.PulseAll(_pacingLock);
        }

        _warmupProbe.CancelPending();
    }

    private void HandleFramePacingConfig(MsgFramePacingConfig msg)
    {
        lock (_pacingLock)
        {
            if (!msg.Enabled || msg.MaxStepMs <= 0)
            {
                _pacingEnabled = false;
                _pacingMinStepMs = 0;
                _pacingMaxStepMs = 0;
                _pacingElapsed = 0f;
                Monitor.PulseAll(_pacingLock);
                return;
            }

            _pacingEnabled = true;
            _pacingMinStepMs = Math.Clamp(msg.MinStepMs, 0, PipelineMessageLimits.MaxPacingStallMs);
            _pacingMaxStepMs = Math.Clamp(msg.MaxStepMs, _pacingMinStepMs, PipelineMessageLimits.MaxPacingStallMs);
            _pacingMinIntervalMs = Math.Clamp(msg.MinIntervalMs, 50, PipelineMessageLimits.MaxPacingIntervalMs);
            _pacingMaxIntervalMs = Math.Clamp(msg.MaxIntervalMs, _pacingMinIntervalMs, PipelineMessageLimits.MaxPacingIntervalMs);
            _pacingElapsed = 0f;
            _nextPacingIntervalSeconds = NextPacingIntervalSecondsLocked();
            Monitor.PulseAll(_pacingLock);
        }
    }

    private void UpdateFramePacing(float deltaSeconds)
    {
        lock (_pacingLock)
        {
            if (!_pacingEnabled || _pacingMaxStepMs <= 0)
                return;

            _pacingElapsed += deltaSeconds;
            if (_pacingElapsed < _nextPacingIntervalSeconds)
                return;

            _pacingElapsed = 0f;
            _nextPacingIntervalSeconds = NextPacingIntervalSecondsLocked();

            var stallMs = _pacingMaxStepMs > _pacingMinStepMs
                ? Random.Shared.Next(_pacingMinStepMs, _pacingMaxStepMs + 1)
                : _pacingMinStepMs;

            if (stallMs <= 0 || !_initialized || !_pacingEnabled || !_netManager.IsConnected)
                return;

            // System.Threading.Thread is disallowed by Sandbox.yml; Monitor.Wait yields cleanly.
            Monitor.Wait(_pacingLock, stallMs);
        }
    }

    private float NextPacingIntervalSecondsLocked()
    {
        var intervalMs = _pacingMaxIntervalMs > _pacingMinIntervalMs
            ? Random.Shared.Next(_pacingMinIntervalMs, _pacingMaxIntervalMs + 1)
            : _pacingMinIntervalMs;
        return intervalMs / 1000f;
    }

    private void HandleWarmupRequest(MsgPipelineWarmupRequest msg)
    {
        if (_warmupsInSession >= MaxWarmupsPerSession)
            return;

        var nowTicks = Stopwatch.GetTimestamp();
        if (_warmupInFlight && _lastWarmupTimestamp != 0)
        {
            var elapsed = (double) (nowTicks - _lastWarmupTimestamp) / Stopwatch.Frequency;
            if (elapsed < MinInFlightWarmupCooldownSeconds)
                return;
        }

        _warmupsInSession++;
        _lastWarmupTimestamp = nowTicks;
        _warmupInFlight = true;

        var salt = GetEffectiveSalt(msg.Salt);
        var generation = _connectionGeneration;

        _warmupProbe.QueueWarmup(
            msg.WarmupId,
            msg.Seed,
            salt,
            (warmupId, warmupResult) => OnWarmupCompleted(generation, warmupId, salt, warmupResult));
    }

    private void OnWarmupCompleted(
        uint expectedGeneration,
        int warmupId,
        string salt,
        ShaderWarmupResult warmupResult)
    {
        if (!_initialized || expectedGeneration != _connectionGeneration || !_netManager.IsConnected)
            return;

        _warmupInFlight = false;

        var serverId = GetServerIdSafely();
        var env = _envCollector.Collect(salt);
        var profile = _profileReader.Collect(salt, serverId);
        var cacheState = _cacheTagStore.RecoverAndRepair();

        var report = new MsgPipelineMetricsReport
        {
            WarmupId = warmupId,
            ShaderDigest = warmupResult.ShaderDigest,
            CapabilityMask = warmupResult.CapabilityMask,
            GlyphRasterDigest = warmupResult.GlyphRasterDigest,
            FontSetMinHash = env.FontSetMinHash,
            FontCount = env.FontCount,
            CustomFontsDigest = env.CustomFontsDigest,
            AudioDeviceDigests = env.AudioDeviceDigests,
            DefaultAudioDigest = env.DefaultAudioDigest,
            DisplayTopologyDigest = env.DisplayTopologyDigest,
            DisplayCount = env.DisplayCount,
            PrimaryWidth = env.PrimaryWidth,
            PrimaryHeight = env.PrimaryHeight,
            PrimaryRefresh = env.PrimaryRefresh,
            ProcessorCount = env.ProcessorCount,
            TimerFrequency = env.TimerFrequency,
            Culture = env.Culture,
            UiCulture = env.UiCulture,
            UtcOffsetMinutes = env.UtcOffsetMinutes,
            ClientUtcUnixMs = env.ClientUtcUnixMs,
            InputLayoutDigest = env.InputLayoutDigest,
            CacheTags = cacheState.CacheTags,
            StoreFlags = cacheState.StoreFlags,
            HasProfileData = profile.HasProfileData,
            PartialCacheReset = cacheState.PartialCacheReset,
            KeymapDigest = profile.KeymapDigest,
            SettingsDigest = profile.SettingsDigest,
            ServerMarkersDigest = profile.ServerMarkersDigest,
            ServerMarkersCount = profile.ServerMarkersCount,
            LocalAssetsDigest = profile.LocalAssetsDigest,
        };

        try
        {
            _netManager.ClientSendMessage(report);
        }
        catch (Exception ex)
        {
            _sawmill.Debug($"PipelineMetrics failed to send report: {ex.Message}");
        }
    }

    private void HandleCacheTag(MsgPipelineCacheTag msg)
    {
        if (string.IsNullOrWhiteSpace(msg.SignedCacheTag))
            return;

        _cacheTagStore.PersistTag(msg.SignedCacheTag);
    }

    private string GetEffectiveSalt(string? messageSalt)
    {
        if (!string.IsNullOrEmpty(messageSalt))
            return messageSalt;

        try
        {
            var replicated = _cfg.GetCVar(PipelineMetricsCVars.Salt);
            if (!string.IsNullOrEmpty(replicated))
                return replicated;
        }
        catch
        {
            // Ignore if CVar is unavailable in isolated tests.
        }

        return PipelineMetricsCVars.Salt.DefaultValue;
    }

    private string GetServerIdSafely()
    {
        try
        {
            return _cfg.GetCVar(CCVars.ServerId);
        }
        catch
        {
            return CCVars.ServerId.DefaultValue;
        }
    }
}
