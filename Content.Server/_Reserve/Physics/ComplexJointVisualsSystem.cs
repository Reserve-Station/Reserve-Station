using System.Linq;
using Content.Shared._Reserve.Physics;
using Robust.Server.GameObjects;
using Robust.Shared.Physics;

using Content.Goobstation.Common.Physics;

namespace Content.Server._Reserve.Physics;

public sealed partial class ComplexJointVisualsSystem : SharedComplexJointVisualsSystem
{
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private PhysicsSystem _physics = default!;

    private static readonly TimeSpan UpdateInterval = TimeSpan.FromMilliseconds(200);
    private TimeSpan _nextUpdate;

    private readonly Dictionary<string, HashSet<EntityUid>> _updatedIds = new();

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = Timing.CurTime;

        if (now < _nextUpdate)
            return;

        _nextUpdate = now + UpdateInterval;

        var query = EntityQueryEnumerator<ComplexJointVisualsComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            _updatedIds.Clear();
            var removed = false;

            foreach (var (netEnt, data) in comp.Data.ToList())
            {
                var expired = data.Duration is { } duration && data.CreationTime is { } creationTime && duration < now - creationTime;
                if (expired || !TryGetEntity(netEnt, out var target) || TerminatingOrDeleted(target.Value) ||
                    data.MaxRange is { } maxRange && !_transform.InRange(target.Value, uid, maxRange))
                {
                    comp.Data.Remove(netEnt);
                    removed = true;
                    continue;
                }

                if (_updatedIds.TryGetValue(data.Id, out var set))
                    set.Add(target.Value);
                else
                    _updatedIds[data.Id] = [target.Value];

                BeamCollision(uid, target.Value, data);
            }

            var ev = new ComplexJointUpdateEvent(uid, _updatedIds);
            RaiseLocalEvent(uid, ref ev);

            if (comp.Data.Count == 0)
                RemCompDeferred(uid, comp);
            else if (removed)
                Dirty(uid, comp);
        }
    }

    public List<RayCastResults>? BeamCollision(EntityUid origin, EntityUid target, ComplexJointVisualsData data, bool raiseEvents = true)
    {
        if (!data.ShouldCollide)
            return null;

        var (originalOrigin, originalTarget) = (origin, target);

        if (data.ReverseBeam)
            (origin, target) = (target, origin);

        var originPos = _transform.GetMapCoordinates(origin);
        var targetPos = _transform.GetMapCoordinates(target);
        if (originPos.MapId != targetPos.MapId)
            return null;

        var dir = targetPos.Position - originPos.Position;
        var dist = dir.Length();
        if (dist <= 0.0001f)
            return null;

        var ray = new CollisionRay(originPos.Position, dir / dist, (int) data.CollisionMask);
        if (data.MaxRange is { } maxRange)
            dist = Math.Min(dist, maxRange);

        var parent = Transform(origin).ParentUid;
        var result = _physics.IntersectRay(originPos.MapId, ray, dist, origin, data.ReturnOnFirstHit)
            .Where(hit => (!data.CollisionIgnoreTarget || hit.HitEntity != target) &&
                          (!data.CollisionIgnoreParent || hit.HitEntity != parent))
            .ToList();

        if (result.Count == 0 || !raiseEvents)
            return result;

        foreach (var hit in result)
        {
            var ev = new ComplexJointCollisionEvent(originalOrigin, hit, originalTarget, data);
            RaiseLocalEvent(originalOrigin, ref ev);
            if (ev.BlockNextCollisions)
                break;
        }

        return result;
    }
}
