using Content.Shared.Heretic.Prototypes;
using Content.Goobstation.Maths.FixedPoint;
using Content.Shared._Reserve.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components.Ghoul;
using Content.Shared._Reserve.Heretic.Components.Side;
using Content.Shared._Reserve.Heretic.Systems;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Shitmed.Surgery;
using Content.Shared.DoAfter;
using Content.Shared.Hands;
using Content.Shared.Heretic;
using Content.Shared.Interaction.Events;
using Content.Shared.Rejuvenate;

namespace Content.Shared._Shitcode.Heretic.Systems.Abilities;

public abstract partial class SharedHereticAbilitySystem
{
    // Reserve start: Trauma flesh abilities
    private readonly HashSet<Entity<GhoulComponent>> _lookupGhouls = new();

    [SubscribeLocalEvent]
    private void OnIncreaseFleshGhoulLimit(Entity<HereticComponent> ent, ref IncreaseFleshGhoulLimitEvent args)
    {
        if (Heretic.TryGetRitual(ent.Owner, args.ImperfectRitual, out var ritual))
        {
            ritual.Value.Comp.Limit += args.VoicelessDeadLimitIncrease;
            Dirty(ritual.Value);
        }

        if (!TryComp(ent, out FleshHereticMindComponent? fleshMind))
            return;

        fleshMind.GhoulLimit += args.GhoulLimitIncrease;
        Dirty(ent, fleshMind);
    }

    [SubscribeLocalEvent]
    private void OnPoisonImmune(Entity<FleshPassiveComponent> ent, ref ImmuneToPoisonDamageEvent args)
    {
        args.Immune = true;
    }

    [SubscribeLocalEvent]
    private void OnTouchSpellUsed(Entity<FleshSurgeryComponent> ent, ref TouchSpellUsedEvent args)
    {
        if (!TryComp(args.Target, out GhoulComponent? ghoul))
            return;
        args.Invoke = true;
        HealGhoul((args.Target, ghoul));
    }

    [SubscribeLocalEvent]
    private void OnIgnore(Entity<FleshSurgeryComponent> ent, ref HeldRelayedEvent<SurgeryIgnorePreviousStepsEvent> args)
    {
        args.Args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnPain(Entity<FleshSurgeryComponent> ent, ref HeldRelayedEvent<SurgeryPainEvent> args)
    {
        args.Args.Cancel();
    }

    private void HealGhoul(Entity<GhoulComponent> target)
    {
        var ev = new RejuvenateEvent(false, false);
        RaiseLocalEvent(target, ev);
        if (_mind.TryGetMind(target, out var mindId, out var mind))
            _mind.UnVisit(mindId, mind);
        // In case some organs were restored after rejuvenate
        if (target.Comp.DeathBehavior is not (GhoulDeathBehavior.Gib or GhoulDeathBehavior.GibOrgans))
            _ghoul.MakeOrgansFragile(target);
    }

    [SubscribeLocalEvent]
    private void OnFleshSurgeryUse(Entity<FleshSurgeryComponent> ent, ref UseInHandEvent args)
    {
        if (!TryComp(ent, out TouchSpellComponent? touchSpell))
            return;

        if (!Heretic.TryGetHereticComponent(args.User, out var heretic, out _) ||
            heretic.CurrentPath != HereticPath.Flesh || !heretic.Ascended)
            return;

        var xform = Transform(args.User);
        var coords = _transform.GetMapCoordinates(args.User, xform);
        _lookupGhouls.Clear();
        Lookup.GetEntitiesInRange(coords, ent.Comp.AreaHealRange, _lookupGhouls, LookupFlags.Dynamic);
        foreach (var ghoul in _lookupGhouls)
        {
            HealGhoul(ghoul);
        }

        var cd = _grasp.CalculateAreaGraspCooldown((float) touchSpell.Cooldown.TotalSeconds,
            _lookupGhouls.Count,
            ent.Comp.AreaHealRange);
        if (cd > ent.Comp.MaxAreaCooldown)
            cd = ent.Comp.MaxAreaCooldown;

        var effect = PredictedSpawnAtPosition(ent.Comp.KnitFleshEffect, xform.Coordinates);
        if (TryComp(effect, out AreaGraspEffectComponent? comp))
        {
            comp.SpawnTime = Timing.CurTime;
            Dirty(effect, comp);
        }

        _touchSpell.InvokeTouchSpell((ent.Owner, touchSpell), args.User, cd);
        args.Handled = true;
    }

    public virtual EntityUid? CreateFleshMimic(EntityUid uid,
        EntityUid user,
        int minionId,
        bool giveBlade,
        bool makeGhostRole,
        FixedPoint2 hp,
        EntityUid? hostile,
        bool hostileToUser)
    {
        return null;
    }
    // Reserve end
}
