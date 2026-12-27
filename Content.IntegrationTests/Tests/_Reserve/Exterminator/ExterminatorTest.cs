#nullable enable
using System.Linq;
using System.Numerics;
using Content.Shared._Trauma.Throwing;
using Content.Shared.Throwing;
using Content.Shared._Shitmed.Medical.Surgery.Consciousness.Components;
using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Body.Components;
using Content.Shared.Body.Part;
using Content.Shared.Body.Organ;
using Content.Shared._Shitmed.Body;
using Content.Shared._Shitmed.Body.Organ;
using Content.Server._Shitmed.DelayedDeath;
using Content.Server.Cargo.Systems;
using Content.Shared.Administration.Systems;
using Content.Shared.Mobs.Components;
using Content.Shared._Shitmed.Targeting;
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Components;
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Systems;
using Content.Shared._Shitmed.Medical.Surgery.Traumas.Components;
using Content.Shared._Shitmed.Medical.Surgery.Traumas.Systems;
using Content.Shared.Fluids.Components;
using Content.Client._Shitmed.Medical.Surgery.Wounds;
using Content.Shared.Weapons.Melee;
using Content.Shared.Interaction.Events;
using Content.Shared.Nutrition.Components;
using Content.Shared.Chemistry.Components;
using Content.Shared.Chemistry;
using Content.Shared.Chemistry.Reaction;
using Content.Shared.Temperature.Components;
using Content.Server._Reserve.Exterminator;
using Content.Server.Body.Components;
using Content.Server.Atmos.Components;
using Content.Server._EinsteinEngines.Language;
using Content.Shared.Speech;
using Content.Shared.ActionBlocker;
using Content.Server._Reserve.Mood;
using Content.Shared._Reserve.Mood;
using Robust.Shared.Containers;
using Content.Server.Antag.Components;
using Content.Server.Ghost.Roles;
using Content.Server.Ghost.Roles.Components;
using Content.Shared.GameTicking.Components;
using Content.Shared.Ghost;
using Content.Shared.Players;
using Content.Server.Objectives.Components;
using Content.Shared.Body.Systems;
using Content.Shared.Damage;
using Content.Shared.Damage.Components;
using Content.Shared.StatusEffectNew;
using Content.Shared.Damage.Prototypes;
using Content.Shared.Damage.Systems;
using Content.Shared.FixedPoint;
using Content.Shared.Mind;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.Roles;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._Reserve.Exterminator;

[TestFixture]
public sealed class ExterminatorTest
{
    [TestCase("MobHumanTerminator", 25)]
    [TestCase("MobTerminatorEndoskeleton", 30)]
    [TestCase("MobHumanTerminatorHostile", 25)]
    [TestCase("MobHumanTerminatorFriendly", 25)]
    [TestCase("MobTerminatorEndoskeletonHostile", 30)]
    [TestCase("MobTerminatorEndoskeletonFriendly", 30)]
    public async Task BodyPartsTakeLocalizedDamage(string prototype, int punchDamage)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await pair.CreateTestMap();
        var body = server.System<SharedBodySystem>();
        var damage = server.System<DamageableSystem>();
        var protos = server.ResolveDependency<IPrototypeManager>();
        await server.WaitAssertion(() =>
        {
            var mob = entities.SpawnEntity(prototype, map.GridCoords);
            var melee = entities.GetComponent<MeleeWeaponComponent>(mob);
            Assert.That(melee.Damage.DamageDict["Blunt"], Is.EqualTo(FixedPoint2.New(punchDamage)));
            Assert.That(melee.AttackRate, Is.EqualTo(punchDamage == 30 ? 0.8f : 1f));
            Assert.That(entities.GetComponent<BodyComponent>(mob).BodyType, Is.EqualTo(BodyType.Complex));
            var parts = body.GetBodyChildren(mob).ToArray();
            Assert.That(parts, Has.Length.EqualTo(11));
            foreach (var part in parts)
            {
                Assert.That(entities.HasComponent<BonelessComponent>(part.Id), Is.True);
                Assert.That(entities.GetComponent<WoundableComponent>(part.Id).Bone.ContainedEntities, Is.Empty);
            }
            Assert.That(entities.HasComponent<HungerComponent>(mob), Is.False);
            Assert.That(entities.HasComponent<RespiratorComponent>(mob), Is.False);
            Assert.That(entities.HasComponent<BarotraumaComponent>(mob), Is.False);
            Assert.That(entities.HasComponent<MetabolizerComponent>(mob), Is.False);
            Assert.That(entities.HasComponent<ReactiveComponent>(mob), Is.False);
            Assert.That(entities.HasComponent<TemperatureDamageComponent>(mob), Is.False);
            Assert.That(entities.HasComponent<ThirstComponent>(mob), Is.False);
            Assert.That(entities.HasComponent<MoodComponent>(mob), Is.False);
            Assert.That(entities.HasComponent<NetMoodComponent>(mob), Is.False);
            var languages = server.System<LanguageSystem>();
            Assert.That(languages.GetSpokenLanguages(mob).Select(l => l.Id), Does.Contain("RobotTalk"));
            Assert.That(languages.GetSpokenLanguages(mob).Count, Is.EqualTo(18));
            Assert.That(languages.GetUnderstoodLanguages(mob).Select(l => l.Id), Does.Contain("Sign"));
            var arm = body.GetBodyChildrenOfType(mob, BodyPartType.Arm, symmetry: BodyPartSymmetry.Left).Single().Id;
            var chest = body.GetBodyChildrenOfType(mob, BodyPartType.Chest).Single().Id;
            Assert.That(entities.HasComponent<WoundableComponent>(arm), Is.True);
            var blunt = protos.Index<DamageTypePrototype>("Blunt");
            damage.TryChangeDamage(mob, new DamageSpecifier(blunt, FixedPoint2.New(20)), true,
                targetPart: TargetBodyPart.LeftArm, canMiss: false);
            Assert.That(entities.GetComponent<DamageableComponent>(arm).TotalDamage, Is.EqualTo(FixedPoint2.New(20)));
            Assert.That(entities.GetComponent<DamageableComponent>(chest).TotalDamage, Is.EqualTo(FixedPoint2.Zero));
            Assert.That(entities.GetComponent<DamageableComponent>(mob).TotalDamage, Is.EqualTo(FixedPoint2.New(20)));
        });
        await pair.CleanReturnAsync();
    }

    [TestCase("MobTerminatorEndoskeleton")]
    [TestCase("MobTerminatorEndoskeletonHostile")]
    [TestCase("MobTerminatorEndoskeletonFriendly")]
    public async Task EndoskeletonHasNoOrganicBleedingOrFractures(string prototype)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = server.System<SharedBodySystem>();
        var damage = server.System<DamageableSystem>();
        var trauma = server.System<TraumaSystem>();
        var wounds = server.System<WoundSystem>();
        var prototypes = server.ResolveDependency<IPrototypeManager>();
        var map = await pair.CreateTestMap();
        EntityUid mob = default;
        EntityUid arm = default;
        var initialPuddles = 0;
        await server.WaitAssertion(() =>
        {
            mob = entities.SpawnAttachedTo(prototype, map.GridCoords);
            Assert.That(entities.HasComponent<BloodstreamComponent>(mob), Is.False);
            foreach (var part in body.GetBodyChildren(mob))
                Assert.That(entities.GetComponent<WoundableComponent>(part.Id).CanBleed, Is.False);

            arm = body.GetBodyChildrenOfType(mob, BodyPartType.Arm, symmetry: BodyPartSymmetry.Left).Single().Id;
            initialPuddles = CountPuddles();
            ProtoId<DamageTypePrototype> slashId = "Slash";
            var slash = prototypes.Index(slashId);
            damage.TryChangeDamage(mob, new DamageSpecifier(slash, 20), true,
                targetPart: TargetBodyPart.LeftArm, canMiss: false);
            Assert.That(entities.GetComponent<DamageableComponent>(arm).TotalDamage, Is.GreaterThan(FixedPoint2.Zero));
            Assert.That(wounds.TryInduceWound(arm, "Slash", 12, out _), Is.True);
            var woundable = entities.GetComponent<WoundableComponent>(arm);
            trauma.TryInflictTrauma((arm, woundable), TraumaSystem.BoneDamage, 30);
            Assert.That(woundable.Bone.ContainedEntities, Is.Empty);
            Assert.That(trauma.HasWoundableTrauma(arm, TraumaSystem.BoneDamage), Is.False);
            Assert.That(wounds.GetWoundableWoundsWithComp<BleedInflicterComponent>(arm).Any(w => w.Comp2.IsBleeding), Is.False);
        });
        await pair.RunTicksSync(75);
        await server.WaitAssertion(() =>
        {
            Assert.That(CountPuddles(), Is.EqualTo(initialPuddles));
            Assert.That(entities.HasComponent<BloodstreamComponent>(mob), Is.False);
            Assert.That(wounds.GetWoundableWoundsWithComp<BleedInflicterComponent>(arm).Any(w => w.Comp2.IsBleeding), Is.False);
        });
        await pair.CleanReturnAsync();

        int CountPuddles()
        {
            var count = 0;
            var query = entities.EntityQueryEnumerator<PuddleComponent>();
            while (query.MoveNext(out _, out _))
                count++;
            return count;
        }
    }

    [Test]
    public async Task EndoskeletonHasMechanicalWoundVisuals()
    {
        await using var pair = await PoolManager.GetServerClient();
        var client = pair.Client;
        var prototypes = client.ResolveDependency<IPrototypeManager>();
        await client.WaitAssertion(() =>
        {
            string[] parts =
            [
                "TorsoTerminator", "HeadTerminator", "GroinTerminator",
                "LeftArmTerminator", "RightArmTerminator", "LeftHandTerminator", "RightHandTerminator",
                "LeftLegTerminator", "RightLegTerminator", "LeftFootTerminator", "RightFootTerminator",
            ];
            foreach (var id in parts)
            {
                var prototype = prototypes.Index<EntityPrototype>(id);
                Assert.That(prototype.TryComp(out WoundableVisualsComponent? visuals, client.ResolveDependency<IComponentFactory>()), Is.True, id);
                Assert.That(visuals!.BleedingOverlay, Is.Null, id);
                Assert.That(visuals.DamageOverlayGroups!["Brute"].Color, Is.EqualTo("#DD8822"), id);
            }
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task EndoskeletonLeavesSpeakingSkullAndTransplantableLimbs()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = server.System<SharedBodySystem>();
        var minds = server.System<SharedMindSystem>();
        var damage = server.System<DamageableSystem>();
        var languages = server.System<LanguageSystem>();
        var blocker = server.System<ActionBlockerSystem>();
        var prototypes = server.ResolveDependency<IPrototypeManager>();
        var map = await pair.CreateTestMap();
        EntityUid endo = default;
        EntityUid skull = default;
        EntityUid mindId = default;
        EntityUid[] limbs = [];
        await server.WaitAssertion(() =>
        {
            endo = entities.SpawnEntity("MobTerminatorEndoskeleton", map.GridCoords);
            skull = body.GetBodyChildrenOfType(endo, BodyPartType.Head).Single().Id;
            limbs = body.GetBodyChildren(endo).Where(p => p.Component.PartType is BodyPartType.Arm or BodyPartType.Leg).Select(p => p.Id).ToArray();
            var mind = minds.CreateMind(null, "Exterminator");
            mindId = mind.Owner;
            minds.TransferTo(mind.Owner, endo);
            var blunt = prototypes.Index<DamageTypePrototype>("Blunt");
            damage.TryChangeDamage(endo, new DamageSpecifier(blunt, FixedPoint2.New(300)), true,
                targetPart: TargetBodyPart.Chest, canMiss: false);
        });
        await pair.RunTicksSync(5);
        await server.WaitAssertion(() =>
        {
            Assert.That(entities.EntityExists(endo), Is.False);
            Assert.That(entities.EntityExists(skull), Is.True);
            Assert.That(entities.GetComponent<MindComponent>(mindId).OwnedEntity, Is.EqualTo(skull));
            Assert.That(entities.GetComponent<SpeechComponent>(skull).Enabled, Is.True);
            Assert.That(blocker.CanSpeak(skull), Is.True);
            Assert.That(languages.GetSpokenLanguages(skull).Count, Is.EqualTo(18));
            var salvaged = limbs.Where(entities.EntityExists).ToArray();
            Assert.That(salvaged.Length, Is.EqualTo(2));
            var limb = salvaged[0];
            var part = entities.GetComponent<BodyPartComponent>(limb);
            Assert.That(part.Body, Is.Null);
            var human = entities.SpawnEntity("MobHuman", map.GridCoords);
            var oldPart = body.GetBodyChildrenOfType(human, part.PartType, symmetry: part.Symmetry).Single().Id;
            Assert.That(body.TryGetParentBodyPart(oldPart, out var parent, out _), Is.True);
            var slot = $"{part.Symmetry.ToString().ToLowerInvariant()} {part.PartType.ToString().ToLowerInvariant()}";
            Assert.That(body.TryDetachPart(oldPart), Is.True);
            Assert.That(body.AttachPart(parent!.Value, slot, limb), Is.True);
            var target = body.GetTargetBodyPart((limb, part));
            var slash = prototypes.Index<DamageTypePrototype>("Slash");
            var before = entities.GetComponent<DamageableComponent>(limb).TotalDamage;
            damage.TryChangeDamage(human, new DamageSpecifier(slash, FixedPoint2.New(30)),
                targetPart: target, canMiss: false);
            Assert.That(entities.GetComponent<DamageableComponent>(limb).TotalDamage, Is.EqualTo(before));
            var oldHead = body.GetBodyChildrenOfType(human, BodyPartType.Head).Single().Id;
            Assert.That(body.TryGetParentBodyPart(oldHead, out var neck, out _), Is.True);
            Assert.That(body.TryDetachPart(oldHead), Is.True);
            Assert.That(body.AttachPart(neck!.Value, "head", skull), Is.True);
            Assert.That(entities.GetComponent<MindComponent>(mindId).OwnedEntity, Is.EqualTo(human));
            Assert.That(body.TryDetachPart(skull), Is.True);
            Assert.That(entities.GetComponent<MindComponent>(mindId).OwnedEntity, Is.EqualTo(skull));
            var occupant = minds.CreateMind(null, "Other occupant");
            minds.TransferTo(occupant.Owner, human);
            Assert.That(body.AttachPart(neck!.Value, "head", skull), Is.True);
            Assert.That(entities.GetComponent<MindComponent>(mindId).OwnedEntity, Is.EqualTo(skull));
            Assert.That(occupant.Comp.OwnedEntity, Is.EqualTo(human));
            Assert.That(body.TryDetachPart(skull), Is.True);
            Assert.That(entities.GetComponent<MindComponent>(mindId).OwnedEntity, Is.EqualTo(skull));
            Assert.That(occupant.Comp.OwnedEntity, Is.EqualTo(human));
        });
        await pair.CleanReturnAsync();
    }
    [Test]
    public async Task TransplantedSkullWorksAsBrain()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = server.System<SharedBodySystem>();
        var minds = server.System<SharedMindSystem>();
        var damage = server.System<DamageableSystem>();
        var states = server.System<MobStateSystem>();
        var blocker = server.System<ActionBlockerSystem>();
        var prototypes = server.ResolveDependency<IPrototypeManager>();
        var map = await pair.CreateTestMap();
        EntityUid endo = default;
        EntityUid skull = default;
        EntityUid human = default;
        EntityUid neck = default;
        Entity<MindComponent> mind = default;
        await server.WaitAssertion(() =>
        {
            endo = entities.SpawnEntity("MobTerminatorEndoskeleton", map.GridCoords);
            skull = body.GetBodyChildrenOfType(endo, BodyPartType.Head).Single().Id;
            mind = minds.CreateMind(null, "Exterminator");
            minds.TransferTo(mind.Owner, endo);
            Assert.That(minds.IsCharacterDeadIc(mind.Comp), Is.False);
            var blunt = prototypes.Index<DamageTypePrototype>("Blunt");
            damage.TryChangeDamage(endo, new DamageSpecifier(blunt, FixedPoint2.New(300)), true,
                targetPart: TargetBodyPart.Chest, canMiss: false);
        });
        await pair.RunTicksSync(5);
        await server.WaitAssertion(() =>
        {
            Assert.That(mind.Comp.OwnedEntity, Is.EqualTo(skull));
            // Otherwise the shutdown objective can't be completed and cargo can't sell the skull.
            Assert.That(entities.HasComponent<MobStateComponent>(skull), Is.False);
            Assert.That(minds.IsCharacterDeadIc(mind.Comp), Is.True);
            Assert.That(server.System<PricingSystem>().GetPrice(skull), Is.GreaterThanOrEqualTo(2000));

            human = entities.SpawnEntity("MobHuman", map.GridCoords);
            var head = body.GetBodyChildrenOfType(human, BodyPartType.Head).Single().Id;
            Assert.That(body.TryGetParentBodyPart(head, out var parent, out _), Is.True);
            neck = parent!.Value;
            Assert.That(body.TryDetachPart(head), Is.True);
            Assert.That(entities.HasComponent<DebrainedComponent>(human), Is.True);
        });
        await pair.RunTicksSync(5);
        await server.WaitAssertion(() =>
        {
            Assert.That(body.AttachPart(neck, "head", skull), Is.True);
            Assert.That(mind.Comp.OwnedEntity, Is.EqualTo(human));
            Assert.That(entities.HasComponent<DebrainedComponent>(human), Is.False);
            Assert.That(entities.HasComponent<DelayedDeathComponent>(human), Is.False);
            Assert.That(entities.GetComponent<ConsciousnessComponent>(human).ForceDead, Is.False);
            server.System<RejuvenateSystem>().PerformRejuvenate(human);
        });
        await pair.RunSeconds(5);
        await server.WaitAssertion(() =>
        {
            Assert.That(body.GetBodyChildrenOfType(human, BodyPartType.Head).Single().Id, Is.EqualTo(skull));
            Assert.That(states.IsAlive(human), Is.True);
            Assert.That(blocker.CanSpeak(human), Is.True);

            var brain = entities.SpawnEntity("OrganHumanBrain", map.GridCoords);
            var other = minds.CreateMind(null, "Other brain");
            minds.TransferTo(other.Owner, brain);
            Assert.That(body.InsertOrgan(skull, brain, "brain"), Is.False);
            Assert.That(mind.Comp.OwnedEntity, Is.EqualTo(human));

            var heart = body.GetBodyOrganEntityComps<HeartComponent>(human).Single().Owner;
            var chest = body.GetBodyChildrenOfType(human, BodyPartType.Chest).Single().Id;
            Assert.That(body.RemoveOrgan(heart), Is.True);
            Assert.That(entities.HasComponent<DelayedDeathComponent>(human), Is.True);
            Assert.That(body.InsertOrgan(chest, heart, "heart"), Is.True);
            Assert.That(entities.HasComponent<DelayedDeathComponent>(human), Is.False);

            Assert.That(body.TryDetachPart(skull), Is.True);
            Assert.That(entities.HasComponent<DebrainedComponent>(human), Is.True);
            Assert.That(mind.Comp.OwnedEntity, Is.EqualTo(skull));
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task HiddenEndoskeletonAndChemicalImmunityAfterOrganLoss()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await pair.CreateTestMap();
        var body = server.System<SharedBodySystem>();
        var damage = server.System<DamageableSystem>();
        var blood = server.System<SharedBloodstreamSystem>();
        var prototypes = server.ResolveDependency<IPrototypeManager>();
        var hands = server.System<SharedHandsSystem>();
        var containers = server.System<SharedContainerSystem>();
        var minds = server.System<SharedMindSystem>();
        EntityUid flesh = default;
        FixedPoint2 beforeTopical = default;
        await server.WaitAssertion(() =>
        {
            flesh = entities.SpawnEntity("MobHumanTerminator", map.GridCoords);
            var organs = body.GetBodyOrgans(flesh).ToArray();
            Assert.That(organs.Length, Is.EqualTo(7));
            Assert.That(organs.Any(o => entities.HasComponent<ExterminatorEndoskeletonComponent>(o.Id)), Is.False);
            var chest = body.GetBodyChildrenOfType(flesh, BodyPartType.Chest).Single().Id;
            Assert.That(containers.TryGetContainer(chest, ExterminatorFleshComponent.CoreContainerId, out var coreSlot), Is.True);
            var core = coreSlot!.ContainedEntities.Single();
            Assert.That(entities.HasComponent<ExterminatorEndoskeletonComponent>(core), Is.True);
            Assert.That(entities.HasComponent<OrganComponent>(core), Is.False);
            Assert.That(entities.HasComponent<MetabolizerComponent>(flesh), Is.False);
            var mind = minds.CreateMind(null, "Exterminator");
            minds.TransferTo(mind.Owner, flesh);
            foreach (var organ in organs)
                Assert.That(body.TryRemoveOrgan(organ.Id), Is.True);
            Assert.That(body.GetBodyOrgans(flesh).Any(), Is.False);
            Assert.That(mind.Comp.OwnedEntity, Is.EqualTo(flesh));
            Assert.That(coreSlot.ContainedEntities.Single(), Is.EqualTo(core));
            Assert.That(entities.GetComponent<DamageableComponent>(flesh).TotalDamage, Is.EqualTo(FixedPoint2.Zero));
            var blunt = prototypes.Index<DamageTypePrototype>("Blunt");
            damage.TryChangeDamage(flesh, new DamageSpecifier(blunt, FixedPoint2.New(20)), true,
                targetPart: TargetBodyPart.Chest, canMiss: false);
            var med = new Solution();
            med.AddReagent("Bicaridine", FixedPoint2.New(10));
            med.AddReagent("SulfuricAcid", FixedPoint2.New(10));
            med.AddReagent("Lexorin", FixedPoint2.New(10));
            server.System<ReactiveSystem>().DoEntityReaction(flesh, med, ReactionMethod.Touch);
            var heart = entities.SpawnEntity("OrganHumanHeart", map.GridCoords);
            Assert.That(body.InsertOrgan(chest, heart, "heart"), Is.True);
            Assert.That(entities.HasComponent<MetabolizerComponent>(heart), Is.True);
            Assert.That(blood.TryAddToBloodstream(flesh, med), Is.True);
        });
        await pair.RunTicksSync(240);
        await server.WaitAssertion(() =>
        {
            Assert.That(entities.GetComponent<DamageableComponent>(flesh).TotalDamage, Is.EqualTo(FixedPoint2.New(20)));
            var blunt = prototypes.Index<DamageTypePrototype>("Blunt");
            damage.TryChangeDamage(flesh, new DamageSpecifier(blunt, FixedPoint2.New(10)), true,
                targetPart: TargetBodyPart.Chest, canMiss: false);
            var pack = entities.SpawnEntity("Brutepack", map.GridCoords);
            Assert.That(hands.TryPickupAnyHand(flesh, pack), Is.True);
            beforeTopical = entities.GetComponent<DamageableComponent>(flesh).TotalDamage;
            var use = new UseInHandEvent(flesh);
            entities.EventBus.RaiseLocalEvent(pack, use);
            Assert.That(use.Handled, Is.True);
        });
        await pair.RunTicksSync(600);
        await server.WaitAssertion(() => Assert.That(entities.GetComponent<DamageableComponent>(flesh).TotalDamage, Is.LessThan(beforeTopical)));
        await pair.CleanReturnAsync();
    }
    [TestCase("MobHumanTerminator")]
    [TestCase("MobHumanTerminatorHostile")]
    [TestCase("MobHumanTerminatorFriendly")]
    public async Task LosingTheShellHeadRevealsTheSameEndoskeleton(string prototype)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var body = server.System<SharedBodySystem>();
        var minds = server.System<SharedMindSystem>();
        var containers = server.System<SharedContainerSystem>();
        var map = await pair.CreateTestMap();
        EntityUid flesh = default;
        EntityUid core = default;
        EntityUid mindId = default;
        await server.WaitAssertion(() =>
        {
            flesh = entities.SpawnEntity(prototype, map.GridCoords);
            var head = body.GetBodyChildrenOfType(flesh, BodyPartType.Head).Single().Id;
            var chest = body.GetBodyChildrenOfType(flesh, BodyPartType.Chest).Single().Id;
            Assert.That(containers.TryGetContainer(chest, ExterminatorFleshComponent.CoreContainerId, out var slot), Is.True);
            core = slot!.ContainedEntities.Single();
            var mind = minds.CreateMind(null, "Exterminator");
            mindId = mind.Owner;
            minds.TransferTo(mind.Owner, flesh);
            Assert.That(body.TryDetachPart(head), Is.True);
        });
        await pair.RunTicksSync(5);
        await server.WaitAssertion(() =>
        {
            Assert.That(entities.EntityExists(flesh), Is.False);
            Assert.That(entities.GetComponent<MindComponent>(mindId).OwnedEntity, Is.EqualTo(core));
        });
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task BloodLossDoesNotHarmFlesh()
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await pair.CreateTestMap();
        var blood = server.System<SharedBloodstreamSystem>();
        var damage = server.System<DamageableSystem>();
        var states = server.System<MobStateSystem>();
        var status = server.System<StatusEffectsSystem>();
        var prototypes = server.ResolveDependency<IPrototypeManager>();
        EntityUid flesh = default;
        EntityUid control = default;
        await server.WaitAssertion(() =>
        {
            control = entities.SpawnEntity("MobHumanTerminator", map.GridCoords);
            flesh = entities.SpawnEntity("MobHumanTerminator", map.GridCoords);
            var damageable = entities.GetComponent<DamageableComponent>(flesh);
            Assert.That(damageable.Damage.DamageDict.ContainsKey("Bloodloss"), Is.False);
            Assert.That(blood.GetBloodLevel(flesh), Is.GreaterThan(0));
            Assert.That(blood.TryModifyBloodLevel(flesh, -10000), Is.True);
            Assert.That(blood.GetBloodLevel(flesh), Is.EqualTo(0));
            var type = prototypes.Index<DamageTypePrototype>("Bloodloss");
            damage.TryChangeDamage(flesh, new DamageSpecifier(type, FixedPoint2.New(1000)), true);
            Assert.That(damageable.TotalDamage, Is.EqualTo(FixedPoint2.Zero));
        });
        await pair.RunTicksSync(240);
        await server.WaitAssertion(() =>
        {
            Assert.That(states.IsAlive(flesh), Is.True);
            Assert.That(blood.GetBloodLevel(flesh), Is.LessThan(0.1f));
            Assert.That(status.HasStatusEffect(flesh, SharedBloodstreamSystem.Bloodloss), Is.False);
            var drainedDamage = entities.GetComponent<DamageableComponent>(flesh);
            var controlDamage = entities.GetComponent<DamageableComponent>(control);
            Assert.That(drainedDamage.Damage.DamageDict.ContainsKey("Bloodloss"), Is.False);
            Assert.That(drainedDamage.Damage.DamageDict, Is.EqualTo(controlDamage.Damage.DamageDict));
        });
        await pair.CleanReturnAsync();
    }


    [TestCase("MobHuman")]
    [TestCase("MobHumanTerminator")]
    [TestCase("MobTerminatorEndoskeleton")]
    public async Task ThrownItemsSurviveThrowerDeletion(string prototype)
    {
        await using var pair = await PoolManager.GetServerClient();
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await pair.CreateTestMap();
        var throwing = server.System<ThrowingSystem>();
        await server.WaitAssertion(() =>
        {
            var thrower = entities.SpawnEntity(prototype, map.GridCoords);
            var other = entities.SpawnEntity("MobHuman", map.GridCoords);
            var item = entities.SpawnEntity("Crowbar", map.GridCoords);
            var otherItem = entities.SpawnEntity("Crowbar", map.GridCoords);
            throwing.TryThrow(item, new Vector2(30, 0), user: thrower, pushbackRatio: 0, recoil: false);
            throwing.TryThrow(otherItem, new Vector2(0, 30), user: other, pushbackRatio: 0, recoil: false);
            Assert.That(entities.GetComponent<ThrownItemComponent>(item).Thrower, Is.EqualTo(thrower));
            Assert.That(entities.GetComponent<PredictedThrownItemComponent>(item).Thrower, Is.EqualTo(thrower));

            entities.DeleteEntity(thrower);

            Assert.That(entities.GetComponent<ThrownItemComponent>(item).Thrower, Is.Null);
            Assert.That(entities.GetComponent<PredictedThrownItemComponent>(item).Thrower, Is.Null);
            Assert.That(entities.GetComponent<ThrownItemComponent>(otherItem).Thrower, Is.EqualTo(other));
            Assert.That(entities.GetComponent<PredictedThrownItemComponent>(otherItem).Thrower, Is.EqualTo(other));
        });
        await pair.RunTicksSync(5);
        await pair.CleanReturnAsync();
    }

    [TestCase("Heat", 100, 1, true)]
    [TestCase("Blunt", 200, 1, true)]
    [TestCase("Blunt", 1000, 5, false)]
    public async Task FleshRevealsEndoskeletonAndPreservesMind(string damageType, int threshold, int hit, bool ignoreResistances)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var entities = server.EntMan;
        var prototypes = server.ResolveDependency<IPrototypeManager>();
        var map = await pair.CreateTestMap();
        var damage = server.System<DamageableSystem>();
        var minds = server.System<SharedMindSystem>();
        var roles = server.System<SharedRoleSystem>();
        var states = server.System<MobStateSystem>();
        EntityUid flesh = default;
        EntityUid mindId = default;

        await server.WaitAssertion(() =>
        {
            var target = entities.SpawnEntity("MobHuman", map.GridCoords);
            var victim = minds.CreateMind(null, "Exterminator target");
            minds.TransferTo(victim.Owner, target);
            flesh = entities.SpawnEntity("MobHumanTerminator", map.GridCoords);
            var mind = minds.CreateMind(null, "Exterminator");
            mindId = mind.Owner;
            minds.TransferTo(mind.Owner, flesh);
            roles.MindAddRole(mind.Owner, "MindRoleTerminator");
            entities.AddComponent<TargetOverrideComponent>(flesh).Target = victim.Owner;
            Assert.That(minds.TryAddObjective(mind.Owner, mind.Comp, "TerminateObjective"), Is.True);
            Assert.That(minds.TryAddObjective(mind.Owner, mind.Comp, "ShutDownObjective"), Is.True);
            Assert.That(entities.HasComponent<RespiratorComponent>(flesh), Is.False);
            Assert.That(states.IsAlive(flesh), Is.True);

            var type = prototypes.Index<DamageTypePrototype>(damageType);
            damage.TryChangeDamage(flesh, new DamageSpecifier(type, FixedPoint2.New(threshold - hit)), ignoreResistances, targetPart: TargetBodyPart.Chest, canMiss: false);
            if (!ignoreResistances)
                Assert.That(entities.GetComponent<DamageableComponent>(flesh).Damage.DamageDict["Blunt"], Is.EqualTo(FixedPoint2.New(199)));
            Assert.That(states.IsAlive(flesh), Is.True);
            Assert.That(mind.Comp.OwnedEntity, Is.EqualTo(flesh));
            damage.TryChangeDamage(flesh, new DamageSpecifier(type, FixedPoint2.New(hit)), ignoreResistances, targetPart: TargetBodyPart.Chest, canMiss: false);
        });
        await pair.RunTicksSync(5);
        await server.WaitAssertion(() =>
        {
            var mind = entities.GetComponent<MindComponent>(mindId);
            Assert.That(mind.OwnedEntity, Is.Not.Null);
            var endo = mind.OwnedEntity!.Value;
            Assert.That(endo, Is.Not.EqualTo(flesh));
            Assert.That(entities.EntityExists(flesh), Is.False);
            var thrown = entities.AllEntityQueryEnumerator<ThrownItemComponent>();
            while (thrown.MoveNext(out _, out var thrownItem))
                Assert.That(thrownItem.Thrower, Is.Not.EqualTo(flesh));
            var predicted = entities.AllEntityQueryEnumerator<PredictedThrownItemComponent>();
            while (predicted.MoveNext(out _, out var predictedItem))
                Assert.That(predictedItem.Thrower, Is.Not.EqualTo(flesh));
            Assert.That(entities.HasComponent<ExterminatorEndoskeletonComponent>(endo), Is.True);
            Assert.That(entities.HasComponent<BloodstreamComponent>(endo), Is.False);
            foreach (var part in server.System<SharedBodySystem>().GetBodyChildren(endo))
            {
                var woundable = entities.GetComponent<WoundableComponent>(part.Id);
                Assert.That(woundable.CanBleed, Is.False);
                Assert.That(woundable.Bone.ContainedEntities, Is.Empty);
            }
            Assert.That(states.IsAlive(endo), Is.True);
            Assert.That(entities.HasComponent<ConsciousnessComponent>(endo), Is.False);
            Assert.That(entities.HasComponent<HandsComponent>(endo), Is.False);
            Assert.That(mind.Objectives, Has.Count.EqualTo(2));
            var blunt = prototypes.Index<DamageTypePrototype>("Blunt");
            damage.TryChangeDamage(endo, new DamageSpecifier(blunt, FixedPoint2.New(300)), ignoreResistances, targetPart: TargetBodyPart.Chest, canMiss: false);
            if (!ignoreResistances)
            {
                Assert.That(entities.GetComponent<DamageableComponent>(endo).Damage.DamageDict["Blunt"], Is.EqualTo(FixedPoint2.New(295)));
                Assert.That(states.IsDead(endo), Is.False);
                damage.TryChangeDamage(endo, new DamageSpecifier(blunt, FixedPoint2.New(10)), targetPart: TargetBodyPart.Chest, canMiss: false);
            }
        });
        await pair.RunTicksSync(5);
        await server.WaitAssertion(() =>
        {
            var mind = entities.GetComponent<MindComponent>(mindId);
            Assert.That(mind.OwnedEntity is { } body && entities.HasComponent<ExterminatorEndoskeletonComponent>(body), Is.False);
        });
        await pair.CleanReturnAsync();
    }
    [TestCase(false, false)]
    [TestCase(true, false)]
    [TestCase(false, true)]
    public async Task TargetedGhostRoleAssignsObjectiveOrCancels(bool removeTarget, bool recoverTarget)
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true,
            Dirty = true,
            DummyTicker = false
        });
        var server = pair.Server;
        var entities = server.EntMan;
        var map = await pair.CreateTestMap();
        var minds = server.System<SharedMindSystem>();
        var rules = server.System<ExterminatorRuleSystem>();
        var ghosts = server.System<GhostRoleSystem>();
        var states = server.System<MobStateSystem>();
        var session = pair.Player!;
        EntityUid target = default;
        EntityUid targetMind = default;
        EntityUid rule = default;
        EntityUid spawner = default;
        EntityUid observer = default;

        await server.WaitAssertion(() =>
        {
            target = entities.SpawnEntity("MobHuman", map.GridCoords);
            var victim = minds.CreateMind(null, "Selected target");
            targetMind = victim.Owner;
            minds.TransferTo(victim.Owner, target);
            // Another valid humanoid must not replace the explicit target.
            var other = entities.SpawnEntity("MobHuman", map.GridCoords);
            var otherMind = minds.CreateMind(null, "Other target");
            minds.TransferTo(otherMind.Owner, other);
            observer = entities.SpawnEntity("MobObserver", map.GridCoords);
            var playerMind = minds.GetOrCreateMind(session.UserId);
            minds.TransferTo(playerMind.Owner, observer, ghostCheckOverride: true);
            Assert.That(rules.CanTarget(target), Is.True);
            Assert.That(rules.CanTarget(observer), Is.False);
            entities.AddComponent<AntagImmuneComponent>(target);
            Assert.That(rules.CanTarget(target), Is.False);
            Assert.That(rules.TryCreateTargetedSpawner(target, out _), Is.False);
            entities.RemoveComponent<AntagImmuneComponent>(target);
            Assert.That(rules.TryCreateTargetedSpawner(target, out rule), Is.True);
            var comp = entities.GetComponent<ExterminatorRuleComponent>(rule);
            Assert.That(comp.TargetMind, Is.EqualTo(targetMind));
            Assert.That(comp.Spawner, Is.Not.Null);
            spawner = comp.Spawner!.Value;
        });
        await pair.RunTicksSync(5);
        await server.WaitAssertion(() =>
        {
            if (recoverTarget)
            {
                states.ChangeMobState(target, MobState.HardCritical);
                var roleId = entities.GetComponent<GhostRoleComponent>(spawner).Identifier;
                Assert.That(ghosts.Takeover(session, roleId), Is.False);
                Assert.That(session.AttachedEntity, Is.EqualTo(observer));
                Assert.That(entities.HasComponent<EndedGameRuleComponent>(rule), Is.False);
                Assert.That(entities.EntityExists(spawner), Is.True);
                Assert.That(rules.CanTarget(target), Is.False);
                states.ChangeMobState(target, MobState.Alive);
            }
            if (removeTarget)
                entities.DeleteEntity(target);
            var id = entities.GetComponent<GhostRoleComponent>(spawner).Identifier;
            Assert.That(ghosts.Takeover(session, id), Is.EqualTo(!removeTarget));
            if (removeTarget)
            {
                Assert.That(session.AttachedEntity, Is.EqualTo(observer));
                Assert.That(entities.HasComponent<EndedGameRuleComponent>(rule), Is.True);
            }
            else
            {
                Assert.That(entities.HasComponent<ExterminatorFleshComponent>(session.AttachedEntity), Is.True);
                var mind = entities.GetComponent<MindComponent>(session.ContentData()!.Mind!.Value);
                Assert.That(mind.Objectives, Has.Count.EqualTo(2));
                Assert.That(mind.Objectives.Any(obj =>
                    entities.TryGetComponent<TargetObjectiveComponent>(obj, out var objective)
                    && objective.Target == targetMind), Is.True);
                Assert.That(entities.GetComponent<AntagSelectionComponent>(rule).AssignedMinds, Has.Count.EqualTo(1));
            }
        });
        await pair.RunTicksSync(5);
        await server.WaitAssertion(() => Assert.That(entities.EntityExists(spawner), Is.False));
        await pair.CleanReturnAsync();
    }
}
