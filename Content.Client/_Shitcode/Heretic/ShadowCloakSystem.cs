// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client._Reserve.Viewcone;
using Content.Client._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Shared._Goobstation.Wizard.Traps;
using Content.Shared._Reserve.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Blade;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Rust;
using Content.Shared._Reserve.Heretic.Components.Side;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Shitcode.Heretic.Systems;
using Content.Shared.Heretic;
using Robust.Client.GameObjects;

namespace Content.Client._Shitcode.Heretic;

public sealed class ShadowCloakSystem : SharedShadowCloakSystem
{
    [Dependency] private readonly SpriteVisibilitySystem _spriteVis = default!; // Reserve: SpriteSystem -> SpriteVisibilitySystem
    [Dependency] private readonly AppearanceSystem _appearance = default!;
    // Reserve start: cloak overlay dependencies
    [Dependency] private readonly SpriteSystem _sprite = default!;
    [Dependency] private readonly EntityQuery<SpriteComponent> _spriteQuery = default!;

    private TimeSpan _nextUpdate;

    private static readonly TimeSpan UpdateDelay = TimeSpan.FromSeconds(1);
    // Reserve end

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ShadowCloakedComponent, SpriteOverlayUpdatedEvent<EntropicPlumeAffectedComponent>>(UpdateOverlay);
        SubscribeLocalEvent<ShadowCloakedComponent, SpriteOverlayUpdatedEvent<FireBlastedComponent>>(UpdateOverlay);
        SubscribeLocalEvent<ShadowCloakedComponent, SpriteOverlayUpdatedEvent<HereticCombatMarkComponent>>(UpdateOverlay);
        SubscribeLocalEvent<ShadowCloakedComponent, SpriteOverlayUpdatedEvent<IceCubeComponent>>(UpdateOverlay);
        SubscribeLocalEvent<ShadowCloakedComponent, SpriteOverlayUpdatedEvent<StarMarkComponent>>(UpdateOverlay);
        SubscribeLocalEvent<ShadowCloakedComponent, SpriteOverlayUpdatedEvent<VoidCurseComponent>>(UpdateOverlay);
        // Reserve start: extra overlay subscriptions
        SubscribeLocalEvent<ShadowCloakedComponent, SpriteOverlayUpdatedEvent<HereticEyeOverlayComponent>>(UpdateOverlay);
        SubscribeLocalEvent<ShadowCloakedComponent, SpriteOverlayUpdatedEvent<SacramentsOfPowerComponent>>(UpdateOverlay);
        SubscribeLocalEvent<ShadowCloakedComponent, SpriteOverlayUpdatedEvent<HereticArenaParticipantComponent>>(UpdateOverlay);
        SubscribeLocalEvent<ShadowCloakedComponent, SpriteOverlayUpdatedEvent<AimedRifleMarkerComponent>>(UpdateOverlay);
        SubscribeLocalEvent<ShadowCloakedComponent, SpriteOverlayUpdatedEvent<UnfathomableCurioShieldComponent>>(UpdateOverlay);
        // Reserve end

        SubscribeLocalEvent<ShadowCloakEntityComponent, ComponentStartup>(OnEntityStartup);

        UpdatesOutsidePrediction = true; // Reserve
    }

    // Reserve start: sync post shaders user -> cloak
    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = Timing.CurTime;

        if (now < _nextUpdate)
            return;

        _nextUpdate = now + UpdateDelay;

        var query = EntityQueryEnumerator<ShadowCloakEntityComponent, SpriteComponent>();
        while (query.MoveNext(out var uid, out var cloak, out var sprite))
        {
            if (cloak.User is not { } user || !Exists(user) || !_spriteQuery.TryComp(user, out var userSprite))
                continue;

            foreach (var shader in cloak.ShadersToCopy)
            {
                if (!_sprite.TryGetPostShader((user, userSprite), shader, out var entry))
                {
                    _sprite.RemovePostShader((uid, sprite), shader);
                    continue;
                }

                if (_sprite.HasPostShader((uid, sprite), shader))
                    continue;

                var args = new SpriteComponent.PostShaderArgs(shader, entry.Shader)
                {
                    Before = entry.Before,
                    After = entry.After,
                };

                _sprite.SetPostShader((uid, sprite), args);
            }
        }
    }
    // Reserve end

    private void OnEntityStartup(Entity<ShadowCloakEntityComponent> ent, ref ComponentStartup args)
    {
        if (!Exists(ent.Comp.User))
            return;

        // Update visual appearance
        if (TryComp(ent.Comp.User.Value, out SpriteComponent? sprite))
            _appearance.OnChangeData(ent.Comp.User.Value, sprite);
    }

    private void UpdateOverlay<T>(Entity<ShadowCloakedComponent> ent, ref SpriteOverlayUpdatedEvent<T> args)
        where T : BaseSpriteOverlayComponent
    {
        if (GetShadowCloakEntity(ent) is not { } cloak)
            return;

        if (args.Added)
            args.Sys.AddOverlay(cloak.Owner, args.Comp, ent);
        else
            args.Sys.RemoveOverlay(cloak.Owner, args.Comp);
    }

    protected override void Startup(Entity<ShadowCloakedComponent> ent)
    {
        base.Startup(ent);

        _spriteVis.UpdateVisibilityModifiers(ent, nameof(ShadowCloakedComponent), 0f); // Reserve: _sprite.SetVisible -> _spriteVis
    }

    protected override void Shutdown(Entity<ShadowCloakedComponent> ent)
    {
        base.Shutdown(ent);

        _spriteVis.UpdateVisibilityModifiers(ent, nameof(ShadowCloakedComponent), 1f); // Reserve: _sprite.SetVisible -> _spriteVis
    }
}
