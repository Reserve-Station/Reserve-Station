// Public-build stub: entity POCOs so the tracked server code compiles without the private module.
// Compiled only when PRIVATE_MODULE is not defined (see csproj); the private
// PipelineMetricsModel.cs in Private/ provides the EF-mapped entities instead.
#if !PRIVATE_MODULE
using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Net;
using Microsoft.EntityFrameworkCore;

namespace Content.Server.Database;

public abstract partial class ServerDbContext
{
    private static void PipelineMetricsOnModelCreating(ModelBuilder modelBuilder)
    {
        // Public build without the private module: pipeline tables are not mapped.
    }
}

[Table("client_cache_tags")]
[Index(nameof(TagId), IsUnique = true)]
[Index(nameof(FirstUserId))]
[Index(nameof(LastUserId))]
public sealed class ClientCacheTag
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    [Required]
    public string TagId { get; set; } = string.Empty;

    public DateTimeOffset IssuedAt { get; set; }

    public Guid FirstUserId { get; set; }

    public Guid LastUserId { get; set; }

    public DateTimeOffset LastSeenAt { get; set; }

    [Required]
    public IPAddress LastIp { get; set; } = IPAddress.None;
}

[Table("client_cache_tag_links")]
[PrimaryKey(nameof(TagId), nameof(UserId))]
[Index(nameof(UserId))]
public sealed class ClientCacheTagLink
{
    [Required]
    public string TagId { get; set; } = string.Empty;

    public Guid UserId { get; set; }

    public DateTimeOffset FirstSeenAt { get; set; }

    public DateTimeOffset LastSeenAt { get; set; }
}

[Table("client_pipeline_reports")]
[Index(nameof(UserId))]
[Index(nameof(RecordedAt))]
[Index(nameof(UserId), nameof(RecordedAt))]
public sealed class ClientPipelineReport
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    public Guid UserId { get; set; }

    public DateTimeOffset RecordedAt { get; set; }

    [Required]
    public IPAddress IpAddress { get; set; } = IPAddress.None;

    public byte[]? ClientHwid { get; set; }

    public int WarmupId { get; set; }

    [Required]
    public string ShaderDigest { get; set; } = string.Empty;

    public long CapabilityMask { get; set; }

    [Required]
    public string GlyphRasterDigest { get; set; } = string.Empty;

    [Required]
    public byte[] FontSetMinHash { get; set; } = [];

    public int FontCount { get; set; }

    [Required]
    public string CustomFontsDigest { get; set; } = string.Empty;

    [Required]
    public string FontLocaleTag { get; set; } = string.Empty;

    [Required]
    public string AudioDevicesDigest { get; set; } = string.Empty;

    [Required]
    public string AudioDevicesJson { get; set; } = string.Empty;

    [Required]
    public string DefaultAudioDigest { get; set; } = string.Empty;

    [Required]
    public string DisplayTopologyDigest { get; set; } = string.Empty;

    public int DisplayCount { get; set; }

    public int PrimaryWidth { get; set; }

    public int PrimaryHeight { get; set; }

    public int PrimaryRefresh { get; set; }

    public float WindowScaleX { get; set; }

    public float WindowScaleY { get; set; }

    public int ProcessorCount { get; set; }

    public long TimerFrequency { get; set; }

    [Required]
    public string Culture { get; set; } = string.Empty;

    [Required]
    public string UiCulture { get; set; } = string.Empty;

    public int AnsiCodePage { get; set; }

    public int UtcOffsetMinutes { get; set; }

    public long ClockDriftMs { get; set; }

    [Required]
    public string InputLayoutDigest { get; set; } = string.Empty;

    public bool MidiAvailable { get; set; }

    [Required]
    public string RecoveredTagIdsJson { get; set; } = "[]";

    public long StoreFlags { get; set; }

    public bool HasProfileData { get; set; }

    public bool PartialCacheReset { get; set; }

    [Required]
    public string KeymapDigest { get; set; } = string.Empty;

    [Required]
    public string SettingsDigest { get; set; } = string.Empty;

    [Required]
    public string ServerMarkersDigest { get; set; } = string.Empty;

    public int ServerMarkersCount { get; set; }

    [Required]
    public string LocalAssetsDigest { get; set; } = string.Empty;

    public int? InputRateHz { get; set; }

    public string? InputHistogramJson { get; set; }

    public string? KeyHoldJson { get; set; }

    public string? KeyStepJson { get; set; }

    public string? CustomKeymapDigest { get; set; }

    public int? CustomKeymapCount { get; set; }
}

[Table("client_correlation_events")]
[Index(nameof(SourceUserId))]
[Index(nameof(MatchedUserId))]
[Index(nameof(CreatedAt))]
public sealed class ClientCorrelationEvent
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    public Guid SourceUserId { get; set; }

    public Guid MatchedUserId { get; set; }

    public int CorrelationScore { get; set; }

    [Required]
    public string SignalsJson { get; set; } = "[]";

    public DateTimeOffset CreatedAt { get; set; }

    public string? ActionTaken { get; set; }

    public Guid? ReviewedByAdminId { get; set; }

    public string? Resolution { get; set; }
}

[Table("client_session_holds")]
[Index(nameof(UserId))]
[Index(nameof(MatchedUserId))]
[Index(nameof(CreatedAt))]
[Index(nameof(RevokedAt))]
public sealed class ClientSessionHold
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int Id { get; set; }

    public Guid UserId { get; set; }

    public Guid MatchedUserId { get; set; }

    public int CorrelationScore { get; set; }

    [Required]
    public string SignalsJson { get; set; } = "[]";

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? ExpiresAt { get; set; }

    public DateTimeOffset? RevokedAt { get; set; }

    public int TriggerCount { get; set; }

    public DateTimeOffset? LastTriggeredAt { get; set; }

    public string? LastDisconnectMode { get; set; }

    public DateTimeOffset? LastAuditLoggedAt { get; set; }
}
#endif
