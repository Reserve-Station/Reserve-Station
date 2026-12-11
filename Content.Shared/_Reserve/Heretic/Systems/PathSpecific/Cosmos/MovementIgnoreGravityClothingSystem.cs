using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.Clothing;
using Content.Shared.Gravity;
using Content.Shared.Inventory;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Cosmos;

namespace Content.Shared._Reserve.Heretic.Systems.PathSpecific.Cosmos;

public sealed partial class MovementIgnoreGravityClothingSystem : EntitySystem
{
    [Dependency] private SharedGravitySystem _gravity = default!;

    public override void Initialize()
    {
        base.Initialize();

        Subs.SubscribeWithRelay<MovementIgnoreGravityClothingComponent, IsWeightlessEvent>(OnIsWeightless,
            held: false,
            baseEvent: false);

        SubscribeLocalEvent<MovementIgnoreGravityClothingComponent, ClothingGotEquippedEvent>(OnEquip);
        SubscribeLocalEvent<MovementIgnoreGravityClothingComponent, ClothingGotUnequippedEvent>(OnUnequip);
    }

    private void OnUnequip(Entity<MovementIgnoreGravityClothingComponent> ent, ref ClothingGotUnequippedEvent args)
    {
        _gravity.RefreshWeightless(args.Wearer, true);
    }

    private void OnEquip(Entity<MovementIgnoreGravityClothingComponent> ent, ref ClothingGotEquippedEvent args)
    {
        EnsureComp<GravityAffectedComponent>(args.Wearer);
        _gravity.RefreshWeightless(args.Wearer, ent.Comp.Weightless);
    }

    private void OnIsWeightless(Entity<MovementIgnoreGravityClothingComponent> ent, ref IsWeightlessEvent args)
    {
        args.IsWeightless = ent.Comp.Weightless;
        args.Handled = true;
    }
}
