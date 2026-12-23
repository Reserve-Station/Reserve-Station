// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Interaction;
using Content.Shared.Standing;
using Content.Shared.Stunnable;
using Robust.Shared.Physics.Events;
using Robust.Shared.Physics.Systems;

using Robust.Shared.GameStates;

namespace Content.Goobstation.Shared._Reserve.Repulse;

public sealed partial class RepulseSystem : EntitySystem
{
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private SharedStunSystem _stun = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private EntityQuery<RepulseComponent> _query = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<RepulseOnCollideComponent, StartCollideEvent>(OnStartCollide);
        SubscribeLocalEvent<RepulseComponent, InteractHandEvent>(OnInteractHand);
    }

    private void OnStartCollide(Entity<RepulseOnCollideComponent> ent, ref StartCollideEvent args)
    {
        if (!_query.TryComp(ent, out var repulse))
            return;

        TryRepulse((ent.Owner, repulse), args.OtherEntity);
    }

    private void OnInteractHand(EntityUid uid, RepulseComponent component, InteractHandEvent args)
    {
        if (args.Handled)
            return;

        Entity<RepulseComponent> ent = (uid, component);
        // A repelled hand interaction must not fall through to door activation.
        args.Handled = TryRepulse(ent, args.User);
    }

    public bool TryRepulse(Entity<RepulseComponent> ent, EntityUid target)
    {
        var ev = new RepulseAttemptEvent(target);
        RaiseLocalEvent(ent, ref ev);
        if (ev.Cancelled)
            return false;

        var origin = _transform.GetMapCoordinates(ent);
        var destination = _transform.GetMapCoordinates(target);
        if (origin.MapId != destination.MapId)
            return false;

        var direction = destination.Position - origin.Position;
        // Normalized() divides by length, so coincident entities would produce NaN.
        if (direction.LengthSquared() > 0.000001f)
            _physics.ApplyLinearImpulse(target, direction.Normalized() * ent.Comp.Impulse);

        _stun.TryUpdateParalyzeDuration(target, ent.Comp.StunDuration);
        _stun.TryKnockdown(target, ent.Comp.KnockdownDuration, true, drop: true);
        return true;
    }
}
