// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Reserve.Maecenas;
using Robust.Client.GameObjects;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.Client._Reserve.Maecenas;

/// <summary>
/// Swaps a ghost's base layer for its personal ghost sprite, and back when the component goes away.
/// </summary>
public sealed class PersonalGhostSystem : EntitySystem
{
    [Dependency] private readonly IPrototypeManager _prototypes = default!;
    [Dependency] private readonly SpriteSystem _sprite = default!;

    private const int BaseLayer = 0;

    public override void Initialize()
    {
        SubscribeLocalEvent<PersonalGhostComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<PersonalGhostComponent, AfterAutoHandleStateEvent>(OnHandleState);
        SubscribeLocalEvent<PersonalGhostComponent, ComponentShutdown>(OnShutdown);
    }

    private void OnStartup(Entity<PersonalGhostComponent> ent, ref ComponentStartup args)
    {
        UpdateSprite(ent);
    }

    private void OnHandleState(Entity<PersonalGhostComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        UpdateSprite(ent);
    }

    private void OnShutdown(Entity<PersonalGhostComponent> ent, ref ComponentShutdown args)
    {
        if (ent.Comp.OriginalSprite is not { } original ||
            TerminatingOrDeleted(ent) ||
            !TryComp(ent, out SpriteComponent? sprite) ||
            !_sprite.TryGetLayer((ent, sprite), BaseLayer, out _, false))
        {
            return;
        }

        _sprite.LayerSetSprite((ent, sprite), BaseLayer, original);
        _sprite.LayerSetScale((ent, sprite), BaseLayer, ent.Comp.OriginalScale);
    }

    private void UpdateSprite(Entity<PersonalGhostComponent> ent)
    {
        if (!_prototypes.TryIndex(ent.Comp.Ghost, out var ghost) ||
            !TryComp(ent, out SpriteComponent? sprite) ||
            !_sprite.TryGetLayer((ent, sprite), BaseLayer, out var layer, false))
        {
            return;
        }

        if (ent.Comp.OriginalSprite == null && layer.ActualRsi is { } rsi && layer.State.Name is { } state)
        {
            ent.Comp.OriginalSprite = new SpriteSpecifier.Rsi(rsi.Path, state);
            ent.Comp.OriginalScale = layer.Scale;
        }

        _sprite.LayerSetSprite((ent, sprite), BaseLayer, ghost.Sprite);
        _sprite.LayerSetScale((ent, sprite), BaseLayer, ghost.Scale);
    }
}
