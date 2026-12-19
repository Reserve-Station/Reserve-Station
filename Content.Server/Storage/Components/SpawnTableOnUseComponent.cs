// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Storage.EntitySystems;
using Content.Shared.EntityTable.EntitySelectors;
using Robust.Shared.Audio; // Reserve edit: Christmas on Reserve

namespace Content.Server.Storage.Components;

/// <summary>
/// Spawns items from an entity table when used in hand.
/// </summary>
[RegisterComponent, Access(typeof(SpawnTableOnUseSystem))]
public sealed partial class SpawnTableOnUseComponent : Component
{
    /// <summary>
    /// The entity table to select entities from.
    /// </summary>
    [DataField(required: true)]
    public EntityTableSelector Table = default!;

    [DataField] // Reserve edit: Christmas on Reserve
    public SoundSpecifier? Sound; // Reserve edit: Christmas on Reserve
}