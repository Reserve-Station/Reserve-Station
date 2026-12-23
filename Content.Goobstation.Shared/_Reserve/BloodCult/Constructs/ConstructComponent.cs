// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
namespace Content.Goobstation.Shared._Reserve.BloodCult.Constructs;

/// <summary>
/// Marker component for the cult rule to track its constructs.
/// </summary>
[RegisterComponent, NetworkedComponent]
public sealed partial class ConstructComponent : Component;
