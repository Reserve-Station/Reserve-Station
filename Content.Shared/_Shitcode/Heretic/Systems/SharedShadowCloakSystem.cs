using Content.Goobstation.Common.Heretic;
using Content.Shared._Reserve.Heretic.Events;
using Content.Goobstation.Common.Identity;
using Content.Goobstation.Common.Speech;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components.Side;
using Content.Shared._Reserve.Heretic.Components.StatusEffects;
using Content.Shared._Shitmed.DoAfter;
using Content.Shared._Shitmed.Targeting;
using Content.Shared.Actions;
using Content.Shared.Chat;
using Content.Shared.Coordinates;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.IdentityManagement;
using Content.Shared.Inventory.VirtualItem;
using Content.Shared.Movement.Systems;
using Content.Shared.Rotation;
using Content.Shared.Standing;
using Content.Shared.StatusEffectNew;
using Content.Shared.Stunnable;
using Content.Shared.Tag;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.DoAfter;
using Content.Shared.Random.Helpers;
using Robust.Shared.Timing;

namespace Content.Shared._Shitcode.Heretic.Systems;

public abstract partial class SharedShadowCloakSystem : EntitySystem // Reserve: Trauma heretic
{
    // Reserve start: Trauma heretic
    [Dependency] protected IGameTiming Timing = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private StatusEffectsSystem _status = default!;
    [Dependency] private TagSystem _tag = default!;
    [Dependency] private SharedActionsSystem _actions = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private MovementSpeedModifierSystem _modifier = default!;
    [Dependency] private StandingStateSystem _standing = default!;
    [Dependency] private EntityQuery<ShadowCloakEntityComponent> _cloakQuery = default!;
    // Reserve end

    private static readonly ProtoId<TagPrototype> ActionTag = "ShadowCloakAction";

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnStand(Entity<ShadowCloakedComponent> ent, ref StoodEvent args)
    {
        if (GetShadowCloakEntity(ent) is { } cloak)
            _appearance.SetData(cloak, RotationVisuals.RotationState, RotationState.Vertical);
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnDowned(Entity<ShadowCloakedComponent> ent, ref DownedEvent args)
    {
        if (GetShadowCloakEntity(ent) is { } cloak)
            _appearance.SetData(cloak, RotationVisuals.RotationState, RotationState.Horizontal);
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnGetBlockingEntity(Entity<ShadowCloakedComponent> ent, ref GetVirtualItemBlockingEntityEvent args)
    {
        if (GetShadowCloakEntity(ent) is { } cloak)
            args.Uid = cloak;
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnGetBark(Entity<ShadowCloakedComponent> ent, ref GetBarkSourceEntityEvent args)
    {
        if (GetShadowCloakEntity(ent) is { } cloak)
            args.Ent = cloak;
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnGetEmoteSound(Entity<ShadowCloakedComponent> ent, ref GetEmoteSoundsEvent args)
    {
        if (args.Handled || GetShadowCloakEntity(ent) is not { } cloak)
            return;

        args.Handled = true;
        args.EmoteSoundProtoId = cloak.Comp.EmoteSounds;
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnGetSpeechSound(Entity<ShadowCloakedComponent> ent, ref GetSpeechSoundEvent args)
    {
        if (args.Handled || GetShadowCloakEntity(ent) is not { } cloak)
            return;

        args.Handled = true;
        args.SpeechSoundProtoId = cloak.Comp.SpeechSounds;
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnGetIdentityEntity(Entity<ShadowCloakedComponent> ent, ref GetIdentityRepresentationEntityEvent args)
    {
        if (GetShadowCloakEntity(ent) is { } cloak)
            args.Uid = cloak;
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnGetIdentity(Entity<ShadowCloakedComponent> ent, ref TryGetIdentityShortInfoEvent args)
    {
        if (GetShadowCloakEntity(ent) is { } cloak)
            args.Title = Name(cloak);
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnTransformName(Entity<ShadowCloakedComponent> ent, ref TransformSpeakerNameEvent args)
    {
        if (GetShadowCloakEntity(ent) is not { } cloak)
            return;

        args.SpeechVerb = cloak.Comp.SpeechVerb;
        args.VoiceName = Name(cloak);
    }

    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void OnDamageDealt(Entity<ShadowCloakedComponent> ent, ref DamageChangedEvent args)
    {
        if (!args.DamageIncreased || args.DamageDelta is not { } delta)
    // Reserve end
            return;

        if (GetShadowCloakEntity(ent) is not { } cloak)
            return;

        // Reserve start: Trauma heretic
        cloak.Comp.SustainedDamage += delta.GetTotal();
        Dirty(cloak);
        // Reserve end

        if (cloak.Comp.SustainedDamage < cloak.Comp.DamageBeforeReveal)
            return;

        // Reserve start: Trauma heretic
        var chance = Math.Clamp(cloak.Comp.SustainedDamage.Float() * cloak.Comp.RevealChanceMultiplier, 0f, 1f);
        if (!SharedRandomExtensions.PredictedProb(Timing, chance, GetNetEntity(ent), GetNetEntity(cloak)))
        // Reserve end
            return;

        if (cloak.Comp.DebuffOnEarlyReveal)
        {
            _stun.KnockdownOrStun(ent, cloak.Comp.KnockdownTime);
            _status.TryUpdateStatusEffectDuration(ent, cloak.Comp.SlowdownEffect, cloak.Comp.SlowdownTime);
        }

        ResetAbilityCooldown(ent, cloak.Comp.ForceRevealCooldown);
        RemoveShadowCloak(ent);
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnCloakShutdown(Entity<ShadowCloakEntityComponent> ent, ref ComponentShutdown args)
    {
        var parent = ent.Comp.User ?? Transform(ent).ParentUid;

        // Reserve: removed
        // RestoreVirtualItemBlockers(ent.Owner, parent);
        if (!RemoveShadowCloak(parent))
            // Reserve start: Trauma heretic
            QueueDel(ent.Owner);
    }

    [SubscribeLocalEvent]
    private void OnGetDoAfterSpeed(Entity<ShadowCloakedComponent> ent, ref GetDoAfterDelayMultiplierEvent args)
            // Reserve end
    {
        if (GetShadowCloakEntity(ent) is { } cloak)
            args.Multiplier *= cloak.Comp.DoAfterSlowdown;
    }

    /// <summary>
    /// Failsafe method in case shadow cloak entity unparents from heretic
    /// </summary>
    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnEntParentChanged(Entity<ShadowCloakEntityComponent> ent, ref EntParentChangedMessage args)
    {
        var userIsOldParent = ent.Comp.User == args.OldParent;

        // If we are being deleted, just remove status effect from our old parent
        if (TerminatingOrDeleted(ent))
        {
            RemoveShadowCloak(args.OldParent);
            if (!userIsOldParent)
                RemoveShadowCloak(ent.Comp.User);
            return;
        }

        // If our current parent is shadow cloaked then it's fine - do nothing
        if (_net.IsClient || HasComp<ShadowCloakedComponent>(args.Transform.ParentUid))
            return;

        // Our current parent isn't shadow cloaked - bad
        // If old parent isn't shadow cloaked either or it is being deleted - delete us
        if (TerminatingOrDeleted(args.OldParent) || !HasComp<ShadowCloakedComponent>(args.OldParent))
        {
            QueueDel(ent.Owner); // Reserve: Trauma heretic
            return;
        }

        ent.Comp.User ??= args.OldParent.Value;

        // Parent us to the old user
        _transform.SetParent(ent, args.Transform, ent.Comp.User.Value);
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnShutdown(Entity<ShadowCloakedComponent> ent, ref ComponentShutdown args)
    {
        if (TerminatingOrDeleted(ent))
            return;

        Shutdown(ent);

        var xform = Transform(ent);

        var revealCooldown = TimeSpan.FromMinutes(1);
        var children = xform.ChildEnumerator;
        while (children.MoveNext(out var child))
        {
            if (!_cloakQuery.TryComp(child, out var cloak))
                continue;

            revealCooldown = cloak.RevealCooldown;
            // Reserve start: Trauma heretic
            QueueDel(child);
        }

        _modifier.RefreshMovementSpeedModifiers(ent.Owner);
            // Reserve end

        ResetAbilityCooldown(ent, revealCooldown);
    }

    [SubscribeLocalEvent] // Reserve: Trauma heretic
    private void OnStartup(Entity<ShadowCloakedComponent> ent, ref ComponentStartup args)
    {
        Startup(ent);

        _modifier.RefreshMovementSpeedModifiers(ent.Owner); // Reserve: Trauma heretic

        if (_net.IsClient)
            return;

        var xform = Transform(ent);

        var children = xform.ChildEnumerator;
        while (children.MoveNext(out var child))
        {
            if (!_cloakQuery.TryComp(child, out var shadowCloak))
                continue;

            shadowCloak.User = ent;
            return;
        }

        var cloakEntity = SpawnAttachedTo(ent.Comp.ShadowCloakEntity, ent.Owner.ToCoordinates());
        var cloak = EnsureComp<ShadowCloakEntityComponent>(cloakEntity);
        cloak.User = ent;
        Dirty(cloakEntity, cloak);

        var relay = EnsureComp<TargetInteractionRelayComponent>(cloakEntity);
        relay.RelayEntity = ent;
        Dirty(cloakEntity, relay);

        _appearance.SetData(cloakEntity,
            RotationVisuals.RotationState,
            _standing.IsDown(ent.Owner) ? RotationState.Horizontal : RotationState.Vertical);
    }

    private void ResetAbilityCooldown(EntityUid uid, TimeSpan cooldown)
    {
        var actions = _actions.GetActions(uid);
        foreach (var (actionUid, _) in actions)
        {
            if (_tag.HasTag(actionUid, ActionTag))
                _actions.SetIfBiggerCooldown(actionUid, cooldown);
        }
    }

    public Entity<ShadowCloakEntityComponent>? GetShadowCloakEntity(EntityUid ent)
    {
        var xform = Transform(ent);

        var children = xform.ChildEnumerator;
        while (children.MoveNext(out var child))
        {
            if (!_cloakQuery.TryComp(child, out var shadowCloak))
                continue;

            shadowCloak.User = ent;

            return (child, shadowCloak);
        }

        return null;
    }

    private bool RemoveShadowCloak(EntityUid? ent)
    {
        if (ent == null || TerminatingOrDeleted(ent))
            return false;

        if (!_status.TryEffectsWithComp<HereticCloakedStatusEffectComponent>(ent, out var effects))
        {
            RemCompDeferred<ShadowCloakedComponent>(ent.Value);
            return false;
        }

        var result = false;

        foreach (var effect in effects)
        {
            result = true;
            QueueDel(effect.Owner); // Reserve: Trauma heretic
        }

        return result;
    }

    protected virtual void Startup(Entity<ShadowCloakedComponent> ent) { }

    protected virtual void Shutdown(Entity<ShadowCloakedComponent> ent) { }
}
