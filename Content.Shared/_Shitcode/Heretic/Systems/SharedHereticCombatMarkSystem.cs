using System.Linq;
using Content.Shared.EntityEffects;
using Content.Shared.Heretic;
using Content.Shared.Humanoid;
using Content.Shared.Mobs.Components;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Shared._Shitcode.Heretic.Systems;

public abstract class SharedHereticCombatMarkSystem : EntitySystem
{
    // Reserve start: Trauma combat mark system
    [Dependency] protected readonly IGameTiming Timing = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly SharedEntityEffectsSystem _effects = default!;
    [Dependency] private readonly EntityLookupSystem _look = default!;
    [Dependency] private readonly SharedHereticSystem _heretic = default!;
    [Dependency] private readonly IPrototypeManager _proto = default!;

    private EntityQuery<MobStateComponent> _mobQuery;

    private readonly HashSet<Entity<HumanoidAppearanceComponent>> _lookupHumanoid = new();

    public override void Initialize()
    {
        base.Initialize();

        _mobQuery = GetEntityQuery<MobStateComponent>();
    }

    public void ApplyMarkEffect(EntityUid target, HereticCombatMarkComponent mark, EntityUid user)
    {
        var protoId = $"HereticMark{mark.Path.ToString()}";
        if (_proto.HasIndex<EntityEffectPrototype>(protoId))
            _effects.TryApplyEffect(target, protoId, 1f, user);

        _audio.PlayPredicted(mark.TriggerSound, target, user);
        RemCompDeferred(target, mark);

        var repetitions = mark.Repetitions - 1;
        if (repetitions <= 0)
            return;

        _lookupHumanoid.Clear();

        var coords = Transform(target).Coordinates;
        _look.GetEntitiesInRange(coords, 5f, _lookupHumanoid, LookupFlags.Dynamic);
        var look = _lookupHumanoid.Where(x => x.Owner != target && !_heretic.IsHereticOrGhoul(x))
            .OrderBy(x => (byte?) (_mobQuery.CompOrNull(x)?.CurrentState) ?? byte.MaxValue)
            .ThenBy(x => coords.TryDistance(EntityManager, Transform(x).Coordinates, out var dist) ? dist : float.MaxValue)
            .ToArray();
        if (look.Length == 0)
            return;

        var lookent = look[0];
        var markComp = EnsureComp<HereticCombatMarkComponent>(lookent);
        markComp.DisappearTime = markComp.MaxDisappearTime;
        markComp.NextDisappear = Timing.CurTime + markComp.DisappearTime;
        markComp.Path = mark.Path;
        markComp.Repetitions = repetitions;
        Dirty(lookent, markComp);
    }
    // Reserve end
}

// Reserve start: combat mark appearance update event
[ByRefEvent]
public readonly record struct UpdateCombatMarkAppearanceEvent;
// Reserve end
