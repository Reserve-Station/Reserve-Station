using System.Numerics;
using System.Linq;
using Content.Goobstation.Common.Weapons;
using Content.Shared.Interaction;
using Content.Shared.Interaction.Events;
using Content.Shared.Weapons.Melee;
using Robust.Shared.Physics.Events;
using Robust.Shared.Map;
using Robust.Shared.Network;
using Robust.Shared.Timing;

namespace Content.Shared._Reserve.SpaceWhale;

public abstract partial class SharedTailedEntitySystem : EntitySystem
{
    [Dependency] protected SharedTransformSystem TransformSystem = default!;

    [Dependency] protected EntityQuery<TailedEntitySegmentComponent> SegmentQuery = default!;

    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private SharedInteractionSystem _interaction = default!;
    [Dependency] private EntityLookupSystem _look = default!;

    private readonly HashSet<Entity<TailedEntitySegmentComponent>> _lookSegments = new();

    public override void Initialize()
    {
        base.Initialize();

        UpdatesOutsidePrediction = true;
    }

    [SubscribeLocalEvent]
    private void OnForceContract(Entity<TailedEntityComponent> ent, ref TailedEntityForceContractEvent args)
    {
        args.Handled = true;
        ent.Comp.PreventSegmentCollide = true;

        var coords = Transform(ent).Coordinates;
        var pos = GetNetCoordinates(coords);

        foreach (var data in ent.Comp.TailSegments)
        {
            if (!TryGetEntity(data.Segment, out var segment) || !SegmentQuery.TryComp(segment.Value, out var comp))
                continue;

            comp.Coords = pos;
            TransformSystem.SetCoordinates(segment.Value, coords);
            TransformSystem.AttachToGridOrMap(segment.Value);
            if (_net.IsServer)
                Dirty(segment.Value, comp);

            data.Coords = pos;
        }

        if (_net.IsServer)
            Dirty(ent);
    }

    [SubscribeLocalEvent]
    private void OnPreventCollide(Entity<TailedEntityComponent> ent, ref PreventCollideEvent args)
    {
        var other = args.OtherEntity;

        var index = ent.Comp.TailSegments.FindIndex(x => TryGetEntity(x.Segment, out var e) && e == other);

        if (index < 0)
            return;

        if (ent.Comp.PreventSegmentCollide ||
            ent.Comp.PreventFirstSegmentsCollideAmount > 0 && index < ent.Comp.PreventFirstSegmentsCollideAmount)
            args.Cancelled = true;
    }

    [SubscribeLocalEvent]
    private void OnAttackAttempt(Entity<TailedEntityComponent> ent, ref AttackAttemptEvent args)
    {
        if (args.Target is { } target &&
            ent.Comp.TailSegments.Any(x => TryGetEntity(x.Segment, out var e) && e == target))
            args.Cancel();
    }

    [SubscribeLocalEvent]
    private void OnGetRange(Entity<TailedEntityComponent> ent, ref GetLightAttackRangeEvent args)
    {
        if (!ent.Comp.MeleeAttackWithSegments || !TryComp(ent, out MeleeWeaponComponent? melee))
            return;

        args.Cancel = true;
        args.Range = ent.Comp.TailSegments.Count + melee.Range;
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        if (_timing.ApplyingState)
            return;

        var query = EntityQueryEnumerator<TailedEntitySegmentComponent>();
        while (query.MoveNext(out var uid, out var segment))
        {
            ResetSegmentPosition((uid, segment));
        }
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_timing.ApplyingState)
            return;

        var query = EntityQueryEnumerator<TailedEntityComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var comp, out var xform))
        {
            if (comp.TailSegments.Count == 0)
                continue;

            UpdateTailPositions((uid, comp, xform));
            UpdateCollision((uid, comp, xform));
        }
    }

    private void UpdateCollision(Entity<TailedEntityComponent, TransformComponent> ent)
    {
        if (!ent.Comp1.ShouldCollideWithSegments || !ent.Comp1.PreventSegmentCollide)
            return;

        _lookSegments.Clear();
        _look.GetEntitiesInRange(ent.Comp2.Coordinates, ent.Comp1.HeadRadius, _lookSegments, LookupFlags.Dynamic);
        if (ent.Comp1.TailSegments.Any(x =>
                TryGetEntity(x.Segment, out var e) && _lookSegments.Any(y => e == y.Owner)))
            return;

        ent.Comp1.PreventSegmentCollide = false;
        if (_net.IsServer)
            Dirty(ent, ent.Comp1);
    }

    protected void UpdateTailPositions(Entity<TailedEntityComponent, TransformComponent> ent)
    {
        if (_timing.ApplyingState)
            return;

        var (uid, comp, xform) = ent;

        var headPos = xform.Coordinates.Offset(comp.TailOffset);
        if (!headPos.IsValid(EntityManager))
            return;

        var lastPos = GetCoordinates(ent.Comp1.LastPos);

        if (headPos == lastPos)
            return;

        ent.Comp1.LastPos = GetNetCoordinates(headPos);

        Angle? headRot = null;
        for (var i = 0; i < comp.TailSegments.Count; i++)
        {
            var data = comp.TailSegments[i];

            var segPos = GetCoordinates(data.Coords);
            var nextPos = i <= 0 ? headPos : GetCoordinates(comp.TailSegments[i - 1].Coords) ?? headPos;
            if (!nextPos.IsValid(EntityManager))
                nextPos = headPos;

            // Compute the desired position: keep `Spacing` units behind the next entity along the line
            // from the segment to the next entity. If the segment is exactly on top of the target, fall back
            // to using the target's forward vector.
            var toTarget = segPos is { } pos &&
                           pos.IsValid(EntityManager) &&
                           Transform(pos.EntityId).MapID == Transform(nextPos.EntityId).MapID
                ? nextPos.Position - TransformSystem.WithEntityId(pos, nextPos.EntityId).Position
                : Vector2.Zero;
            var distance = toTarget.Length();

            var nextRot = Angle.FromWorldVec(toTarget);
            headRot ??= nextRot;

            EntityCoordinates desiredPos;
            if (distance > 0.0001f)
            {
                var dir = toTarget / distance;
                desiredPos = nextPos.Offset(-dir * comp.Spacing);
            }
            else
            {
                desiredPos = nextPos.Offset(-nextRot.ToWorldVec() * comp.Spacing);
            }

            var netDesired = GetNetCoordinates(desiredPos);

            comp.TailSegments[i].Coords = netDesired;

            if (!TryGetEntity(data.Segment, out var segment) ||
                !SegmentQuery.TryComp(segment.Value, out var segmentComp))
                continue;

            segmentComp.Coords = netDesired;
            segmentComp.WorldRotation = nextRot;

            if (_net.IsServer)
                Dirty(segment.Value, segmentComp);

            ResetSegmentPosition((segment.Value, segmentComp));
        }

        if (comp.HeadFollowSegmentRotation && headRot is { } rot)
            TransformSystem.SetWorldRotation(uid, rot);

        if (_net.IsServer)
            Dirty(uid, comp);
    }

    protected void ResetSegmentPosition(Entity<TailedEntitySegmentComponent> segment)
    {
        if (!Exists(segment) || TerminatingOrDeleted(segment))
            return;

        TransformSystem.SetWorldRotation(segment, segment.Comp.WorldRotation);
        if (segment.Comp.Coords is not { } netCoords)
            return;

        var coords = GetCoordinates(netCoords);
        if (!coords.IsValid(EntityManager))
            return;

        TransformSystem.SetCoordinates(segment, coords);
        TransformSystem.AttachToGridOrMap(segment);
    }
}
