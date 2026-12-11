// Based on wwdpublic (White Dream) Blood Cult
using System.Linq;
using Content.Goobstation.Common.Religion;
using Content.Shared.Administration.Components;
using Content.Shared._EinsteinEngines.Flight;
using Content.Shared._Reserve.Antags.BloodCult.BloodCultist;
using Content.Shared._Reserve.Antags.BloodCult.Spells;
using Content.Shared.Cuffs;
using Content.Shared.Cuffs.Components;
using Content.Shared.DoAfter;
using Content.Shared.Hands.Components;
using Content.Shared.IdentityManagement;
using Content.Shared.Popups;
using Content.Shared.Stunnable;
using Content.Shared.Weapons.Melee.Events;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Containers;
using Robust.Shared.Player;

namespace Content.Shared._Reserve.Antags.BloodCult.Items.ShadowShacklesAura;

/// <summary>
/// Handles applying Shadow Shackles held inside the aura container to hit targets.
/// </summary>
public sealed class SharedShadowShacklesAuraSystem : EntitySystem
{
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly SharedContainerSystem _container = default!;
    [Dependency] private readonly SharedCuffableSystem _cuffable = default!;
    [Dependency] private readonly SharedDoAfterSystem _doAfter = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ShadowShacklesAuraComponent, MapInitEvent>(OnInit);
        SubscribeLocalEvent<ShadowShacklesAuraComponent, MeleeHitEvent>(OnMeleeHit);
        SubscribeLocalEvent<ShadowShacklesAuraComponent, ShadowShacklesDoAfterEvent>(OnShadowShacklesDoAfter);
    }

    private void OnInit(EntityUid uid, ShadowShacklesAuraComponent component, MapInitEvent args)
    {
        var container = _container.EnsureContainer<Container>(uid, "shackles");
        component.Shackles = Spawn(component.ShacklesProto, _transform.GetMapCoordinates(uid));
        _container.Insert(component.Shackles, container);
        Dirty(uid, component);
    }

    private void OnMeleeHit(EntityUid uid, ShadowShacklesAuraComponent component, MeleeHitEvent args)
    {
        if (!args.HitEntities.Any())
            return;

        var target = args.HitEntities.First();
        if (args.User == target
            || HasComp<BloodCultistComponent>(target)
            || !TryComp<CuffableComponent>(target, out var cuffable)
            || !TryComp<HandcuffComponent>(component.Shackles, out var handcuff))
            return;

        if (!HasComp<StunnedComponent>(target))
        {
            _popup.PopupClient(
                Loc.GetString("blood-cult-shadow-shackles-not-stunned",
                    ("targetName", Identity.Name(target, EntityManager, args.User))),
                args.User,
                args.User);
            return;
        }

        var touchEv = new BeforeCastTouchSpellEvent(target);
        RaiseLocalEvent(touchEv);
        if (touchEv.Cancelled)
            return;

        if (!TryComp<HandsComponent>(target, out var hands))
        {
            _popup.PopupClient(
                Loc.GetString("handcuff-component-target-has-no-hands-error",
                    ("targetName", Identity.Name(target, EntityManager, args.User))),
                args.User,
                args.User);
            return;
        }

        if (cuffable.CuffedHandCount >= hands.Count)
        {
            _popup.PopupClient(
                Loc.GetString("handcuff-component-target-has-no-free-hands-error",
                    ("targetName", Identity.Name(target, EntityManager, args.User))),
                args.User,
                args.User);
            return;
        }

        if (TryComp<FlightComponent>(target, out var flight) && flight.On)
        {
            _popup.PopupClient(
                Loc.GetString("handcuff-component-target-flying-error",
                    ("targetName", Identity.Name(target, EntityManager, args.User))),
                args.User,
                args.User);
            return;
        }

        var cuffTime = handcuff.CuffTime;
        if (HasComp<StunnedComponent>(target))
            cuffTime = MathF.Max(0.1f, cuffTime - handcuff.StunBonus);

        if (HasComp<DisarmProneComponent>(target))
            cuffTime = 0.0f;

        component.Target = target;
        Dirty(uid, component);

        var doAfterArgs = new DoAfterArgs(
            EntityManager,
            args.User,
            cuffTime,
            new ShadowShacklesDoAfterEvent(),
            uid,
            target,
            uid)
        {
            BreakOnMove = true,
            BreakOnWeightlessMove = false,
            BreakOnDamage = true,
            NeedHand = true,
            DistanceThreshold = component.DistanceThreshold
        };

        if (!_doAfter.TryStartDoAfter(doAfterArgs))
            return;

        _popup.PopupEntity(
            Loc.GetString("handcuff-component-start-cuffing-observer",
                ("user", Identity.Name(args.User, EntityManager)),
                ("target", Identity.Entity(target, EntityManager))),
            target,
            Filter.Pvs(target, entityManager: EntityManager)
                .RemoveWhere(e => e.AttachedEntity == target || e.AttachedEntity == args.User),
            true);

        _popup.PopupClient(
            Loc.GetString("handcuff-component-start-cuffing-target-message",
                ("targetName", Identity.Name(target, EntityManager, args.User))),
            args.User,
            args.User);
        _popup.PopupEntity(
            Loc.GetString("handcuff-component-start-cuffing-by-other-message",
                ("otherName", Identity.Name(args.User, EntityManager, target))),
            target,
            target);

        _audio.PlayPredicted(handcuff.StartCuffSound, uid, args.User);
        RaiseLocalEvent(uid, new SpeakOnAuraUseEvent(args.User));
    }

    private void OnShadowShacklesDoAfter(Entity<ShadowShacklesAuraComponent> ent, ref ShadowShacklesDoAfterEvent args)
    {
        if (args.Handled || args.Args.Target is not { } target)
            return;

        args.Handled = true;

        var user = args.Args.User;
        if (args.Cancelled || !TryComp<HandcuffComponent>(ent.Comp.Shackles, out var handcuff))
        {
            _popup.PopupClient(
                Loc.GetString("handcuff-component-cuff-interrupt-message",
                    ("targetName", Identity.Name(target, EntityManager, user))),
                user,
                user);
            _popup.PopupClient(
                Loc.GetString("handcuff-component-cuff-interrupt-other-message",
                    ("otherName", Identity.Name(user, EntityManager, target)),
                    ("otherEnt", user)),
                target,
                target);
            return;
        }

        ent.Comp.Target = target;
        Dirty(ent);

        if (!_cuffable.TryAddNewCuffs(target, user, ent.Comp.Shackles, cuff: handcuff))
            return;

        _audio.PlayPredicted(handcuff.EndCuffSound, ent.Comp.Shackles, user);
        _popup.PopupEntity(
            Loc.GetString("handcuff-component-cuff-observer-success-message",
                ("user", Identity.Name(user, EntityManager)),
                ("target", Identity.Name(target, EntityManager))),
            target,
            Filter.Pvs(target, entityManager: EntityManager)
                .RemoveWhere(e => e.AttachedEntity == target || e.AttachedEntity == user),
            true);
        _popup.PopupClient(
            Loc.GetString("handcuff-component-cuff-other-success-message",
                ("otherName", Identity.Name(target, EntityManager, user))),
            user,
            user);
        _popup.PopupClient(
            Loc.GetString("handcuff-component-cuff-by-other-success-message",
                ("otherName", Identity.Name(user, EntityManager, target))),
            target,
            target);
    }
}
