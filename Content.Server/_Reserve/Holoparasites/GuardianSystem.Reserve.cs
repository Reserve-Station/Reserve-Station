// Adapted from White Dream's Holo Update by CaypenNow (withcodevz), PR #948.
using System.Linq;
using Content.Server.Lightning;
using Content.Shared._Reserve.Holoparasites;
using Content.Shared._White.RadialSelector;
using Content.Shared.Interaction;
using Content.Shared.Movement.Systems;
using Content.Shared.Physics;
using Content.Shared.Stealth;
using Content.Shared.Stealth.Components;
using Content.Shared.Weapons.Melee.Events;
using Robust.Server.GameObjects;
using Robust.Shared.Audio;
using Robust.Shared.Physics;
using Robust.Shared.Physics.Systems;
using Robust.Shared.Utility;

namespace Content.Server.Guardian;

public sealed partial class GuardianSystem
{
    [Dependency] private readonly UserInterfaceSystem _holoUi = default!;
    [Dependency] private readonly SharedInteractionSystem _holoInteraction = default!;
    [Dependency] private readonly LightningSystem _holoLightning = default!;
    [Dependency] private readonly SharedPhysicsSystem _holoPhysics = default!;
    [Dependency] private readonly SharedStealthSystem _holoStealth = default!;
    [Dependency] private readonly MovementSpeedModifierSystem _holoMovement = default!;

    private static readonly Dictionary<string, string> HoloparasiteChoices = new()
    {
        ["MobHoloparasiteGuardianStandart"] = "standart",
        ["MobHoloparasiteGuardianAssasin"] = "assasin",
        ["MobHoloparasiteGuardianCharger"] = "charger",
        ["MobHoloparasiteGuardianLighting"] = "lighting",
    };

    private const string AssassinAction = "ActionReserveHoloparasiteAssassin";
    private const string ChargerAction = "ActionReserveHoloparasiteCharger";

    private void InitializeHoloparasites()
    {
        SubscribeLocalEvent<GuardianCreatorComponent, RadialSelectorSelectedMessage>(OnHoloparasiteSelected);
        SubscribeLocalEvent<HoloparasitePowerComponent, MapInitEvent>(OnHoloparasiteInit);
        SubscribeLocalEvent<HoloparasitePowerComponent, HoloparasiteManifestActionEvent>(OnHoloparasiteManifest);
        SubscribeLocalEvent<HoloparasitePowerComponent, HoloparasitePowerActionEvent>(OnHoloparasitePower);
        SubscribeLocalEvent<HoloparasitePowerComponent, MeleeHitEvent>(OnHoloparasiteHit);
        SubscribeLocalEvent<HoloparasitePowerComponent, RefreshMovementSpeedModifiersEvent>(OnHoloparasiteSpeed);
    }

    private void OpenHoloparasiteSelector(EntityUid user, EntityUid target, EntityUid injector)
    {
        if (!_handsSystem.IsHolding(user, injector, out _))
            return;

        var pending = EnsureComp<HoloparasiteSelectionComponent>(injector);
        pending.User = user;
        pending.Target = target;
        var entries = HoloparasiteChoices.Select(pair => new RadialSelectorEntry
        {
            Prototype = pair.Key,
            Icon = new SpriteSpecifier.Rsi(new ResPath("/Textures/_Reserve/Holoparasites/guardianselector.rsi"), pair.Value)
        }).ToList();
        _holoUi.SetUiState(injector, RadialSelectorUiKey.Key, new RadialSelectorState(entries, true));
        _holoUi.TryOpenUi(injector, RadialSelectorUiKey.Key, user);
    }

    private void OnHoloparasiteSelected(EntityUid uid, GuardianCreatorComponent component, RadialSelectorSelectedMessage args)
    {
        if (component.Used || component.GuardianProto.Id != "MobHoloparasiteGuardian"
            || !HoloparasiteChoices.ContainsKey(args.SelectedItem)
            || !TryComp<HoloparasiteSelectionComponent>(uid, out var pending)
            || args.Actor != pending.User
            || TerminatingOrDeleted(pending.Target)
            || !_handsSystem.IsHolding(args.Actor, uid, out _)
            || !_holoInteraction.InRangeUnobstructed(args.Actor, pending.Target))
            return;

        var target = pending.Target;
        RemComp<HoloparasiteSelectionComponent>(uid);
        _holoUi.CloseUi(uid, RadialSelectorUiKey.Key, args.Actor);
        UseCreator(args.Actor, target, uid, component, args.SelectedItem);
    }

    private void OnHoloparasiteManifest(EntityUid uid, HoloparasitePowerComponent component, HoloparasiteManifestActionEvent args)
    {
        if (args.Handled || !TryComp<GuardianComponent>(uid, out var guardian)
            || guardian.Host is not {} host || !TryComp<GuardianHostComponent>(host, out var hostComp)
            || hostComp.HostedGuardian != uid || (!guardian.GuardianLoose && _container.IsEntityInContainer(host)))
            return;
        ToggleGuardian(host, hostComp);
        args.Handled = true;
    }

    private void OnHoloparasiteInit(EntityUid uid, HoloparasitePowerComponent component, MapInitEvent args)
    {
        if (component.Kind == HoloparasiteKind.Assassin)
            _actionSystem.AddAction(uid, ref component.Action, AssassinAction);
        else if (component.Kind == HoloparasiteKind.Charger)
            _actionSystem.AddAction(uid, ref component.Action, ChargerAction);
    }

    private void OnHoloparasitePower(EntityUid uid, HoloparasitePowerComponent component, HoloparasitePowerActionEvent args)
    {
        if (args.Handled || !TryComp<GuardianComponent>(uid, out var guardian) || guardian.Host == null)
            return;

        if (component.Kind == HoloparasiteKind.Charger)
        {
            if (component.Active)
                return;
            component.Active = true;
            _actionSystem.SetToggled(component.Action, true);
            _audio.PlayPvs(new SoundPathSpecifier("/Audio/Effects/sparks1.ogg"), uid);
            args.Handled = true;
            return;
        }

        if (component.Kind != HoloparasiteKind.Assassin)
            return;
        if (component.Active)
        {
            ResetHoloparasitePower(uid);
            args.Handled = true;
            return;
        }
        if (guardian.GuardianLoose || !TryComp<FixturesComponent>(uid, out var fixtures))
            return;

        component.Active = true;
        component.OriginalDistance = guardian.DistanceAllowed;
        guardian.DistanceAllowed = 25f;
        foreach (var (key, fixture) in fixtures.Fixtures)
        {
            component.OriginalFixtures[key] = (fixture.CollisionMask, fixture.CollisionLayer);
            _holoPhysics.SetCollisionMask(uid, key, fixture, (int) CollisionGroup.GhostImpassable, fixtures);
            _holoPhysics.SetCollisionLayer(uid, key, fixture, 0, fixtures);
        }
        component.AddedStealth = !HasComp<StealthComponent>(uid);
        var stealth = EnsureComp<StealthComponent>(uid);
        _holoStealth.SetVisibility(uid, -1, stealth);
        _holoMovement.RefreshMovementSpeedModifiers(uid);
        _actionSystem.SetToggled(component.Action, true);
        args.Handled = true;
    }

    private void OnHoloparasiteSpeed(EntityUid uid, HoloparasitePowerComponent component, RefreshMovementSpeedModifiersEvent args)
    {
        if (component.Kind == HoloparasiteKind.Assassin && component.Active)
            args.ModifySpeed(1.5f, 1.5f);
    }

    private void ResetHoloparasitePower(EntityUid uid)
    {
        if (!TryComp<HoloparasitePowerComponent>(uid, out var component)
            || component.Kind != HoloparasiteKind.Assassin || !component.Active)
            return;

        component.Active = false;
        if (TryComp<GuardianComponent>(uid, out var guardian))
            guardian.DistanceAllowed = component.OriginalDistance;
        if (TryComp<FixturesComponent>(uid, out var fixtures))
        {
            foreach (var (key, original) in component.OriginalFixtures)
            {
                if (!fixtures.Fixtures.TryGetValue(key, out var fixture))
                    continue;
                _holoPhysics.SetCollisionMask(uid, key, fixture, original.Mask, fixtures);
                _holoPhysics.SetCollisionLayer(uid, key, fixture, original.Layer, fixtures);
            }
        }
        component.OriginalFixtures.Clear();
        if (component.AddedStealth)
            RemComp<StealthComponent>(uid);
        _holoMovement.RefreshMovementSpeedModifiers(uid);
        _actionSystem.SetToggled(component.Action, false);
    }

    private void OnHoloparasiteHit(EntityUid uid, HoloparasitePowerComponent component, MeleeHitEvent args)
    {
        if (!args.IsHit || args.User != uid || !TryComp<GuardianComponent>(uid, out var guardian)
            || !guardian.GuardianLoose)
            return;
        foreach (var target in args.HitEntities)
        {
            if (target == guardian.Host || TerminatingOrDeleted(target))
                continue;
            switch (component.Kind)
            {
                case HoloparasiteKind.Lightning:
                    _holoLightning.ShootLightning(uid, target);
                    break;
                case HoloparasiteKind.Assassin when component.Active:
                    _damageSystem.ChangeDamage(target, args.BaseDamage * 3f, origin: uid, ignoreResistances: true);
                    ResetHoloparasitePower(uid);
                    return;
                case HoloparasiteKind.Charger when component.Active:
                    foreach (var hand in _handsSystem.EnumerateHands(target).ToArray())
                        _handsSystem.TryDrop(target, hand, checkActionBlocker: false);
                    component.Active = false;
                    _actionSystem.SetToggled(component.Action, false);
                    return;
            }
        }
    }
}
