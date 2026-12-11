// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Maths.FixedPoint;
using Content.Shared.StatusIcon;
using Robust.Shared.Audio;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using System.Numerics;
using Robust.Shared.Network;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.EntityEffects;
using Content.Shared.NPC.Prototypes;

namespace Content.Shared.Heretic;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState] // Reserve: Trauma heretic
public sealed partial class GhoulComponent : Component
{
    /// <summary>
    ///     Total health for ghouls.
    /// </summary>
    // Reserve start: Trauma heretic
    [DataField]
    public FixedPoint2 TotalHealth = 50;
    // Reserve end

    [DataField]
    public GhoulDeathBehavior DeathBehavior = GhoulDeathBehavior.GibOrgans; // Reserve: Trauma heretic

    [DataField]
    public EntProtoId? SpawnOnDeathPrototype;

    /// <summary>
    ///     Whether ghoul should be given a bloody blade
    /// </summary>
    [DataField]
    public bool GiveBlade;

    [DataField]
    // Reserve start: Trauma heretic
    public bool ChangeHumanoidProfile = true;

    [DataField, AutoNetworkedField]
    // Reserve end
    public LocId? ExamineMessage = "examine-system-cant-see-entity";

    [DataField]
    public EntityUid? BoundWeapon;

    [DataField]
    public EntProtoId BladeProto = "HereticBladeFleshGhoul";

    [DataField]
    public SoundSpecifier? BladeDeleteSound = new SoundCollectionSpecifier("gib");

    [DataField]
    public LocId GhostRoleName = "ghostrole-ghoul-name";

    [DataField]
    public LocId GhostRoleDesc = "ghostrole-ghoul-desc";

    [DataField]
    public LocId GhostRoleRules = "ghostrole-ghoul-rules";
    // Reserve start: Trauma heretic

    [DataField]
    public Color? OldSkinColor;

    [DataField]
    public Color? OldEyeColor;

    [DataField]
    public HashSet<ProtoId<NpcFactionPrototype>> OldFactions = new();

/* Reserve: no Trauma SkillSystem in Reserve
    [DataField]
    public ProtoId<EntityEffectPrototype> SkillEffect = "GhoulSkills";

    [DataField]
    public ProtoId<EntityEffectPrototype> SkillEffectRemove = "GhoulSkillsRemove";
*/
    // Reserve end
}
// Reserve start: Trauma heretic

public enum GhoulDeathBehavior : byte
{
    GibOrgans, // Gibs into organs
    Gib, // Gibs without organs
    NoGib, // Doesn't gib
    Deconvert, // Doesn't gib, deconverts automatically
}
// Reserve end
