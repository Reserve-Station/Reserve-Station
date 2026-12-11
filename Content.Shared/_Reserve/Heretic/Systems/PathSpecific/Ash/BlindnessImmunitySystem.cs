using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.StatusEffectNew;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Ash;

namespace Content.Shared._Reserve.Heretic.Systems.PathSpecific.Ash;

public sealed partial class BlindnessImmunitySystem : EntitySystem
{
    [SubscribeLocalEvent]
    private void OnBeforeBlur(Entity<BlurryVisionImmunityComponent> ent, ref BeforeStatusEffectAddedEvent args)
    {
        if (args.Effect == ent.Comp.Key)
            args.Cancelled = true;
    }

    [SubscribeLocalEvent]
    private void OnBeforeBlindness(Entity<BlindnessImmunityComponent> ent, ref BeforeStatusEffectAddedEvent args)
    {
        if (args.Effect == ent.Comp.Key)
            args.Cancelled = true;
    }
}
