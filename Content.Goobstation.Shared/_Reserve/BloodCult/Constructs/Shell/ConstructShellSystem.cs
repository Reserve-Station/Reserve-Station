// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.Popups;
using Content.Shared.Verbs;
using Content.Shared._White.RadialSelector;
using Content.Goobstation.Shared._Reserve.BloodCult.Constructs.SoulShard;
using Robust.Shared.Containers;
using System.Linq;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Constructs.Shell;

public sealed partial class ConstructShellSystem : EntitySystem
{
    [Dependency] private BloodCultSystem _cult = default!;
    [Dependency] private ItemSlotsSystem _slots = default!;
    [Dependency] private SharedMindSystem _mind = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedTransformSystem _transform = default!;
    [Dependency] private SharedUserInterfaceSystem _ui = default!;
    [Dependency] private EntityQuery<SoulShardComponent> _shardQuery = default!;

    [SubscribeLocalEvent]
    private void OnGetVerbs(Entity<ConstructShellComponent> ent, ref GetVerbsEvent<ExamineVerb> args)
    {
        var shell = ent.Owner;
        if (_ui.IsUiOpen(shell, RadialSelectorUiKey.Key))
            return;

        var user = args.User;
        var blessed = false;

        // only the shell or a shard inside it can use the verb
        if (user != shell)
        {
            if (_slots.GetItemOrNull(shell, ent.Comp.ShardSlotId) is not { } shard ||
                shard != user ||
                !_shardQuery.TryComp(shard, out var shardComp))
                return;

            blessed = shardComp.IsBlessed;
        }

        var items = blessed ? ent.Comp.PurifiedConstructs : ent.Comp.Constructs;
        args.Verbs.Add(new ExamineVerb
        {
            DoContactInteraction = true,
            Text = Loc.GetString("cult-construct-select"),
            Icon = new SpriteSpecifier.Rsi(
                new("/Textures/_Reserve/BloodCult/Entities/Items/construct_shell.rsi"), "icon"),
            Act = () =>
            {
                _ui.SetUiState(shell, RadialSelectorUiKey.Key, new RadialSelectorState(items));
                _ui.TryToggleUi(shell, RadialSelectorUiKey.Key, user);
            }
        });
    }

    [SubscribeLocalEvent]
    private void OnShellInit(Entity<ConstructShellComponent> shell, ref ComponentInit args)
    {
        _slots.AddItemSlot(shell.Owner, shell.Comp.ShardSlotId, shell.Comp.ShardSlot);
    }

    [SubscribeLocalEvent]
    private void OnInsertAttempt(Entity<ConstructShellComponent> ent, ref ItemSlotInsertAttemptEvent args)
    {
        var item = args.Item;
        var (uid, comp) = ent;
        if (args.Slot.ID != comp.ShardSlotId ||
            !_shardQuery.TryComp(item, out var soulShard))
        {
            args.Cancelled = true;
            return;
        }

        if (!TryComp<MindContainerComponent>(item, out var mindContainer) || !mindContainer.HasMind)
        {
            _popup.PopupClient(Loc.GetString("cult-construct-no-soul"), uid, args.User);
            args.Cancelled = true;
            return;
        }
    }

    [SubscribeLocalEvent]
    private void OnInserted(Entity<ConstructShellComponent> ent, ref EntInsertedIntoContainerMessage args)
    {
        var item = args.Entity;
        var (uid, comp) = ent;
        if (args.Container.ID != comp.ShardSlotId ||
            !_shardQuery.TryComp(item, out var soulShard) ||
            _ui.IsUiOpen(uid, RadialSelectorUiKey.Key))
            return;

        _slots.SetLock(uid, comp.ShardSlotId, true);
        _ui.SetUiState(uid,
            RadialSelectorUiKey.Key,
            new RadialSelectorState(soulShard.IsBlessed ? comp.PurifiedConstructs : comp.Constructs));

        _ui.TryToggleUi(uid, RadialSelectorUiKey.Key, item);
    }

    [SubscribeLocalEvent]
    private void OnConstructSelected(Entity<ConstructShellComponent> ent, ref RadialSelectorSelectedMessage args)
    {
        if (TerminatingOrDeleted(ent) || _slots.GetItemOrNull(ent.Owner, ent.Comp.ShardSlotId) is not { } shard
            || shard != args.Actor || !_shardQuery.TryComp(shard, out var soulShard)
            || !_mind.TryGetMind(shard, out var mindId, out var mind))
            return;

        var blessed = soulShard.IsBlessed;
        if (!blessed && _cult.GetRule(shard) == null)
            return;
        var entries = blessed ? ent.Comp.PurifiedConstructs : ent.Comp.Constructs;

        var id = args.SelectedItem;
        if (!entries.Any(entry => entry.Prototype == id))
            return; // malf

        _ui.CloseUi(ent.Owner, RadialSelectorUiKey.Key);
        var coords = Transform(ent).Coordinates;
        var construct = PredictedSpawnAtPosition(id, coords);
        if (!blessed)
            _cult.CopyMember(args.Actor, construct);
        _mind.TransferTo(mindId, construct, mind: mind);
        _mind.UnVisit(mindId);
        // TODO: unvisit or something??? set this as original entity??
        Del(ent.Owner);
    }

    [SubscribeLocalEvent]
    private void OnShellRemove(Entity<ConstructShellComponent> shell, ref ComponentRemove args)
    {
        _slots.RemoveItemSlot(shell.Owner, shell.Comp.ShardSlot);
    }
}
