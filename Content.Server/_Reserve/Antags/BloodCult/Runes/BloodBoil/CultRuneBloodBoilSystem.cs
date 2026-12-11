// Based on wwdpublic (White Dream) Blood Cult
using System.Linq;
using System.Numerics;
using Content.Server.Atmos.EntitySystems;
using Content.Server.Examine;
using Content.Server.Popups;
using Content.Server.Weapons.Ranged.Systems;
using Content.Shared._ES.Camera;
using Content.Shared._Reserve.Antags.BloodCult.BloodCultist;
using Content.Shared._Reserve.Antags.BloodCult.Runes.Components;
using Content.Shared._Reserve.Camera;
using Content.Shared.Atmos.Components;
using Content.Shared.Body.Components;
using Content.Shared.Mobs.Components;
using Content.Shared.Projectiles;
using Robust.Server.Audio;
using Robust.Server.GameObjects;
using Robust.Shared.Audio;
using Robust.Shared.Physics.Events;
using Robust.Shared.Player;
using Robust.Shared.Random;

namespace Content.Server._Reserve.Antags.BloodCult.Runes.BloodBoil;

public sealed class CultRuneBloodBoilSystem : EntitySystem
{
    [Dependency] private readonly IRobustRandom _random = default!;

    [Dependency] private readonly AudioSystem _audio = default!;
    [Dependency] private readonly BloodCultRuneSystem _bloodCultRune = default!;
    [Dependency] private readonly ExamineSystem _examine = default!;
    [Dependency] private readonly FlammableSystem _flammable = default!;
    [Dependency] private readonly GunSystem _gun = default!;
    [Dependency] private readonly ESScreenshakeSystem _screenshake = default!;
    [Dependency] private readonly TransformSystem _transform = default!;
    [Dependency] private readonly PopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<CultRuneBloodBoilComponent, InvokeRuneEvent>(OnBloodBoilRuneInvoked);

        SubscribeLocalEvent<BloodBoilProjectileComponent, PreventCollideEvent>(CheckCollision);
    }

    private void OnBloodBoilRuneInvoked(Entity<CultRuneBloodBoilComponent> ent, ref InvokeRuneEvent args)
    {
        var targets = _bloodCultRune.GetTargetsNearRune(ent,
                ent.Comp.TargetsLookupRange,
                entity =>
                    HasComp<BloodCultistComponent>(entity) ||
                    !HasComp<BloodstreamComponent>(entity) ||
                    !_examine.InRangeUnOccluded(ent, entity, ent.Comp.TargetsLookupRange))
            .ToList();

        if (targets.Count == 0)
        {
            _popup.PopupEntity(Loc.GetString("blood-cult-blood-boil-rune-no-targets"), ent, args.User);
            args.Cancel();
            return;
        }

        for (var i = 0; i < ent.Comp.ProjectileCount && targets.Count > 0; i++)
        {
            var target = _random.PickAndTake(targets);
            if (HasComp<FlammableComponent>(target))
            {
                _flammable.AdjustFireStacks(target, ent.Comp.FireStacksPerProjectile);
                _flammable.Ignite(target, ent);
            }

            Shoot(ent, target);
        }

        _audio.PlayPvs(ent.Comp.ActivationSound, ent, AudioParams.Default.WithMaxDistance(2f));
        var shake = new ESScreenshakeParameters { Trauma = 0.25f, DecayRate = 0.7f, Frequency = 0.02f };
        _screenshake.Screenshake(Filter.Pvs(ent), shake, null, ESScreenshakeType.General);
    }

    private void CheckCollision(Entity<BloodBoilProjectileComponent> ent, ref PreventCollideEvent args)
    {
        if (args.OtherEntity != ent.Comp.Target && HasComp<MobStateComponent>(args.OtherEntity))
            args.Cancelled = true;
    }

    private void Shoot(Entity<CultRuneBloodBoilComponent> ent, EntityUid target)
    {
        var runeMapPos = _transform.GetMapCoordinates(ent);
        var targetMapPos = _transform.GetMapCoordinates(target);

        var projectileEntity = Spawn(ent.Comp.ProjectilePrototype, runeMapPos);
        var direction = targetMapPos.Position - runeMapPos.Position;
        if (direction.LengthSquared() < 0.0001f)
            direction = Vector2.UnitY;

        if (!HasComp<ProjectileComponent>(projectileEntity))
            return;

        var bloodBoilProjectile = EnsureComp<BloodBoilProjectileComponent>(projectileEntity);
        bloodBoilProjectile.Target = target;

        _gun.ShootProjectile(projectileEntity, direction, Vector2.Zero, ent, ent, ent.Comp.ProjectileSpeed);
    }
}
