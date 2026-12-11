// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Goobstation.Heretic.Components;
using Content.Shared._Goobstation.Wizard;
using Content.Shared._Shitcode.Heretic.Systems;
using Content.Shared._Reserve.Heretic.Systems;
using Content.Shared.Inventory.Events;
using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared._Shitmed.Targeting;
using Content.Shared.Clothing;
using Content.Shared.Clothing.Components;
using Content.Shared.Damage.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Damage;
using Content.Shared.Inventory;
using Content.Shared.Mobs.Systems;
using Content.Shared.Popups;
using Content.Shared.Heretic;
using Content.Shared.Heretic.Components;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Reserve.Heretic.Components;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Shared.Heretic.Systems;

public sealed partial class HereticClothingSystem : EntitySystem // Reserve: Trauma heretic
{
    // Reserve start: Trauma heretic
    [Dependency] private INetManager _net = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedHereticSystem _heretic = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private DamageableSystem _dmg = default!;
    [Dependency] private MobStateSystem _mob = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private EntityQuery<DamageableComponent> _damageQuery = default!;
    [Dependency] private EntityQuery<HereticBodyComponent> _hereticBodyQuery = default!;
    // Reserve end

    public override void Update(float frameTime) // Reserve: Trauma heretic
    {
        base.Update(frameTime); // Reserve: Trauma heretic

        // Reserve start: Trauma heretic
        if (_net.IsClient)
            return;

        var now = _timing.CurTime;

        var query = EntityQueryEnumerator<HereticClothingComponent, ClothingComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var comp, out var clothing, out var xform))
        {
            if (now < comp.NextUpdate)
                continue;

            comp.NextUpdate = now + comp.UpdateDelay;

            if (clothing.InSlotFlag is null or SlotFlags.POCKET || clothing.InSlot is not { } slot)
                continue;

            var parent = xform.ParentUid;

            if (_hereticBodyQuery.HasComp(parent) || _heretic.IsHereticOrGhoul(parent))
                continue;

            if (!_mob.IsAlive(parent) || !_damageQuery.TryComp(parent, out var dmg))
            {
                _inventory.TryUnequip(parent, slot, silent: true, force: true, predicted: false, clothing: clothing);
                continue;
            }

            _dmg.ChangeDamage((parent, dmg), comp.DamageOverTime, ignoreResistances: true, interruptsDoAfters: false, targetPart: TargetBodyPart.Vital);

            if (_random.Prob(comp.DamagePopupProb))
                Popup("heretic-clothing-component-wear", uid, parent);
        }
        // Reserve end
    }

    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void OnEquip(Entity<HereticClothingComponent> ent, ref ClothingGotEquippedEvent args)
    // Reserve end
    {
        if (_heretic.IsHereticOrGhoul(args.Wearer)) // Reserve: Trauma heretic
            return;

        // Reserve start: Trauma heretic
        ent.Comp.NextUpdate = _timing.CurTime + ent.Comp.UpdateDelay;
        Popup("heretic-clothing-component-equip", ent, args.Wearer);
        // Reserve end
    }

    private void Popup(LocId message, EntityUid clothing, EntityUid user) // Reserve: Trauma heretic
    {
        _popup.PopupEntity(Loc.GetString(message, ("item", clothing)), user, user, PopupType.MediumCaution); // Reserve: Trauma heretic
    }
}
