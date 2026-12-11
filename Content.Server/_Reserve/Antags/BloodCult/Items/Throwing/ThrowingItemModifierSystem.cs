// Based on wwdpublic (White Dream) Blood Cult
using Content.Shared.Throwing;

namespace Content.Server._Reserve.Antags.BloodCult.Items.Throwing;

public sealed class ThrowingItemModifierSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ThrowingItemModifierComponent, BeforeThrowEvent>(OnGettingThrown);
    }

    public void OnGettingThrown(EntityUid uid, ThrowingItemModifierComponent component, ref BeforeThrowEvent args) =>
        args.ThrowSpeed *= component.ThrowingMultiplier;
}
