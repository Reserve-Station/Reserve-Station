using Content.Shared._Reserve.Heretic.Components.StatusEffects;
using Content.Shared.StatusEffectNew;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;

namespace Content.Shared._Reserve.Heretic.Systems;

public sealed partial class StatusEffectsOnStatusRemoveSystem : EntitySystem
{
    [Dependency] private readonly INetManager _net = default!;
    [Dependency] private readonly StatusEffectsSystem _status = default!;

    private readonly Dictionary<EntityUid, Dictionary<EntProtoId, TimeSpan>> _toApply = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<StatusEffectsOnStatusRemoveComponent, StatusEffectRemovedEvent>(OnRemove);
    }

    private void OnRemove(Entity<StatusEffectsOnStatusRemoveComponent> ent, ref StatusEffectRemovedEvent args)
    {
        if (_net.IsClient || TerminatingOrDeleted(args.Target))
            return;

        if (!_toApply.TryGetValue(args.Target, out var existing))
        {
            _toApply.Add(args.Target, new Dictionary<EntProtoId, TimeSpan>(ent.Comp.StatusEffects));
            return;
        }

        foreach (var (key, value) in ent.Comp.StatusEffects)
        {
            if (existing.TryGetValue(key, out var existingTime))
            {
                if (existingTime < value)
                    existing[key] = value;
            }
            else
                existing.Add(key, value);
        }
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_net.IsClient || _toApply.Count == 0)
            return;

        foreach (var (uid, dict) in _toApply)
        {
            if (!Exists(uid) || TerminatingOrDeleted(uid))
                continue;

            foreach (var (key, value) in dict)
            {
                _status.TryUpdateStatusEffectDuration(uid, key, out _, value);
            }
        }

        _toApply.Clear();
    }
}
