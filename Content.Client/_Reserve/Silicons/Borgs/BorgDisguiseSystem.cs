// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Silicons.Borgs;
using Content.Shared._Reserve.Silicons.Borgs;
using Content.Shared._Reserve.Silicons.Borgs.Components;
using Content.Shared.Silicons.Borgs.Components;
using Robust.Client.GameObjects;

namespace Content.Client._Reserve.Silicons.Borgs;

public sealed partial class BorgDisguiseSystem : SharedBorgDisguiseSystem
{
    [Dependency] private AppearanceSystem _appearance = default!;
    [Dependency] private BorgSystem _borg = default!;
    [Dependency] private SpriteSystem _borgSprite = default!;

    private CompName _chassisName;
    private CompName _lightName;

    public override void Initialize()
    {
        base.Initialize();

        _chassisName = Factory.CompName<BorgChassisComponent>();
        _lightName = Factory.CompName<PointLightComponent>();
    }

    [SubscribeLocalEvent]
    private void OnStateUpdate(Entity<BorgDisguiseComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        if (!TryComp<SpriteComponent>(ent.Owner, out var sprite))
            return;
        UpdateAppearance(ent, sprite);
    }

    /// <summary>
    /// Handles updates to the appearance of the entity.
    /// </summary>
    [SubscribeLocalEvent]
    private void OnBorgAppearanceChanged(Entity<BorgDisguiseComponent> ent, ref AppearanceChangeEvent args)
    {
        if (args.Sprite == null)
            return;
        UpdateAppearance(ent, args.Sprite);
    }

    /// <summary>
    /// Updates the appearance data of the entity.
    /// </summary>
    private void UpdateAppearance(Entity<BorgDisguiseComponent> ent, SpriteComponent sprite)
    {
        if (!TryComp<AppearanceComponent>(ent.Owner, out var appearance))
            return;

        _appearance.SetData(ent.Owner, BorgDisguiseVisuals.IsDisguised, ent.Comp.Disguised, appearance);

        // Update mind states and immediately sync the light layer RSI state
        if (TryPrototype(ent.Owner, out var entityPrototype))
        {
            if (TryComp<BorgChassisComponent>(ent.Owner, out var borgChassis)
                && entityPrototype.TryComp(_chassisName, out BorgChassisComponent? borgPrototype))
            {
                var hasMindState = ent.Comp.Disguised ? ent.Comp.HasMindState : borgPrototype.HasMindState;
                var noMindState = ent.Comp.Disguised ? ent.Comp.NoMindState : borgPrototype.NoMindState;
                _borg.SetMindStates((ent.Owner, borgChassis), hasMindState, noMindState);

                if (!_appearance.TryGetData<bool>(ent.Owner, BorgVisuals.HasPlayer, out var hasPlayer, appearance))
                    hasPlayer = false;

                _borgSprite.LayerSetRsiState((ent.Owner, sprite),
                    BorgVisualLayers.Light,
                    hasPlayer ? hasMindState : noMindState);
            }

            if (entityPrototype.TryComp(_lightName, out PointLightComponent? lightPrototype))
            {
                _light.SetColor(ent.Owner,
                    ent.Comp.Disguised
                        ? ent.Comp.DisguisedLightColor
                        : lightPrototype.Color);
            }
        }

        _borgSprite.LayerSetRsiState((ent.Owner, sprite), "light",
            ent.Comp.Disguised ? ent.Comp.DisguisedLight : ent.Comp.RealLight);

        UpdateSharedAppearance(ent);
    }
}
