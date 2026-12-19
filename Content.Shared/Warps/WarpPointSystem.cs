// SPDX-License-Identifier: MIT

using System.Linq;
using Content.Shared.Examine;
using Content.Shared.Ghost;

namespace Content.Shared.Warps;

public sealed class WarpPointSystem : EntitySystem
{
    private Dictionary<string, EntityUid> warpPoints = new Dictionary<string, EntityUid>(); // Reserve edit: Warper

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<WarpPointComponent, ExaminedEvent>(OnWarpPointExamine);
    }

    // Reserve edit start: Warper
    public EntityUid? FindWarpPoint(string id) => IoCManager.Resolve<IEntityManager>().EntityQuery<WarpPointComponent>(true).FirstOrDefault(p => p.Location == id)?.Owner;
    // Reserve edit end: Warper

    private void OnWarpPointExamine(EntityUid uid, WarpPointComponent component, ExaminedEvent args)
    {
        if (!HasComp<GhostComponent>(args.Examiner))
            return;

        var loc = component.Location == null ? "<null>" : $"'{component.Location}'";
        args.PushText(Loc.GetString("warp-point-component-on-examine-success", ("location", loc)));
    }
}
