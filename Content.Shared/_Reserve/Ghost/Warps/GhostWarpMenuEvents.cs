// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Roles;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Reserve.Ghost.Warps;

/// <summary>
/// Client to server request for the ghost warp menu contents.
/// Warps to points and players go through the upstream <see cref="Content.Shared.Ghost.GhostWarpToTargetRequestEvent"/>.
/// </summary>
[Serializable, NetSerializable]
public sealed class GhostWarpMenuRequestEvent : EntityEventArgs;

/// <summary>
/// Client to server request to warp to the centre of a grid that has no warp points.
/// </summary>
[Serializable, NetSerializable]
public sealed class GhostWarpMenuGridWarpRequestEvent(NetEntity grid) : EntityEventArgs
{
    public readonly NetEntity Grid = grid;
}

[Serializable, NetSerializable]
public sealed class GhostWarpMenuStateEvent(
    List<GhostWarpMenuLocation> locations,
    List<GhostWarpMenuPlayer> players,
    List<GhostWarpMenuGhost> ghosts,
    bool showAntags,
    bool showGhosts)
    : EntityEventArgs
{
    public readonly List<GhostWarpMenuLocation> Locations = locations;

    /// <summary>
    /// Whether the antagonists tab is shown. If false, no player is marked as an antag.
    /// </summary>
    public readonly bool ShowAntags = showAntags;

    /// <summary>
    /// Every listed player is sent once; the client sorts them into the crew, antag and ghost role tabs.
    /// </summary>
    public readonly List<GhostWarpMenuPlayer> Players = players;

    /// <summary>
    /// Whether the ghosts tab is shown. If false, no ghost is sent.
    /// </summary>
    public readonly bool ShowGhosts = showGhosts;

    /// <summary>
    /// Other players who are ghosts right now, admin ghosts only if they are shown.
    /// </summary>
    public readonly List<GhostWarpMenuGhost> Ghosts = ghosts;
}

/// <summary>
/// A station, grid or map holding warp points.
/// </summary>
[Serializable, NetSerializable]
public sealed class GhostWarpMenuLocation(string name, bool isStation)
{
    public readonly string Name = name;
    public readonly bool IsStation = isStation;
    public readonly List<GhostWarpMenuPoint> Points = new();
}

[Serializable, NetSerializable]
public readonly record struct GhostWarpMenuPoint(NetEntity Entity, string Name, bool GridCenter = false);

[Serializable, NetSerializable]
public enum GhostWarpMenuPlayerState : byte
{
    Alive,
    Critical,
    Dead,
}

[Serializable, NetSerializable]
public readonly record struct GhostWarpMenuPlayer(
    NetEntity Entity,
    string Name,
    GhostWarpMenuPlayerState State,
    bool Ssd,
    ProtoId<JobPrototype>? Job,
    ProtoId<DepartmentPrototype>? Department,
    bool IsAntag,
    ProtoId<AntagPrototype>? Antag,
    string? GhostRole);

[Serializable, NetSerializable]
public readonly record struct GhostWarpMenuGhost(NetEntity Entity, string Name, bool Admin);
