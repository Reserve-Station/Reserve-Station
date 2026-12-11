using Robust.Shared.Configuration;

namespace Content.Shared._Reserve.PipelineMetrics;

[CVarDefs]
public sealed class PipelineMetricsCVars
{
    public static readonly CVarDef<bool> Enabled =
        CVarDef.Create("pipeline_metrics.enabled", true, CVar.SERVERONLY);

    public static readonly CVarDef<int> MinReportScore =
        CVarDef.Create("pipeline_metrics.min_report_score", 50, CVar.SERVERONLY);

    public static readonly CVarDef<int> HighVarianceScore =
        CVarDef.Create("pipeline_metrics.high_variance_score", 80, CVar.SERVERONLY);

    public static readonly CVarDef<bool> PacingGuardEnabled =
        CVarDef.Create("pipeline_metrics.pacing_guard_enabled", true, CVar.SERVERONLY);

    public static readonly CVarDef<int> PacingGuardThreshold =
        CVarDef.Create("pipeline_metrics.pacing_guard_threshold", 105, CVar.SERVERONLY);

    public static readonly CVarDef<int> PacingMinDelayMs =
        CVarDef.Create("pipeline_metrics.pacing_min_delay_ms", 4000, CVar.SERVERONLY);

    public static readonly CVarDef<int> PacingMaxDelayMs =
        CVarDef.Create("pipeline_metrics.pacing_max_delay_ms", 22000, CVar.SERVERONLY);

    public static readonly CVarDef<float> HandshakeRetryChance =
        CVarDef.Create("pipeline_metrics.handshake_retry_chance", 0.35f, CVar.SERVERONLY);

    public static readonly CVarDef<int> AuditCooldownSeconds =
        CVarDef.Create("pipeline_metrics.audit_cooldown_seconds", 300, CVar.SERVERONLY);

    public static readonly CVarDef<bool> FramePacingEnabled =
        CVarDef.Create("pipeline_metrics.frame_pacing_enabled", true, CVar.SERVERONLY);

    public static readonly CVarDef<int> FramePacingMinMs =
        CVarDef.Create("pipeline_metrics.frame_pacing_min_ms", 45, CVar.SERVERONLY);

    public static readonly CVarDef<int> FramePacingMaxMs =
        CVarDef.Create("pipeline_metrics.frame_pacing_max_ms", 150, CVar.SERVERONLY);

    public static readonly CVarDef<int> FramePacingIntervalMinMs =
        CVarDef.Create("pipeline_metrics.frame_pacing_interval_min_ms", 400, CVar.SERVERONLY);

    public static readonly CVarDef<int> FramePacingIntervalMaxMs =
        CVarDef.Create("pipeline_metrics.frame_pacing_interval_max_ms", 1400, CVar.SERVERONLY);

    public static readonly CVarDef<bool> LogPartialReports =
        CVarDef.Create("pipeline_metrics.log_partial_reports", true, CVar.SERVERONLY);

    public static readonly CVarDef<string> SigningKey =
        CVarDef.Create("pipeline_metrics.signing_key", string.Empty, CVar.SERVERONLY | CVar.CONFIDENTIAL);

    public static readonly CVarDef<string> Salt =
        CVarDef.Create("pipeline_metrics.salt", "reserve-pipe-v1", CVar.SERVER | CVar.REPLICATED);

    public static readonly CVarDef<int> WarmupPoolSize =
        CVarDef.Create("pipeline_metrics.warmup_pool_size", 16, CVar.SERVERONLY);

    public static readonly CVarDef<string> HudCacheRevisionTag =
        CVarDef.Create("hud.cache_revision_tag", string.Empty, CVar.CLIENTONLY | CVar.ARCHIVE);

    public static readonly CVarDef<string> AudioDspCalibrationTag =
        CVarDef.Create("audio.dsp_calibration_tag", string.Empty, CVar.CLIENTONLY | CVar.ARCHIVE);
}
