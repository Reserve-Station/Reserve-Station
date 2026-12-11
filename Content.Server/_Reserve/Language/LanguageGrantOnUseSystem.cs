// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server._EinsteinEngines.Language;
using Content.Shared._EinsteinEngines.Language.Components;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Interaction.Events;
using Content.Shared.Popups;

namespace Content.Server._Reserve.Language;

public sealed partial class LanguageGrantOnUseSystem : EntitySystem
{
    [Dependency] private readonly LanguageSystem _language = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;
    [Dependency] private readonly SharedHandsSystem _hands = default!;

    [SubscribeLocalEvent]
    private void OnUseInHand(Entity<LanguageGrantOnUseComponent> ent, ref UseInHandEvent args)
    {
        if (args.Handled)
            return;

        if (_language.CanSpeak(args.User, ent.Comp.Language) && _language.CanUnderstand(args.User, ent.Comp.Language))
        {
            _popup.PopupEntity(Loc.GetString("language-grant-already-known"), args.User, args.User);
            return;
        }

        _language.AddLanguage(args.User, ent.Comp.Language);
        _popup.PopupEntity(Loc.GetString("language-grant-learned", ("language", Loc.GetString($"language-{ent.Comp.Language}-name"))), args.User, args.User);
        args.Handled = true;

        if (!ent.Comp.SingleUse)
            return;

        var coords = Transform(ent).Coordinates;
        QueueDel(ent);
        var ash = Spawn(ent.Comp.AshProto, coords);
        _hands.TryPickupAnyHand(args.User, ash);
    }
}
