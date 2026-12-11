using System.Linq;
using Content.Goobstation.Maths.FixedPoint;
using Content.Server.Body.Systems;
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Components;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Movement.Systems;
using Content.Server._Reserve.Heretic.Components.PathSpecific;
using Robust.Shared.Prototypes;

namespace Content.Server._Reserve.Heretic.Systems.PathSpecific;

public sealed partial class ChampionStanceSystem : EntitySystem
{
    [Dependency] private MobThresholdSystem _threshold = default!;
    [Dependency] private MovementSpeedModifierSystem _movement = default!;
    [Dependency] private BodySystem _body = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ChampionStanceComponent, DamageModifyEvent>(OnDamageModify);
        SubscribeLocalEvent<ChampionStanceComponent, ComponentStartup>(OnChampionStartup);
        SubscribeLocalEvent<ChampionStanceComponent, ComponentShutdown>(OnChampionShutdown);
    }

    private void OnChampionShutdown(Entity<ChampionStanceComponent> ent, ref ComponentShutdown args)
    {
        if (TerminatingOrDeleted(ent))
            return;

        MakePartsRemovable(ent, true);
        _movement.RefreshMovementSpeedModifiers(ent.Owner);
    }

    private void OnChampionStartup(Entity<ChampionStanceComponent> ent, ref ComponentStartup args)
    {
        MakePartsRemovable(ent, false);
        _movement.RefreshMovementSpeedModifiers(ent.Owner);
    }

    private void MakePartsRemovable(EntityUid uid, bool removable)
    {
        foreach (var (partUid, _) in _body.GetBodyChildren(uid))
        {
            if (!TryComp<WoundableComponent>(partUid, out var woundable))
                continue;

            woundable.CanRemove = removable;
            Dirty(partUid, woundable);
        }
    }

    public bool Condition(Entity<ChampionStanceComponent> ent)
    {
        if (!TryComp(ent, out MobThresholdsComponent? thresholdComp) ||
            !TryComp(ent, out DamageableComponent? dmg))
            return false;

        if (!_threshold.TryGetThresholdForState(ent, MobState.SoftCritical, out var threshold, thresholdComp) &&
            !_threshold.TryGetThresholdForState(ent, MobState.Critical, out threshold, thresholdComp) &&
            !_threshold.TryGetThresholdForState(ent, MobState.Dead, out threshold, thresholdComp))
            return false;

        return _threshold.CheckVitalDamage(ent.Owner, dmg) >= threshold.Value * 0.5f;
    }

    private void OnDamageModify(Entity<ChampionStanceComponent> ent, ref DamageModifyEvent args)
    {
        if (!Condition(ent))
            return;

        var dict = new Dictionary<ProtoId<DamageTypePrototype>, FixedPoint2>(args.OriginalDamage.DamageDict.Count);
        foreach (var key in args.OriginalDamage.DamageDict.Keys)
        {
            if (args.OriginalDamage.WoundSeverityMultipliers.TryGetValue(key, out var existing))
                dict[key] = existing * 0.5f;
            else
                dict[key] = 0.5f;
        }

        args.Damage.WoundSeverityMultipliers = dict;
    }
}
