using System.Linq;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared._Shitmed.Targeting;
using Content.Shared.Damage.Systems;
using Content.Shared.Damage;
using Content.Shared.Heretic;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Network;
using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Cosmos;

namespace Content.Shared._Shitcode.Heretic.Systems;

public sealed partial class CosmosComboSystem : EntitySystem // Reserve: Trauma heretic
{
    [Dependency] private INetManager _net = default!; // Reserve: Trauma heretic

    // Reserve start: Trauma heretic
    [Dependency] private DamageableSystem _damageable = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    // Reserve end

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CosmosComboComponent, ComponentShutdown>(OnShutdown);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_net.IsClient)
            return;

        var query = EntityQueryEnumerator<CosmosComboComponent>();
        while (query.MoveNext(out var uid, out var combo))
        {
            combo.ComboTimer -= frameTime;

            if (combo.ComboTimer < 0)
                RemCompDeferred(uid, combo);
        }
    }

    private void OnShutdown(Entity<CosmosComboComponent> ent, ref ComponentShutdown args)
    {
        if (!TerminatingOrDeleted(ent))
            RemComp<CosmicTrailComponent>(ent);
    }

    // Hell
    public void ComboProgress(EntityUid uid, int pathStage, IReadOnlyList<EntityUid> hitEntities) // Reserve: Trauma heretic
    {
        if (_net.IsClient)
            return;

        var hitAliveMobs = false;
        HashSet<EntityUid> hitMobs = new();
        foreach (var ent in hitEntities)
        {
            if (!TryComp(ent, out MobStateComponent? mobState))
                continue;

            hitAliveMobs |= mobState.CurrentState != MobState.Dead;

            hitMobs.Add(ent);
        }

        if (hitMobs.Count == 0 || hitMobs.Contains(uid))
        {
            RemCompDeferred<CosmosComboComponent>(uid);
            return;
        }

        if (!TryComp(uid, out CosmosComboComponent? combo))
        {
            var dict = hitMobs.ToDictionary(x => x, _ => 1);
            combo = AddComp<CosmosComboComponent>(uid);
            combo.HitEntities = dict;
            combo.ComboCounter = hitAliveMobs ? 1 : 0;
            return;
        }

        if (hitMobs.All(x => combo.HitEntities.ContainsKey(x)))
        {
            RemCompDeferred(uid, combo);
            return;
        }

        if (pathStage >= 10) // Reserve: Trauma heretic
        {
            combo.ComboIncreaseTime = 3f;
            combo.MaxComboDuration = 30f;
            combo.ComboDuration = 10f;
            combo.ComboTimer = 10f;
        }

        if (hitAliveMobs)
            combo.ComboCounter++;

        foreach (var hit in hitMobs)
        {
            combo.HitEntities[hit] = 0;
        }

        foreach (var (hitEnt, hitCount) in combo.HitEntities.ToList()) // Reserve: snapshot before mutating
        {
            if (!Exists(hitEnt))
                continue;

            switch (hitCount) // Reserve: use snapshot value
            {
                case 1:
                    _damageable.TryChangeDamage(hitEnt, // Reserve: Trauma heretic
                        combo.DamageToSecondTargets,
                        origin: uid,
                        targetPart: TargetBodyPart.Chest,
                        canMiss: false);
                    _audio.PlayPvs(combo.Sound, hitEnt); // Reserve: use snapshot key
                    Spawn(combo.SecondTargetEffect, Transform(hitEnt).Coordinates); // Reserve: use snapshot key
                    break;
                case 2:
                    _damageable.TryChangeDamage(hitEnt, // Reserve: Trauma heretic
                        combo.DamageToThirdTargets,
                        origin: uid,
                        targetPart: TargetBodyPart.Chest,
                        canMiss: false);
                    _audio.PlayPvs(combo.Sound, hitEnt); // Reserve: use snapshot key
                    Spawn(combo.ThirdTargetEffect, Transform(hitEnt).Coordinates); // Reserve: use snapshot key
                    break;
                case > 2:
                    continue;
            }

            combo.HitEntities[hitEnt] = hitCount + 1; // Reserve: use snapshot key/value
        }

        combo.HitEntities = combo.HitEntities.Where(x => x.Value < 3 && Exists(x.Key)).ToDictionary();

        combo.ComboDuration = MathF.Min(combo.ComboDuration + combo.ComboIncreaseTime, combo.MaxComboDuration);
        combo.ComboTimer = combo.ComboDuration;

        if (combo.ComboCounter >= 3)
            EnsureComp<CosmicTrailComponent>(uid).Strength = pathStage; // Reserve: Trauma heretic
    }
}
