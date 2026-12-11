// Based on wwdpublic (White Dream) Blood Cult
using Content.Server._Reserve.Antags.BloodCult.Items.BaseAura;
using Content.Shared._Reserve.Antags.BloodCult.Items.ShadowShacklesAura;
using Content.Shared.Speech.Muting;
using Content.Shared.StatusEffect;
using Robust.Shared.Containers;

namespace Content.Server._Reserve.Antags.BloodCult.Items.ShadowShacklesAura;

public sealed class ShadowShacklesAuraSystem : BaseAuraSystem<ShadowShacklesAuraComponent>
{
#pragma warning disable CS0618
    [Dependency] private readonly StatusEffectsSystem _statusEffects = default!;
#pragma warning restore CS0618

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ShadowShacklesAuraComponent, EntRemovedFromContainerMessage>(OnShackles);
    }

    private void OnShackles(EntityUid uid, ShadowShacklesAuraComponent component, EntRemovedFromContainerMessage args)
    {
        if (args.Entity != component.Shackles || args.Container.ID != "shackles" || !Exists(component.Target))
            return;

        QueueDel(uid);
#pragma warning disable CS0618
        _statusEffects.TryAddStatusEffect<MutedComponent>(component.Target, "Muted", component.MuteDuration, true);
#pragma warning restore CS0618
    }
}
