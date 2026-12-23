using Robust.Shared.Containers;

namespace Content.Server._Reserve.Borer;

[RegisterComponent]
public sealed partial class BorerHostComponent : Component
{
    public EntityUid Worm;
    public ContainerSlot Container = default!;
}

[RegisterComponent]
public sealed partial class BorerLinkComponent : Component
{
    public EntityUid? Host;
    public EntityUid? WormMind;
    public EntityUid? HostMind;
    public TimeSpan NextPoint;
    public bool AddedGodmode;
    public bool Exiting;
    public List<EntityUid> WormActions = new();
    public List<EntityUid> HostActions = new();
}
