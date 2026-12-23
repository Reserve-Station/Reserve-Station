// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
namespace Content.Server._Reserve.BloodCult.Objectives;

/// <summary>
/// Blood cult objective condition that succeeds when the cult summons Nar'Sie.
/// </summary>
[RegisterComponent]
public sealed partial class NarSieObjectiveComponent : Component;
