// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._EinsteinEngines.Language;
using Robust.Shared.Prototypes;

namespace Content.Server._Reserve.Language;

/// <summary>
/// Grants a language when used in hand.
/// </summary>
[RegisterComponent]
public sealed partial class LanguageGrantOnUseComponent : Component
{
    [DataField(required: true)]
    public ProtoId<LanguagePrototype> Language;

    [DataField]
    public bool SingleUse = true;

    [DataField]
    public EntProtoId AshProto = "Ash";
}
