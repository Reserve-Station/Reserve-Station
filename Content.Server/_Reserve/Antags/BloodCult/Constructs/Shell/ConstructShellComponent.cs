// Based on wwdpublic (White Dream) Blood Cult
using Content.Shared._White.RadialSelector;
using Content.Shared.Containers.ItemSlots;

namespace Content.Server._Reserve.Antags.BloodCult.Constructs.Shell;

[RegisterComponent]
public sealed partial class ConstructShellComponent : Component
{
    [DataField(required: true)]
    public ItemSlot ShardSlot = new();

    public readonly string ShardSlotId = "Shard";

    [DataField]
    public List<RadialSelectorEntry> Constructs = new()
    {
        new() { Prototype = "MobConstructArtificer", },
        new() { Prototype = "MobConstructJuggernaut", },
        new() { Prototype = "MobConstructWraith", }
    };

    [DataField]
    public List<RadialSelectorEntry> PurifiedConstructs = new()
    {
        new() { Prototype = "MobConstructArtificerHoly", },
        new() { Prototype = "MobConstructJuggernautHoly", },
        new() { Prototype = "MobConstructWraithHoly", }
    };
}
