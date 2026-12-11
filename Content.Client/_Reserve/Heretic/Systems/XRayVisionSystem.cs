using Content.Shared._Reserve.Heretic.Crucible.Components;
using Content.Shared._Reserve.Heretic.Crucible.Systems;
using Content.Shared.StatusEffectNew;
using Robust.Client.Graphics;
using Robust.Client.Player;
using Robust.Shared.Player;

namespace Content.Client._Reserve.Heretic.Systems;

public sealed partial class XRayVisionSystem : SharedXRayVisionSystem
{
    [Dependency] private ILightManager _light = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private StatusEffectsSystem _status = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<LocalPlayerAttachedEvent>(OnPlayerAttached);
        SubscribeLocalEvent<LocalPlayerDetachedEvent>(OnPlayerDetached);
    }

    private void OnPlayerAttached(LocalPlayerAttachedEvent args)
    {
        _light.DrawLighting = !_status.TryEffectsWithComp<XRayVisionStatusEffectComponent>(args.Entity, out var effects) ||
                              effects.Count == 0;
    }

    private void OnPlayerDetached(LocalPlayerDetachedEvent args)
    {
        _light.DrawLighting = true;
    }

    protected override void DrawLight(EntityUid uid, bool value)
    {
        base.DrawLight(uid, value);

        if (_player.LocalEntity != uid)
            return;

        _light.DrawLighting = value;
    }
}
