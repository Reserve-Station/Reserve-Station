// Based on wwdpublic (White Dream) Blood Cult
using Content.Server.Popups;
using Content.Shared._Reserve.Antags.BloodCult.BloodCultist;
using Content.Shared._Reserve.Antags.BloodCult.CultBarrier;
using Content.Shared._Reserve.Antags.BloodCult.Repulse;
using Content.Shared._Reserve.Antags.BloodCult.Runes.Components;
using Content.Shared.Doors;
using Content.Shared.Interaction;

namespace Content.Server._Reserve.Antags.BloodCult.CultBarrier;

public sealed class BloodCultBarrierSystem : EntitySystem
{
    [Dependency] private readonly PopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BloodCultBarrierComponent, InteractUsingEvent>(OnInteract);
        SubscribeLocalEvent<BloodCultRepulseComponent, BeforeDoorOpenedEvent>(OnBeforeDoorOpened);
    }

    private void OnBeforeDoorOpened(Entity<BloodCultRepulseComponent> ent, ref BeforeDoorOpenedEvent args)
    {
        if (args.User is { } user && !HasComp<BloodCultistComponent>(user))
            args.Cancel();
    }

    private void OnInteract(Entity<BloodCultBarrierComponent> ent, ref InteractUsingEvent args)
    {
        if (!HasComp<RuneDrawerComponent>(args.Used) || !HasComp<BloodCultistComponent>(args.User))
            return;

        _popup.PopupEntity(Loc.GetString("blood-cult-barrier-destroyed"), args.User, args.User);
        QueueDel(args.Target);
        args.Handled = true;
    }
}
