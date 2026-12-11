using Content.Shared._Reserve.Antags.BloodCult.BloodRites;
using Content.Shared._Reserve.Antags.BloodCult.CultItem;
using Content.Shared._Reserve.Antags.BloodCult.Items.ShadowShacklesAura;
using Content.Shared.Damage.Systems;
using Content.Shared.Speech.Muting;
using Content.Shared.StatusEffect;
using Content.Shared.Stunnable;
using Content.Shared.Weapons.Melee.Events;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Network;
using Robust.Shared.Timing;

namespace Content.Shared._Reserve.Antags.BloodCult.CombatMark;

public sealed class BloodCultCombatMarkSystem : EntitySystem
{
    [Dependency] private readonly INetManager _net = default!;
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly SharedStaminaSystem _stamina = default!;
#pragma warning disable CS0618
    [Dependency] private readonly StatusEffectsSystem _statusEffects = default!;
#pragma warning restore CS0618

    private EntityQuery<CultItemComponent> _cultItemQuery;
    private EntityQuery<BloodRitesComponent> _ritesQuery;
    private EntityQuery<ShadowShacklesAuraComponent> _shacklesQuery;

    public override void Initialize()
    {
        base.Initialize();

        _cultItemQuery = GetEntityQuery<CultItemComponent>();
        _ritesQuery = GetEntityQuery<BloodRitesComponent>();
        _shacklesQuery = GetEntityQuery<ShadowShacklesAuraComponent>();

        SubscribeLocalEvent<BloodCultCombatMarkComponent, ComponentInit>(OnInit);
        SubscribeLocalEvent<BloodCultCombatMarkComponent, AttackedEvent>(OnAttacked);
        SubscribeLocalEvent<BloodCultCombatMarkComponent, StunnedEvent>(OnStunned);
    }

    private void OnInit(Entity<BloodCultCombatMarkComponent> ent, ref ComponentInit args)
    {
        if (ent.Comp.DisappearTime != TimeSpan.Zero)
            return;

        ent.Comp.DisappearTime = _timing.CurTime + ent.Comp.Duration;
        Dirty(ent);
    }

    private void OnAttacked(Entity<BloodCultCombatMarkComponent> ent, ref AttackedEvent args)
    {
        if (!_cultItemQuery.HasComp(args.Used)
            || _ritesQuery.HasComp(args.Used)
            || _shacklesQuery.HasComp(args.Used))
            return;

        _stamina.TakeStaminaDamage(ent.Owner, ent.Comp.StaminaDamage, source: args.User, with: args.Used, immediate: true);
#pragma warning disable CS0618
        _statusEffects.TryAddStatusEffect<MutedComponent>(ent.Owner, "Muted", ent.Comp.MuteDuration, true);
#pragma warning restore CS0618
        _audio.PlayPredicted(ent.Comp.TriggerSound, ent.Owner, args.User);
        RemCompDeferred(ent, ent.Comp);
    }

    private void OnStunned(Entity<BloodCultCombatMarkComponent> ent, ref StunnedEvent args)
    {
        RemCompDeferred(ent, ent.Comp);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_net.IsClient)
            return;

        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<BloodCultCombatMarkComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (now < comp.DisappearTime)
                continue;

            RemCompDeferred(uid, comp);
        }
    }
}
