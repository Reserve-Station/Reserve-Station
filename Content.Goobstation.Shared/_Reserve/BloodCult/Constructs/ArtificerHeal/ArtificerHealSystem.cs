// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.Damage.Systems;
using Content.Shared.Popups;
using Content.Shared.Weapons.Melee;
using Content.Shared.Weapons.Melee.Events;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Constructs.ArtificerHeal;

/// <summary>
/// Heals constructs when they are attacked by artificer.
/// </summary>
public sealed partial class ArtificerHealSystem : EntitySystem
{
    [Dependency] private INetManager _net = default!;
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private SharedPopupSystem _popup = default!;

    [SubscribeLocalEvent]
    private void OnBeforeHarmfulAction(EntityUid uid, ConstructComponent component, BeforeHarmfulActionEvent args)
    {
        Entity<ConstructComponent> ent = (uid, component);
        if (args.Cancelled || args.Type != HarmfulActionType.Harm)
            return;

        if (!TryComp<ArtificerHealComponent>(args.User, out var artificer))
            return;

        if (_damageable.TryChangeDamage(ent.Owner, artificer.Damage, true, false))
            if (_net.IsServer)
                _popup.PopupEntity(Loc.GetString("cult-construct-healed"), ent.Owner, args.User);

        args.Cancel();
    }
}
