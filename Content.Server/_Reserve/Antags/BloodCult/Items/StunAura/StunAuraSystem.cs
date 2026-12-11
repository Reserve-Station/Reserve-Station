// Based on wwdpublic (White Dream) Blood Cult
using System.Linq;
using Content.Goobstation.Common.Religion;
using Content.Server._Reserve.Antags.BloodCult.Items.BaseAura;
using Content.Server.Stunnable;
using Content.Shared._Reserve.Antags.BloodCult.BloodCultist;
using Content.Shared._Reserve.Antags.BloodCult.Construct;
using Content.Shared._Reserve.Antags.BloodCult.Spells;
using Content.Shared.Speech.Muting;
using Content.Shared.StatusEffect;
using Content.Shared.Weapons.Melee.Events;

namespace Content.Server._Reserve.Antags.BloodCult.Items.StunAura;

public sealed class StunAuraSystem : BaseAuraSystem<StunAuraComponent>
{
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
        if (args.User == target || HasComp<BloodCultistComponent>(target) || HasComp<ConstructComponent>(target))
            return;

        var touchEv = new BeforeCastTouchSpellEvent(target);
        RaiseLocalEvent(touchEv);
        if (touchEv.Cancelled)
            return;

        RaiseLocalEvent(uid, new SpeakOnAuraUseEvent(args.User));

#pragma warning disable CS0618
        _statusEffects.TryAddStatusEffect<MutedComponent>(target, "Muted", component.MuteDuration, true);
#pragma warning restore CS0618
        _stun.TryUpdateParalyzeDuration(target, component.ParalyzeDuration);
        QueueDel(uid);
    }
}
