// SPDX-FileCopyrightText: 2026 Space Station 14 Contributors
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Shitcode.Heretic.Systems;
using Content.Shared.Heretic;
using Robust.Client.GameObjects;

namespace Content.Client._Shitcode.Heretic.SpriteOverlay;

public sealed class HereticCombatMarkOverlaySystem : SpriteOverlaySystem<HereticCombatMarkComponent>
{
    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<HereticCombatMarkComponent, AfterAutoHandleStateEvent>((uid, comp, _) =>
            AddOverlay(uid, comp));
        // Reserve start: update combat mark appearance event
        SubscribeLocalEvent<HereticCombatMarkComponent, UpdateCombatMarkAppearanceEvent>((uid, comp, _) =>
            AddOverlay(uid, comp));
        // Reserve end
    }

    protected override int? GetLayerIndex(Entity<SpriteComponent> ent, HereticCombatMarkComponent comp)
    {
        return comp.Path == HereticPath.Cosmos ? 0 : null; // Reserve: Cosmos mark should be behind the sprite (enum check)
    }

    protected override void UpdateOverlayLayer(Entity<SpriteComponent> ent,
        HereticCombatMarkComponent comp,
        int layer,
        EntityUid? source = null)
    {
        base.UpdateOverlayLayer(ent, comp, layer, source);
        var state = comp.Path.ToString().ToLower(); // Reserve
        Sprite.LayerSetRsiState(ent.AsNullable(), layer, state);
    }
}
