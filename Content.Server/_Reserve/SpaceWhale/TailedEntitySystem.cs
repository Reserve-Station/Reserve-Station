using Content.Shared._Reserve.SpaceWhale;
using Content.Shared._Reserve.Viewcone.Components;
using Content.Shared.Movement.Components;

namespace Content.Server._Reserve.SpaceWhale;

public sealed partial class TailedEntitySystem : SharedTailedEntitySystem
{
    [SubscribeLocalEvent]
    private void OnUpdate(Entity<TailedEntityComponent> ent, ref UpdateTailedEntitySegmentCountEvent args)
    {
        var difference = args.Amount - ent.Comp.TailSegments.Count;
        switch (difference)
        {
            case > 0:
                AddSegments(ent, difference);
                break;
            case < 0:
                RemoveSegments(ent, -difference);
                break;
        }
    }

    [SubscribeLocalEvent]
    private void OnSegmentShutdown(Entity<TailedEntitySegmentComponent> ent, ref ComponentShutdown args)
    {
        if (TerminatingOrDeleted(ent.Comp.Head) || !TryComp(ent.Comp.Head, out TailedEntityComponent? comp))
            return;

        var head = ent.Comp.Head.Value;
        var netEnt = GetNetEntity(ent);

        var index = comp.TailSegments.FindIndex(x => x.Segment == netEnt);
        if (index < 0)
            return;

        comp.TailSegments.RemoveAt(index);

        for (var i = 0; i < comp.TailSegments.Count; i++)
        {
            var data = comp.TailSegments[i];
            if (!TryGetEntity(data.Segment, out var segment) || !SegmentQuery.TryComp(segment.Value, out var otherComp))
                continue;

            otherComp.Order = i;
            otherComp.SegmentCount = comp.TailSegments.Count;
            Dirty(segment.Value, otherComp);
        }

        Dirty(head, comp);

        UpdateNoRotateOnMove((head, comp));
        UpdateTailPositions((head, comp, Transform(head)));
    }

    [SubscribeLocalEvent]
    private void OnMapInit(Entity<TailedEntityComponent> ent, ref MapInitEvent args)
    {
        var ev = new GetTailedEntitySegmentCountEvent(ent.Comp.Amount);
        RaiseLocalEvent(ent, ref ev);
        var count = ev.Amount;

        ent.Comp.PreventSegmentCollide = true;
        AddSegments(ent, count);
        UpdateNoRotateOnMove(ent);
    }

    [SubscribeLocalEvent]
    private void OnComponentShutdown(Entity<TailedEntityComponent> ent, ref ComponentShutdown args)
    {
        foreach (var data in ent.Comp.TailSegments)
        {
            if (TryGetEntity(data.Segment, out var segment) && !TerminatingOrDeleted(segment))
                QueueDel(segment);
        }
    }

    private void RemoveSegments(Entity<TailedEntityComponent> ent, int count)
    {
        if (count < 1)
            return;

        var min = Math.Min(count, ent.Comp.TailSegments.Count);
        for (var i = 0; i < min; i++)
        {
            var segment = ent.Comp.TailSegments[^(i + 1)];
            QueueDel(GetEntity(segment.Segment));
        }
    }

    private void UpdateNoRotateOnMove(Entity<TailedEntityComponent> ent)
    {
        if (!ent.Comp.HeadFollowSegmentRotation)
            return;

        if (ent.Comp.TailSegments.Count == 0)
            RemCompDeferred<NoRotateOnMoveComponent>(ent);
        else
            EnsureComp<NoRotateOnMoveComponent>(ent);
    }

    private void AddSegments(Entity<TailedEntityComponent> ent, int count)
    {
        if (count < 1)
            return;

        var xform = Transform(ent);

        var headRot = TransformSystem.GetWorldRotation(xform);
        var coords = GetNetCoordinates(xform.Coordinates);

        var startIndex = ent.Comp.TailSegments.Count;

        for (var i = 0; i < count; i++)
        {
            var segment = Spawn(ent.Comp.Prototype, xform.Coordinates);
            var segmentComp = EnsureComp<TailedEntitySegmentComponent>(segment);
            segmentComp.Coords = coords;
            segmentComp.WorldRotation = headRot;
            segmentComp.Order = startIndex + i;
            segmentComp.Head = ent;
            var viewconeSegment = EnsureComp<ViewconeTailedSegmentComponent>(segment);
            viewconeSegment.Head = ent;
            Dirty(segment, viewconeSegment);
            ent.Comp.TailSegments.Add(new(GetNetEntity(segment), coords));
        }

        var totalCount = ent.Comp.TailSegments.Count;
        foreach (var data in ent.Comp.TailSegments)
        {
            if (!TryGetEntity(data.Segment, out var seg) || !SegmentQuery.TryComp(seg.Value, out var segComp))
                continue;

            segComp.SegmentCount = totalCount;
            Dirty(seg.Value, segComp);
        }

        Dirty(ent);
    }
}
