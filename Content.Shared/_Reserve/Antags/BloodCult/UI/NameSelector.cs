// Based on wwdpublic (White Dream) Blood Cult
using Robust.Shared.Serialization;

namespace Content.Shared._Reserve.Antags.BloodCult.UI;

[Serializable, NetSerializable]
public enum NameSelectorUiKey
{
    Key
}

[Serializable, NetSerializable]
public sealed class NameSelectedMessage(string name)
    : BoundUserInterfaceMessage
{
    public string Name { get; } = name;
}
