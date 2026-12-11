// Based on wwdpublic (White Dream) Blood Cult
using System.Linq;
using Content.Goobstation.Common.Religion;
using Content.Server._Reserve.Antags.BloodCult.Items.BaseAura;
using Content.Server.Popups;
using Content.Server.Stunnable;
using Content.Shared._EinsteinEngines.Silicon.Components;
using Content.Shared._Reserve.Antags.BloodCult.BloodCultist;
using Content.Shared._Reserve.Antags.BloodCult.CombatMark;
using Content.Shared._Reserve.Antags.BloodCult.Construct;
using Content.Shared._Reserve.Antags.BloodCult.Spells;
using Content.Shared.Damage.Systems;
using Content.Shared.Mobs.Components;
using Content.Shared.Popups;
using Content.Shared.Silicons.Borgs.Components;
using Content.Shared.Speech.Muting;
using Content.Shared.StatusEffect;
using Content.Shared.Stunnable;
using Content.Shared.Weapons.Melee.Events;
using Robust.Shared.Timing;

namespace Content.Server._Reserve.Antags.BloodCult.Items.StunAura;

public sealed class StunAuraSystem : BaseAuraSystem<StunAuraComponent>
{
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly PopupSystem _popup = default!;
    [Dependency] private readonly SharedStaminaSystem _stamina = default!;
#pragma warning disable CS0618
    [Dependency] private readonly StatusEffectsSystem _statusEffects = default!;
#pragma warning restore CS0618
    [Dependency] private readonly StunSystem _stun = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<StunAuraComponent, MeleeHitEvent>(OnMeleeHit);
    }

    private void OnMeleeHit(EntityUid uid, StunAuraComponent component, MeleeHitEvent args)
    {
        if (!args.HitEntities.Any())
            return;

        var target = args.HitEntities.First();
        if (args.User == target
            || !HasComp<MobStateComponent>(target)
            || HasComp<BloodCultistComponent>(target)
            || HasComp<ConstructComponent>(target)
            || HasComp<StunnedComponent>(target))
            return;

        var touchEv = new BeforeCastTouchSpellEvent(target);
        RaiseLocalEvent(touchEv);
        if (touchEv.Cancelled)
            return;

        RaiseLocalEvent(uid, new SpeakOnAuraUseEvent(args.User));
        SpawnAtPosition(component.FlashEffect, Transform(target).Coordinates);

        if (HasComp<BorgChassisComponent>(target) || HasComp<SiliconComponent>(target))
        {
            _stun.TryUpdateParalyzeDuration(target, component.ParalyzeDuration);
#pragma warning disable CS0618
            _statusEffects.TryAddStatusEffect<MutedComponent>(target, "Muted", component.MuteDuration, true);
#pragma warning restore CS0618
        }
        else
        {
            _stamina.TakeStaminaDamage(target, component.StaminaDamage, source: args.User, with: uid);
            _stun.TryKnockdown(target, component.KnockdownDuration, true);
#pragma warning disable CS0618
            _statusEffects.TryAddStatusEffect<MutedComponent>(target, "Muted", component.MuteDuration, true);
#pragma warning restore CS0618

            if (!HasComp<StunnedComponent>(target))
            {
                var mark = EnsureComp<BloodCultCombatMarkComponent>(target);
                mark.DisappearTime = _timing.CurTime + mark.Duration;
                Dirty(target, mark);

                _popup.PopupEntity(Loc.GetString("blood-cult-stun-mark-applied"), target, args.User, PopupType.MediumCaution);
            }
        }

        args.Handled = true;
        QueueDel(uid);
    }
}
