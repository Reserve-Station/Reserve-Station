// Based on wwdpublic (White Dream) Blood Cult
using Content.Client.Popups;
using Content.Shared._Reserve.Antags.BloodCult.BloodCultist;
using Content.Shared._Reserve.Antags.BloodCult.Runes;
using Content.Shared._Reserve.Antags.BloodCult.Runes.Components;
using Content.Shared.Interaction;

namespace Content.Client._Reserve.Antags.BloodCult.Runes;

public sealed class BloodCultRuneSystem : SharedBloodCultRuneSystem
{
    [Dependency] private readonly PopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BloodCultRuneComponent, ActivateInWorldEvent>(OnRuneActivate);
    }

    private void OnRuneActivate(Entity<BloodCultRuneComponent> rune, ref ActivateInWorldEvent args)
    {
        if (!HasComp<BloodCultistComponent>(args.User))
            return;

        var cultists = GatherCultists(rune, rune.Comp.RuneActivationRange);
        if (cultists.Count < rune.Comp.RequiredInvokers)
        {
            _popup.PopupClient(Loc.GetString("blood-cult-rune-not-enough-cultists"), rune, args.User);
            return;
        }

        var tryInvokeEv = new InvokeRuneEvent(args.User, cultists);
        RaiseLocalEvent(rune, tryInvokeEv);

        if (!tryInvokeEv.Cancelled)
            args.Handled = true;
    }
}
