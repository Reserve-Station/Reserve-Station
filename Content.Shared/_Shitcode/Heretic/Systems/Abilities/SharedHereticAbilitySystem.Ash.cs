using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared.Heretic;
using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.Atmos.Components;
using Content.Shared.Heretic.Components;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Ash;
using Content.Shared.Heretic.Prototypes;

namespace Content.Shared._Shitcode.Heretic.Systems.Abilities;

public abstract partial class SharedHereticAbilitySystem
{
    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnVolcanoBlast(EventHereticVolcanoBlast args)
    {
        if (!TryUseAbility(args, false))
            return;

        var ent = args.Performer;

        if (!StatusNew.TrySetStatusEffectDuration(ent, args.StatusEffect, TimeSpan.FromSeconds(2))) // Reserve: Trauma heretic
            return;

        args.Handled = true;

        var fireBlasted = EnsureComp<FireBlastedComponent>(ent);
        fireBlasted.Damage = -2f;

        if (!Heretic.TryGetHereticComponent(ent, out var heretic, out _) ||
            heretic.CurrentPath != HereticPath.Ash) // Reserve: Trauma heretic
            return;

        // Reserve start: Trauma heretic
        if (IsAshSpellEmpowered(ent))
        {
            fireBlasted.MaxBounces += 2;
            fireBlasted.BeamTime *= 0.8;
        }

        if (!heretic.Ascended)
            return;

        fireBlasted.MaxBounces += 3;
        fireBlasted.BeamTime *= 0.7;
    }

    protected bool IsAshSpellEmpowered(EntityUid uid)
    {
        return CompOrNull<FlammableComponent>(uid)?.FireStacks >= 3f;
        // Reserve end
    }
}
