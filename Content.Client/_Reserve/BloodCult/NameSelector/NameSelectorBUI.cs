// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Client.UserInterface;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Goobstation.Shared._Reserve.BloodCult.UI;

namespace Content.Client._Reserve.BloodCult.NameSelector;

public sealed class NameSelectorBUI : BoundUserInterface
{
    public NameSelectorBUI(EntityUid owner, Enum key) : base(owner, key)
    {
        var window = this.CreateWindow<NameSelectorWindow>();
        window.OnSelected += name =>
        {
            SendPredictedMessage(new NameSelectedMessage(name));
            Close();
        };
    }
}
