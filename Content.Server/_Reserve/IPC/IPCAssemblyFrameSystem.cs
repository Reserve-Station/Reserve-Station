// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Shared.Construction.Components;
using Content.Shared.Examine;
using Content.Shared.Power.Components;
using Content.Shared.PowerCell.Components;
using Content.Shared.Tag;
using Robust.Shared.Containers;

namespace Content.Server._Reserve.IPC;

public sealed class IPCAssemblyFrameSystem : EntitySystem
{
    [Dependency] private readonly TagSystem _tags = default!;
    [Dependency] private readonly SharedContainerSystem _containers = default!;

    public override void Initialize()
    {
        SubscribeLocalEvent<IPCAssemblyFrameComponent, ExaminedEvent>(OnExamined);
    }

    public IReadOnlyList<string> GetMissingParts(PartAssemblyComponent assembly)
    {
        var remaining = assembly.PartsContainer.ContainedEntities.ToList();
        var missing = new List<string>();
        foreach (var tag in assembly.Parts["ipc"])
        {
            var index = remaining.FindIndex(item => _tags.HasTag(item, tag));
            if (index >= 0)
                remaining.RemoveAt(index);
            else
                missing.Add(tag);
        }

        return missing;
    }

    private void OnExamined(Entity<IPCAssemblyFrameComponent> ent, ref ExaminedEvent args)
    {
        if (!TryComp<PartAssemblyComponent>(ent, out var assembly))
            return;

        var missing = GetMissingParts(assembly);

        foreach (var tag in missing)
            args.PushMarkup(Loc.GetString("ipc-assembly-missing-part",
                ("part", Loc.GetString("ent-" + tag["IPCAssembly".Length..]))));
    }

    public bool InstallBattery(EntityUid uid, BaseContainer parts)
    {
        // Never allow the assembled chassis to retain the inherited IPC battery.
        RemComp<BatteryComponent>(uid);

        if (!TryComp<PowerCellSlotComponent>(uid, out var cellSlot) ||
            !_containers.TryGetContainer(uid, cellSlot.CellSlotId, out var slot))
            return false;

        foreach (var item in parts.ContainedEntities.ToArray())
        {
            if (!HasComp<PowerCellComponent>(item) || !HasComp<BatteryComponent>(item))
                continue;

            if (!_containers.Insert(item, slot))
                return false;

            return true;
        }

        return false;
    }
}
