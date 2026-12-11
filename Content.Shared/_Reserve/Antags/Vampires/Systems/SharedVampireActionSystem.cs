using Content.Shared._Reserve.Antags.Vampires.Components;
using Content.Shared._Reserve.Antags.Vampires.Components.Classes;
using Content.Shared.Actions.Events;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Popups;
using Content.Shared.RetractableItemAction;

namespace Content.Shared._Reserve.Antags.Vampires.Systems;

public sealed class SharedVampireActionSystem : EntitySystem
{
    [Dependency] private readonly SharedHandsSystem _hands = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<VampireActionComponent, ActionAttemptEvent>(OnActionAttempt);
    }

    private void OnActionAttempt(Entity<VampireActionComponent> ent, ref ActionAttemptEvent args)
    {
        if (args.Cancelled)
            return;

        if (!TryComp<VampireComponent>(args.User, out var vamp))
            return;

        if (ent.Comp.BlockedByHoly && !vamp.FullPower)
        {
            if (vamp.Nullification >= vamp.NullificationBlockThreshold || vamp.InHolyPlace)
            {
                _popup.PopupClient(Loc.GetString("vampire-abilities-blocked-by-holy"), args.User, args.User, PopupType.MediumCaution);
                args.Cancelled = true;
                return;
            }
        }

        if (vamp.TotalBlood < ent.Comp.BloodToUnlock)
        {
            args.Cancelled = true;
            return;
        }

        if (ent.Comp.BloodCost <= 0)
            return;

        if (ent.Comp.AllowWhenAnchorPlaced
            && TryComp<UmbraeComponent>(args.User, out var umbrae)
            && umbrae.SpawnedShadowAnchorBeacon != null)
            return;

        if (TryComp<RetractableItemActionComponent>(ent, out var retract)
            && retract.ActionItemUid is { } item
            && _hands.IsHolding(args.User, item))
            return;

        if (vamp.DrunkBlood < ent.Comp.BloodCost)
        {
            _popup.PopupClient(Loc.GetString("vampire-not-enough-blood"), args.User, args.User);
            args.Cancelled = true;
        }
    }
}
