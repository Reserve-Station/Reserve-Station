// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;

namespace Content.Shared._Reserve.Maecenas;

/// <summary>
/// Replaces a ghost's base sprite layer with a personal ghost sprite.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState(true)]
public sealed partial class PersonalGhostComponent : Component
{
    [DataField, AutoNetworkedField]
    public ProtoId<PersonalGhostPrototype> Ghost;

    // Client-side: the base layer as it was before the personal sprite was applied.
    [ViewVariables]
    public SpriteSpecifier.Rsi? OriginalSprite;

    [ViewVariables]
    public Vector2 OriginalScale = Vector2.One;
}

/// <summary>
/// Sent by the client to choose a personal ghost, or the standard ghost if <see cref="Ghost"/> is null.
/// </summary>
[Serializable, NetSerializable]
public sealed class ChangePersonalGhostEvent : EntityEventArgs
{
    public ProtoId<PersonalGhostPrototype>? Ghost;
}
