using Content.Shared.EntityEffects;
using Content.Shared.Whitelist;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared._Reserve.Heretic.Rituals;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState, EntityCategory("HereticRituals")]
public sealed partial class HereticRitualComponent : Component
{
    [DataField]
    public int Limit;

    [DataField]
    public int LimitGhoulCleanupIterations = 1;

    [DataField, AutoNetworkedField]
    public EntityUid? RitualOwner;

    [DataField, AutoNetworkedField]
    public List<EntityUid> LimitedOutput = new();

    [DataField(required: true)]
    public EntityEffect[] Effects = default!;

    [DataField]
    public EntityEffect[]? LimitReachedEffects;

    [DataField]
    public bool PlaySuccessAnimation = true;

    [DataField]
    public LocId? CancelLoc;
}

[DataDefinition, Serializable, NetSerializable]
public sealed partial class RitualIngredient : IEquatable<RitualIngredient>
{
    [DataField]
    public int Amount = 1;

    [DataField(required: true)]
    public EntityWhitelist Whitelist = new();

    [DataField]
    public EntityWhitelist? Blacklist;

    [DataField(required: true)]
    public LocId Name { get; private set; }

    public bool Equals(RitualIngredient? other)
    {
        if (other is null)
            return false;

        return ReferenceEquals(this, other) || Name.Equals(other.Name);
    }

    public override bool Equals(object? obj)
    {
        return ReferenceEquals(this, obj) || obj is RitualIngredient other && Equals(other);
    }

    public override int GetHashCode()
    {
        return Name.GetHashCode();
    }
}
