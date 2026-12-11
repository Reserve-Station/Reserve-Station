// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Shitmed.Targeting;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Interaction.Events;
using Content.Shared.Mobs.Components;
using Content.Shared.Standing;
using Content.Shared.StatusEffect;
using Content.Shared.Stunnable;
using Content.Shared.Tag;
using Content.Shared.Throwing;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Physics.Events;
using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Rust;
using Content.Shared.Heretic;
using Content.Shared.Heretic.Prototypes;

namespace Content.Shared._Shitcode.Heretic.Systems;

public abstract partial class SharedRustChargeSystem : EntitySystem // Reserve: Trauma heretic
{
    // Reserve start: Trauma heretic
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private TagSystem _tag = default!;
    // Reserve end

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<RustChargeComponent, StartCollideEvent>(OnCollide);
        SubscribeLocalEvent<RustChargeComponent, PreventCollideEvent>(OnPreventCollide);
        SubscribeLocalEvent<RustChargeComponent, LandEvent>(OnLand);
        SubscribeLocalEvent<RustChargeComponent, StopThrowEvent>(OnStopThrow);
        SubscribeLocalEvent<RustChargeComponent, DownAttemptEvent>(OnDownAttempt);
        SubscribeLocalEvent<RustChargeComponent, InteractionAttemptEvent>(OnInteractAttempt);
        SubscribeLocalEvent<RustChargeComponent, KnockDownAttemptEvent>(OnKnockDownAttempt); // Reserve: Trauma heretic
        SubscribeLocalEvent<RustChargeComponent, ComponentShutdown>(OnRustChargeShutdown);
        // Reserve start: Trauma heretic
        SubscribeLocalEvent<RustChargeComponent, HereticMagicCastAttemptEvent>(OnMagicAttempt);
    }

    private void OnMagicAttempt(Entity<RustChargeComponent> ent, ref HereticMagicCastAttemptEvent args)
    {
        args.Cancelled = true;
        // Reserve end
    }

    private void OnRustChargeShutdown(Entity<RustChargeComponent> ent, ref ComponentShutdown args)
    {
        if (TerminatingOrDeleted(ent) || ent.Comp.HadAoeRust) // Reserve: Trauma heretic
            return;

        RemCompDeferred<RustObjectsInRadiusComponent>(ent);
    }

    private void OnKnockDownAttempt(Entity<RustChargeComponent> ent, ref KnockDownAttemptEvent args) // Reserve: Trauma heretic
    {
        args.Cancelled = true; // Reserve: Trauma heretic
    }

    private void OnInteractAttempt(Entity<RustChargeComponent> ent, ref InteractionAttemptEvent args)
    {
        args.Cancelled = true;
    }

    private void OnDownAttempt(Entity<RustChargeComponent> ent, ref DownAttemptEvent args)
    {
        args.Cancel();
    }

    private void OnPreventCollide(Entity<RustChargeComponent> ent, ref PreventCollideEvent args)
    {
        if (!args.OtherFixture.Hard)
            return;

        var other = args.OtherEntity;

        if (!HasComp<DamageableComponent>(other) || _tag.HasTag(other, ent.Comp.IgnoreTag) ||
            ent.Comp.DamagedEntities.Contains(other))
            args.Cancelled = true;
    }

    private void OnStopThrow(Entity<RustChargeComponent> ent, ref StopThrowEvent args)
    {
        RemCompDeferred(ent.Owner, ent.Comp);
    }

    private void OnLand(Entity<RustChargeComponent> ent, ref LandEvent args)
    {
        RemCompDeferred(ent.Owner, ent.Comp);
    }

    private void OnCollide(Entity<RustChargeComponent> ent, ref StartCollideEvent args)
    {
        if (!args.OtherFixture.Hard)
            return;

        var other = args.OtherEntity;

        if (ent.Comp.DamagedEntities.Contains(other))
            return;

        _audio.PlayPredicted(ent.Comp.HitSound, ent, ent);

        ent.Comp.DamagedEntities.Add(other);

        if (!TryComp(other, out DamageableComponent? damageable) || _tag.HasTag(other, ent.Comp.IgnoreTag))
            return;

        // Damage mobs
        if (HasComp<MobStateComponent>(other))
        {
            _stun.KnockdownOrStun(other, ent.Comp.KnockdownTime); // Reserve: Trauma heretic

            _damageable.TryChangeDamage((other, damageable), // Reserve: Trauma heretic
                ent.Comp.Damage,
                /* Reserve: removed
                false,
                true,
                */
                targetPart: TargetBodyPart.Chest);

            return;
        }

        // Destroy structures
        DestroyStructure(other, ent);
    }

    protected virtual void DestroyStructure(EntityUid uid, EntityUid user)
    {
    }
}
