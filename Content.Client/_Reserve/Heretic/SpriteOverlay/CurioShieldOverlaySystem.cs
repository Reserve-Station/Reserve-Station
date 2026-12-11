using Content.Client._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Reserve.Heretic.Components.Side;

namespace Content.Client._Reserve.Heretic.SpriteOverlay;

public sealed partial class CurioShieldOverlaySystem : SpriteOverlaySystem<UnfathomableCurioShieldComponent>
{
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<UnfathomableCurioShieldComponent, AfterAutoHandleStateEvent>((uid, comp, _) =>
            AddOverlay(uid, comp));
    }
}
