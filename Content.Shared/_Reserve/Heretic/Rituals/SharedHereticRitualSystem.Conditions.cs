using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using System.Linq;
using System.Text;
using Content.Shared.Stacks;
using Content.Shared.Heretic;
using Content.Shared.Heretic.Components;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components.Ghoul;
using Content.Shared._Reserve.Heretic.Components.Side;

namespace Content.Shared._Reserve.Heretic.Rituals;

public abstract partial class SharedHereticRitualSystem
{
    public void SubscribeConditions()
    {
        SubscribeLocalEvent<TransformComponent, HereticRitualConditionEvent<IsTargetCondition>>(OnTargetCheck);
        SubscribeLocalEvent<TransformComponent, HereticRitualConditionEvent<ConditionsRitualCondition>>(
            OnApplyConditions);
        SubscribeLocalEvent<TransformComponent, HereticRitualConditionEvent<IsLimitedOutputCondition>>(
            OnLimitedCondition);
        SubscribeLocalEvent<HereticRitualComponent, HereticRitualConditionEvent<ProcessIngredientsCondition>>(
            OnProcessIngredients);
        SubscribeLocalEvent<HereticComponent, HereticRitualConditionEvent<CanAscendCondition>>(OnCanAscend);
        SubscribeLocalEvent<HereticComponent, HereticRitualConditionEvent<ObjectivesCompleteCondition>>(
            OnObjectivesComplete);
        SubscribeLocalEvent<HereticRitualComponent, HereticRitualConditionEvent<TryApplyEffectSequenceCondition>>(
            OnApplySequence);

        SubscribeLocalEvent<TransformComponent, HereticRitualConditionEvent<HereticMinStageCondition>>(OnMinStage);
        SubscribeLocalEvent<TransformComponent, HereticRitualConditionEvent<HereticMinPassiveLevelCondition>>(
            OnMinLevel);
        SubscribeLocalEvent<TransformComponent, HereticRitualConditionEvent<BackstabCondition>>(OnBackstab);
        SubscribeLocalEvent<TransformComponent, HereticRitualConditionEvent<TryMakeRustWallCondition>>(OnRustWall);
        SubscribeLocalEvent<TransformComponent, HereticRitualConditionEvent<FleshGhoulLimitCondition>>(
            OnFleshGhoulLimitCheck);
    }

    private void OnFleshGhoulLimitCheck(Entity<TransformComponent> ent,
        ref HereticRitualConditionEvent<FleshGhoulLimitCondition> args)
    {
        if (!TryGetValue(args.Ritual, Performer, out EntityUid user) ||
            !TryGetValue(args.Ritual, Mind, out EntityUid mind) ||
            !TryComp(mind, out FleshHereticMindComponent? fleshMind))
            return;

        fleshMind.Ghouls = fleshMind.Ghouls.Where(Exists).ToList();
        args.Result = fleshMind.Ghouls.Count < fleshMind.GhoulLimit;

        // Below we kill 1 existing ghoul that is ssd to free up the limit
        // This _net check WILL cause misspredicts if any ghoul is successfully killed, but it is checking for
        // player sessions which client doesn't see anyway
        if (args.Result || _net.IsClient)
            return;

        if (fleshMind.Ghouls.Any(x => _ghoul.TryKillAndDeconvertInactiveGhoul(x)))
            args.Result = fleshMind.Ghouls.Count < fleshMind.GhoulLimit;

        if (!args.Result)
            _popup.PopupEntity(Loc.GetString("heretic-ritual-fail-ghoul-limit"), user, user);
    }

    private void OnRustWall(Entity<TransformComponent> ent,
        ref HereticRitualConditionEvent<TryMakeRustWallCondition> args)
    {
        if (!TryGetValue(args.Ritual, Performer, out EntityUid user) ||
            !TryGetValue(args.Ritual, Mind, out EntityUid mind) || !TryComp(mind, out HereticComponent? heretic))
            return;

        args.Result = _ability.TryMakeRustWall(ent, user, heretic, args.Condition.RustStrengthOverride);
    }

    private void OnBackstab(Entity<TransformComponent> ent, ref HereticRitualConditionEvent<BackstabCondition> args)
    {
        if (!TryGetValue(args.Ritual, Performer, out EntityUid user))
            return;

        args.Result = _backStab.TryBackstab(ent,
            user,
            args.Condition.Tolerance,
            args.Condition.ShowPopup,
            args.Condition.PlaySound,
            args.Condition.AlwaysBackstabLaying);
    }

    private void OnMinLevel(Entity<TransformComponent> ent,
        ref HereticRitualConditionEvent<HereticMinPassiveLevelCondition> args)
    {
        if (!TryGetValue(args.Ritual, Mind, out EntityUid mind) || !TryComp(mind, out HereticComponent? heretic))
            return;

        args.Result = heretic.PassiveLevel >= args.Condition.MinLevel;
    }

    private void OnMinStage(Entity<TransformComponent> ent,
        ref HereticRitualConditionEvent<HereticMinStageCondition> args)
    {
        if (!TryGetValue(args.Ritual, Mind, out EntityUid mind) || !TryComp(mind, out HereticComponent? heretic))
            return;

        args.Result = heretic.PathStage >= args.Condition.MinStage;
    }

    private void OnLimitedCondition(Entity<TransformComponent> ent,
        ref HereticRitualConditionEvent<IsLimitedOutputCondition> args)
    {
        args.Result = Comp<HereticRitualComponent>(args.Ritual).LimitedOutput.Contains(ent.Owner);
    }

    private void OnApplyConditions(Entity<TransformComponent> ent,
        ref HereticRitualConditionEvent<ConditionsRitualCondition> args)
    {
        args.Result = args.Condition.RequireAll
            ? _effects.TryConditions(ent, args.Condition.Conditions, args.Ritual)
            : _effects.AnyCondition(ent, args.Condition.Conditions, args.Ritual);
    }

    private void OnApplySequence(Entity<HereticRitualComponent> ent,
        ref HereticRitualConditionEvent<TryApplyEffectSequenceCondition> args)
    {
        TryGetValue(args.Ritual, Performer, out EntityUid? user);

        args.Result = _effects.TryEffects(ent,
            ent.Comp.Effects.Skip(args.Condition.From).Take(args.Condition.To - args.Condition.From),
            args.Ritual,
            user);
    }

    private void OnObjectivesComplete(Entity<HereticComponent> ent,
        ref HereticRitualConditionEvent<ObjectivesCompleteCondition> args)
    {
        args.Result = _heretic.ObjectivesAllowAscension(ent);
    }

    private void OnCanAscend(Entity<HereticComponent> ent, ref HereticRitualConditionEvent<CanAscendCondition> args)
    {
        args.Result = ent.Comp.CanAscend;
    }

    private void OnProcessIngredients(Entity<HereticRitualComponent> ent,
        ref HereticRitualConditionEvent<ProcessIngredientsCondition> args)
    {
        if (args.Condition.ApplyOn == string.Empty)
            return;

        var missingList = new Dictionary<LocId, int>();
        var toDelete = new HashSet<EntityUid>();
        var toSplit = new Dictionary<Entity<StackComponent>, int>();

        var ingredients = CompOrNull<HereticKnowledgeRitualComponent>(ent)?.Ingredients ?? args.Condition.Ingredients;

        var ingredientAmounts = Enumerable.Repeat(0, ingredients.Count).ToList();

        foreach (var look in args.Ritual.Comp.Raiser.GetTargets<EntityUid>(args.Condition.ApplyOn))
        {
            var stack = _stackQuery.CompOrNull(look);
            var available = stack?.Count ?? 1;
            var used = 0;

            for (var i = 0; i < ingredients.Count; i++)
            {
                if (available <= 0)
                    break;

                var ritIng = ingredients[i];
                var compAmount = ingredientAmounts[i];

                if (compAmount >= ritIng.Amount)
                    continue;

                if (!_whitelist.CheckBoth(look, ritIng.Blacklist, ritIng.Whitelist))
                    continue;

                var amount = Math.Min(available, ritIng.Amount - compAmount);

                ingredientAmounts[i] += amount;
                available -= amount;
                used += amount;
            }

            if (used == 0)
                continue;

            if (stack == null || available <= 0)
                toDelete.Add(look);
            else
                toSplit[(look, stack)] = used;
        }

        for (var i = 0; i < ingredients.Count; i++)
        {
            var ritIng = ingredients[i];
            var difference = ritIng.Amount - ingredientAmounts[i];
            if (difference > 0)
                missingList.Add(ritIng.Name, difference);
        }

        if (missingList.Count == 0)
        {
            args.Result = true;
            args.Ritual.Comp.Blackboard[args.Condition.DeleteEntitiesKey] = toDelete;
            args.Ritual.Comp.Blackboard[args.Condition.SplitEntitiesKey] = toSplit;
            return;
        }

        var sb = new StringBuilder();
        foreach (var (name, amount) in missingList)
        {
            sb.Append($"{Loc.GetString(name)} x{amount} ");
        }

        sb.Remove(sb.Length - 1, 1);

        var str = Loc.GetString("heretic-ritual-fail-items", ("itemlist", sb.ToString()));
        CancelCondition(args.Ritual, ref args, str);
    }

    private void OnTargetCheck(Entity<TransformComponent> ent, ref HereticRitualConditionEvent<IsTargetCondition> args)
    {
        if (!TryGetValue(args.Ritual, Mind, out EntityUid mind) || !TryComp(mind, out HereticComponent? heretic))
        {
            CancelCondition(args.Ritual, ref args);
            return;
        }

        args.Result = IsSacrificeTarget((mind, heretic), ent);
    }
}
