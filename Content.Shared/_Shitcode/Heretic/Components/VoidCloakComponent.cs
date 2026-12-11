// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;
using Robust.Shared.Serialization;

namespace Content.Shared._Goobstation.Heretic.Components;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState] // Reserve: network Transparent
public sealed partial class VoidCloakComponent : Component
{
    [ViewVariables(VVAccess.ReadWrite), AutoNetworkedField] // Reserve: network Transparent
    public bool Transparent;
}

[Serializable, NetSerializable]
public enum VoidCloakVisuals : byte
{
    Transparent,
}
