// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Client.GameObjects;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.Antag;
using Content.Shared.Ghost;
using Content.Shared.Localizations;
using Content.Shared.StatusIcon;
using Content.Shared.StatusIcon.Components;
using Content.Goobstation.Shared._Reserve.BloodCult;
using Content.Goobstation.Shared._Reserve.BloodCult.Components;
using Content.Goobstation.Shared._Reserve.BloodCult.Constructs;
using Robust.Shared.Player;
using Robust.Shared.Random;
using static Content.Client.CharacterInfo.CharacterInfoSystem;

namespace Content.Client._Reserve.BloodCult;

public sealed partial class ClientBloodCultSystem : BloodCultSystem
{
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private ISharedPlayerManager _player = default!;
    [Dependency] private SpriteSystem _sprite = default!;

    private static readonly ProtoId<FactionIconPrototype> CultistIcon = "BloodCultMember";
    private static readonly ProtoId<FactionIconPrototype> LeaderIcon = "BloodCultLeader";

    [SubscribeLocalEvent]
    private void OnPentagramInit(EntityUid uid, PentagramComponent component, ComponentInit args)
    {
        if (!TryComp<SpriteComponent>(uid, out var sprite) || _sprite.LayerExists((uid, sprite), PentagramKey.Key))
            return;

        var bounds = _sprite.GetLocalBounds((uid, sprite));
        var adj = bounds.Height / 2 + 1.0f / 32 * 10.0f;

        var randomState = _random.Pick(component.States);

        var layer = _sprite.AddLayer((uid, sprite), new SpriteSpecifier.Rsi(component.RsiPath, randomState));

        _sprite.LayerMapSet((uid, sprite), PentagramKey.Key, layer);
        _sprite.LayerSetOffset((uid, sprite), layer, new Vector2(0.0f, adj));
    }

    [SubscribeLocalEvent]
    private void OnPentagramRemoved(Entity<PentagramComponent> ent, ref ComponentRemove args)
    {
        if (TerminatingOrDeleted(ent))
            return;

        _sprite.RemoveLayer(ent.Owner, PentagramKey.Key);
    }

    [SubscribeLocalEvent]
    private void OnGetStatusIcons(Entity<BloodCultMemberComponent> ent, ref GetStatusIconsEvent args)
    {
        if (!TryComp<BloodCultMemberComponent>(_player.LocalEntity, out var viewer) || viewer.Rule != ent.Comp.Rule)
            return;

        var id = HasComp<BloodCultLeaderComponent>(ent)
            ? LeaderIcon
            : CultistIcon;
        if (ProtoMan.Resolve(id, out var icon))
            args.StatusIcons.Add(icon);
    }

    [SubscribeLocalEvent]
    private void OnGetCharacterInfoControls(ref GetCharacterInfoControlsEvent args)
    {
        if (_player.LocalEntity != args.Entity ||
            GetRule(args.Entity) is not { } rule)
            return;

        var areaSystem = EntityManager.System<Content.Goobstation.Shared._Reserve.BloodCult.Gamerule.BloodCultAreaSystem>();
        var areasList = new List<string>();
        foreach (var id in rule.Comp.RitualAreas)
        {
            areasList.Add(areaSystem.GetAreaName(id));
        }

        var areas = ContentLocalizationManager.FormatList(areasList);
        var label = new Label()
        {
            Text = rule.Comp.NarSieSummoned
                ? Loc.GetString("cult-ritual-sites-completed")
                : areasList.Count == 0
                    ? Loc.GetString("cult-ritual-sites-spent")
                    : Loc.GetString("cult-ritual-sites", ("areas", areas))
        };
        args.Controls.Add(label);
    }
}
