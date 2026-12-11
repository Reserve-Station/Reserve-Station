// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Access;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Reserve.Silicons.Borgs.Components;

/// <summary>
/// Enables a borg to disguise as another borg. This holds data about the disguise needed.
/// </summary>
[RegisterComponent, NetworkedComponent, Access(typeof(SharedBorgDisguiseSystem)), AutoGenerateComponentState(true)]
public sealed partial class BorgDisguiseComponent : Component
{
    /// <summary>
    /// The real AccessListsOriginal, stashed here while disguised
    /// so it can be restored when the disguise is toggled off. Display-only. Does not
    /// affect actual access checks.
    /// </summary>
    [DataField]
    public List<HashSet<ProtoId<AccessLevelPrototype>>>? RealAccessListsOriginal;

    /// <summary>
    /// The entity needed to actually disguise. This will be granted (and removed) upon the entity's creation.
    /// </summary>
    [DataField(required: true)]
    public EntProtoId Action;

    [DataField, AutoNetworkedField]
    public EntityUid? ActionEntity;

    /// <summary>
    /// The prototype to pull the disguise name and description from.
    /// </summary>
    [DataField(required: true), AutoNetworkedField]
    public EntProtoId DisguisedPrototype;

    /// <summary>
    /// Whether the disguise is currently active.
    /// </summary>
    [DataField, AutoNetworkedField]
    public bool Disguised;

    #region Visuals

    /// <summary>
    /// The sprite state to use when the borg has a mind.
    /// </summary>
    [DataField(required: true), AutoNetworkedField]
    public string HasMindState = string.Empty;

    /// <summary>
    /// The sprite state to use when the borg has no mind.
    /// </summary>
    [DataField(required: true), AutoNetworkedField]
    public string NoMindState = string.Empty;

    /// <summary>
    /// The sprite state to use for the borg's flashlight when disguised.
    /// </summary>
    [DataField(required: true), AutoNetworkedField]
    public string DisguisedLight = string.Empty;

    /// <summary>
    /// The sprite state to use for the borg's flashlight when undisguised.
    /// </summary>
    [DataField(required: true), AutoNetworkedField]
    public string RealLight = string.Empty;

    /// <summary>
    /// The color of the light when the borg is disguised.
    /// </summary>
    [DataField]
    public Color DisguisedLightColor = Color.White;

    #endregion
}

[Serializable, NetSerializable]
public enum BorgDisguiseVisuals : byte
{
    /// <summary>
    /// Whether the borg has a disguise activated.
    /// </summary>
    IsDisguised,
}

/// <summary>
/// Visual layers used when the borg is disguised.
/// </summary>
[Serializable, NetSerializable]
public enum BorgDisguiseVisualLayers : byte
{
    /// <summary>
    /// Main borg body layer.
    /// </summary>
    Body,

    /// <summary>
    /// Layer for the borg's mind state.
    /// </summary>
    Light,

    /// <summary>
    /// Layer for the borg flashlight status.
    /// </summary>
    LightStatus,
}
