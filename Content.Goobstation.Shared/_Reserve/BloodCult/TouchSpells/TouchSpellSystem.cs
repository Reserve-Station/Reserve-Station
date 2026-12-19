// SPDX-License-Identifier: AGPL-3.0-or-later
using Content.Goobstation.Common.Religion;
using Content.Shared.Actions;
using Content.Shared.ActionBlocker;
using Content.Goobstation.Shared._Reserve.BloodCult.Deconvert;
using Content.Shared.Chat;
using Content.Shared.EntityConditions;
using Content.Shared.EntityEffects;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Weapons.Melee.Events;
using Content.Shared.Whitelist;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Network;

namespace Content.Goobstation.Shared._Reserve.BloodCult.TouchSpells;

public sealed partial class TouchSpellSystem : EntitySystem
{
    [Dependency] private BloodCultSystem _cult = default!;
    [Dependency] private ActionBlockerSystem _blocker = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedChatSystem _chat = default!;
    [Dependency] private SharedActionsSystem _actions = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private EntityWhitelistSystem _whitelist = default!;
    [Dependency] private SharedEntityEffectsSystem _effects = default!;
    [Dependency] private SharedEntityConditionsSystem _conditions = default!;
    [Dependency] private INetManager _net = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<TouchSpellComponent, MeleeHitEvent>(OnMelee);
        SubscribeLocalEvent<TouchSpellComponent, AfterInteractEvent>(OnInteract);
        SubscribeLocalEvent<TouchSpellEffectsComponent, TouchSpellUsedEvent>(OnEffects);
    }

    private void OnEffects(Entity<TouchSpellEffectsComponent> ent, ref TouchSpellUsedEvent args)
    {
        if (!_conditions.TryConditions(args.Target, ent.Comp.Conditions))
            return;

        if (ent.Comp.Effects is { } effects)
            _effects.ApplyEffects(args.Target, effects, user: args.User);
        args.Invoke = true;
    }

    private void OnMelee(EntityUid uid, TouchSpellComponent component, MeleeHitEvent args)
    {
        Entity<TouchSpellComponent> ent = (uid, component);
        if (args.Handled || !args.IsHit)
            return;
        foreach (var target in args.HitEntities)
        {
            if (!TryUse(ent, args.User, target))
                continue;
            args.Handled = true;
            if (ent.Comp.DeleteOnInvoke)
                break;
        }
    }

    private void OnInteract(EntityUid uid, TouchSpellComponent component, AfterInteractEvent args)
    {
        Entity<TouchSpellComponent> ent = (uid, component);
        if (!args.Handled && args.CanReach && args.Target is { } target)
            args.Handled = TryUse(ent, args.User, target);
    }

    private bool TryUse(Entity<TouchSpellComponent> ent, EntityUid user, EntityUid target)
    {
        if (ent.Comp.Consumed)
            return true;

        if (!_cult.IsCultist(user) || !_hands.IsHolding(user, ent, out _) ||
            !_blocker.CanConsciouslyPerformAction(user) || HasComp<BloodCultDeconvertComponent>(user) ||
            (!ent.Comp.CanUseOnSelf && user == target) ||
            !_whitelist.CheckBoth(target, ent.Comp.TargetBlacklist, ent.Comp.TargetWhitelist))
            return false;

        if (_net.IsClient)
            return true;

        var denied = new BeforeCastTouchSpellEvent(target);
        if (!ent.Comp.BypassNullrod)
            RaiseLocalEvent(target, denied, true);

        var ev = new TouchSpellUsedEvent(user, target);
        if (!denied.Cancelled)
            RaiseLocalEvent(ent, ref ev);

        if (!denied.Cancelled && !ev.Invoke)
            return true;

        if (ent.Comp.DeleteOnInvoke)
            ent.Comp.Consumed = true;

        _audio.PlayPvs(ent.Comp.Sound, user);
        if (ent.Comp.Speech is { } speech)
            _chat.TrySendInGameICMessage(user, Loc.GetString(speech), InGameICChatType.Speak, false);
        var cooldown = ev.CooldownOverride ?? ent.Comp.Cooldown;
        if (cooldown > TimeSpan.Zero && ent.Comp.Action is { } action && Exists(action))
            _actions.SetCooldown(action, cooldown);

        if (ent.Comp.DeleteOnInvoke)
            QueueDel(ent);
        return true;
    }
}
