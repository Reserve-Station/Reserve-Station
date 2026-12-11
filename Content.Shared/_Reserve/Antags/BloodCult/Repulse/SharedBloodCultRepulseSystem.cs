// Based on wwdpublic (White Dream) Blood Cult
using Content.Shared.Interaction;
using Content.Shared.Stunnable;
using Content.Shared.Whitelist;
using Robust.Shared.Physics.Events;
using Robust.Shared.Physics.Systems;

namespace Content.Shared._Reserve.Antags.BloodCult.Repulse;

/// <summary>
/// Pushes back and stuns non-whitelisted entities colliding or interacting with repulsing cult structures.
/// </summary>
public sealed class SharedBloodCultRepulseSystem : EntitySystem
{
    [Dependency] private readonly EntityWhitelistSystem _entityWhitelist = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    [Dependency] private readonly SharedStunSystem _stunSystem = default!;
    [Dependency] private readonly SharedPhysicsSystem _physics = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<BloodCultRepulseOnTouchComponent, StartCollideEvent>(HandleCollision);
        SubscribeLocalEvent<BloodCultRepulseComponent, InteractHandEvent>(OnHandInteract);
    }

    private void HandleCollision(Entity<BloodCultRepulseOnTouchComponent> touchRepulsor, ref StartCollideEvent args)
    {
        if (!TryComp(touchRepulsor, out BloodCultRepulseComponent? repulse))
            return;

        Repulse((touchRepulsor.Owner, repulse), args.OtherEntity);
    }

    private void OnHandInteract(Entity<BloodCultRepulseComponent> repulsor, ref InteractHandEvent args)
    {
        Repulse(repulsor, args.User);
    }

    public void Repulse(Entity<BloodCultRepulseComponent> repulsor, EntityUid user)
    {
        if (_entityWhitelist.IsWhitelistPass(repulsor.Comp.TargetBlacklist, user))
            return;

        var direction = _transform.GetMapCoordinates(user).Position - _transform.GetMapCoordinates(repulsor).Position;
        var impulse = direction * repulsor.Comp.ForceMultiplier;

        _physics.ApplyLinearImpulse(user, impulse);
        _stunSystem.TryUpdateStunDuration(user, repulsor.Comp.StunDuration);
        _stunSystem.TryKnockdown(user, repulsor.Comp.KnockdownDuration, true);
    }
}
