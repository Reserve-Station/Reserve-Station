using Content.Client._Shitcode.Heretic.SpriteOverlay;
using Content.Client._Shitcode.Heretic;
using Robust.Client.GameObjects;
using Content.Shared.Tag;
using Content.Goobstation.Common.Heretic;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Rust;

namespace Content.Client._Reserve.Heretic.SpriteOverlay;

public sealed partial class RustOverlaySystem : SpriteOverlaySystem<RustOverlayComponent>
{
    [Dependency] private TagSystem _tag = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<RustOverlayComponent, IconSmoothCornersInitializedEvent>(OnIconSmoothInit);
    }

    private void OnIconSmoothInit(Entity<RustOverlayComponent> ent, ref IconSmoothCornersInitializedEvent args)
    {
        RemoveOverlay(ent.Owner, ent.Comp);
        AddOverlay(ent.Owner, ent.Comp);
    }

    protected override void UpdateOverlayLayer(Entity<SpriteComponent> ent,
        RustOverlayComponent comp,
        int layer,
        EntityUid? source = null)
    {
        base.UpdateOverlayLayer(ent, comp, layer, source);

        var diagonal = _tag.HasTag(ent, comp.DiagonalTag);
        var state = diagonal ? comp.DiagonalState : comp.OverlayState;

        Sprite.LayerSetRsiState(ent.AsNullable(), layer, state);
    }
}
