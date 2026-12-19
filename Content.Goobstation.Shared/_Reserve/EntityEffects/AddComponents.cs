// SPDX-License-Identifier: AGPL-3.0-or-later
using Content.Shared.EntityEffects;
using Robust.Shared.Prototypes;

namespace Content.Goobstation.Shared._Reserve.EntityEffects;

public sealed partial class AddComponents : EntityEffectBase<AddComponents>
{
    [DataField(required: true)] public ComponentRegistry Components = new();
    [DataField] public bool ReplaceExisting;
}

public sealed partial class AddComponentsEffectSystem : EntityEffectSystem<MetaDataComponent, AddComponents>
{
    protected override void Effect(Entity<MetaDataComponent> ent, ref EntityEffectEvent<AddComponents> args)
    {
        if (!TerminatingOrDeleted(ent))
            EntityManager.AddComponents(ent, args.Effect.Components, args.Effect.ReplaceExisting);
    }
}
