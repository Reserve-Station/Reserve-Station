using Content.Shared.Examine;
using Content.Shared.Hands.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Heretic;
using Content.Shared.Heretic.Components;
using Content.Shared.Interaction;
using Content.Shared.Item;
using Content.Shared.Mobs.Components;
using Content.Shared.Speech.EntitySystems;
using Content.Shared.StatusEffect;
using Content.Shared.Stunnable;
using Content.Shared.Weapons.Melee.Events;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Network;
using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.Damage.Components;
using Content.Shared.Mobs;
using Content.Shared.Throwing;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Blade;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Shared._Reserve.Heretic.Rituals;
using System.Linq;

namespace Content.Shared._Shitcode.Heretic.Systems;

public sealed partial class InfusedItemSystem : EntitySystem // Reserve: Trauma heretic
{
    [Dependency] private INetManager _net = default!; // Reserve: Trauma heretic

    // Reserve start: Trauma heretic
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedRatvarianLanguageSystem _language = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedItemSystem _item = default!;
    [Dependency] private SharedMansusGraspSystem _grasp = default!;
    [Dependency] private SharedHereticSystem _heretic = default!;
    [Dependency] private HereticRitualEffectSystem _effects = default!;
    // Reserve end

    public override void Initialize()
    {
        base.Initialize();

        /* Reserve: removed
        SubscribeLocalEvent<MansusInfusedComponent, ExaminedEvent>(OnInfusedExamine);
        SubscribeLocalEvent<MansusInfusedComponent, InteractHandEvent>(OnInfusedInteract);
        */
        SubscribeLocalEvent<MansusInfusedComponent, MeleeHitEvent>(OnInfusedMeleeHit,
            after: new[] { typeof(SharedHereticBladeSystem) }); // Reserve: Trauma heretic
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnInfusedExamine(Entity<MansusInfusedComponent> ent, ref ExaminedEvent args)
    {
        args.PushMarkup(Loc.GetString("mansus-infused-item-examine"));
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnInfusedInteract(Entity<MansusInfusedComponent> ent, ref InteractHandEvent args)
    {
        var target = args.User;

        if (_heretic.IsHereticOrGhoul(target))
            return;

        if (HasComp<StatusEffectsComponent>(target))
        {
            _audio.PlayPvs(new SoundPathSpecifier("/Audio/Items/welder.ogg"), target);
            _stun.TryUpdateParalyzeDuration(target, TimeSpan.FromSeconds(5f));
            _language.DoRatvarian(target, TimeSpan.FromSeconds(10f), true);
        }

        _hands.TryDrop(target, Transform(target).Coordinates);
        SpendInfusionCharges(ent);
    }

    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void OnThrowHit(Entity<MansusInfusedComponent> ent, ref ThrowDoHitEvent args)
    {
        if (args.Component.Thrower is { } user && HasComp<DamageOtherOnHitComponent>(ent))
            ApplyInfusionEffects(ent, user, args.Target);
    }

    // Reserve end
    private void OnInfusedMeleeHit(Entity<MansusInfusedComponent> ent, ref MeleeHitEvent args)
    {
        if (!args.IsHit || args.HitEntities.Count == 0 || args.Direction != null) // Reserve: Trauma heretic
            return;

        // Reserve start: Trauma heretic
        ApplyInfusionEffects(ent, args.User, args.HitEntities.First());
    }

    private void ApplyInfusionEffects(Entity<MansusInfusedComponent> ent, EntityUid user, EntityUid target)
    {
        if (!_heretic.TryGetHereticComponent(user, out var heretic, out var mind) ||
            heretic.CurrentPath is not { } path)
        // Reserve end
            return;

        // Reserve start: Trauma heretic
        if (target == user)
            return;
        // Reserve end

        // Reserve start: Trauma heretic
        if (!HasComp<StatusEffectsComponent>(target) || !TryComp(target, out MobStateComponent? mobState) ||
            mobState.CurrentState == MobState.Dead)
            return;
        // Reserve end

        // Reserve start: Trauma heretic
        var raiser = EnsureComp<HereticRitualRaiserComponent>(ent);
        raiser.Blackboard.Clear();
        raiser.Blackboard[SharedHereticRitualSystem.Performer] = user;
        raiser.Blackboard[SharedHereticRitualSystem.Mind] = mind;
        // Reserve end

        // Reserve start: Trauma heretic
        _effects.TryApplyEffect(target, ent.Comp.InfusedHitEffect, (ent, raiser), user);
        _grasp.ApplyMark(target, path, heretic.PassiveLevel);
        // Reserve end

        // Reserve start: Trauma heretic
        raiser.Blackboard.Clear();
        SpendInfusionCharges(ent);
        // Reserve end
    }

    private void SpendInfusionCharges(Entity<MansusInfusedComponent> ent)
    {
        if (_net.IsClient)
            return;

        ent.Comp.AvailableCharges -= 1;
        if (ent.Comp.AvailableCharges <= 0)
            RemComp(ent.Owner, ent.Comp);
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnInfusedStartup(Entity<MansusInfusedComponent> ent, ref ComponentStartup args)
    {
        _appearance.SetData(ent, InfusedBladeVisuals.Infused, true);
        _item.SetHeldPrefix(ent, ent.Comp.HeldPrefix);
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnInfusedShutdown(Entity<MansusInfusedComponent> ent, ref ComponentShutdown args)
    {
        if (TerminatingOrDeleted(ent))
            return;

        _appearance.SetData(ent, InfusedBladeVisuals.Infused, false);
        _item.SetHeldPrefix(ent, null);
    }
}
