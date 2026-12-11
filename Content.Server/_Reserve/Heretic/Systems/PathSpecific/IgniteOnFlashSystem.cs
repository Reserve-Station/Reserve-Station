using Content.Server.Atmos.EntitySystems;
using Content.Server.Examine;
using Content.Shared.Atmos.Components;
using Content.Shared.Flash;
using Content.Shared.Flash.Components;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Ash;

namespace Content.Server._Reserve.Heretic.Systems.PathSpecific;

public sealed partial class IgniteOnFlashSystem : EntitySystem
{
    [Dependency] private EntityLookupSystem _look = default!;
    [Dependency] private ExamineSystem _examine = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private FlammableSystem _flammable = default!;

    private readonly HashSet<Entity<FlammableComponent>> _targetEntities = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<IgniteOnFlashComponent, AfterFlashedEvent>(OnFlashActivated);
    }

    private void OnFlashActivated(Entity<IgniteOnFlashComponent> ent, ref AfterFlashedEvent args)
    {
        if (!TryComp(ent, out FlashComponent? flash))
            return;

        var coords = _transform.GetMapCoordinates(ent);

        _targetEntities.Clear();
        _look.GetEntitiesInRange(coords, flash.Range, _targetEntities, LookupFlags.Dynamic);
        foreach (var (uid, flam) in _targetEntities)
        {
            if (uid == args.User)
                continue;

            if (!_examine.InRangeUnOccluded(uid, coords, flash.Range))
                continue;

            _flammable.AdjustFireStacks(uid, ent.Comp.FireStacks, flam);
            if (ent.Comp.FireStacks > 0f)
                _flammable.Ignite(uid, ent, flam, args.User);
        }
    }
}
