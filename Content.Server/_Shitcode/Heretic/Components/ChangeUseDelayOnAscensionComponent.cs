// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Shitcode.Heretic.Components;

using Content.Shared.Heretic;

namespace Content.Server.Heretic.Components;

[RegisterComponent]
public sealed partial class ChangeUseDelayOnAscensionComponent : Component
{
    [DataField(required: true)]
    public TimeSpan NewUseDelay;

    [DataField]
/* Reserve: removed
    public string? RequiredPath;
}
*/
    // Reserve start: Trauma heretic
    public HereticPath? RequiredPath;
}
    // Reserve end
