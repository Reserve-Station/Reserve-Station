using Content.Shared._Reserve.Heretic.Components.PathSpecific.Rust;
using Content.Shared._Shitcode.Heretic.Systems.Abilities;
using Robust.Shared.Timing;

using Content.Shared._Goobstation.Heretic.Components;
using Content.Shared._Shitcode.Heretic.Components;

namespace Content.Server._Reserve.Heretic.Systems.PathSpecific;

public sealed partial class RustbringerSystem : EntitySystem
{
    [Dependency] private SharedHereticAbilitySystem _ability = default!;
    [Dependency] private IGameTiming _timing = default!;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;

        var rustBringerQuery = EntityQueryEnumerator<RustbringerComponent, TransformComponent>();
        while (rustBringerQuery.MoveNext(out var rustBringer, out var xform))
        {
            if (rustBringer.NextUpdate > now)
                continue;

            rustBringer.NextUpdate = now + rustBringer.Delay;

            if (!_ability.IsTileRust(xform.Coordinates, out _))
                continue;

            Spawn(rustBringer.Effect, xform.Coordinates);
        }
    }
}
