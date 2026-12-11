// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Reserve.Silicons.Borgs;
using Content.Shared._Reserve.Silicons.Borgs.Components;
using Content.Shared.Item.ItemToggle.Components;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Content.Shared.PowerCell;
using Content.Shared.Silicons.Borgs.Components;
using Robust.Server.GameObjects;

namespace Content.Server._Reserve.Silicons.Borgs;

public sealed partial class BorgDisguiseSystem : SharedBorgDisguiseSystem
{
    [Dependency] private readonly MobStateSystem _mobState = default!;
    [Dependency] private readonly PowerCellSystem _powerCell = default!;

    private CompName _lightName;

    public override void Initialize()
    {
        base.Initialize();

        _lightName = Factory.CompName<PointLightComponent>();
    }

    /// <summary>
    /// Toggles the disguise.
    /// </summary>
    [SubscribeLocalEvent]
    private void OnDisguiseToggle(Entity<BorgDisguiseComponent> ent, ref BorgDisguiseToggleActionEvent args)
    {
        if (args.Handled)
            return;

        if (!_mobState.IsAlive(ent.Owner) ||
            !_powerCell.HasDrawCharge(ent.Owner) ||
            (TryComp<BorgChassisComponent>(ent.Owner, out var chassis) && !chassis.Active))
            return;

        ent.Comp.Disguised = !ent.Comp.Disguised;
        Dirty(ent);
        args.Handled = true;
        UpdateAppearance(ent);
    }

    /// <summary>
    /// Disables the disguise.
    /// </summary>
    private void DisableDisguise(Entity<BorgDisguiseComponent> ent)
    {
        if (!ent.Comp.Disguised)
            return;

        ent.Comp.Disguised = false;
        Dirty(ent);
        UpdateAppearance(ent);
    }

    /// <summary>
    /// Disables the disguise if the borg loses power.
    /// </summary>
    [SubscribeLocalEvent]
    private void OnPowerCellEmpty(Entity<BorgDisguiseComponent> ent, ref PowerCellSlotEmptyEvent args)
    {
        DisableDisguise(ent);
    }

    /// <summary>
    /// Disables the disguise if the borg is no longer powered.
    /// </summary>
    [SubscribeLocalEvent]
    private void OnToggled(Entity<BorgDisguiseComponent> ent, ref ItemToggledEvent args)
    {
        if (!args.Activated)
            DisableDisguise(ent);
    }

    /// <summary>
    /// Disables the disguise if the borg is no longer alive.
    /// </summary>
    [SubscribeLocalEvent]
    private void OnMobStateChanged(Entity<BorgDisguiseComponent> ent, ref MobStateChangedEvent args)
    {
        if (args.NewMobState != MobState.Alive)
            DisableDisguise(ent);
    }

    /// <summary>
    /// Updates the appearance data of the entity.
    /// </summary>
    private void UpdateAppearance(Entity<BorgDisguiseComponent> ent)
    {
        if (TryPrototype(ent.Owner, out var entityPrototype)
            && entityPrototype.TryComp(_lightName, out PointLightComponent? lightPrototype))
        {
            _light.SetColor(ent.Owner,
                ent.Comp.Disguised
                    ? ent.Comp.DisguisedLightColor
                    : lightPrototype.Color);
        }

        UpdateSharedAppearance(ent);
    }
}
