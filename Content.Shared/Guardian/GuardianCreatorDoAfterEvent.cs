// SPDX-License-Identifier: MIT

using Content.Shared.DoAfter;
using Robust.Shared.Serialization;

namespace Content.Shared.Guardian;

[Serializable, NetSerializable]
public sealed partial class GuardianCreatorDoAfterEvent : DoAfterEvent // Reserve edit: Holoparasite classes
{
    // Reserve edit start: Holoparasite classes
    public string? SelectedGuardian;
    public override DoAfterEvent Clone() => new GuardianCreatorDoAfterEvent { SelectedGuardian = SelectedGuardian };
    // Reserve edit end: Holoparasite classes
}