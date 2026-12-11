// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Reserve.Heretic.Systems.PathSpecific.Blade;
using Content.Goobstation.Common.MartialArts;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Shared._Shitcode.Heretic.Systems.Abilities;
using Content.Shared.ActionBlocker;
using Content.Shared.CombatMode;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Content.Shared.Standing;
using Content.Shared.Stunnable;
using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Melee.Events;
using Content.Shared.Whitelist;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Random;
using Robust.Shared.Serialization;
using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Content.Goobstation.Common.Weapons;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Blade;
using Robust.Shared.Audio;

namespace Content.Shared._Goobstation.Heretic.Systems;

public sealed partial class RiposteeSystem : EntitySystem // Reserve: Trauma heretic
{
    // Reserve start: Trauma heretic
    [Dependency] private SharedMeleeWeaponSystem _melee = default!;
    [Dependency] private EntityWhitelistSystem _whitelist = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedCombatModeSystem _combatMode = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private ActionBlockerSystem _blocker = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private StandingStateSystem _standing = default!;
    [Dependency] private SharedSacramentsSystem _sacraments = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private ISharedPlayerManager _player = default!;
    [Dependency] private IRobustRandom _random = default!;

    [SubscribeNetworkEvent]
    // Reserve end
    private void OnRiposteUsed(RiposteUsedEvent ev)
    {
        if (_net.IsServer)
            return;

        if (!TryGetEntity(ev.User, out var user) || !TryGetEntity(ev.Target, out var target) ||
            !TryGetEntity(ev.Weapon, out var weapon))
            return;

        if (_player.LocalEntity != user.Value)
            return;

        // Reserve start: Trauma heretic
        if (!TryComp(weapon.Value, out MeleeWeaponComponent? melee))
            return;

        CounterAttack((weapon.Value, melee),
            user.Value,
            target.Value,
            ev.Sound,
            ev.Message);
        // Reserve end
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_net.IsClient)
            return;

        var eqe = EntityQueryEnumerator<RiposteeComponent>();
        while (eqe.MoveNext(out var uid, out var rip))
        {
            if (!uid.IsValid())
                continue;

            foreach (var data in rip.Data.Values)
            {
                if (data.Cooldown <= 0f)
                {
                    data.CanRiposte = true;
                    continue;
                }

                if (data.CanRiposte)
                    continue;

                data.Timer -= frameTime;

                if (data.Timer > 0)
                    continue;

                data.Timer = data.Cooldown;

                data.CanRiposte = true;
                if (data.RiposteAvailableMessage != null)
                    _popup.PopupEntity(Loc.GetString(data.RiposteAvailableMessage), uid, uid);
            }
        }
    }

    [SubscribeLocalEvent(before: new[] { typeof(SharedHereticAbilitySystem) })] // Reserve: Trauma heretic
    private void OnHarmAttempt(Entity<RiposteeComponent> ent, ref BeforeHarmfulActionEvent args)
    {
        if (args.Cancelled || args.Type != HarmfulActionType.Harm) // Reserve: Trauma heretic
            return;

        if (_net.IsClient)
            return;

        if (_mobState.IsIncapacitated(ent))
            return;

        if (_sacraments.ShouldBlockDamage(ent.Owner, args.User)) // Reserve: Trauma heretic
            return;

        foreach (var data in ent.Comp.Data.Values)
        {
            if (!data.CanRiposte)
                continue;

            if (args.User == ent.Owner)
                continue;

            if (data.CanRiposteEvent != null)
            {
                var ev = data.CanRiposteEvent;
                ev.Handled = false;
                RaiseLocalEvent(ent, (object) ev);
                if (!ev.Handled)
                    continue;
            }

            if (!data.CanRiposteWhileProne && _standing.IsDown(ent.Owner))
                continue;

            if (data.RiposteChance is > 0f and < 1f)
            {
                if (!_random.Prob(data.RiposteChance))
                    continue;
            }

            Entity<MeleeWeaponComponent>? weapon = null;
            if (data.RequiresWeapon)
            {
                foreach (var held in _hands.EnumerateHeld(ent.Owner))
                {
                    if (_whitelist.IsWhitelistPassOrNull(data.WeaponWhitelist, held) &&
                        TryComp(held, out MeleeWeaponComponent? melee))
                        weapon = (held, melee);
                }
            }
            else
            {
                if (TryComp(ent.Owner, out MeleeWeaponComponent? melee)
                    && _hands.TryGetEmptyHand(ent.Owner, out _))
                    weapon = (ent.Owner, melee);
            }

            if (weapon == null)
                continue;

            if (!_blocker.CanAttack(ent, args.User, weapon.Value))
                continue;

            args.Cancel(); // Reserve: Trauma heretic

            if (data.Cooldown > 0f)
                data.CanRiposte = false;

            // Reserve start: Trauma heretic
            if (CounterAttack(weapon.Value, ent, args.User, data.RiposteSound, data.RiposteUsedMessage))
            {
                if (data.StunTime > TimeSpan.Zero)
                    _stun.TryUpdateParalyzeDuration(args.User, data.StunTime);

                if (data.KnockdownTime > TimeSpan.Zero)
                    _stun.TryKnockdown(args.User, data.KnockdownTime);
            }

            // Reserve end
            RaiseNetworkEvent(new RiposteUsedEvent(GetNetEntity(ent.Owner),
                    GetNetEntity(args.User),
                    GetNetEntity(weapon.Value.Owner),
                    // Reserve start: Trauma heretic
                    data.RiposteSound,
                    data.RiposteUsedMessage),
                    // Reserve end
                ent.Owner);

            break;
        }
    }

    // Reserve start: Trauma heretic
    public bool CounterAttack(Entity<MeleeWeaponComponent> weapon,
        EntityUid user,
    // Reserve end
        EntityUid target,
        // Reserve start: Trauma heretic
        SoundSpecifier? sound,
        LocId? message)
        // Reserve end
    {
        var nextAttack = weapon.Comp.NextAttack;
        weapon.Comp.NextAttack = TimeSpan.Zero;
        /* Reserve: removed

        RaiseLocalEvent(user, new SaveLastAttacksEvent());
        RaiseLocalEvent(user, new ResetLastAttacksEvent(false));
        */

        var inCombat = _combatMode.IsInCombatMode(user);
        if (!inCombat)
            _combatMode.SetInCombatMode(user, true);

        // Reserve start: Trauma heretic
        var result = _melee.AttemptLightAttack(user, weapon.Owner, weapon.Comp, target) && _net.IsServer &&
                     _melee.InRange(user,
                         target,
                         weapon.Comp.Range,
                         CompOrNull<ActorComponent>(user)?.PlayerSession);
        // Reserve end

        if (!inCombat)
            _combatMode.SetInCombatMode(user, false);

        // Reserve: removed
        // RaiseLocalEvent(user, new LoadLastAttacksEvent());
        weapon.Comp.NextAttack = nextAttack;
        Dirty(weapon);

        if (_net.IsClient && _player.LocalEntity == target)
            // Reserve start: Trauma heretic
            return result;

        _audio.PlayPredicted(sound, user, user);

        if (message != null)
            _popup.PopupEntity(Loc.GetString(message), user, user);

        return result;
            // Reserve end
    }
}

[Serializable, NetSerializable]
// Reserve start: Trauma heretic
public sealed class RiposteUsedEvent(
    NetEntity user,
    NetEntity target,
    NetEntity weapon,
    SoundSpecifier? sound,
    LocId? message)
// Reserve end
    : EntityEventArgs
{
    public NetEntity User = user;

    public NetEntity Target = target;

    public NetEntity Weapon = weapon;

    // Reserve start: Trauma heretic
    public SoundSpecifier? Sound = sound;

    public LocId? Message = message;
    // Reserve end
}
