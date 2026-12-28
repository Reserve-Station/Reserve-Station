// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Server._Reserve.IPC;

/// <summary>
/// A newly assembled chassis awaiting first activation and a controlling mind.
/// </summary>
[RegisterComponent]
public sealed partial class IPCAssembledBodyComponent : Component
{
    [DataField]
    public bool Activated;
}
