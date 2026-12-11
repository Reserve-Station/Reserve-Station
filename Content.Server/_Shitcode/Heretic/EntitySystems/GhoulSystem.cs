// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Server.GameTicking.Rules;
using Content.Server._Reserve.Heretic.Components;
using Content.Server._Reserve.Heretic.Components.PathSpecific;
using Content.Server._Reserve.Heretic.Systems;
using Content.Server._Reserve.Heretic.Systems.PathSpecific;
using Content.Server.Heretic.Components;
using Content.Server.Heretic.Components.PathSpecific;
using Content.Server.Heretic.EntitySystems.PathSpecific;
using Content.Shared.Heretic;
using Content.Goobstation.Common.Religion;
using Content.Goobstation.Shared.Fishing.Events;
using Content.Goobstation.Shared.Religion;
using Content.Goobstation.Shared.Religion.Nullrod;
using Content.Server.Ghost.Roles.Components;
using Content.Server.Hands.Systems;
using Content.Server.NPC;
using Content.Server.NPC.HTN;
using Content.Server.NPC.Systems;
using Content.Server.Polymorph.Components;
using Content.Server.Polymorph.Systems;
using Content.Server.Roles;
using Content.Server.Storage.EntitySystems;
using Content.Shared.Administration.Systems;
using Content.Shared.Antag;
using Content.Shared.Body;
using Content.Shared.CombatMode;
using Content.Shared.Coordinates;
using Content.Shared.EntityEffects;
using Content.Shared.Ghost.Roles.Components;
using Content.Shared.Gibbing.Events;
using Content.Shared.Gibbing.Systems;
using Content.Shared.Hands;
using Content.Shared.Hands.Components;
using Content.Shared.Humanoid;
using Content.Shared.IdentityManagement;
using Content.Shared.Inventory;
using Content.Shared.Body.Components;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.NPC.Components;
using Content.Shared.NPC.Systems;
using Content.Shared.Polymorph;
using Content.Shared.Popups;
using Content.Shared.Roles;
using Content.Shared.Roles.Components;
using Content.Shared.Species.Components;
using Content.Shared._Starlight.CollectiveMind;
using Content.Goobstation.Shared.Religion.Nullrod;
using Content.Goobstation.Shared.Religion;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components.Ghoul;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Flesh;
using Content.Shared._Reserve.Heretic.Components.Side;
using Content.Shared._Reserve.Heretic.Events;
using Content.Shared.Heretic.Prototypes;
using Content.Shared._Reserve.Heretic.Rituals;
using Content.Shared._Shitcode.Heretic.Systems;
using Content.Shared._Shitcode.Heretic.Systems.Abilities;
using Content.Shared._Reserve.Physics;
using Content.Shared._Shitcode.Roles;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Enums;
using Robust.Shared.Serialization.Manager;

using Robust.Shared.Prototypes;
using Content.Shared._Reserve.Heretic.Systems;
using Content.Server.Body.Systems;
using Content.Server.Antag;
using Content.Server.Humanoid;

namespace Content.Server.Heretic.EntitySystems;

/* Reserve: removed
public sealed class GhoulSystem : EntitySystem
*/
public sealed partial class GhoulSystem : SharedGhoulSystem // Reserve: Trauma heretic
{
    private static readonly ProtoId<HTNCompoundPrototype> Compound = "HereticSummonCompound";
    private static readonly EntProtoId<MindRoleComponent> GhoulRole = "MindRoleGhoul";

/* Reserve: removed
    [Dependency] private readonly SharedMindSystem _mind = default!;
    [Dependency] private readonly AntagSelectionSystem _antag = default!;
    [Dependency] private readonly HumanoidAppearanceSystem _humanoid = default!;
    [Dependency] private readonly RejuvenateSystem _rejuvenate = default!;
    [Dependency] private readonly NpcFactionSystem _faction = default!;
    [Dependency] private readonly MobThresholdSystem _threshold = default!;
    [Dependency] private readonly SharedBodySystem _body = default!;
    [Dependency] private readonly StorageSystem _storage = default!;
    [Dependency] private readonly InventorySystem _inventory = default!;
    [Dependency] private readonly HandsSystem _hands = default!;
    [Dependency] private readonly AudioSystem _audio = default!;
    [Dependency] private readonly NPCSystem _npc = default!;
    [Dependency] private readonly HTNSystem _htn = default!;
    [Dependency] private readonly SharedRoleSystem _role = default!;
    [Dependency] private readonly HereticSystem _heretic = default!;
*/
    // Reserve start: Trauma heretic
    private static readonly ProtoId<ComponentRegistryPrototype> ComponentsToRemoveOnGhoulify =
        "ComponentsToRemoveOnGhoulify";
    // Reserve end

/* Reserve: removed
    public override void Initialize()
*/
    // Reserve start: Trauma heretic
    private static readonly ProtoId<ComponentRegistryPrototype> ComponentsToRemoveOnUnGhoulify =
        "ComponentsToRemoveOnUnGhoulify";

    [Dependency] private ISerializationManager _seriMan = default!;
    [Dependency] private SharedMindSystem _mind = default!;
    [Dependency] private AntagSelectionSystem _antag = default!;
    [Dependency] private GibbingSystem _gibbing = default!;
    [Dependency] private RejuvenateSystem _rejuvenate = default!;
    [Dependency] private NpcFactionSystem _faction = default!;
    [Dependency] private MobThresholdSystem _threshold = default!;
    [Dependency] private StorageSystem _storage = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private HandsSystem _hands = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private NPCSystem _npc = default!;
    [Dependency] private HTNSystem _htn = default!;
    [Dependency] private SharedRoleSystem _role = default!;
    [Dependency] private PolymorphSystem _polymorph = default!;
    [Dependency] private HereticSystem _heretic = default!;
    [Dependency] private HumanoidAppearanceSystem _humanoid = default!;
/* Reserve: no Trauma SkillSystem in Reserve
    [Dependency] private SharedEntityEffectsSystem _effect = default!;
*/
    [Dependency] private SharedPopupSystem _popup = default!;

    [SubscribeLocalEvent]
    private void OnBeforeBeamDamaged(Entity<HereticMinionComponent> ent, ref BeforeContinuousBeamDamagedEvent args)
    // Reserve end
    {
/* Reserve: removed
        base.Initialize();

        SubscribeLocalEvent<GhoulComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<GhoulComponent, ComponentShutdown>(OnShutdown);
        SubscribeLocalEvent<GhoulComponent, ExaminedEvent>(OnExamine);
        SubscribeLocalEvent<GhoulComponent, MobStateChangedEvent>(OnMobStateChange);

        SubscribeLocalEvent<GhoulRoleComponent, GetBriefingEvent>(OnGetBriefing);

        SubscribeLocalEvent<GhoulWeaponComponent, ExaminedEvent>(OnWeaponExamine);

        SubscribeLocalEvent<HereticMinionComponent, AttackAttemptEvent>(OnTryAttack);
        SubscribeLocalEvent<HereticMinionComponent, TakeGhostRoleEvent>(OnTakeGhostRole);
        SubscribeLocalEvent<HereticMinionComponent, ComponentShutdown>(OnMinionShutdown);
*/
        // Reserve start: Trauma heretic
        if (ent.Comp.BoundHeretic == args.Target)
            args.Cancelled = true;
        // Reserve end
    }

/* Reserve: removed
    private void OnMinionShutdown(Entity<HereticMinionComponent> ent, ref ComponentShutdown args)
*/
    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void OnFishCaught(Entity<GhoulComponent> ent, ref FishCaughtEvent args)
    // Reserve end
    {
/* Reserve: removed
        var query = EntityQueryEnumerator<HereticComponent>();
        while (query.MoveNext(out var mind, out var heretic))
*/
        if (args.User is not { } user)
            return;

        if (_heretic.TryGetHereticComponent(user, out _, out _)) // Reserve: Trauma heretic
        {
            // Reserve start: Trauma heretic
            SetBoundHeretic(ent.Owner, user);
            return;
        }

        if (TryComp(user, out HereticMinionComponent? minion) && Exists(minion.BoundHeretic))
            SetBoundHeretic(ent.Owner, minion.BoundHeretic.Value);
    }

    [SubscribeLocalEvent]
    private void OnDamageUnholy(Entity<GhoulComponent> ent, ref DamageUnholyEvent args)
    {
        if (ent.Comp.LifeStage > ComponentLifeStage.Running)
            return;

        args.ShouldTakeHoly = true;
    }

    [SubscribeLocalEvent]
    private void OnBound(Entity<GhoulComponent> ent, ref SetGhoulBoundHereticEvent args)
    {
        SetBoundHeretic(ent.Owner, args.Heretic, args.Ritual);
    }

    [SubscribeLocalEvent]
    private void OnHandCountChanged(Entity<ShatteredRisenComponent> ent, ref HandCountChangedEvent args)
    {
        if (TerminatingOrDeleted(ent))
            return;

        RefreshShatteredHands(ent);
    }

    [SubscribeLocalEvent(after: [typeof(BodySystem)])]
    private void OnRisenMapInit(Entity<ShatteredRisenComponent> ent, ref MapInitEvent args)
    {
        RefreshShatteredHands(ent);
    }

    // This is stinky but idk how to make it more sane. Shattered risen should have its hands always blocked by its 2 types of weapons
    private void RefreshShatteredHands(Entity<ShatteredRisenComponent> ent)
    {
        if (TerminatingOrDeleted(ent) || Transform(ent).MapID == Robust.Shared.Map.MapId.Nullspace) // Reserve: skip teardown/nullspace
            return;

        if (!TryComp(ent, out HandsComponent? hands) || hands.Count == 0)
            return;

        var handsEnt = (ent, hands);

        var hasWeapon1 = false;

        foreach (var held in _hands.EnumerateHeld(handsEnt))
        {
            var proto = Prototype(held);
            if (proto == null)
            {
                DropOrDelete();
                continue;
            }

            if (proto == ent.Comp.Weapon1)
                hasWeapon1 = true;
            else if (proto != ent.Comp.Weapon2)
                DropOrDelete();

            continue;

            void DropOrDelete()
            {
                if (!_hands.TryDrop(handsEnt, held, null, false, false))
                    QueueDel(held);
            }
        }

        var coords = Transform(ent).Coordinates;

        foreach (var hand in _hands.EnumerateHands(handsEnt))
        {
            if (_hands.TryGetHeldItem(handsEnt, hand, out _))
                continue;

            var toSpawn = ent.Comp.Weapon1;
            if (!hasWeapon1)
                hasWeapon1 = true;
            else
                toSpawn = ent.Comp.Weapon2;

            var weapon = Spawn(toSpawn, coords);
            if (!_hands.TryForcePickup(handsEnt, weapon, hand, false, false, hands))
                QueueDel(weapon);
            // Reserve end
        }
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnGetBriefing(Entity<GhoulRoleComponent> ent, ref GetBriefingEvent args)
    {
        var uid = args.Mind.Comp.OwnedEntity;

        if (!TryComp(uid, out HereticMinionComponent? minion))
            return;

        var start = Loc.GetString("heretic-ghoul-briefing-start-noname");
        var master = minion.BoundHeretic;

        if (Exists(master))
        {
            start = Loc.GetString("heretic-ghoul-briefing-start",
                ("ent", Identity.Entity(master.Value, EntityManager)));
        }

        args.Append(start);
        args.Append(Loc.GetString("heretic-ghoul-briefing-end"));
    }

/* Reserve: removed
    private void OnWeaponExamine(Entity<GhoulWeaponComponent> ent, ref ExaminedEvent args)
*/
    // Reserve start: Trauma heretic
    public void SetBoundHeretic(Entity<HereticMinionComponent?, HTNComponent?> ent,
        EntityUid heretic,
        EntityUid? ritual = null,
        bool dirty = true)
    // Reserve end
    {
/* Reserve: removed
        args.PushMarkup(Loc.GetString(ent.Comp.ExamineMessage));
*/
        // Reserve start: Trauma heretic
        if (_heretic.TryGetHereticComponent(heretic, out var comp, out var mind))
            comp.Minions.Add(ent);

        if (!Resolve(ent, ref ent.Comp1, false))
            ent.Comp1 = AddComp<HereticMinionComponent>(ent);

        ent.Comp1.CreationRitual ??= ritual;
        ent.Comp1.BoundHeretic = heretic;
        ent.Comp1.MinionId = GetNetEntity(mind).Id;
        _npc.SetBlackboard(ent, NPCBlackboard.FollowTarget, heretic.ToCoordinates(), ent.Comp2);

        if (dirty)
            Dirty(ent, ent.Comp1);
        // Reserve end
    }

/* Reserve: removed
    public void SetBoundHeretic(Entity<HereticMinionComponent?> ent, EntityUid heretic, bool dirty = true)
*/
    public override void UnGhoulifyEntity(Entity<GhoulComponent> ent) // Reserve: Trauma heretic
    {
/* Reserve: removed
        if (!_heretic.TryGetHereticComponent(heretic, out var hereticComp, out var mind))
*/
        // Reserve start: Trauma heretic
/* Reserve: no Trauma SkillSystem in Reserve
        _effect.TryApplyEffect(ent, ent.Comp.SkillEffectRemove);
*/

        if (_mind.TryGetMind(ent, out var mindId, out var mind))
            _role.MindRemoveRole<GhoulRoleComponent>((mindId, mind));

        if (TryComp(ent, out HereticMinionComponent? minion))
        {
            if (Exists(minion.BoundHeretic) &&
                _heretic.TryGetHereticComponent(minion.BoundHeretic.Value, out var heretic, out var masterMind))
            {
                heretic.Minions.Remove(ent);
                if (TryComp(masterMind, out FleshHereticMindComponent? fleshMind))
                {
                    fleshMind.Ghouls.Remove(ent);
                    Dirty<HereticComponent, FleshHereticMindComponent>((masterMind, heretic, fleshMind));
                }
                else
                    Dirty(masterMind, heretic);
            }

            if (Exists(minion.CreationRitual) && TryComp(minion.CreationRitual.Value, out HereticRitualComponent? ritual))
            {
                ritual.LimitedOutput.Remove(ent);
                Dirty(minion.CreationRitual.Value, ritual);
            }
        }

        _popup.PopupCoordinates(Loc.GetString("ghoul-unghoulify-message", ("ent", Identity.Entity(ent, EntityManager))), Transform(ent).Coordinates, PopupType.LargeCaution);

        // Revert to species default comps if its humanoid
        // If not, polymorph into itself
        if (!TryComp(ent, out HumanoidAppearanceComponent? humanoid))
        {
            if (Prototype(ent) is not { } proto)
                return;

            var config = new PolymorphConfiguration
            {
                Entity = proto,
                TransferDamage = true,
                TransferName = true,
                Forced = true,
                RevertOnCrit = false,
                RevertOnDeath = false,
                RevertOnEat = false,
                AllowRepeatedMorphs = true,
            };

            if (_polymorph.PolymorphEntity(ent, config) is { } newEnt)
            {
                RemCompDeferred<PolymorphedEntityComponent>(newEnt);
                QueueDel(ent);
            }
        // Reserve end
            return;
        } // Reserve: Trauma heretic

/* Reserve: removed
        hereticComp.Minions.Add(ent);
        Dirty(mind, hereticComp);
*/
        // Reserve start: Trauma heretic
        if (ent.Comp.OldEyeColor is { } eyeColor)
            _humanoid.SetBaseLayerColor(ent, Content.Shared.Humanoid.HumanoidVisualLayers.Eyes, eyeColor, true, humanoid);
        if (ent.Comp.OldSkinColor is { } skinColor)
            _humanoid.SetSkinColor(ent, skinColor, true, false, humanoid);
        // Reserve end

/* Reserve: removed
        if (!Resolve(ent, ref ent.Comp, false))
            ent.Comp = AddComp<HereticMinionComponent>(ent);
*/
        // Reserve start: Trauma heretic
        var species = ProtoMan.Index(humanoid.Species);
        var prototype = ProtoMan.Index(species.Prototype);
        // Reserve end

/* Reserve: removed
        ent.Comp.BoundHeretic = heretic;
        _npc.SetBlackboard(ent, NPCBlackboard.FollowTarget, heretic.ToCoordinates());
*/
        // Reserve start: Trauma heretic
        var comps = prototype.Components
            .IntersectBy(ProtoMan.Index(ComponentsToRemoveOnGhoulify).Components.Keys, x => x.Key)
            .ToDictionary();
        // Reserve end

/* Reserve: removed
        if (dirty)
            Dirty(ent);
*/
        // Reserve start: Trauma heretic
        EntityManager.AddComponents(ent, new ComponentRegistry(comps));

        var name = Factory.GetComponentName<MobThresholdsComponent>();
        if (prototype.Components.TryGetComponent(name, out var thresholds))
        {
            var component = (Component) Factory.GetComponent(name);
            var temp = (object) component;
            _seriMan.CopyTo(thresholds, ref temp);
            AddComp(ent, (Component) temp!, true);
        }

        if (TryComp(ent, out CollectiveMindComponent? collective))
            collective.Channels.Remove(SharedHereticAbilitySystem.MansusLinkMind);

        if (TryComp(ent, out NpcFactionMemberComponent? fact))
        {
            _faction.ClearFactions((ent, fact));
            _faction.AddFactions((ent.Owner, fact), ent.Comp.OldFactions);
        }

        EntityManager.RemoveComponents(ent, ProtoMan.Index(ComponentsToRemoveOnUnGhoulify).Components);
        // Reserve end
    }

    public void GhoulifyEntity(Entity<GhoulComponent> ent)
    {
/* Reserve: removed
        RemComp<RespiratorComponent>(ent);
        RemComp<BarotraumaComponent>(ent);
        RemComp<HungerComponent>(ent);
        RemComp<ThirstComponent>(ent);
        RemComp<ReproductiveComponent>(ent);
        RemComp<ReproductivePartnerComponent>(ent);
        RemComp<TemperatureComponent>(ent);
        RemComp<ConsciousnessComponent>(ent);
        RemComp<PacifiedComponent>(ent);
        RemComp<XenomorphComponent>(ent);
        RemComp<RatKingComponent>(ent);
        RemComp<DragonComponent>(ent);
*/
        // Reserve start: Trauma heretic
        EntityManager.RemoveComponents(ent, ProtoMan.Index(ComponentsToRemoveOnGhoulify).Components);

/* Reserve: no Trauma SkillSystem in Reserve
        _effect.TryApplyEffect(ent, ent.Comp.SkillEffect);
*/

        EnsureComp<WeakToHolyComponent>(ent).AlwaysTakeHoly = true;

        // Reserve end
        EnsureComp<CombatModeComponent>(ent);

/* Reserve: removed
        EnsureComp<CollectiveMindComponent>(ent).Channels.Add(HereticAbilitySystem.MansusLinkMind);
*/
        EnsureComp<CollectiveMindComponent>(ent).Channels.Add(SharedHereticAbilitySystem.MansusLinkMind); // Reserve: Trauma heretic

/* Reserve: removed
        if (TryComp(ent.Owner, out HereticMinionComponent? minion) && minion.BoundHeretic is { } heretic)
            SetBoundHeretic((ent.Owner, minion), heretic, false);
*/
        // Reserve start: Trauma heretic
        if (TryComp(ent.Owner, out NpcFactionMemberComponent? fact))
        {
            ent.Comp.OldFactions = fact.Factions.ToHashSet();
        // Reserve end

/* Reserve: removed
        _faction.ClearFactions(ent.Owner);
        _faction.AddFaction(ent.Owner, HereticSystem.HereticFactionId);
*/
            // Reserve start: Trauma heretic
            _faction.ClearFactions((ent.Owner, fact));
            _faction.AddFaction((ent.Owner, fact), HereticSystem.HereticFactionId);
        }

        _rejuvenate.PerformRejuvenate(ent);
            // Reserve end

        var hasMind = _mind.TryGetMind(ent, out var mindId, out var mind);
/* Reserve: removed
        if (hasMind)
*/
        // Reserve start: Trauma heretic
        if (hasMind && Player.TryGetSessionById(mind?.UserId, out var session) &&
            session.Status == SessionStatus.InGame)
        // Reserve end
        {
            _mind.UnVisit(mindId, mind);
            if (!_role.MindHasRole<GhoulRoleComponent>(mindId))
            {
                SendBriefing(ent.Owner);
                _role.MindAddRole(mindId, GhoulRole, mind);
            }
        }
        else
        {
/* Reserve: removed
            var htn = EnsureComp<HTNComponent>(ent);
            htn.RootTask = new HTNCompoundTask { Task = Compound };
            _htn.Replan(htn);
*/
            // Reserve start: Trauma heretic
            // Remove ssd mind from body if we still have it
            if (hasMind)
            {
                _mind.TransferTo(mindId, null);
                hasMind = false;
            }
            var htn = EnsureComp<HTNComponent>(ent);
            htn.RootTask = new HTNCompoundTask { Task = Compound };
            _htn.Replan(htn);

            if (TryComp(ent.Owner, out HereticMinionComponent? minion) && minion.BoundHeretic is { } heretic)
                SetBoundHeretic((ent.Owner, minion), heretic, null, false);
            // Reserve end
        }

        if (ent.Comp.ChangeHumanoidProfile && TryComp<HumanoidAppearanceComponent>(ent, out var humanoid)) // Reserve: Trauma heretic
        {
            ent.Comp.OldSkinColor = humanoid.SkinColor;
            if (humanoid.CustomBaseLayers.TryGetValue(Content.Shared.Humanoid.HumanoidVisualLayers.Eyes, out var eyeLayer) && eyeLayer.Color is { } oldEye)
                ent.Comp.OldEyeColor = oldEye;
            var grey = Color.FromHex("#505050");
            _humanoid.SetSkinColor(ent, grey, true, false, humanoid);
            _humanoid.SetBaseLayerColor(ent, Content.Shared.Humanoid.HumanoidVisualLayers.Eyes, grey, true, humanoid);
        }

/* Reserve: removed
        _rejuvenate.PerformRejuvenate(ent);
*/
        // Reserve start: Trauma heretic
        if (ent.Comp.DeathBehavior == GhoulDeathBehavior.Deconvert)
            MakeOrgansFragile(ent);

        // Reserve end
        if (TryComp<MobThresholdsComponent>(ent, out var th))
        {
            _threshold.SetMobStateThreshold(ent, ent.Comp.TotalHealth, MobState.Dead, th);
/* Reserve: removed
            _threshold.SetMobStateThreshold(ent, ent.Comp.TotalHealth * 0.99f, MobState.SoftCritical, th); // Reserve edit: Soft Crit port
*/
            _threshold.SetMobStateThreshold(ent, ent.Comp.TotalHealth * 0.99f, MobState.Critical, th); // Reserve: Trauma heretic
        }

        _mind.MakeSentient(ent);

        if (!hasMind)
        {
            var ghostRole = EnsureComp<GhostRoleComponent>(ent);
            ghostRole.RoleName = Loc.GetString(ent.Comp.GhostRoleName);
            ghostRole.RoleDescription = Loc.GetString(ent.Comp.GhostRoleDesc);
            ghostRole.RoleRules = Loc.GetString(ent.Comp.GhostRoleRules);
            ghostRole.MindRoles = [GhoulRole];
        }

        if (!HasComp<GhostRoleMobSpawnerComponent>(ent) && !hasMind)
            EnsureComp<GhostTakeoverAvailableComponent>(ent);

        if (TryComp(ent, out FleshMimickedComponent? mimicked))
        {
            foreach (var mimic in mimicked.FleshMimics)
            {
                if (!Exists(mimic))
                    continue;

                _faction.DeAggroEntity(mimic, ent);
            }

            RemCompDeferred(ent, mimicked);
        }

/* Reserve: removed
        if (!ent.Comp.GiveBlade || !TryComp(ent, out HandsComponent? hands))
            return;

        var blade = Spawn(ent.Comp.BladeProto, Transform(ent).Coordinates);
        EnsureComp<GhoulWeaponComponent>(blade);
        ent.Comp.BoundWeapon = blade;

        if (!_hands.TryPickup(ent, blade, animate: false, handsComp: hands) &&
            _inventory.TryGetSlotEntity(ent, "back", out var slotEnt) &&
            _storage.CanInsert(slotEnt.Value, blade, out _))
            _storage.Insert(slotEnt.Value, blade, out _, out _, playSound: false);
*/
        GiveGhoulWeapon(ent); // Reserve: Trauma heretic
    }

    private void SendBriefing(Entity<HereticMinionComponent?> ent)
    {
        if (!Resolve(ent, ref ent.Comp, false))
            return;

        var brief = Loc.GetString("heretic-ghoul-greeting-noname");
        var master = ent.Comp.BoundHeretic;

        if (Exists(master))
            brief = Loc.GetString("heretic-ghoul-greeting", ("ent", Identity.Entity(master.Value, EntityManager)));

        var sound = new SoundPathSpecifier("/Audio/_Goobstation/Heretic/Ambience/Antag/Heretic/heretic_gain.ogg");
        _antag.SendBriefing(ent, brief, Color.MediumPurple, sound);
    }

/* Reserve: removed
    private void OnStartup(Entity<GhoulComponent> ent, ref ComponentStartup args)
*/
    // Reserve start: Trauma heretic
    [SubscribeLocalEvent(after: [typeof(BodySystem)])]
    private void OnGhoulInit(Entity<GhoulComponent> ent, ref MapInitEvent args)
    // Reserve end
    {
        GhoulifyEntity(ent);
        EnsureComp<WeakToHolyComponent>(ent).AlwaysTakeHoly = true; // Reserve: weak to holy
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnShutdown(Entity<GhoulComponent> ent, ref ComponentShutdown args)
    // Reserve start: Trauma heretic
    {
        DestroyGhoulWeapon(ent);

        if (TerminatingOrDeleted(ent))
            return;

        RemCompDeferred<WeakToHolyComponent>(ent);
    }

    [SubscribeLocalEvent]
    private void OnTakeGhostRole(Entity<HereticMinionComponent> ent, ref TakeGhostRoleEvent args)
    {
        SendBriefing(ent.AsNullable());
    }

    private void GiveGhoulWeapon(Entity<GhoulComponent> ent)
    {
        if (!ent.Comp.GiveBlade || !TryComp(ent, out HandsComponent? hands) || Exists(ent.Comp.BoundWeapon))
            return;

        var blade = Spawn(ent.Comp.BladeProto, Transform(ent).Coordinates);
        EnsureComp<GhoulWeaponComponent>(blade);
        ent.Comp.BoundWeapon = blade;

        if (!_hands.TryPickup(ent, blade, animate: false, handsComp: hands) &&
            _inventory.TryGetSlotEntity(ent, "back", out var slotEnt) &&
            _storage.CanInsert(slotEnt.Value, blade, out _))
            _storage.Insert(slotEnt.Value, blade, out _, out _, playSound: false);
    }

    private void DestroyGhoulWeapon(Entity<GhoulComponent> ent)
    // Reserve end
    {
        if (ent.Comp.BoundWeapon == null || TerminatingOrDeleted(ent.Comp.BoundWeapon.Value))
            return;

        _audio.PlayPvs(ent.Comp.BladeDeleteSound, Transform(ent.Comp.BoundWeapon.Value).Coordinates);
        QueueDel(ent.Comp.BoundWeapon.Value);
    }

/* Reserve: removed
    private void OnTakeGhostRole(Entity<HereticMinionComponent> ent, ref TakeGhostRoleEvent args)
    {
        SendBriefing(ent.AsNullable());
    }

    private void OnTryAttack(Entity<HereticMinionComponent> ent, ref AttackAttemptEvent args)
    {
        if (args.Target == null)
            return;

        if (args.Target == ent.Comp.BoundHeretic || HasComp<ShadowCloakEntityComponent>(args.Target.Value) &&
            Transform(args.Target.Value).ParentUid == ent.Comp.BoundHeretic)
            args.Cancel();
    }

    private void OnExamine(Entity<GhoulComponent> ent, ref ExaminedEvent args)
    {
        if (ent.Comp.ExamineMessage == null)
            return;

        args.PushMarkup(Loc.GetString(ent.Comp.ExamineMessage));
    }

*/
    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnMobStateChange(Entity<GhoulComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState != MobState.Dead)
        // Reserve start: Trauma heretic
        {
            if (args.NewMobState == MobState.Alive)
                GiveGhoulWeapon(ent);
        // Reserve end
            return;
        // Reserve start: Trauma heretic
        }

        DestroyGhoulWeapon(ent);

        switch (ent.Comp.DeathBehavior)
        {
            case GhoulDeathBehavior.NoGib:
                return;
            case GhoulDeathBehavior.Deconvert:
                UnGhoulifyEntity(ent);
                return;
        }
        // Reserve end

        if (ent.Comp.SpawnOnDeathPrototype != null)
            Spawn(ent.Comp.SpawnOnDeathPrototype.Value, Transform(ent).Coordinates);

/* Reserve: removed
        if (!TryComp(ent, out BodyComponent? body))
*/
        if (!HasComp<BodyComponent>(ent)) // Reserve: Trauma heretic
            return;

/* Reserve: removed
        foreach (var nymph in _body.GetBodyOrganEntityComps<NymphComponent>((ent, body)))
*/
        // Reserve start: Trauma heretic
/* Reserve: no Trauma SkillSystem in Reserve
        _effect.TryApplyEffect(ent, ent.Comp.SkillEffectRemove);
*/

        if (_gibbing.TryGibEntity(ent.Owner,
                ent.Owner,
                GibType.Gib,
                ent.Comp.DeathBehavior == GhoulDeathBehavior.GibOrgans ? GibContentsOption.Drop : GibContentsOption.Skip,
                out var dropped))
        {
            foreach (var giblet in dropped)
            {
                RemComp<NymphComponent>(giblet); // no reforming chuddy
            }
        }
        // Reserve end
/* Reserve: removed

        _body.GibBody(ent,
            body: body,
            contents: ent.Comp.DropOrgansOnDeath ? GibContentsOption.Drop : GibContentsOption.Skip);
*/
    }
}
