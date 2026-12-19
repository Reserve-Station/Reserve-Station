// SPDX-License-Identifier: AGPL-3.0-or-later

using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Content.Server.Database;

[Table("rmc_discord_accounts")]
public sealed class RMCDiscordAccount
{
    [Key]
    public ulong Id { get; set; }

    public RMCLinkedAccount LinkedAccount { get; set; } = default!;
    public List<RMCLinkedAccountLogs> LinkedAccountLogs { get; set; } = default!;
}

[Table("rmc_linked_accounts")]
public sealed class RMCLinkedAccount
{
    [Key]
    public Guid PlayerId { get; set; }

    public Player Player { get; set; } = default!;

    public ulong DiscordId { get; set; }

    public RMCDiscordAccount Discord { get; set; } = default!;
}

[Table("rmc_patron_tiers")]
[Index(nameof(LobbyMessage))]
[Index(nameof(RoundEndShoutout))]
public sealed class RMCPatronTier
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.None)] // Goob - tiers are defined by prototypes
    public int Id { get; set; }

    public bool ShowOnCredits { get; set; }

    public bool GhostColor { get; set; }

    // Goob - ghost cosmetics
    public bool GhostCosmetics { get; set; }

    // Goob - ghost cosmetics
    public bool GhostParticles { get; set; }

    public bool LobbyMessage { get; set; }

    public bool RoundEndShoutout { get; set; }

    public string Name { get; set; } = default!;

    public string? Icon { get; set; }

    public ulong DiscordRole { get; set; }

    public int Priority { get; set; }

    public List<RMCPatron> Patrons { get; set; } = default!;
    public List<RMCPatronTierAssignment> Assignments { get; set; } = [];  // Reserve edit: Maecenas System
}

// Reserve edit start: Maecenas System
[Table("rmc_patron_tier_assignments")]
public sealed class RMCPatronTierAssignment
{
    public Guid PlayerId { get; set; }

    public RMCPatron Patron { get; set; } = default!;

    public int TierId { get; set; }

    public RMCPatronTier Tier { get; set; } = default!;
}

/// <summary>
/// Personal ghost and OOC icon choices, saved for every player, patron or not.
/// </summary>
[Table("maecenas_personal")]
public sealed class MaecenasPersonalSettings
{
    [Key]
    public Guid PlayerId { get; set; }

    public Player Player { get; set; } = default!;

    public string? Ghost { get; set; }

    /// <summary>
    /// The selected OOC icon of a player without a patron row; patrons keep theirs in <see cref="RMCPatron.OocIcon"/>.
    /// </summary>
    public string? OocIcon { get; set; }
}
// Reserve edit end: Maecenas System

[Table("rmc_patrons")]
[Index(nameof(TierId))]
public sealed class RMCPatron
{
    [Key]
    public Guid PlayerId { get; set; }

    public Player Player { get; set; } = default!;

    public int TierId { get; set; }

    public RMCPatronTier Tier { get; set; } = default!;
    public List<RMCPatronTierAssignment> TierAssignments { get; set; } = [];  // Reserve edit: Maecenas System
    public int? GhostColor { get; set; } = default!;
    // Goob start - ghost cosmetics: selected cosmetic prototype ids
    public string? GhostParticles { get; set; }
    public string? GhostHat { get; set; }
    public string? GhostMask { get; set; }
    public string? OocIcon { get; set; }
    // Goob end
    public RMCPatronLobbyMessage? LobbyMessage { get; set; } = default!;
    public RMCPatronRoundEndNTShoutout? RoundEndNTShoutout { get; set; } = default!;
}

[Table("rmc_linking_codes")]
[Index(nameof(Code))]
public sealed class RMCLinkingCodes
{
    [Key]
    public Guid PlayerId { get; set; }

    public Player Player { get; set; } = default!;

    public Guid Code { get; set; }

    public DateTime CreationTime { get; set; }
}

[Table("rmc_linked_accounts_logs")]
[Index(nameof(PlayerId))]
[Index(nameof(DiscordId))]
[Index(nameof(At))]
public sealed class RMCLinkedAccountLogs
{
    [Key]
    public int Id { get; set; }

    public Guid PlayerId { get; set; }

    public Player Player { get; set; } = default!;

    public ulong DiscordId { get; set; }

    public RMCDiscordAccount Discord { get; set; } = default!;

    public DateTime At { get; set; }
}

[Table(("rmc_patron_lobby_messages"))]
public sealed class RMCPatronLobbyMessage
{
    [Key, ForeignKey("Patron")]
    public Guid PatronId { get; set; }

    public RMCPatron Patron { get; set; } = default!;

    [StringLength(500)]
    public string Message { get; set; } = default!;
}

[Table(("rmc_patron_round_end_nt_shoutouts"))]
public sealed class RMCPatronRoundEndNTShoutout
{
    [Key, ForeignKey("Patron")]
    public Guid PatronId { get; set; }

    public RMCPatron Patron { get; set; } = default!;

    [StringLength(100), Required]
    public string Name { get; set; } = default!;
}
