// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Shared.Clothing.Components;
using Content.Server.GameTicking.Rules;
using Content.Server._Reserve.Heretic.Components;
using Content.Server._Reserve.Heretic.Components.PathSpecific;
using Content.Server._Reserve.Heretic.Systems;
using Content.Server._Reserve.Heretic.Systems.PathSpecific;
using Content.Server.Heretic.Components;
using Content.Server.Heretic.Components.PathSpecific;
using Content.Server.Heretic.EntitySystems;
using Content.Server.Heretic.EntitySystems.PathSpecific;
using Content.Shared.Heretic;
using Content.Goobstation.Shared.Disease.Components;
using Content.Shared._Shitmed.Body;
using Content.Server.Ghost.Roles.Components;
using Content.Shared.Body;
using Content.Shared.Body.Components;
using Content.Shared.Body.Organ;
using Content.Shared.Body.Systems;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Cloning;
using Content.Shared.Damage;
using Content.Goobstation.Maths.FixedPoint;
using Content.Shared.Hands.Components;
using Content.Shared.Interaction.Components;
using Content.Server.Body.Components;
using Content.Shared.Mobs.Components;
using Content.Shared.NPC.Components;
using Content.Shared.Silicons.Borgs.Components;
using Content.Shared.Stunnable;
using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Ranged.Components;
using Content.Goobstation.Common.Heretic;
using Content.Shared._Reserve.Heretic.Components.Ghoul;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Flesh;
using Robust.Shared.Audio;
using Robust.Shared.Containers;

using Robust.Shared.Prototypes;
using Content.Shared.Heretic.Prototypes;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Reserve.Heretic.Events;

namespace Content.Server.Heretic.Abilities;

public sealed partial class HereticAbilitySystem
{
    // Reserve start: Trauma heretic
    [Dependency] private SharedSolutionContainerSystem _solution = default!;
    [Dependency] private EntityQuery<CartridgeAmmoComponent> _cartridgeQuery = default!;

    // Reserve end
    private static readonly ProtoId<CloningSettingsPrototype> Settings = "FleshMimic";
    private static readonly SoundSpecifier MimicSpawnSound = new SoundCollectionSpecifier("gib");

/* Reserve: removed
    protected override void SubscribeFlesh()
*/
    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void OnConsumingFood(Entity<FleshPassiveComponent> ent, ref ConsumingFoodEvent args)
    // Reserve end
    {
/* Reserve: removed
        base.SubscribeFlesh();

        SubscribeLocalEvent<FleshPassiveComponent, DamageChangedEvent>(OnDamageChanged);
        SubscribeLocalEvent<FleshPassiveComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<FleshPassiveComponent, GetBodyOrganOverrideEvent<StomachComponent>>(OnGetStomach);
        SubscribeLocalEvent<FleshPassiveComponent, IngestingEvent>(OnIngesting);
        SubscribeLocalEvent<FleshPassiveComponent, ExcludeMetabolismGroupsEvent>(OnExclude);
        SubscribeLocalEvent<FleshPassiveComponent, ComponentShutdown>(OnShutdown);
    }

    private void OnShutdown(Entity<FleshPassiveComponent> ent, ref ComponentShutdown args)
    {
        if (TerminatingOrDeleted(ent.Comp.FleshStomach))
*/
        if (HasComp<LordOfTheNightComponent>(ent)) // Reserve: Trauma heretic
            return;

/* Reserve: removed
        QueueDel(ent.Comp.FleshStomach);
    }

    private void OnExclude(Entity<FleshPassiveComponent> ent, ref ExcludeMetabolismGroupsEvent args)
    {
        var stomach = ResolveStomach(ent);
        ent.Comp.FleshStomach = stomach;
        if (args.Metabolizer == stomach.Owner)
*/
        if (args.Volume <= FixedPoint2.Zero) // Reserve: Trauma heretic
            return;

/* Reserve: removed
        args.Groups ??= [];
        args.Groups.Add("Food");
        args.Groups.Add("Drink");
    }

    private void OnIngesting(Entity<FleshPassiveComponent> ent, ref IngestingEvent args)
    {
        var volume = args.Split.Volume;

        if (volume <= FixedPoint2.Zero)
*/
        if (!Heretic.TryGetHereticComponent(ent.Owner, out var heretic, out _)) // Reserve: Trauma heretic
            return;

/* Reserve: removed
        if (!Heretic.TryGetHereticComponent(ent, out var heretic, out _) || heretic.PathStage <= 0)
            return;

        var multiplier = GetMultiplier((ent.Owner, ent.Comp), heretic, volume, args.Food, out var stage, out var multipliersApplied);
*/
        var multiplier = GetMultiplier((ent.Owner, ent.Comp), heretic, ref args, out var multipliersApplied); // Reserve: Trauma heretic
        if (!multipliersApplied)
            return;

/* Reserve: removed
        var time = TimeSpan.FromMinutes(1) * stage;
        if (heretic.Ascended)
            time += TimeSpan.FromMinutes(1);

        ApplyMultiplier(ent, multiplier * ent.Comp.BaseHealingPerFlesh, time, MartialArtModifierType.Healing);
        ApplyMultiplier(ent, multiplier * ent.Comp.BaseAttackRatePerFlesh, time, MartialArtModifierType.AttackRate);
        ApplyMultiplier(ent, multiplier * ent.Comp.BaseMoveSpeedPerFlesh, time, MartialArtModifierType.MoveSpeed);
        _modifier.RefreshMovementSpeedModifiers(ent.Owner);
*/
        // Reserve start: Trauma heretic
        IHateWoundMed(ent.Owner,
            AllDamage * multiplier * ent.Comp.Heal,
            multiplier * ent.Comp.BloodHeal,
            multiplier * ent.Comp.BleedHeal,
            0);
        // Reserve end
    }

    private float GetMultiplier(Entity<FleshPassiveComponent> ent,
/* Reserve: removed
        HereticComponent heretic,
        FixedPoint2 volume,
        EntityUid food,
        out float stage,
*/
        // Reserve start: Trauma heretic
        HereticComponent heretic,
        ref ConsumingFoodEvent args,
        // Reserve end
        out bool multipliersApplied)
    {
/* Reserve: removed
        stage = MathF.Pow(heretic.PathStage, 0.3f);
        var multiplier = volume.Float() * stage;
*/
        var multiplier = args.Volume.Float(); // Reserve: Trauma heretic
        var oldMult = multiplier;

/* Reserve: removed
        if (HasComp<MobStateComponent>(food))
*/
        if (HasComp<MobStateComponent>(args.Food)) // Reserve: Trauma heretic
            multiplier *= ent.Comp.MobMultiplier;
/* Reserve: removed
        if (HasComp<BrainComponent>(food))
*/
        if (HasComp<BrainComponent>(args.Food)) // Reserve: Trauma heretic
            multiplier *= ent.Comp.BrainMultiplier;
/* Reserve: removed
        if (HasComp<BodyPartComponent>(food))
*/
        // Reserve start: Trauma heretic
        if (HasComp<OrganComponent>(args.Food))
            multiplier *= ent.Comp.OrganMultiplier;
        // Reserve end
        if (HasComp<HumanOrganComponent>(args.Food)) // Reserve: Trauma heretic
            multiplier *= ent.Comp.HumanMultiplier;
/* Reserve: removed
        if (_tag.HasTag(food, ent.Comp.MeatTag))
            multiplier *= ent.Comp.MeatMultiplier;
*/

        multipliersApplied = oldMult < multiplier; // Reserve: Trauma heretic
        if (heretic.Ascended)
            multiplier *= ent.Comp.AscensionMultiplier;

/* Reserve: removed
        multipliersApplied = oldMult < multiplier;
*/
        return multiplier;
    }

/* Reserve: removed
    // Martial arts cuz yeah
    private void ApplyMultiplier(EntityUid uid, float multiplier, TimeSpan time, MartialArtModifierType type)
*/
    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void OnMapInit(Entity<FleshPassiveComponent> ent, ref MapInitEvent args)
    // Reserve end
    {
/* Reserve: removed
        if (Math.Abs(multiplier) < 0.01f || time <= TimeSpan.Zero)
            return;

        var multComp = EnsureComp<MartialArtModifiersComponent>(uid);
        multComp.Data.Add(new MartialArtModifierData
        {
            Type = type,
            Multiplier = multiplier + 1f,
            EndTime = Timing.CurTime + time,
        });

        Dirty(uid, multComp);
*/
        // Reserve start: Trauma heretic
        RemCompDeferred<DiseaseCarrierComponent>(ent);
        ResolveStomach(ent);
        // Reserve end
    }

/* Reserve: removed
    private void OnGetStomach(Entity<FleshPassiveComponent> ent, ref GetBodyOrganOverrideEvent<StomachComponent> args)
*/
    private EntityUid? ResolveStomach(Entity<FleshPassiveComponent> ent) // Reserve: Trauma heretic
    {
/* Reserve: removed
        var stomach = ResolveStomach(ent);
        ent.Comp.FleshStomach = stomach;
        args.Organ = stomach;
*/
        // Reserve start: Trauma heretic
        if (HasComp<LordOfTheNightComponent>(ent))
            return null;

        if (ent.Comp.Stomach is { } stomach)
            return stomach;

        var stomachs = _body.GetBodyOrganEntityComps<StomachComponent>(ent.Owner);
        if (stomachs.Count == 0)
            return null;

        var (uid, stomachComp, _) = stomachs[0];

        if (_solution.TryGetSolution(uid, StomachSystem.DefaultSolutionName, out var sol))
            _solution.SetCapacity(sol.Value, 1984); // hungry

        stomachComp.IsSpecialDigestibleExclusive = false;

        if (TryComp<OrganComponent>(uid, out var organ))
        {
            organ.IntegrityCap = 1984;
            organ.OrganIntegrity = 1984;
            organ.Indestructible = true;
            Dirty(uid, organ);
        }

        if (TryComp<MetabolizerComponent>(uid, out var metabolizer))
        {
            metabolizer.UpdateInterval = TimeSpan.FromSeconds(0.1);
            metabolizer.MaxReagentsProcessable = 10;
            metabolizer.MetabolizerTypes = [ent.Comp.FleshMetabolizer];
            Dirty(uid, metabolizer);
        }

        return ent.Comp.Stomach = uid;
        // Reserve end
    }

/* Reserve: removed
    private void OnMapInit(Entity<FleshPassiveComponent> ent, ref MapInitEvent args)
    {
        ent.Comp.FleshStomach = ResolveStomach(ent);
    }

    private Entity<StomachComponent, OrganComponent> ResolveStomach(Entity<FleshPassiveComponent> ent)
    {
        if (Exists(ent.Comp.FleshStomach) && TryComp(ent.Comp.FleshStomach.Value, out StomachComponent? stomach) &&
            TryComp(ent.Comp.FleshStomach.Value, out OrganComponent? organ))
            return (ent.Comp.FleshStomach.Value, stomach, organ);

        QueueDel(ent.Comp.FleshStomach);

        var solName = StomachSystem.DefaultSolutionName;

        var fleshStomach = SpawnAttachedTo(null, ent.Owner.ToCoordinates());
        var solutionContainer = EnsureComp<SolutionContainerManagerComponent>(fleshStomach);
        _solution.EnsureSolutionPrototype((fleshStomach, solutionContainer), solName, 1984, null, out _);
        _solution.EnsureAllSolutions((fleshStomach, solutionContainer));
        stomach = EnsureComp<StomachComponent>(fleshStomach);
        stomach.DigestionDelay = TimeSpan.FromSeconds(5);
        organ = EnsureComp<OrganComponent>(fleshStomach);
        organ.IntegrityCap = 1984;
        organ.OrganIntegrity = 1984;
        organ.Body = ent;
        Dirty(fleshStomach, organ);
        var metabolizer = EnsureComp<MetabolizerComponent>(fleshStomach);
        metabolizer.UpdateInterval = TimeSpan.FromMilliseconds(100);
        metabolizer.MaxPoisonsProcessable = 10;
        metabolizer.MetabolismGroups = new() { new() { Id = "Food" }, new() { Id = "Drink" } };
        metabolizer.MetabolizerTypes = new() { "Vox" };
        metabolizer.SolutionOnBody = false;
        metabolizer.RemoveEmpty = true;
        metabolizer.SolutionName = solName;
        return (fleshStomach, stomach, organ);
    }

    private void OnDamageChanged(Entity<FleshPassiveComponent> ent, ref DamageChangedEvent args)
    {
        if (!args.DamageIncreased || args.DamageDelta == null)
            return;

        if (_mobstate.IsDead(ent))
            return;

        var damage = args.DamageDelta.GetTotal();

        if (damage <= 0)
            return;

        if (!Heretic.TryGetHereticComponent(ent, out var heretic, out _) || !heretic.Ascended)
            return;

        ent.Comp.TrackedDamage += damage;

        ent.Comp.FleshMimics.RemoveAll(x => !Exists(x));

        if (ent.Comp.MaxMimics <= ent.Comp.FleshMimics.Count)
        {
            var toHeal = -ent.Comp.TrackedDamage / ent.Comp.FleshMimics.Count * ent.Comp.MimicHealMultiplier;
            ent.Comp.TrackedDamage = FixedPoint2.Zero;
            foreach (var mimic in ent.Comp.FleshMimics)
            {
                IHateWoundMed(mimic, AllDamage * toHeal, toHeal, toHeal, toHeal, null, null);
            }

            return;
        }

        var maxToSpawn = ent.Comp.MaxMimics - ent.Comp.FleshMimics.Count;
        var toSpawn = (int) (ent.Comp.TrackedDamage / ent.Comp.MimicDamage);
        toSpawn = Math.Clamp(toSpawn, 0, maxToSpawn);

        if (toSpawn == 0)
            return;

        for (var i = 0; i < toSpawn; i++)
        {
            if (CreateFleshMimic(ent, ent, true, true, 50, args.Origin) is { } clone)
                ent.Comp.FleshMimics.Add(clone);
        }

        ent.Comp.TrackedDamage -= toSpawn * ent.Comp.MimicDamage;
    }

    public EntityUid? CreateFleshMimic(EntityUid uid,
*/
    public override EntityUid? CreateFleshMimic(EntityUid uid, // Reserve: Trauma heretic
        EntityUid user,
        int minionId, // Reserve: Trauma heretic
        bool giveBlade,
        bool makeGhostRole,
        FixedPoint2 hp,
/* Reserve: removed
        EntityUid? hostile)
*/
        // Reserve start: Trauma heretic
        EntityUid? hostile,
        bool hostileToSource)
        // Reserve end
    {
/* Reserve: removed
        if (_mobstate.IsDead(uid) || HasComp<GhoulComponent>(uid) || HasComp<BorgChassisComponent>(uid))
*/
        if (_mobstate.IsDead(uid) || HasComp<BorgChassisComponent>(uid)) // Reserve: Trauma heretic
            return null;

        var xform = Transform(uid);
        if (!_cloning.TryCloning(uid, _xform.GetMapCoordinates(xform), Settings, out var clone))
            return null;

        _aud.PlayPvs(MimicSpawnSound, xform.Coordinates);

        EntityUid? weapon = null;
        if (!giveBlade && TryComp(uid, out HandsComponent? hands))
        {
            foreach (var held in _hands.EnumerateHeld((uid, hands)))
            {
                if (HasComp<GunComponent>(held))
                {
                    weapon = held;
                    break;
                }

                if (HasComp<MeleeWeaponComponent>(held) && weapon == null)
                    weapon = held;
            }
        }

        var minion = EnsureComp<HereticMinionComponent>(clone.Value);
        minion.BoundHeretic = user;
        minion.MinionId = minionId; // Reserve: Trauma heretic
        Dirty(clone.Value, minion);

/* Reserve: removed
        var ghoul = _compFactory.GetComponent<GhoulComponent>();
*/
        var ghoul = Factory.GetComponent<GhoulComponent>(); // Reserve: Trauma heretic
        ghoul.GiveBlade = giveBlade;
        ghoul.TotalHealth = hp;
/* Reserve: removed
        ghoul.DropOrgansOnDeath = false;
*/
        ghoul.DeathBehavior = GhoulDeathBehavior.Gib; // Reserve: Trauma heretic
        ghoul.GhostRoleName = "ghostrole-flesh-mimic-name";
        ghoul.GhostRoleDesc = "ghostrole-flesh-mimic-desc";
        if (weapon != null && _cloning.CopyItem(weapon.Value, xform.Coordinates, copyStorage: false) is { } weaponClone)
        {
            if (!_hands.TryPickup(clone.Value, weaponClone, null, false, false, false))
                QueueDel(weaponClone);
            else
            {
                EnsureComp<GhoulWeaponComponent>(weaponClone);
                ghoul.BoundWeapon = weaponClone;
/* Reserve: removed
                var cartridgeQuery = GetEntityQuery<CartridgeAmmoComponent>();
*/
                if (TryComp(weaponClone, out ContainerManagerComponent? containerManager))
                {
                    foreach (var container in containerManager.Containers.Values)
                    {
                        foreach (var contained in container.ContainedEntities)
                        {
/* Reserve: removed
                            if (!cartridgeQuery.HasComp(contained))
*/
                            if (!_cartridgeQuery.HasComp(contained)) // Reserve: Trauma heretic
                                EnsureComp<UnremoveableComponent>(contained);
                        }
                    }
                }
            }
        }

        AddComp(clone.Value, ghoul);

/* Reserve: removed
        if (_statusEffect.TryGetTime(uid, "KnockedDown", out var knockdownStartEnd))
*/
        if (TryComp(uid, out KnockedDownComponent? knocked)) // Reserve: Trauma heretic
        {
/* Reserve: removed
            var time = knockdownStartEnd.Value.Item2 - Timing.CurTime;
*/
            var time = knocked.NextUpdate - Timing.CurTime; // Reserve: Trauma heretic
            if (time > TimeSpan.Zero)
/* Reserve: removed
                _stun.TryKnockdown(clone.Value, time, true, true, false);
*/
                _stun.TryKnockdown(clone.Value, time, drop: false); // Reserve: Trauma heretic
        }

        var damage = EnsureComp<DamageOverTimeComponent>(clone.Value);
        damage.Damage = new DamageSpecifier
        {
            DamageDict =
            {
                { "Blunt", 0.3 },
                { "Slash", 0.3 },
                { "Piercing", 0.3 },
            }
        };
        damage.MultiplierIncrease = 0.02f;
        damage.IgnoreResistances = true;
        Dirty(clone.Value, damage);

        if (!makeGhostRole)
            RemCompDeferred<GhostTakeoverAvailableComponent>(clone.Value);
        else if (TryComp(clone.Value, out GhostRoleComponent? ghostRole))
            ghostRole.RaffleConfig = null;

        var exception = EnsureComp<FactionExceptionComponent>(clone.Value);
        _npcFaction.IgnoreEntity((clone.Value, exception), user);
/* Reserve: removed
        if (user != uid)
*/
        // Reserve start: Trauma heretic
        if (hostileToSource &&
            (!TryComp(uid, out HereticMinionComponent? minionComp) || minionComp.MinionId != minionId))
        // Reserve end
        {
            _npcFaction.AggroEntity((clone.Value, exception), uid);
            EnsureComp<FleshMimickedComponent>(uid).FleshMimics.Add(clone.Value);
        }
/* Reserve: removed
        if (hostile != null && hostile.Value != user)
*/

// Reserve start: Trauma heretic

        if (hostile != null && hostile.Value != user && hostile.Value != uid &&
            (!TryComp(hostile.Value, out minionComp) || minionComp.MinionId != minionId))

// Reserve end
        {
            _npcFaction.AggroEntity((clone.Value, exception), hostile.Value);
            EnsureComp<FleshMimickedComponent>(hostile.Value).FleshMimics.Add(clone.Value);
        }

        return clone.Value;
    }
}
