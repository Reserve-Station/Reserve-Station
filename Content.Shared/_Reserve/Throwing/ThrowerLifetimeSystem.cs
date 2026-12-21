using Content.Shared._Trauma.Throwing;
using Content.Shared.Throwing;

namespace Content.Shared._Reserve.Throwing;

[RegisterComponent]
public sealed partial class TrackedThrowerComponent : Component;

public sealed class ThrowerLifetimeSystem : EntitySystem
{
    public override void Initialize()
    {
        SubscribeLocalEvent<TrackedThrowerComponent, EntityTerminatingEvent>(OnThrowerTerminating);
    }

    // Thrown items can outlive their thrower.
    private void OnThrowerTerminating(EntityUid thrower, TrackedThrowerComponent component, ref EntityTerminatingEvent args)
    {
        var thrownQuery = AllEntityQuery<ThrownItemComponent>();
        while (thrownQuery.MoveNext(out var uid, out var thrown))
        {
            if (thrown.Thrower != thrower || TerminatingOrDeleted(uid))
                continue;

            thrown.Thrower = null;
            Dirty(uid, thrown);
        }

        var predictedQuery = AllEntityQuery<PredictedThrownItemComponent>();
        while (predictedQuery.MoveNext(out var uid, out var predicted))
        {
            if (predicted.Thrower != thrower || TerminatingOrDeleted(uid))
                continue;

            predicted.Thrower = null;
            Dirty(uid, predicted);
        }
    }
}
