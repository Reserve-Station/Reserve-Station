using Content.Client._Reserve.Heretic;
using Content.Shared._Shitcode.Heretic.Systems;

namespace Content.Client._Shitcode.Heretic;

// Reserve start: sac target component removal timer
public sealed class HereticSystem : SharedHereticSystem
{
    public override void Initialize()
    {
        base.Initialize();

        UpdatesOutsidePrediction = true;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (!Timing.IsFirstTimePredicted)
            return;

        var now = Timing.CurTime;

        var query = EntityQueryEnumerator<HereticSacrificeTargetComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (now < comp.RemovalTimer)
                continue;

            RemCompDeferred(uid, comp);
        }
    }
}
// Reserve end
