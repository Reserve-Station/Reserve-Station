using Content.Client._Shitcode.Heretic.SpriteOverlay;
using Robust.Client.GameObjects;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Blade;

namespace Content.Client._Reserve.Heretic.SpriteOverlay;

public sealed class HereticArenaCrownOverlaySystem : SpriteOverlaySystem<HereticArenaParticipantComponent>
{
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<HereticArenaParticipantComponent, AfterAutoHandleStateEvent>((uid, comp, _) =>
            AddOverlay(uid, comp));
    }

    protected override void UpdateOverlayLayer(Entity<SpriteComponent> ent,
        HereticArenaParticipantComponent comp,
        int layer,
        EntityUid? source = null)
    {
        base.UpdateOverlayLayer(ent, comp, layer, source);

        var state = comp.IsVictor ? comp.VictorState : comp.FighterState;

        Sprite.LayerSetRsiState(ent.AsNullable(), layer, state);
    }
}
