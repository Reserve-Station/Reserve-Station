using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared._Shitmed.Targeting;
using Content.Shared.Damage;
using Content.Shared.Damage.Events;
using Content.Shared.Damage.Systems;
using Content.Shared.IdentityManagement;
using Content.Shared.Mobs.Components;
using Content.Shared.Popups;
using Content.Shared._Reserve.Heretic.Events;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Blade;

namespace Content.Shared._Reserve.Heretic.Systems.PathSpecific.Blade;

public abstract partial class SharedSacramentsSystem : EntitySystem
{
    [Dependency] private DamageableSystem _dmg = default!;
    [Dependency] private SharedStaminaSystem _stam = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private EntityQuery<SacramentsOfPowerComponent> _sacramentsQuery = default!;

    [SubscribeLocalEvent]
    private void OnDamage(Entity<MobStateComponent> ent, ref DamageChangedEvent args)
    {
        if (!args.DamageIncreased)
            return;

        AddIgnoredEntity(ent, args.Origin);
    }

    [SubscribeLocalEvent]
    private void OnStamina(Entity<MobStateComponent> ent, ref TookStaminaDamageEvent args)
    {
        if (args.Amount <= 0f)
            return;

        AddIgnoredEntity(ent, args.Source);
    }

    private void AddIgnoredEntity(EntityUid uid, EntityUid? origin)
    {
        if (origin is not { } || !_sacramentsQuery.TryComp(origin.Value, out var comp))
            return;

        if (!comp.IgnoredEntities.Add(uid))
            return;

        var heretic = Identity.Entity(origin.Value, EntityManager, uid);
        _popup.PopupEntity(Loc.GetString("heretic-sacraments-can-attack", ("heretic", heretic)), uid, uid, PopupType.Medium);
        Dirty(origin.Value, comp);
    }

    public bool ShouldBlockDamage(Entity<SacramentsOfPowerComponent?> ent, EntityUid? user)
    {
        return ent != user && _sacramentsQuery.Resolve(ent, ref ent.Comp, false) &&
            ent.Comp.State == SacramentsState.Open &&
            (user is not { } || !ent.Comp.IgnoredEntities.Contains(user.Value));
    }

    [SubscribeLocalEvent]
    private void OnBeforeStamina(Entity<SacramentsOfPowerComponent> ent, ref BeforeStaminaDamageEvent args)
    {
        if (args.Value <= 0)
            return;

        if (!ShouldBlockDamage(ent.AsNullable(), args.Source))
            return;

        args.Cancelled = true;
        Pulse(ent);

        if (args.Source is not { } source)
            return;

        _stam.TakeStaminaDamage(source, args.Value);
    }

    [SubscribeLocalEvent]
    private void OnBeforeDamageChange(Entity<SacramentsOfPowerComponent> ent, ref BeforeDamageChangedEvent args)
    {
        if (!args.Damage.AnyPositive())
            return;

        if (!ShouldBlockDamage(ent.AsNullable(), args.Origin))
            return;

        args.Cancelled = true;
        Pulse(ent);

        if (args.Origin is not { } origin)
            return;

        var dmg = args.Damage * ent.Comp.DamageReturnRatio;

        _dmg.ChangeDamage(origin, dmg, targetPart: TargetBodyPart.Vital, canMiss: false);
    }

    protected virtual void Pulse(EntityUid ent) { }
}

[Serializable, NetSerializable]
public sealed class SacramentsPulseEvent(NetEntity entity) : EntityEventArgs
{
    public NetEntity Entity = entity;
}

[Serializable, NetSerializable]
public enum SacramentsKey : byte
{
    Key
}

[Serializable, NetSerializable]
public enum SacramentsState : byte
{
    Opening,
    Open,
    Closing
}
