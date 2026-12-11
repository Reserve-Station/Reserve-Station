using Content.Server.Atmos.EntitySystems;
using Content.Shared._Reserve.Heretic.Systems.PathSpecific.Ash;

namespace Content.Server._Reserve.Heretic.Systems.PathSpecific;

public sealed partial class ScorchedMantleSystem : SharedScorchedMantleSystem
{
    [Dependency] private FlammableSystem _flammable = default!;

    protected override void UpdateFirestacks(EntityUid uid)
    {
        base.UpdateFirestacks(uid);

        _flammable.SetFireStacks(uid, 0.1f, ignite: true);
    }
}
