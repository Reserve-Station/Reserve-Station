using Content.Client._Reserve.Viewcone.ComponentTree;
using Content.Client.Eye;
using Content.Shared._Reserve.Viewcone.Components;
using Content.Shared.Humanoid;
using Content.Shared.IdentityManagement;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Shared.Containers;
using Robust.Shared.Enums;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Client._Reserve.Viewcone.Overlays;

/// <summary>
/// Queries the bounds for each viewport for all <see cref="ViewconeOccludableComponent"/>, then
/// sets their alpha before entities render in accordance with whether they should be in view or not.
/// </summary>
public sealed partial class ViewconeSetAlphaOverlay : Overlay
{
    [Dependency] private IEntityManager _ent = default!;
    [Dependency] private IGameTiming _timing = default!;
    private readonly MetaDataSystem _meta;
    private readonly SharedContainerSystem _container;
    private readonly SpriteSystem _sprite;
    private readonly TransformSystem _xform;
    private readonly ViewconeOverlaySystem _cone;
    private readonly ViewconeOcclusionSystem _tree;

    private readonly EntityQuery<HumanoidAppearanceComponent> _humanoidQuery;
    private readonly EntityQuery<SpriteComponent> _spriteQuery;
    private readonly EntityQuery<ViewconeComponent> _query;
    private readonly EntityQuery<ViewconeOccludedComponent> _occludedQuery;

    public override OverlaySpace Space => OverlaySpace.WorldSpaceBelowEntities;

    public static readonly EntProtoId MemoryEntity = "ViewconeMemory";

    // cached from BeforeDraw to use in Draw.
    private Entity<EyeComponent, ViewconeComponent>? _nextEye;
    private bool _needsReset;

    public ViewconeSetAlphaOverlay()
    {
        IoCManager.InjectDependencies(this);

        _meta = _ent.System<MetaDataSystem>();
        _container = _ent.System<SharedContainerSystem>();
        _sprite = _ent.System<SpriteSystem>();
        _xform = _ent.System<TransformSystem>();
        _cone = _ent.System<ViewconeOverlaySystem>();
        _tree = _ent.System<ViewconeOcclusionSystem>();

        _humanoidQuery = _ent.GetEntityQuery<HumanoidAppearanceComponent>();
        _spriteQuery = _ent.GetEntityQuery<SpriteComponent>();
        _query = _ent.GetEntityQuery<ViewconeComponent>();
        _occludedQuery = _ent.GetEntityQuery<ViewconeOccludedComponent>();
    }

    protected override bool BeforeDraw(in OverlayDrawArgs args)
    {
        _nextEye = null;

        if (args.Viewport.Eye == null)
        {
            ResetIfNeeded();
            return false;
        }

        var enumerator = _ent.AllEntityQueryEnumerator<LerpingEyeComponent, EyeComponent>();
        while (enumerator.MoveNext(out var uid, out _, out var eye))
        {
            if (args.Viewport.Eye != eye.Eye)
                continue;

            if (!_query.TryComp(uid, out var viewcone))
            {
                ResetIfNeeded();
                return false;
            }

            _nextEye = (uid, eye, viewcone);
            break;
        }

        if (_nextEye == null)
        {
            ResetIfNeeded();
            return false;
        }

        return true;
    }

    private void ResetIfNeeded()
    {
        if (!_needsReset)
            return;

        _needsReset = false;
        _cone.ResetOccludables();
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        if (_nextEye is not { } nextEye)
            return;

        _needsReset = true;

        var (ent, eye, cone) = nextEye;

        var eyeTransform = _ent.GetComponent<TransformComponent>(ent);
        var eyePos = _xform.GetWorldPosition(eyeTransform);
        var eyeRot = cone.ViewAngle - eye.Rotation;

        var radConeAngle = MathHelper.DegreesToRadians(cone.CurrentConeAngle);
        var enabled = cone.CurrentConeAngle < 360f; // dont have feather jank with full vision arc
        var halfAngle = radConeAngle * 0.5f;
        var radConeFeather = MathHelper.DegreesToRadians(cone.ConeFeather);

        var occludables = _tree.QueryAabb(args.MapId, args.WorldBounds);
        var fadeTime = cone.FadeTime.TotalSeconds;
        var now = _timing.CurTime;
        foreach (var entry in occludables)
        {
            var (comp, xform) = entry;
            var uid = entry.Uid;

            // dynamic clientside disabling, for effects like pulled entities
            if (_cone.IgnoresViewcone(uid))
                continue;

            if (!_spriteQuery.TryComp(uid, out var sprite))
                continue;

            if (comp.Source == ent || uid == ent)
                continue; // sentient walls should be allowed to see things

            if (!comp.OccludeIfAnchored && xform.Anchored)
                continue;

            // floor goblin and maybe other things set ContainerOccluded without being inside a container
            if (sprite.ContainerOccluded || _container.IsEntityInContainer(uid))
            {
                if (comp.Memory is { } containedMemory)
                    _cone.SetAlpha(containedMemory, 0f);
                continue; // completely ignore anything in a container since it won't be visible anyway
            }

            var entPos = _xform.GetWorldPosition(xform);

            var dist = entPos - eyePos;
            var distLength = dist.Length();
            var angleDist = Math.Abs(Angle.ShortestDistance(dist.ToWorldAngle(), eyeRot).Theta);

            // calculate opacity for the actual entity first
            var targetAlpha = 1f;
            if (enabled)
            {
                var feather = MathF.Max(radConeFeather, 0.0001f);
                var ignoreFeather = MathF.Max(cone.ConeIgnoreFeather, 0.0001f);
                var angleAlpha = (float) Math.Clamp((angleDist - halfAngle) + (radConeFeather * 0.5f), 0f, radConeFeather) / feather;
                var distAlpha = Math.Clamp((distLength - cone.ConeIgnoreRadius) + (cone.ConeIgnoreFeather * 0.5f), 0f, cone.ConeIgnoreFeather) / ignoreFeather;
                targetAlpha = 1f - Math.Min(angleAlpha, distAlpha);
            }

            // simplified logic for effects that dont spawn memories or anything likely stealthed
            if (!comp.UseMemory || ((!sprite.Visible || sprite.Color.A < 0.4) && !_occludedQuery.HasComp(uid)))
            {
                // don't want to show memory for invisible things
                if (comp.Memory is { } oldMemory)
                    _cone.SetAlpha(oldMemory, 0f);

                var alpha = comp.Inverted ? 1f - targetAlpha : targetAlpha;
                _cone.SetAlpha(uid, alpha);
                continue;
            }

            ViewconeOccludedComponent? occluded = null;
            if (targetAlpha > 0.001f)
            {
                // update time for fading whenever you see it
                comp.LastSeen = now;
                if (!_occludedQuery.TryComp(uid, out occluded))
                    continue; // most of the time we stop here, this only happens once until it leaves view again

                // hide the memory if it goes back in view
                if (comp.Memory is { } oldMemory)
                    _cone.SetAlpha(oldMemory, 0f);
                // and show the real entity again
                _cone.SetAlpha(uid, 1f);
                _ent.RemoveComponent(uid, occluded);
                continue;
            }

            // when things go out of view, they get a memory in their place
            comp.Memory ??= _ent.SpawnAtPosition(MemoryEntity, xform.Coordinates);
            var memory = comp.Memory.Value;
            if (!_ent.EnsureComponent<ViewconeOccludedComponent>(uid, out occluded))
            {
                // occluded for the first frame, copy original sprite data to memory entity
                _xform.SetCoordinates(memory, xform.Coordinates);
                _xform.AttachToGridOrMap(memory); // don't move along with the parent, e.g. for a tile embedded in someone
                _xform.SetLocalRotation(memory, xform.LocalRotation);
                _meta.SetEntityName(memory, Identity.Name(uid, _ent));
                _sprite.CopySprite((uid, sprite), memory);
                // don't show the real entity
                _cone.SetAlpha(uid, 0f);
            }

            if (!_spriteQuery.TryComp(memory, out _))
            {
                // try again next frame? should never happen
                _ent.DeleteEntity(memory);
                comp.Memory = null;
                continue;
            }

            var memoryVisible = _cone.IsVisible((ent, cone), eyePos, _xform.GetWorldPosition(memory), eye);

            var diff = now - comp.LastSeen;
            // FIXME: this looks awful for people because the sprite opacity is applied to each layer instead of being deferred somehow
            if (_humanoidQuery.HasComp(uid))
            {
                _cone.SetAlpha(memory, diff.TotalSeconds < fadeTime && !memoryVisible ? 1f : 0f);
                continue;
            }

            var memoryAlpha = diff < cone.FadeStart
                ? 1f
                : 1f - (float) Math.Min(1.0, (diff - cone.FadeStart).TotalSeconds / fadeTime);
            if (memoryVisible)
                memoryAlpha = 0f; // if you can see where a memory was and it's not there, the memory must be wrong
            // now actually fade the memory out
            _cone.SetAlpha(memory, memoryAlpha);
        }
    }
}
