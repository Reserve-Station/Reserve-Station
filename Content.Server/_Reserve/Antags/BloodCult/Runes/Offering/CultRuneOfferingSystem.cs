// Based on wwdpublic (White Dream) Blood Cult
using System.Linq;
using Content.Goobstation.Common.Conversion;
using Content.Goobstation.Common.Religion;
using Content.Server._Reserve.GameTicking.Rules;
using Content.Server.Administration.Logs;
using Content.Server.Body.Systems;
using Content.Server.Cuffs;
using Content.Server.Mind;
using Content.Server.Stunnable;
using Content.Shared._EinsteinEngines.Silicon.Components;
using Content.Shared._Reserve.Antags.BloodCult.BloodCultist;
using Content.Shared._Reserve.Antags.BloodCult.Runes;
using Content.Shared._Reserve.Antags.BloodCult.Runes.Components;
using Content.Shared._Reserve.Mood;
using Content.Shared._Shitmed.Damage;
using Content.Shared._Shitmed.Targeting;
using Content.Shared.Cuffs.Components;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.Database;
using Content.Shared.DoAfter;
using Content.Shared.Mindshield.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.StatusEffect;
using Robust.Server.GameObjects;
using Robust.Shared.Player;

namespace Content.Server._Reserve.Antags.BloodCult.Runes.Offering;

public sealed class CultRuneOfferingSystem : EntitySystem
{
    [Dependency] private readonly IAdminLogManager _adminLogger = default!;
    [Dependency] private readonly BloodCultRuleSystem _bloodCultRule = default!;
    [Dependency] private readonly BloodCultRuneSystem _bloodCultRune = default!;
    [Dependency] private readonly BodySystem _body = default!;
    [Dependency] private readonly CuffableSystem _cuffable = default!;
    [Dependency] private readonly DamageableSystem _damageable = default!;
    [Dependency] private readonly MindSystem _mind = default!;
    [Dependency] private readonly MobStateSystem _mobState = default!;
#pragma warning disable CS0618
    [Dependency] private readonly StatusEffectsSystem _statusEffects = default!;
#pragma warning restore CS0618
    [Dependency] private readonly StunSystem _stun = default!;
    [Dependency] private readonly SharedDoAfterSystem _doAfter = default!;
    [Dependency] private readonly TransformSystem _transform = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CultRuneOfferingComponent, InvokeRuneEvent>(OnOfferingRuneInvoked);
        SubscribeLocalEvent<CultRuneOfferingComponent, CultOfferingDoAfterEvent>(OnCultOfferingDoAfter);
    }

    private void OnOfferingRuneInvoked(Entity<CultRuneOfferingComponent> rune, ref InvokeRuneEvent args)
    {
        var possibleTargets = _bloodCultRune.GetTargetsNearRune(
            rune,
            rune.Comp.OfferingRange,
            entity => HasComp<BloodCultistComponent>(entity));

        if (possibleTargets.Count == 0)
        {
            args.Cancel();
            return;
        }

        var target = possibleTargets.First();
        if (!TryOffer(rune, target, args.User, args.Invokers.Count))
            args.Cancel();
    }

    private bool TryOffer(Entity<CultRuneOfferingComponent> rune, EntityUid target, EntityUid user, int invokersTotal)
    {
        // if the target is dead we should always sacrifice it.
        if (_mobState.IsDead(target))
        {
            StartSacrificeDoAfter(rune, target, user);
            return true;
        }

        if (!_mind.TryGetMind(target, out _, out _) || _bloodCultRule.IsTarget(target) ||
            HasComp<BibleUserComponent>(target) || HasComp<MindShieldComponent>(target) ||
            HasComp<SiliconComponent>(target))
            return TrySacrifice(rune, target, invokersTotal, user);

        var convEv = new BeforeConversionEvent(target);
        RaiseLocalEvent(target, ref convEv, true);
        if (convEv.Blocked)
            return TrySacrifice(rune, target, invokersTotal, user);

        return TryConvert(rune, target, user, invokersTotal);
    }

    private bool TrySacrifice(Entity<CultRuneOfferingComponent> rune, EntityUid target, int invokersAmount, EntityUid user)
    {
        if (invokersAmount < rune.Comp.AliveSacrificeInvokersAmount)
            return false;

        StartSacrificeDoAfter(rune, target, user);
        return true;
    }

    private bool TryConvert(Entity<CultRuneOfferingComponent> rune, EntityUid target, EntityUid user, int invokersTotal)
    {
        if (invokersTotal < rune.Comp.ConvertInvokersAmount)
            return false;

        if (!HasComp<ActorComponent>(target) || !_bloodCultRule.Convert(target))
            return false;

        var charges = _bloodCultRule.GetRevivalCharges();
        _bloodCultRule.SetRevivalCharges(charges + rune.Comp.ReviveChargesPerOffering);
        Convert(rune, target, user);
        return true;
    }

    private void StartSacrificeDoAfter(Entity<CultRuneOfferingComponent> rune, EntityUid target, EntityUid? user)
    {
        if (!Exists(target))
            return;

        var doAfterArgs = new DoAfterArgs(
            EntityManager,
            user ?? target,
            rune.Comp.SacrificeDelay,
            new CultOfferingDoAfterEvent(),
            rune,
            target: target
        )
        {
            BreakOnMove = true,
        };

        _doAfter.TryStartDoAfter(doAfterArgs);
    }

    private void OnCultOfferingDoAfter(Entity<CultRuneOfferingComponent> rune, ref CultOfferingDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || args.Args.Target == null)
            return;

        if (args.Target is not { Valid: true } target || !Exists(target) || TerminatingOrDeleted(target))
            return;

        if (!_transform.InRange(Transform(rune).Coordinates, Transform(target).Coordinates, rune.Comp.OfferingRange))
            return;

        Sacrifice(rune, target, args.User);
    }

    private void Sacrifice(Entity<CultRuneOfferingComponent> rune, EntityUid target, EntityUid user)
    {
        _adminLogger.Add(LogType.AntagSelection, LogImpact.High, $"{ToPrettyString(user)} sacrificed {ToPrettyString(target)} on {ToPrettyString(rune)}.");
        var hasMind = _mind.TryGetMind(target, out var mindId, out _);
        _bloodCultRule.RecordSacrifice(hasMind ? mindId : null, target);
        var charges = _bloodCultRule.GetRevivalCharges();
        _bloodCultRule.SetRevivalCharges(charges + rune.Comp.ReviveChargesPerOffering);
        var transform = Transform(target);

        if (!hasMind)
            Spawn(rune.Comp.SoulShardGhostProto, transform.Coordinates);
        else
        {
            var shard = Spawn(rune.Comp.SoulShardProto, transform.Coordinates);
            _mind.TransferTo(mindId, shard);
            _mind.UnVisit(mindId);
        }

        _body.GibBody(target);
    }

    private void Convert(Entity<CultRuneOfferingComponent> rune, EntityUid target, EntityUid user)
    {
        _stun.TryUpdateStunDuration(target, TimeSpan.FromSeconds(2f));
        RaiseLocalEvent(target, new MoodEffectEvent("BloodCultConvert"));
        if (TryComp(target, out CuffableComponent? cuffs) &&
            _cuffable.TryGetAllCuffs((target, cuffs), out var allCuffs) &&
            allCuffs.Count >= 1)
        {
            _cuffable.Uncuff(target, user, allCuffs[^1]);
        }

        _statusEffects.TryRemoveStatusEffect(target, "Muted");
        _damageable.TryChangeDamage(
            target,
            rune.Comp.ConvertHealing,
            targetPart: TargetBodyPart.All,
            ignoreBlockers: true,
            splitDamage: SplitDamageBehavior.SplitEnsureAll);
    }
}
