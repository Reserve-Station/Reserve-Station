// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.GameStates;

namespace Content.Shared._Reserve.PersonalizedItem;

/// <summary>
/// An item that remembers the name of the character who spawned with it, and shows it on examine.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
[Access(typeof(PersonalizedItemSystem))]
public sealed partial class PersonalizedItemComponent : Component
{
    /// <summary>
    /// Name of the owner. Null if nobody has spawned with this item, in which case nothing is shown.
    /// </summary>
    [DataField, AutoNetworkedField]
    public string? OwnerName;

    /// <summary>
    /// Text shown on close examine. Receives the owner's name as $name.
    /// </summary>
    [DataField(required: true)]
    public LocId ExamineText;
}
