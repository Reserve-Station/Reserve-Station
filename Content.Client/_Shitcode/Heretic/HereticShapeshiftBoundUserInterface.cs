// SPDX-FileCopyrightText: 2024 BombasterDS <115770678+BombasterDS@users.noreply.github.com>
// SPDX-FileCopyrightText: 2025 Aiden <28298836+Aidenkrz@users.noreply.github.com>
// SPDX-FileCopyrightText: 2025 Aviu00 <93730715+Aviu00@users.noreply.github.com>
// SPDX-FileCopyrightText: 2025 NazrinNya <137837419+NazrinNya@users.noreply.github.com>
// SPDX-FileCopyrightText: 2025 ReserveBot <211949879+ReserveBot@users.noreply.github.com>
// SPDX-FileCopyrightText: 2025 SX-7 <sn1.test.preria.2002@gmail.com>
// SPDX-FileCopyrightText: 2025 gus <august.eymann@gmail.com>
// SPDX-FileCopyrightText: 2025 nazrin <tikufaev@outlook.com>
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.UserInterface.Controls;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared.Polymorph;
using JetBrains.Annotations;
using Robust.Client.Player;
using Robust.Client.UserInterface;
using Robust.Shared.Prototypes;

namespace Content.Client._Shitcode.Heretic;

// Reserve start: use SimpleRadialMenu
[UsedImplicitly]
public sealed partial class HereticShapeshiftBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    [Dependency] private readonly IPrototypeManager _proto = default!;
    [Dependency] private readonly IPlayerManager _player = default!;

    private SimpleRadialMenu? _menu;

    protected override void Open()
    {
        base.Open();

        if (_player.LocalEntity is not { } player)
            return;

        if (!EntMan.TryGetComponent(Owner, out ShapeshiftActionComponent? shapeshift))
            return;

        _menu = this.CreateWindow<SimpleRadialMenu>();
        _menu.Track(player);
        var buttonModels = ConvertToButtons(shapeshift.Polymorphs);
        _menu.SetButtons(buttonModels);

        _menu.Open();
    }

    private IEnumerable<RadialMenuActionOption<ProtoId<PolymorphPrototype>>> ConvertToButtons(
        IReadOnlyList<ProtoId<PolymorphPrototype>> protos)
    {
        var models = new RadialMenuActionOption<ProtoId<PolymorphPrototype>>[protos.Count];
        for (var i = 0; i < protos.Count; i++)
        {
            var protoId = protos[i];
            var proto = _proto.Index(protoId);

            if (proto.Configuration.Entity is not { } entity)
                throw new ArgumentException($"Expected {proto.ID} configuration Entity to not be null");

            models[i] = new RadialMenuActionOption<ProtoId<PolymorphPrototype>>(HandleRadialMenuClick, protoId)
            {
                IconSpecifier = new RadialMenuEntityPrototypeIconSpecifier(entity),
                ToolTip = _proto.Index(entity).Name,
            };
        }

        return models;
    }

    private void HandleRadialMenuClick(ProtoId<PolymorphPrototype> protoId)
    {
        SendMessage(new HereticShapeshiftMessage(protoId));
    }
}
// Reserve end
