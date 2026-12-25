// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Guardian;
using Content.Server.Lightning;
using Content.Shared.Electrocution;
using Content.Shared.Mobs.Components;
using Content.Shared.Physics;
using Content.Shared.Weapons.Melee.Events;
using Robust.Shared.Timing;

namespace Content.Server._Reserve.Holoparasites;

[RegisterComponent]
public sealed partial class GuardianDischargeComponent : Component
{
    [DataField] public float ShockDamage = 7.5f;
    [DataField] public float StunTime = 1f;

    /// <summary>
    /// Standing up takes 2 seconds and is interrupted by every stun, so stunning on each hit would lock the target down.
    /// </summary>
    [DataField] public TimeSpan StunCooldown = TimeSpan.FromSeconds(6);

    public TimeSpan NextStun;
}

public sealed class GuardianDischargeSystem : EntitySystem
{
    private const float NoStunSiemens = 0.5f;

    [Dependency] private readonly IGameTiming _timing = default!;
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

        var canStun = _timing.CurTime >= ent.Comp.NextStun;
        foreach (var victim in args.HitEntities)
        {
            if (victim == link.Host || TerminatingOrDeleted(victim))
                continue;

            var stun = canStun && HasComp<MobStateComponent>(victim);
            if (stun)
                ent.Comp.NextStun = _timing.CurTime + ent.Comp.StunCooldown;

            _lightning.ShootLightning(ent.Owner, victim, beamAction: beam =>
            {
                // Touching the host would use up the bolt's shock before it reaches the victim.
                if (link.Host is { } host)
                {
                    var preventCollide = EnsureComp<PreventCollideComponent>(beam);
                    preventCollide.Uid = host;
                    Dirty(beam, preventCollide);
                }

                var electrified = EnsureComp<ElectrifiedComponent>(beam);
                electrified.IgnoredEntity = link.Host;
                electrified.ShockTime = ent.Comp.StunTime;
                electrified.SiemensCoefficient = stun ? 1f : NoStunSiemens;
                electrified.ShockDamage = ent.Comp.ShockDamage / electrified.SiemensCoefficient;
                Dirty(beam, electrified);
            });
        }
    }
}
