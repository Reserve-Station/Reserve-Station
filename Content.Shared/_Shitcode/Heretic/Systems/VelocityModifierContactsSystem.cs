using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared.Whitelist;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Events;
using Robust.Shared.Physics.Systems;
using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared.Heretic;
using Content.Shared.Heretic.Components;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Shared._Reserve.Heretic.Components;

namespace Content.Shared._Shitcode.Heretic.Systems;

public sealed partial class VelocityModifierContactsSystem : EntitySystem // Reserve: Trauma heretic
{
    // Reserve start: Trauma heretic
    [Dependency] private SharedPhysicsSystem _physics = default!;
    [Dependency] private EntityWhitelistSystem _whitelistSystem = default!;
    // Reserve end

    private readonly HashSet<EntityUid> _toUpdate = new();
    private readonly HashSet<EntityUid> _toRemove = new();

    public override void Initialize()
    {
        base.Initialize();
        /* Reserve: removed
        SubscribeLocalEvent<VelocityModifierContactsComponent, StartCollideEvent>(OnEntityEnter);
        SubscribeLocalEvent<VelocityModifierContactsComponent, EndCollideEvent>(OnEntityExit);
        SubscribeLocalEvent<VelocityModifierContactsComponent, ComponentShutdown>(OnShutdown);

        */
        UpdatesAfter.Add(typeof(SharedPhysicsSystem));
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        _toRemove.Clear();

        foreach (var ent in _toUpdate)
        {
            RefreshVelocity(ent);
        }

        foreach (var ent in _toRemove)
        {
            RemComp<VelocityModifiedByContactComponent>(ent);
        }

        _toUpdate.Clear();
    }

    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void OnShutdown(Entity<VelocityModifierContactsComponent> ent, ref ComponentShutdown args)
    // Reserve end
    {
        if (!TryComp(ent, out PhysicsComponent? phys)) // Reserve: Trauma heretic
            return;

        _toUpdate.UnionWith(_physics.GetContactingEntities(ent, phys)); // Reserve: Trauma heretic
    }

    private void RefreshVelocity(EntityUid uid)
    {
        if (!TryComp<PhysicsComponent>(uid, out var physicsComponent) ||
            !TryComp(uid, out VelocityModifiedByContactComponent? modified) || modified.OriginalVelocity == null)
            return;

        var velocity = 0.0f;

        var entries = 0;
        foreach (var ent in _physics.GetContactingEntities(uid, physicsComponent))
        {
            var velocityModified = false;

            if (TryComp<VelocityModifierContactsComponent>(ent, out var slowContactsComponent) &&
                slowContactsComponent.IsActive)
            {
                if (!CheckWhitelist(uid, slowContactsComponent))
                    continue;

                velocity += slowContactsComponent.Modifier;
                velocityModified = true;
            }

            if (!velocityModified)
                continue;

            entries++;
        }

        switch (entries)
        {
            case > 0 when !MathHelper.CloseTo(velocity, entries):
                velocity /= entries;
                _physics.SetLinearVelocity(uid, modified.OriginalVelocity.Value * velocity, body: physicsComponent);
                break;
            case 0:
                _toRemove.Add(uid);
                _physics.SetLinearVelocity(uid, modified.OriginalVelocity.Value, body: physicsComponent);
                break;
        }
    }

    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void OnEndCollide(Entity<VelocityModifierContactsComponent> ent, ref EndCollideEvent args)
    // Reserve end
    {
        if (!ent.Comp.IsActive || ent.Comp.CollisionFixture != args.OurFixtureId) // Reserve: Trauma heretic
            return;

        var otherUid = args.OtherEntity;

        if (!CheckWhitelist(otherUid, ent.Comp)) // Reserve: Trauma heretic
            return;

        _toUpdate.Add(otherUid);
    }

    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void OnStartCollide(Entity<VelocityModifierContactsComponent> ent, ref StartCollideEvent args)
    // Reserve end
    {
        if (!ent.Comp.IsActive || ent.Comp.CollisionFixture != args.OurFixtureId) // Reserve: Trauma heretic
            return;

        if (!CheckWhitelist(args.OtherEntity, ent.Comp)) // Reserve: Trauma heretic
            return;

        AddModifiedEntity(args.OtherEntity);
    }

    /// <summary>
    /// Add an entity to be checked for Velocity modification from contact with another entity.
    /// </summary>
    /// <param name="uid">The entity to be added.</param>
    public void AddModifiedEntity(EntityUid uid)
    {
        if (!TryComp(uid, out PhysicsComponent? physics))
            return;

        var modified = EnsureComp<VelocityModifiedByContactComponent>(uid);
        if (modified.OriginalVelocity == null)
        {
            modified.OriginalVelocity = physics.LinearVelocity;
            Dirty(uid, modified);
        }
        _toUpdate.Add(uid);
    }

    private bool CheckWhitelist(EntityUid uid, VelocityModifierContactsComponent slowContactsComponent)
    {
        return _whitelistSystem.CheckBoth(uid, slowContactsComponent.Blacklist, slowContactsComponent.Whitelist);
    }
}
