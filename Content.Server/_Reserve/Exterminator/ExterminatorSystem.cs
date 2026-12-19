using Content.Server.Body.Components;
using Content.Shared._Trauma.Throwing;
using Content.Shared._Shitmed.Medical.Surgery.Consciousness.Components;
using Content.Shared.Nutrition.Components;
using Content.Shared.Throwing;

namespace Content.Server._Reserve.Exterminator;

public sealed class ExterminatorSystem : EntitySystem
{
    public override void Initialize()
    {
        SubscribeLocalEvent<ExterminatorFleshComponent, MapInitEvent>(OnFleshInit);
        SubscribeLocalEvent<ExterminatorFleshComponent, EntityTerminatingEvent>(OnFleshTerminating);
        SubscribeLocalEvent<ExterminatorEndoskeletonComponent, EntityTerminatingEvent>(OnEndoskeletonTerminating);
    }

    private void OnFleshInit(EntityUid uid, ExterminatorFleshComponent component, MapInitEvent args)
    {
        RemComp<RespiratorComponent>(uid);
        RemComp<HungerComponent>(uid);
        RemComp<ThirstComponent>(uid);
        RemComp<ConsciousnessComponent>(uid);
    }

    private void OnFleshTerminating(EntityUid uid, ExterminatorFleshComponent component, ref EntityTerminatingEvent args)
    {
        ClearThrowerReferences(uid);
    }

    private void OnEndoskeletonTerminating(EntityUid uid, ExterminatorEndoskeletonComponent component, ref EntityTerminatingEvent args)
    {
        ClearThrowerReferences(uid);
    }

    // Gibs and previously thrown items can outlive their thrower. Clear both networked
    // references before the old body is deleted, without changing the item's trajectory.
    private void ClearThrowerReferences(EntityUid thrower)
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
