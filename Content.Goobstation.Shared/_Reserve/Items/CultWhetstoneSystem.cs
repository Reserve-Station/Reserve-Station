// SPDX-License-Identifier: AGPL-3.0-or-later
using Content.Goobstation.Shared._Reserve.BloodCult;
using Content.Shared.Damage;
using Content.Shared.DoAfter;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction;
using Content.Shared.Item;
using Content.Shared.Popups;
using Content.Shared.Weapons.Melee;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Serialization;

namespace Content.Goobstation.Shared._Reserve.Items;

[RegisterComponent, NetworkedComponent]
public sealed partial class CultWhetstoneComponent : Component
{
    [DataField] public float MaxFlatBonus = 4;
    [DataField] public float MaxMultiplier = 1.3f;
    [DataField] public TimeSpan SharpenTime = TimeSpan.FromSeconds(3);
}

/// <summary>
/// One sharpening bonus per weapon.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class CultSharpenedComponent : Component;

[Serializable, NetSerializable]
public sealed partial class CultSharpenDoAfterEvent : SimpleDoAfterEvent;

public sealed partial class CultWhetstoneSystem : EntitySystem
{
    [Dependency] private BloodCultSystem _cult = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private INetManager _net = default!;

    [SubscribeLocalEvent]
    private void OnInteract(EntityUid uid, CultWhetstoneComponent comp, AfterInteractEvent args)
    {
        if (args.Handled || !args.CanReach || args.Target is not { } target ||
            !CanSharpen(args.User, uid, target, out _))
            return;

        args.Handled = _doAfter.TryStartDoAfter(new DoAfterArgs(EntityManager, args.User, comp.SharpenTime,
            new CultSharpenDoAfterEvent(), uid, target: target, used: uid)
        {
            NeedHand = true,
            BreakOnMove = true,
            BreakOnDamage = true
        });
    }

    [SubscribeLocalEvent]
    private void OnSharpen(Entity<CultWhetstoneComponent> ent, ref CultSharpenDoAfterEvent args)
    {
        if (args.Cancelled || args.Handled || args.Target is not { } target ||
            !CanSharpen(args.User, ent, target, out var melee))
            return;

        var total = melee.Damage.GetTotal().Float();
        if (total <= 0)
            return;

        var multiplier = MathF.Min(ent.Comp.MaxMultiplier, 1 + ent.Comp.MaxFlatBonus / total);
        args.Handled = true;
        if (_net.IsClient)
            return;

        EnsureComp<CultSharpenedComponent>(target);
        melee.Damage = melee.Damage * multiplier;
        DirtyField(target, melee, nameof(MeleeWeaponComponent.Damage));
        _popup.PopupEntity(Loc.GetString("cult-whetstone-sharpened"), target, args.User);
        QueueDel(ent);
    }

    private bool CanSharpen(EntityUid user, EntityUid stone, EntityUid target, out MeleeWeaponComponent melee)
    {
        melee = default!;
        if (!_cult.IsCultist(user) || !_hands.IsHolding(user, stone, out _) ||
            !HasComp<ItemComponent>(target) || HasComp<CultSharpenedComponent>(target) ||
            !TryComp<MeleeWeaponComponent>(target, out var weapon))
            return false;
        if ((!weapon.Damage.DamageDict.TryGetValue("Slash", out var slash) || slash <= 0) &&
            (!weapon.Damage.DamageDict.TryGetValue("Piercing", out var pierce) || pierce <= 0))
            return false;
        melee = weapon;
        return true;
    }
}
