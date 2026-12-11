// Based on wwdpublic (White Dream) Blood Cult
using Content.Shared._Reserve.Antags.BloodCult;
using Content.Shared.Interaction;
using Content.Shared.Item;
using Content.Shared.Weapons.Melee;
using Content.Shared.Whitelist;
using Robust.Server.Audio;
using Robust.Server.GameObjects;

namespace Content.Server._Reserve.Antags.BloodCult.Items.Whetstone;

public sealed class BloodCultWhetstoneSystem : EntitySystem
{
    [Dependency] private readonly AppearanceSystem _appearance = default!;
    [Dependency] private readonly AudioSystem _audio = default!;
    [Dependency] private readonly EntityWhitelistSystem _whitelist = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BloodCultWhetstoneComponent, AfterInteractEvent>(OnAfterInteract);
    }

    private void OnAfterInteract(Entity<BloodCultWhetstoneComponent> ent, ref AfterInteractEvent args)
    {
        if (args.Handled || !args.CanReach || ent.Comp.Uses <= 0)
            return;

        if (args.Target is not { } target ||
            !HasComp<ItemComponent>(target) ||
            !TryComp<MeleeWeaponComponent>(target, out var melee))
            return;

        if (!_whitelist.CheckBoth(target, ent.Comp.Blacklist, ent.Comp.Whitelist))
            return;

        if (melee.Damage.GetTotal() >= ent.Comp.MaximumIncrease)
            return;

        melee.Damage += ent.Comp.DamageIncrease;
        Dirty(target, melee);
        ent.Comp.Uses--;
        _audio.PlayPvs(ent.Comp.SharpenAudio, target);

        if (ent.Comp.Uses <= 0)
            _appearance.SetData(ent, GenericCultVisuals.State, false);

        args.Handled = true;
    }
}
