using Content.Shared.EntityEffects;
using Robust.Shared.Prototypes;

namespace Content.Shared._Reserve.Heretic.EntityEffects;

public sealed partial class RemoveAccess : EntityEffectBase<RemoveAccess>
{
    public override string? EntityEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
        => "Removes all target access.";
}
