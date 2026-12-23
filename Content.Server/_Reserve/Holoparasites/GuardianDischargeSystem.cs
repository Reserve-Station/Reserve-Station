// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Guardian;
using Content.Server.Lightning;
using Content.Shared.Weapons.Melee.Events;

namespace Content.Server._Reserve.Holoparasites;

[RegisterComponent]
public sealed partial class GuardianDischargeComponent : Component;

public sealed class GuardianDischargeSystem : EntitySystem
{
    [Dependency] private readonly LightningSystem _lightning = default!;

    public override void Initialize()
    {
        SubscribeLocalEvent<GuardianDischargeComponent, MeleeHitEvent>(OnHit);
    }

    private void OnHit(Entity<GuardianDischargeComponent> ent, ref MeleeHitEvent args)
    {
        if (!args.IsHit || args.User != ent.Owner || !TryComp<GuardianComponent>(ent.Owner, out var link) ||
            !link.GuardianLoose)
            return;

        foreach (var victim in args.HitEntities)
        {
            if (victim != link.Host && !TerminatingOrDeleted(victim))
                _lightning.ShootLightning(ent.Owner, victim);
        }
    }
}
