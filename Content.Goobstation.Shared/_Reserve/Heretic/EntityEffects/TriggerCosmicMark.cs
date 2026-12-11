using Content.Shared._Shitcode.Heretic.Systems;
using Content.Shared._Reserve.Heretic.Systems;
using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.EntityEffects;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Cosmos;
using Content.Shared._Reserve.Heretic.Systems.PathSpecific.Cosmos;
using Content.Goobstation.Shared.Teleportation.Components;
using Content.Goobstation.Shared.Teleportation.Systems;

namespace Content.Goobstation.Shared._Reserve.Heretic.EntityEffects;

public sealed partial class TriggerCosmicMark : EntityEffectBase<TriggerCosmicMark>;

public sealed partial class TriggerCosmicMarkEffectSystem : EntityEffectSystem<HereticCosmicMarkComponent, TriggerCosmicMark>
{
    [Dependency] private SharedStarMarkSystem _starMark = default!;
    [Dependency] private TeleportSystem _teleport = default!;

    protected override void Effect(Entity<HereticCosmicMarkComponent> ent,
        ref EntityEffectEvent<TriggerCosmicMark> args)
    {
        var targetCoords = Transform(ent).Coordinates;
        _starMark.SpawnCosmicField(targetCoords, ent.Comp.PassiveLevel, predicted: false);

        if (ent.Comp.CosmicDiamondUid is not {} dest || TerminatingOrDeleted(dest))
            return;

        PredictedSpawnAtPosition(ent.Comp.CosmicCloud, targetCoords);
        var newCoords = Transform(dest).Coordinates;
        _teleport.Teleport(ent.Owner, newCoords, user: args.User);
        PredictedSpawnAtPosition(ent.Comp.CosmicCloud, newCoords);
        PredictedQueueDel(dest);
        ent.Comp.CosmicDiamondUid = null;
        Dirty(ent);
    }
}
