using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.StatusEffectNew;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Reserve.Heretic.Components.StatusEffects;
using Content.Shared.Heretic;
using Content.Shared.Heretic.Prototypes;
using Content.Goobstation.Shared.Teleportation.Components;
using Content.Goobstation.Shared.Teleportation.Systems;

namespace Content.Goobstation.Shared._Reserve.Heretic.Crucible.Systems;

public sealed partial class CrucibleSoulStatusEffectSystem : EntitySystem
{
    [Dependency] private StatusEffectsSystem _status = default!;
    [Dependency] private TeleportSystem _teleport = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CrucibleSoulStatusEffectComponent, StatusEffectAppliedEvent>(OnApply);
        SubscribeLocalEvent<CrucibleSoulStatusEffectComponent, StatusEffectRemovedEvent>(OnRemove);

        SubscribeLocalEvent<CrucibleSoulRecallEvent>(OnRecall);
    }

    private void OnRecall(CrucibleSoulRecallEvent ev)
    {
        _status.TryRemoveStatusEffect(ev.User, ev.EffectProto);
    }

    private void OnRemove(Entity<CrucibleSoulStatusEffectComponent> ent, ref StatusEffectRemovedEvent args)
    {
        if (ent.Comp.Coords is not { } coords ||
            !coords.IsValid(EntityManager) ||
            TerminatingOrDeleted(args.Target))
            return;

        _teleport.Teleport(args.Target, coords);
    }

    private void OnApply(Entity<CrucibleSoulStatusEffectComponent> ent, ref StatusEffectAppliedEvent args)
    {
        ent.Comp.Coords = Transform(args.Target).Coordinates;
        Dirty(ent);
    }
}
