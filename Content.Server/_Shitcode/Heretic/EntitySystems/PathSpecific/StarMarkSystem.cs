// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Atmos.Components;
using Content.Server.Atmos.EntitySystems;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Cosmos;
using Content.Shared._Reserve.Heretic.Systems.PathSpecific.Cosmos;

using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.Systems;

namespace Content.Server._Shitcode.Heretic.EntitySystems.PathSpecific;

/* Reserve: removed
public sealed class StarMarkSystem : SharedStarMarkSystem
*/
public sealed partial class StarMarkSystem : SharedStarMarkSystem // Reserve: Trauma heretic
{
/* Reserve: removed
    [Dependency] private readonly AirtightSystem _airtight = default!;
*/
    [Dependency] private AirtightSystem _airtight = default!; // Reserve: Trauma heretic

    protected override void InitializeCosmicField(Entity<CosmicFieldComponent> field, int strength)
    {
        base.InitializeCosmicField(field, strength);

/* Reserve: removed
        if (strength < 7) // Cosmic blade level
*/
        if (strength < 2) // Reserve: Trauma heretic
            return;

        var airtight = EnsureComp<AirtightComponent>(field);
        airtight.BlockExplosions = true;
        _airtight.UpdatePosition((field.Owner, airtight));
    }
}
