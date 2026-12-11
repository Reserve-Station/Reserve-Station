// Based on wwdpublic (White Dream) Blood Cult
using Content.Goobstation.Common.Religion;
using Content.Goobstation.Maths.FixedPoint;
using Content.Server.Body.Systems;
using Content.Server.DoAfter;
using Content.Server.Popups;
using Content.Shared._Reserve.Antags.BloodCult.BloodCultist;
using Content.Shared._Reserve.Antags.BloodCult.BloodRites;
using Content.Shared._Shitmed.Damage;
using Content.Shared._Shitmed.Targeting;
using Content.Shared.Body.Components;
using Content.Shared.Chemistry.Components.SolutionManager;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.DoAfter;
using Content.Shared.Fluids.Components;
using Content.Shared.Interaction;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Robust.Server.Audio;
using Robust.Shared.Prototypes;

namespace Content.Server._Reserve.Antags.BloodCult.BloodRites;

public sealed class BloodRitesSystem : SharedBloodRitesSystem
{
    [Dependency] private readonly IPrototypeManager _protoManager = default!;

    [Dependency] private readonly AudioSystem _audio = default!;
    [Dependency] private readonly BloodstreamSystem _bloodstream = default!;
    [Dependency] private readonly DamageableSystem _damageable = default!;
    [Dependency] private readonly DoAfterSystem _doAfter = default!;
    [Dependency] private readonly EntityLookupSystem _lookup = default!;
    [Dependency] private readonly PopupSystem _popup = default!;
    [Dependency] private readonly SharedSolutionContainerSystem _solutionContainer = default!;

    private static readonly ProtoId<ReagentPrototype>[] _acceptedBloodProtos = ["Blood", "Slime"];

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BloodRitesComponent, AfterInteractEvent>(OnAfterInteract);
        SubscribeLocalEvent<BloodRitesComponent, BloodRitesExtractDoAfterEvent>(OnDoAfter);
    }

    private void OnAfterInteract(Entity<BloodRitesComponent> rites, ref AfterInteractEvent args)
    {
        if (args.Handled
            || args.Target is not { } target
            || !TryComp<BloodCultistComponent>(args.User, out var bloodCultist))
            return;

        if (HasComp<BloodCultistComponent>(target))
        {
            if ((!TryComp(target, out BloodstreamComponent? bloodstream)
                    || !RestoreBloodLevel(rites, (args.User, bloodCultist), (target, bloodstream)))
                && (!TryComp(target, out DamageableComponent? damageable)
                    || !Heal(rites, (args.User, bloodCultist), (target, damageable))))
                return;

            _audio.PlayPvs(rites.Comp.BloodRitesAudio, rites);
            args.Handled = true;

            return;
        }

        if (HasComp<BloodstreamComponent>(target))
        {
            var touchEv = new BeforeCastTouchSpellEvent(target);
            RaiseLocalEvent(touchEv);
            if (touchEv.Cancelled)
            {
                args.Handled = true;
                return;
            }

            var ev = new BloodRitesExtractDoAfterEvent();
            var time = rites.Comp.BloodExtractionTime;
            var doAfterArgs = new DoAfterArgs(EntityManager, args.User, time, ev, rites, target)
            {
                BreakOnMove = true,
                BreakOnDamage = true
            };

            if (!_doAfter.TryStartDoAfter(doAfterArgs))
                return;

            args.Handled = true;
            return;
        }

        if (HasComp<PuddleComponent>(target))
            args.Handled = ConsumePuddles(target, (args.User, bloodCultist), rites);
        else if (TryComp<BloodOrbComponent>(target, out var orb))
        {
            if (!args.CanReach)
                return;

            args.Handled = DrainBloodOrb((target, orb), (args.User, bloodCultist), rites);
        }
        else if (TryComp(target, out SolutionContainerManagerComponent? solutionContainer))
            args.Handled = ConsumeBloodFromSolution((target, solutionContainer), (args.User, bloodCultist));

        if (args.Handled)
            _audio.PlayPvs(rites.Comp.BloodRitesAudio, rites);
    }

    private void OnDoAfter(Entity<BloodRitesComponent> rites, ref BloodRitesExtractDoAfterEvent args)
    {
        if (args.Cancelled
            || args.Handled
            || args.Target is not { } target
            || !TryComp(target, out BloodstreamComponent? bloodstream)
            || bloodstream.BloodSolution is not { } solution
            || !TryComp<BloodCultistComponent>(args.User, out var bloodCultist))
            return;

        var extracted = FixedPoint2.Zero;
        foreach (var (reagentId, _) in bloodstream.BloodReferenceSolution.Contents)
        {
            extracted += solution.Comp.Solution.RemoveReagent(
                reagentId.Prototype,
                rites.Comp.BloodExtractionAmount - extracted,
                ignoreReagentData: true);

            if (extracted >= rites.Comp.BloodExtractionAmount)
                break;
        }

        if (extracted <= FixedPoint2.Zero)
            return;

        bloodCultist.StoredBloodAmount += extracted;
        Dirty(args.User, bloodCultist);

        _audio.PlayPvs(rites.Comp.BloodRitesAudio, rites);
        args.Handled = true;
    }

    private bool Heal(Entity<BloodRitesComponent> rites, Entity<BloodCultistComponent> user, Entity<DamageableComponent> target)
    {
        if (target.Comp.TotalDamage == 0)
            return false;

        if (TryComp(target, out MobStateComponent? mobState) && mobState.CurrentState == MobState.Dead)
        {
            _popup.PopupEntity(Loc.GetString("blood-rites-heal-dead"), target, user);
            return false;
        }

        if (!HasComp<BloodstreamComponent>(target))
        {
            _popup.PopupEntity(Loc.GetString("blood-rites-heal-no-bloodstream"), target, user);
            return false;
        }

        var bloodCost = rites.Comp.HealingCost;
        if (target.Owner == user.Owner)
            bloodCost *= rites.Comp.SelfHealRatio;

        if (bloodCost > user.Comp.StoredBloodAmount)
        {
            _popup.PopupEntity(Loc.GetString("blood-rites-not-enough-blood"), rites, user);
            return false;
        }

        var healingLeft = rites.Comp.TotalHealing;

        foreach (var (type, value) in target.Comp.Damage.DamageDict)
        {
            if (!_protoManager.TryIndex(type, out DamageTypePrototype? damageType))
                continue;

            var toHeal = value;
            if (toHeal > healingLeft)
                toHeal = healingLeft;

            _damageable.TryChangeDamage(
                target.Owner,
                new DamageSpecifier(damageType, -toHeal),
                targetPart: TargetBodyPart.All,
                ignoreBlockers: true,
                splitDamage: SplitDamageBehavior.SplitEnsureAll);

            healingLeft -= toHeal;
            if (healingLeft == 0)
                break;
        }

        user.Comp.StoredBloodAmount -= bloodCost;
        Dirty(user);
        return true;
    }

    private bool RestoreBloodLevel(
        Entity<BloodRitesComponent> rites,
        Entity<BloodCultistComponent> user,
        Entity<BloodstreamComponent> target
    )
    {
        if (target.Comp.BloodSolution is null || user.Comp.StoredBloodAmount <= FixedPoint2.Zero)
            return false;

        var missingBlood = target.Comp.BloodSolution.Value.Comp.Solution.AvailableVolume;
        if (missingBlood <= FixedPoint2.Zero)
            return false;

        _bloodstream.FlushChemicals((target.Owner, target.Comp), 10);
        missingBlood = target.Comp.BloodSolution.Value.Comp.Solution.AvailableVolume;
        if (missingBlood <= FixedPoint2.Zero)
            return false;

        var bloodCost = missingBlood * rites.Comp.BloodRegenerationRatio;
        if (target.Owner == user.Owner)
            bloodCost *= rites.Comp.SelfHealRatio;

        if (bloodCost > user.Comp.StoredBloodAmount)
        {
            _popup.PopupEntity(Loc.GetString("blood-rites-no-blood-left"), rites, user);
            bloodCost = user.Comp.StoredBloodAmount;
        }

        _bloodstream.TryModifyBleedAmount((target.Owner, target.Comp), -3);
        _bloodstream.TryModifyBloodLevel((target.Owner, target.Comp), bloodCost / rites.Comp.BloodRegenerationRatio);

        user.Comp.StoredBloodAmount -= bloodCost;
        Dirty(user);
        return true;
    }

    private bool ConsumePuddles(EntityUid origin, Entity<BloodCultistComponent> user, Entity<BloodRitesComponent> rites)
    {
        var coords = Transform(origin).Coordinates;

        var lookup = _lookup.GetEntitiesInRange<PuddleComponent>(
            coords,
            rites.Comp.PuddleConsumeRadius,
            LookupFlags.Uncontained);

        var result = false;
        foreach (var puddle in lookup)
        {
            if (!TryComp(puddle, out SolutionContainerManagerComponent? solutionContainer))
                continue;

            result |= ConsumeBloodFromSolution((puddle, solutionContainer), user);
        }

        return result;
    }

    private bool ConsumeBloodFromSolution(
        Entity<SolutionContainerManagerComponent?> ent,
        Entity<BloodCultistComponent> user
    )
    {
        var totalConsumed = FixedPoint2.Zero;
        foreach (var (_, solution) in _solutionContainer.EnumerateSolutions(ent))
        {
            var consumed = FixedPoint2.Zero;
            foreach (var proto in _acceptedBloodProtos)
                consumed += solution.Comp.Solution.RemoveReagent(proto, 1000, ignoreReagentData: true);

            if (consumed == FixedPoint2.Zero)
                continue;

            totalConsumed += consumed;
            _solutionContainer.UpdateChemicals(solution);
        }

        if (totalConsumed == FixedPoint2.Zero)
            return false;

        user.Comp.StoredBloodAmount += totalConsumed;
        Dirty(user);
        return true;
    }

    private bool DrainBloodOrb(
        Entity<BloodOrbComponent> orb,
        Entity<BloodCultistComponent> user,
        Entity<BloodRitesComponent> rites)
    {
        if (orb.Comp.StoredBlood <= FixedPoint2.Zero)
        {
            QueueDel(orb);
            return false;
        }

        var amount = FixedPoint2.Min(orb.Comp.StoredBlood, rites.Comp.OrbExtractionAmount);
        orb.Comp.StoredBlood -= amount;
        user.Comp.StoredBloodAmount += amount;
        Dirty(orb);
        Dirty(user);

        _popup.PopupEntity(Loc.GetString("blood-rites-orb-absorbed", ("amount", amount.Int())), user, user);

        if (orb.Comp.StoredBlood <= FixedPoint2.Zero)
            QueueDel(orb);

        return true;
    }
}
