// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;

namespace Content.Goobstation.Shared._Reserve.Actions;

/// <summary>
/// Action component that removes itself after being performed.
/// If the action has limited charges it will only remove it if empty.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class SelfRemovingActionComponent : Component;
