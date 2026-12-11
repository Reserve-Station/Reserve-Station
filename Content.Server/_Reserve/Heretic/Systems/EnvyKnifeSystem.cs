using Content.Server.Humanoid;
using Content.Shared.Humanoid;
using Content.Shared.Weapons.Melee.Events;
using Content.Shared._Reserve.Heretic.Components.Side;
using System.Linq;

namespace Content.Server._Reserve.Heretic.Systems;

public sealed partial class EnvyKnifeSystem : EntitySystem
{
    [Dependency] private HumanoidAppearanceSystem _humanoid = default!;

    [SubscribeLocalEvent]
    private void OnHit(Entity<EnvyKnifeComponent> ent, ref MeleeHitEvent args)
    {
        if (!args.IsHit || args.HitEntities.Count == 0)
            return;

        var victim = args.HitEntities.First();
        if (victim == args.User ||
            !TryComp(args.User, out HumanoidAppearanceComponent? userAppearance) ||
            !TryComp(victim, out HumanoidAppearanceComponent? targetAppearance))
            return;

        _humanoid.CloneAppearance(victim, args.User, targetAppearance, userAppearance);
    }
}
