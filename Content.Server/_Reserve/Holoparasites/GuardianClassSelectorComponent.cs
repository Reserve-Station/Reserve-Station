// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._White.RadialSelector;

namespace Content.Server._Reserve.Holoparasites;

/// <summary>
/// Class choices supported by this particular injector. The normal guardian
/// creation system still owns the injection and the host link.
/// </summary>
[RegisterComponent]
public sealed partial class GuardianClassSelectorComponent : Component
{
    [DataField(required: true)]
    public List<RadialSelectorEntry> Options = new();

    public EntityUid? SelectingUser;
    public EntityUid? InjectionTarget;
}

public sealed class GuardianClassChosenEvent(EntityUid user, EntityUid target, string prototype) : EntityEventArgs
{
    public readonly EntityUid User = user;
    public readonly EntityUid Target = target;
    public readonly string Prototype = prototype;
}
