// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Goobstation.Shared._Reserve.Spider;

/// <summary>
/// Marks a maintenance spider at any life stage: egg, spiderling or adult.
/// Living ones count towards the population cap that stops egg laying.
/// </summary>
[RegisterComponent]
public sealed partial class MaintSpiderComponent : Component
{
    /// <summary>
    /// This entity can't lay eggs while this many living maintenance spiders exist, eggs and spiderlings included.
    /// </summary>
    [DataField]
    public int MaxPopulation = 8;
}
