// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;

namespace Content.Goobstation.Shared._Reserve.Repulse;

/// <summary>
/// Repulses whatever collides with this entity.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class RepulseOnCollideComponent : Component;
