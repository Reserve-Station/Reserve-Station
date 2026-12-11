using Content.Goobstation.Common.Weapons;
using Content.Shared._Reserve.Antags.BloodCult.Construct;
using Content.Shared.Damage.Systems;
using Content.Shared.Popups;
using Content.Shared.Weapons.Melee.Events;

namespace Content.Shared._Reserve.Antags.BloodCult.Constructs;

/// <summary>
/// Heals constructs when they are attacked by an artificer.
/// </summary>
public sealed class ArtificerHealSystem : EntitySystem
{
    [Dependency] private readonly DamageableSystem _damageable = default!;
    [Dependency] private readonly SharedPopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ConstructComponent, BeforeHarmfulActionEvent>(OnBeforeHarmfulAction);
    }

    private void OnBeforeHarmfulAction(Entity<ConstructComponent> ent, ref BeforeHarmfulActionEvent args)
    {
        if (args.Cancelled || args.Type != HarmfulActionType.Harm)
            return;

        if (!TryComp<ArtificerHealComponent>(args.User, out var artificer))
            return;

        if (_damageable.TryChangeDamage(ent.Owner, artificer.Damage, true, false))
            _popup.PopupClient(Loc.GetString("artificer-heal-construct"), ent.Owner, args.User);

        args.Cancel();
    }
}
