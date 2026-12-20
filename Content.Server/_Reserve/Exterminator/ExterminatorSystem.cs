using Content.Server.Body.Components;
using Content.Shared._Shitmed.Medical.Surgery.Consciousness.Components;
using Content.Shared.Nutrition.Components;

namespace Content.Server._Reserve.Exterminator;

public sealed class ExterminatorSystem : EntitySystem
{
    public override void Initialize()
    {
        SubscribeLocalEvent<ExterminatorFleshComponent, MapInitEvent>(OnFleshInit);
    }

    private void OnFleshInit(EntityUid uid, ExterminatorFleshComponent component, MapInitEvent args)
    {
        RemComp<RespiratorComponent>(uid);
        RemComp<HungerComponent>(uid);
        RemComp<ThirstComponent>(uid);
        RemComp<ConsciousnessComponent>(uid);
    }
}
