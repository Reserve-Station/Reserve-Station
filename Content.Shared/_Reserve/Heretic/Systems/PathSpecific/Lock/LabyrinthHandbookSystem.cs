using Content.Shared._Shitcode.Heretic.Systems;
using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Goobstation.Common.Religion;
using Content.Goobstation.Common.Singularity;
using Content.Shared.Examine;
using Content.Goobstation.Common.Heretic;
using Content.Shared._Reserve.Heretic.Events;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Lock;

namespace Content.Shared._Reserve.Heretic.Systems.PathSpecific.Lock;

public sealed partial class LabyrinthHandbookSystem : EntitySystem
{
    [Dependency] private ExamineSystemShared _examine = default!;
    [Dependency] private SharedHereticSystem _heretic = default!;
    [Dependency] private EntityQuery<LabyrinthWallComponent> _wallQuery = default!;

    [SubscribeLocalEvent]
    private void OnThrow(ref ContainmentFieldThrowEvent args)
    {
        if (!_wallQuery.HasComp(args.Field))
            return;

        if (_heretic.IsHereticOrGhoul(args.Entity))
        {
            args.Cancelled = true;
            return;
        }

        var ev = new BeforeCastTouchSpellEvent(args.Entity, false);
        RaiseLocalEvent(args.Entity, ev, true);
        args.Cancelled = ev.Cancelled;
    }

    [SubscribeLocalEvent]
    private void OnBeforeHolosign(Entity<LabyrinthHandbookComponent> ent, ref BeforeHolosignUsedEvent args)
    {
        args.Handled = true;

        if (!_heretic.IsHereticOrGhoul(args.User) || !_examine.InRangeUnOccluded(args.User, args.ClickLocation))
            args.Cancelled = true;
    }
}
