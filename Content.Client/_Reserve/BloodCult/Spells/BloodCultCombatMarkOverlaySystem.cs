// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Client._Shitcode.Heretic.SpriteOverlay;
using Content.Goobstation.Shared._Reserve.BloodCult.Spells;

namespace Content.Client._Reserve.BloodCult.Spells;

public sealed class BloodCultCombatMarkOverlaySystem : SpriteOverlaySystem<BloodCultCombatMarkComponent>;
