// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Goobstation.Common._Reserve.CorticalBorer;

[ByRefEvent]
public record struct CheckCorticalBorerEvent(bool Found = false);


[ByRefEvent]
public readonly record struct EjectCorticalBorerEvent;
