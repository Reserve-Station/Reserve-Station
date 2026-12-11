// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Shared._Reserve.Antags.Vampires;
using Content.Shared._Reserve.Antags.Vampires.Components;
using Robust.Client.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.Client._Reserve.Antags.Vampires;

/// <summary>
/// Lightweight client-side visual handler for vampire drain/blood-bond beams and shadow boxing punches.
/// </summary>
public sealed class VampireEffectsSystem : EntitySystem
{
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    [Dependency] private readonly SpriteSystem _sprite = default!;

    private static readonly EntProtoId DrainBeamVisualProto = "VampireDrainBeamVisual";
    private static readonly EntProtoId BloodBondBeamVisualProto = "VampireBloodBondBeamVisual";

    private readonly Dictionary<(EntityUid Source, EntityUid Target, bool IsBond), EntityUid> _activeBeams = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeNetworkEvent<VampireDrainBeamEvent>(OnDrainBeam);
        SubscribeNetworkEvent<VampireBloodBondBeamEvent>(OnBloodBondBeam);
        SubscribeNetworkEvent<VampireShadowBoxingPunchEvent>(OnShadowBoxingPunch);
    }

    public override void Shutdown()
    {
        base.Shutdown();
        ClearAllBeams();
    }

    private void ClearAllBeams()
    {
        foreach (var visual in _activeBeams.Values)
        {
            if (Exists(visual))
                QueueDel(visual);
        }

        _activeBeams.Clear();
    }

    private void OnDrainBeam(VampireDrainBeamEvent ev)
        => HandleBeamEvent(GetEntity(ev.Source), GetEntity(ev.Target), ev.Create, isBond: false);

    private void OnBloodBondBeam(VampireBloodBondBeamEvent ev)
        => HandleBeamEvent(GetEntity(ev.Source), GetEntity(ev.Target), ev.Create, isBond: true);

    private void HandleBeamEvent(EntityUid source, EntityUid target, bool create, bool isBond)
    {
        var key = (source, target, isBond);

        if (!create)
        {
            if (_activeBeams.Remove(key, out var existing) && Exists(existing))
                QueueDel(existing);
            return;
        }

        if (!Exists(source) || !Exists(target))
            return;

        if (_activeBeams.ContainsKey(key))
            return;

        var proto = isBond ? BloodBondBeamVisualProto : DrainBeamVisualProto;
        var visual = Spawn(proto, Transform(source).Coordinates);
        _activeBeams[key] = visual;
        UpdateBeamTransform(source, target, visual);
    }

    private void OnShadowBoxingPunch(VampireShadowBoxingPunchEvent ev)
    {
        var source = GetEntity(ev.Source);
        var target = GetEntity(ev.Target);
        if (!Exists(target))
            return;

        var targetXform = Transform(target);
        var visual = Spawn(ev.EffectProto, targetXform.Coordinates);

        if (Exists(source))
        {
            var sourceXform = Transform(source);
            if (sourceXform.MapID == targetXform.MapID)
            {
                var delta = _transform.GetWorldPosition(targetXform) - _transform.GetWorldPosition(sourceXform);
                if (delta.LengthSquared() > float.Epsilon && TryComp<SpriteComponent>(visual, out var sprite))
                    _sprite.SetRotation((visual, sprite), delta.ToWorldAngle());
            }
        }
    }

    public override void FrameUpdate(float frameTime)
    {
        base.FrameUpdate(frameTime);

        if (_activeBeams.Count == 0)
            return;

        List<(EntityUid, EntityUid, bool)>? toRemove = null;
        foreach (var (key, visual) in _activeBeams)
        {
            if (!Exists(key.Source) || !Exists(key.Target) || !Exists(visual) || !UpdateBeamTransform(key.Source, key.Target, visual))
            {
                toRemove ??= new();
                toRemove.Add(key);
            }
        }

        if (toRemove == null)
            return;

        foreach (var key in toRemove)
        {
            if (_activeBeams.Remove(key, out var visual) && Exists(visual))
                QueueDel(visual);
        }
    }

    private bool UpdateBeamTransform(EntityUid source, EntityUid target, EntityUid visual)
    {
        var sourceXform = Transform(source);
        var targetXform = Transform(target);
        if (sourceXform.MapID != targetXform.MapID)
            return false;

        var sourcePos = _transform.GetWorldPosition(sourceXform);
        var targetPos = _transform.GetWorldPosition(targetXform);
        var delta = targetPos - sourcePos;
        var dist = delta.Length();

        var mid = (sourcePos + targetPos) * 0.5f;
        _transform.SetMapCoordinates(visual, new Robust.Shared.Map.MapCoordinates(mid, sourceXform.MapID));

        if (TryComp<SpriteComponent>(visual, out var sprite))
        {
            if (dist > float.Epsilon)
                _sprite.SetRotation((visual, sprite), delta.ToWorldAngle());
            _sprite.SetScale((visual, sprite), new Vector2(1f, MathF.Max(dist, 0.1f)));
        }

        return true;
    }
}
