// Based on wwdpublic (White Dream) Blood Cult
using System.Linq;
using Content.Server._Reserve.GameTicking.Rules;
using Content.Server._Shitmed.Medical.Trauma;
using Content.Server.Body.Systems;
using Content.Server.EUI;
using Content.Server.Ghost;
using Content.Server.Mind;
using Content.Server.Popups;
using Content.Shared._Reserve.Antags.BloodCult.BloodCultist;
using Content.Shared._Reserve.Antags.BloodCult.Runes.Components;
using Content.Shared._Shitmed.Damage;
using Content.Shared._Shitmed.Medical.Surgery.Consciousness.Components;
using Content.Shared._Shitmed.Medical.Surgery.Consciousness.Systems;
using Content.Shared._Shitmed.Targeting;
using Content.Shared.Atmos.Rotting;
using Content.Shared.Body.Components;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Robust.Shared.Player;

namespace Content.Server._Reserve.Antags.BloodCult.Runes.Revive;

public sealed class CultRuneReviveSystem : EntitySystem
{
    [Dependency] private readonly ISharedPlayerManager _player = default!;
    [Dependency] private readonly EuiManager _eui = default!;

    [Dependency] private readonly BloodCultRuleSystem _bloodCultRule = default!;
    [Dependency] private readonly BloodCultRuneSystem _bloodCultRune = default!;
    [Dependency] private readonly BloodstreamSystem _bloodstream = default!;
    [Dependency] private readonly ConsciousnessSystem _consciousness = default!;
    [Dependency] private readonly DamageableSystem _damageable = default!;
    [Dependency] private readonly MindSystem _mind = default!;
    [Dependency] private readonly MobStateSystem _mobState = default!;
    [Dependency] private readonly MobThresholdSystem _threshold = default!;
    [Dependency] private readonly PopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CultRuneReviveComponent, InvokeRuneEvent>(OnReviveRuneInvoked);
    }

    private void OnReviveRuneInvoked(Entity<CultRuneReviveComponent> ent, ref InvokeRuneEvent args)
    {
        var charges = _bloodCultRule.GetRevivalCharges();
        if (charges <= 0)
        {
            _popup.PopupEntity(Loc.GetString("blood-cult-rune-revive-no-charges"), args.User, args.User);
            args.Cancel();
            return;
        }

        var possibleTargets = _bloodCultRune.GetTargetsNearRune(
            ent,
            ent.Comp.ReviveRange,
            entity =>
                !HasComp<BloodCultistComponent>(entity) ||
                !HasComp<DamageableComponent>(entity) ||
                !HasComp<MobThresholdsComponent>(entity) ||
                !HasComp<MobStateComponent>(entity) ||
                _mobState.IsAlive(entity)
        );

        if (possibleTargets.Count == 0)
        {
            _popup.PopupEntity(Loc.GetString("blood-cult-rune-no-targets"), args.User, args.User);
            args.Cancel();
            return;
        }

        var victim = possibleTargets.First();
        if (!Revive(victim, args.User, ent))
        {
            _popup.PopupEntity(Loc.GetString("blood-cult-rune-revive-failed"), args.User, args.User);
            args.Cancel();
            return;
        }

        _bloodCultRule.SetRevivalCharges(charges - 1);
    }

    private bool Revive(EntityUid target, EntityUid user, Entity<CultRuneReviveComponent> rune)
    {
        RemCompDeferred<RottingComponent>(target);
        RemCompDeferred<ConstantBleedComponent>(target);

        if (HasComp<ConsciousnessComponent>(target) && _consciousness.TryGetNerveSystem(target, out _))
        {
            _consciousness.RemoveConsciousnessModifier(target, target, "Suffocation");
            _consciousness.RemoveConsciousnessModifier(target, target, "DeathThreshold");
        }

        _damageable.TryChangeDamage(
            target,
            rune.Comp.Healing,
            true,
            targetPart: TargetBodyPart.All,
            ignoreBlockers: true,
            splitDamage: SplitDamageBehavior.SplitEnsureAll);

        if (!_threshold.TryGetThresholdForState(target, MobState.Dead, out var deadThreshold)
            || !TryComp<DamageableComponent>(target, out var damageable)
            || _threshold.CheckVitalDamage(target, damageable) >= deadThreshold)
            return false;

        if (TryComp<BloodstreamComponent>(target, out var bloodstream))
        {
            _bloodstream.TryModifyBleedAmount((target, bloodstream), -bloodstream.BleedAmount);
            var minBlood = bloodstream.BloodReferenceSolution.Volume * 0.75f;
            if (bloodstream.BloodSolution is { } bloodSol && bloodSol.Comp.Solution.Volume < minBlood)
                _bloodstream.TryModifyBloodLevel((target, bloodstream), minBlood - bloodSol.Comp.Solution.Volume);
        }

        _mobState.ChangeMobState(target, MobState.SoftCritical, origin: user);
        if (_mind.TryGetMind(target, out _, out var mind)
            && mind.UserId is { } userId
            && _player.TryGetSessionById(userId, out var playerSession)
            && mind.CurrentEntity != target)
        {
            _eui.OpenEui(new ReturnToBodyEui(mind, _mind, _player), playerSession);
        }

        return true;
    }
}
