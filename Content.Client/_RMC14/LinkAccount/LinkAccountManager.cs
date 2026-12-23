// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._RMC14.LinkAccount;
using Content.Shared._Reserve.Maecenas; // Reserve edit: Maecenas System
using Robust.Client.Player; // Reserve edit: Maecenas System
using Robust.Shared.Network;
using Robust.Shared.Prototypes; // Reserve edit: Maecenas System

namespace Content.Client._RMC14.LinkAccount;

public sealed class LinkAccountManager : IPostInjectInit
{
    [Dependency] private readonly INetManager _net = default!;
    [Dependency] private readonly IPlayerManager _player = default!; // Reserve edit: Maecenas System
    [Dependency] private readonly IPrototypeManager _prototypes = default!; // Reserve edit: Maecenas System

    private readonly List<SharedRMCPatron> _allPatrons = [];

    public SharedRMCPatronTier? Tier { get; private set; }
    public List<SharedRMCPatronTier> Tiers { get; private set; } = [];  // Reserve edit: Maecenas System
    public bool Linked { get; private set; }
    public Color? GhostColor { get; set; }  // Reserve edit: Maecenas System
    public SharedRMCGhostCosmetics? GhostCosmetics { get; set; } // Goob - ghost cosmetics  // Reserve edit: Maecenas System
    public string? OocIcon { get; set; } // Goob - ooc icon selection  // Reserve edit: Maecenas System
    public SharedRMCLobbyMessage? LobbyMessage { get; set; }  // Reserve edit: Maecenas System
    public SharedRMCRoundEndShoutouts? RoundEndShoutout { get; set; }  // Reserve edit: Maecenas System
    public string? PersonalGhost { get; set; }  // Reserve edit: Maecenas System

    public event Action<Guid>? CodeReceived;
    public event Action? Updated;

    private void OnCode(LinkAccountCodeMsg message)
    {
        CodeReceived?.Invoke(message.Code);
    }

    private void OnStatus(LinkAccountStatusMsg ev)
    {
        Tier = ev.Patron?.Tier;
        Tiers = ev.Patron?.Tiers ?? [];  // Reserve edit: Maecenas System
        Linked = ev.Patron?.Linked ?? false;
        GhostColor = ev.Patron?.GhostColor;
        GhostCosmetics = ev.Patron?.GhostCosmetics; // Goob - ghost cosmetics
        OocIcon = ev.Patron?.OocIcon; // Goob - ooc icon selection
        LobbyMessage = ev.Patron?.LobbyMessage;
        RoundEndShoutout = ev.Patron?.RoundEndShoutout;
        PersonalGhost = ev.Patron?.PersonalGhost;  // Reserve edit: Maecenas System
        Updated?.Invoke();
    }

    private void OnPatronList(RMCPatronListMsg ev)
    {
        _allPatrons.Clear();
        _allPatrons.AddRange(ev.Patrons);
    }

    public IReadOnlyList<SharedRMCPatron> GetPatrons()
    {
        return _allPatrons;
    }

    // Reserve edit start: Maecenas System
    /// <summary>
    /// The local player's ckey, for personal perks.
    /// </summary>
    public string? Ckey => _player.LocalSession?.Name;

    public bool HasPersonalPerks()
    {
        return Ckey is { } ckey && MaecenasPersonal.HasPersonalPerks(_prototypes, ckey);
    }
    // Reserve edit end: Maecenas System

    public bool CanViewPatronPerks()
    {
        if (HasPersonalPerks())  // Reserve edit: Maecenas System
            return true;

        return Tier is { } tier &&
               (tier.GhostColor ||
                tier.GhostCosmetics || // Goob - ghost cosmetics
                tier.GhostParticles || // Goob - ghost cosmetics
                tier.OocIcons || // Goob - ooc icon selection
                tier.LobbyMessage ||
                tier.RoundEndShoutout ||
                tier is not null  // Reserve edit: Maecenas System
                );
    }

    void IPostInjectInit.PostInject()
    {
        _net.RegisterNetMessage<LinkAccountCodeMsg>(OnCode);
        _net.RegisterNetMessage<LinkAccountRequestMsg>();
        _net.RegisterNetMessage<LinkAccountStatusMsg>(OnStatus);
        _net.RegisterNetMessage<RMCPatronListMsg>(OnPatronList);
        _net.RegisterNetMessage<RMCClearGhostColorMsg>();
        _net.RegisterNetMessage<RMCChangeGhostColorMsg>();
        _net.RegisterNetMessage<RMCChangeLobbyMessageMsg>();
        _net.RegisterNetMessage<RMCChangeNTShoutoutMsg>();
    }
}
