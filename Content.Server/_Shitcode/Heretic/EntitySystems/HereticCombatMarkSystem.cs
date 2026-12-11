// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Shitcode.Heretic.Components;
using Content.Server.GameTicking.Rules;
using Content.Server._Reserve.Heretic.Components;
using Content.Server._Reserve.Heretic.Components.PathSpecific;
using Content.Server._Reserve.Heretic.Systems;
using Content.Server._Reserve.Heretic.Systems.PathSpecific;
using Content.Server.Heretic.Components;
using Content.Server.Heretic.Components.PathSpecific;
using Content.Server.Heretic.EntitySystems.PathSpecific;
using Content.Shared.Heretic;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Cosmos;
using Content.Shared._Shitcode.Heretic.Systems;

using Content.Server._Goobstation.Heretic.EntitySystems.PathSpecific;

namespace Content.Server.Heretic.EntitySystems;

public sealed class HereticCombatMarkSystem : SharedHereticCombatMarkSystem
{
/* Reserve: removed
    [Dependency] private readonly IGameTiming _timing = default!;
    [Dependency] private readonly SharedDoorSystem _door = default!;
    [Dependency] private readonly EntityLookupSystem _lookup = default!;
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    // [Dependency] private readonly BloodstreamSystem _blood = default!; // Reserve edit: Fix warnings
    [Dependency] private readonly IRobustRandom _random = default!;
    [Dependency] private readonly SharedStaminaSystem _stamina = default!;
    [Dependency] private readonly ProtectiveBladeSystem _pbs = default!;
    [Dependency] private readonly VoidCurseSystem _voidcurse = default!;
    [Dependency] private readonly VomitSystem _vomit = default!;
    [Dependency] private readonly DamageableSystem _damageable = default!;
    [Dependency] private readonly SharedStunSystem _stun = default!;
    [Dependency] private readonly PullingSystem _pulling = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;
    [Dependency] private readonly StarMarkSystem _starMark = default!;
    [Dependency] private readonly HereticAbilitySystem _ability = default!;
    [Dependency] private readonly HereticSystem _heretic = default!;

*/
    public override void Initialize()
    {
        base.Initialize();

/* Reserve: removed
        SubscribeLocalEvent<HereticCombatMarkComponent, ComponentStartup>(OnStart);
*/
        SubscribeLocalEvent<HereticCombatMarkComponent, MapInitEvent>(OnMapInit); // Reserve: Trauma heretic
        SubscribeLocalEvent<HereticCombatMarkComponent, ComponentRemove>(OnRemove);

        SubscribeLocalEvent<HereticCosmicMarkComponent, ComponentRemove>(OnCosmicRemove);
/* Reserve: removed
    }

    public override bool ApplyMarkEffect(EntityUid target,
        HereticCombatMarkComponent mark,
        string? path,
        EntityUid user,
        HereticComponent heretic)
    {
        if (!base.ApplyMarkEffect(target, mark, path, user, heretic))
            return false;

        switch (path)
        {
            case "Ash":
                _stamina.TakeStaminaDamage(target, 6f * mark.Repetitions);

                var dmg = new DamageSpecifier
                {
                    DamageDict =
                    {
                        { "Heat", 3f * mark.Repetitions },
                    },
                };

                _damageable.TryChangeDamage(target, dmg, origin: user, targetPart: TargetBodyPart.All);
                break;

            case "Blade":
                _pbs.AddProtectiveBlade(user);
                break;

            case "Flesh":
                {
                    _ability.CreateFleshMimic(target, user, false, true, 50, null);
                }
                break;

            case "Lock":
                // bolts nearby doors
                var lookup = _lookup.GetEntitiesInRange(target, 5f);
                foreach (var door in lookup)
                {
                    if (!TryComp<DoorBoltComponent>(door, out var doorComp))
                        continue;
                    _door.SetBoltsDown((door, doorComp), true);
                }
                _audio.PlayPvs(new SoundPathSpecifier("/Audio/Magic/knock.ogg"), target);
                break;

            case "Rust":
                _vomit.Vomit(target);
                _stun.KnockdownOrStun(target, TimeSpan.FromSeconds(20), true);
                break;

            case "Void":
                _voidcurse.DoCurse(target, 3);
                break;

            case "Cosmos":
                if (!TryComp(target, out HereticCosmicMarkComponent? cosmicMark))
                    break;

                var targetCoords = Transform(target).Coordinates;
                _starMark.SpawnCosmicField(targetCoords, heretic.PathStage);

                if (Exists(cosmicMark.CosmicDiamondUid))
                {
                    Spawn(cosmicMark.CosmicCloud, targetCoords);
                    var newCoords = Transform(cosmicMark.CosmicDiamondUid.Value).Coordinates;
                    _pulling.StopAllPulls(target);
                    _transform.SetCoordinates(target, newCoords);
                    Spawn(cosmicMark.CosmicCloud, newCoords);
                    Del(cosmicMark.CosmicDiamondUid.Value); // Just in case
                }

                _stun.TryUpdateParalyzeDuration(target, cosmicMark.ParalyzeTime);
                break;

            default:
                return false;
        }

        var repetitions = mark.Repetitions - 1;
        if (repetitions <= 0)
            return true;

        // transfers the mark to the next nearby person
        var look = _lookup.GetEntitiesInRange(target, 5f, flags: LookupFlags.Dynamic)
            .Where(x => x != target && HasComp<HumanoidAppearanceComponent>(x) && !_heretic.IsHereticOrGhoul(x))
            .ToList();
        if (look.Count == 0)
            return true;

        _random.Shuffle(look);
        var lookent = look.First();

        var markComp = EnsureComp<HereticCombatMarkComponent>(lookent);
        markComp.DisappearTime = markComp.MaxDisappearTime;
        markComp.Path = path;
        markComp.Repetitions = repetitions;
        Dirty(lookent, markComp);
        return true;
*/
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

/* Reserve: removed
        if (!_timing.IsFirstTimePredicted)
            return;
*/
        var now = Timing.CurTime; // Reserve: Trauma heretic

/* Reserve: removed
        foreach (var comp in EntityQuery<HereticCombatMarkComponent>())
*/
        // Reserve start: Trauma heretic
        var query = EntityQueryEnumerator<HereticCombatMarkComponent>();
        while (query.MoveNext(out var uid, out var comp))
        // Reserve end
        {
/* Reserve: removed
            if (_timing.CurTime > comp.Timer)
                RemComp(comp.Owner, comp);
*/
            // Reserve start: Trauma heretic
            if (now > comp.NextDisappear)
                RemComp(uid, comp);
            // Reserve end
        }
    }

/* Reserve: removed
    private void OnStart(Entity<HereticCombatMarkComponent> ent, ref ComponentStartup args)
*/
    private void OnMapInit(Entity<HereticCombatMarkComponent> ent, ref MapInitEvent args) // Reserve: Trauma heretic
    {
/* Reserve: removed
        if (ent.Comp.Timer == TimeSpan.Zero)
            ent.Comp.Timer = _timing.CurTime + TimeSpan.FromSeconds(ent.Comp.DisappearTime);
*/
        ent.Comp.NextDisappear = Timing.CurTime + ent.Comp.DisappearTime; // Reserve: Trauma heretic
    }

    private void OnRemove(Entity<HereticCombatMarkComponent> ent, ref ComponentRemove args)
    {
        if (TerminatingOrDeleted(ent.Owner))
            return;

        RemComp<HereticCosmicMarkComponent>(ent.Owner);
    }

    private void OnCosmicRemove(Entity<HereticCosmicMarkComponent> ent, ref ComponentRemove args)
    {
        if (TerminatingOrDeleted(ent.Comp.CosmicDiamondUid))
            return;

        Del(ent.Comp.CosmicDiamondUid);
    }
}
