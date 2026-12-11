// Based on wwdpublic (White Dream) Blood Cult
using System.Linq;
using Content.Server._Reserve.Antags.BloodCult.Constructs.SoulShard;
using Content.Server.Mind;
using Content.Server.Popups;
using Content.Shared._White.RadialSelector;
using Content.Shared.Containers.ItemSlots;
using Content.Shared.Mind.Components;
using Content.Shared.Verbs;
using Robust.Server.GameObjects;
using Robust.Shared.Containers;
using Robust.Shared.Player;
using Robust.Shared.Utility;

namespace Content.Server._Reserve.Antags.BloodCult.Constructs.Shell;

public sealed class ConstructShellSystem : EntitySystem
{
    [Dependency] private readonly ItemSlotsSystem _slots = default!;
    [Dependency] private readonly MindSystem _mind = default!;
    [Dependency] private readonly PopupSystem _popup = default!;
    [Dependency] private readonly TransformSystem _transform = default!;
    [Dependency] private readonly UserInterfaceSystem _ui = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ConstructShellComponent, GetVerbsEvent<ExamineVerb>>(OnGetVerbs);
        SubscribeLocalEvent<ConstructShellComponent, ComponentInit>(OnShellInit);
        SubscribeLocalEvent<ConstructShellComponent, ContainerIsInsertingAttemptEvent>(OnInteractUsing);
        SubscribeLocalEvent<ConstructShellComponent, RadialSelectorSelectedMessage>(OnConstructSelected);
        SubscribeLocalEvent<ConstructShellComponent, BoundUIClosedEvent>(OnUiClosed);
        SubscribeLocalEvent<ConstructShellComponent, ComponentRemove>(OnShellRemove);
    }

    private void OnGetVerbs(Entity<ConstructShellComponent> shell, ref GetVerbsEvent<ExamineVerb> args)
    {
        var shellUid = shell.Owner;
        if (_ui.IsUiOpen(shellUid, RadialSelectorUiKey.Key))
            return;

        Action action;
        if (args.User == shellUid)
        {
            action = () =>
            {
                _ui.SetUiState(shellUid, RadialSelectorUiKey.Key, new TrackedRadialSelectorState(shell.Comp.Constructs));
                _ui.TryToggleUi(shellUid, RadialSelectorUiKey.Key, shell);
            };
        }
        else if (_slots.GetItemOrNull(shell, shell.Comp.ShardSlotId) is { } shard && args.User == shard &&
                 TryComp(shard, out SoulShardComponent? soulShard))
        {
            action = () =>
            {
                _ui.SetUiState(shellUid,
                    RadialSelectorUiKey.Key,
                    new TrackedRadialSelectorState(soulShard.IsBlessed ? shell.Comp.PurifiedConstructs : shell.Comp.Constructs));
                _ui.TryToggleUi(shellUid, RadialSelectorUiKey.Key, shard);
            };
        }
        else
            return;

        args.Verbs.Add(new ExamineVerb
        {
            DoContactInteraction = true,
            Text = Loc.GetString("soul-shard-selector-form"),
            Icon = new SpriteSpecifier.Rsi(
                new ResPath("/Textures/_Reserve/BloodCult/Objects/Specific/BloodCult/construct_shell.rsi"),
                "icon"),
            Act = action
        });
    }

    private void OnShellInit(Entity<ConstructShellComponent> shell, ref ComponentInit args)
    {
        _slots.AddItemSlot(shell, shell.Comp.ShardSlotId, shell.Comp.ShardSlot);
    }

    private void OnInteractUsing(Entity<ConstructShellComponent> shell, ref ContainerIsInsertingAttemptEvent args)
    {
        var shellUid = shell.Owner;
        if (!TryComp(args.EntityUid, out SoulShardComponent? soulShard) ||
            _ui.IsUiOpen(shellUid, RadialSelectorUiKey.Key))
            return;

        if (TryComp<MindContainerComponent>(shellUid, out var shellMind) && shellMind.HasMind)
        {
            args.Cancel();
            return;
        }

        if (!TryComp<MindContainerComponent>(args.EntityUid, out var mindContainer) || !mindContainer.HasMind)
        {
            _popup.PopupEntity(Loc.GetString("soul-shard-try-insert-no-soul"), shell);
            args.Cancel();
            return;
        }

        var shardUid = args.EntityUid;
        if (!HasComp<ActorComponent>(shardUid))
        {
            args.Cancel();
            return;
        }

        _slots.SetLock(shell, shell.Comp.ShardSlotId, true);
        _ui.SetUiState(shellUid,
            RadialSelectorUiKey.Key,
            new TrackedRadialSelectorState(soulShard.IsBlessed ? shell.Comp.PurifiedConstructs : shell.Comp.Constructs));

        if (!_ui.TryToggleUi(shellUid, RadialSelectorUiKey.Key, shardUid))
        {
            _slots.SetLock(shell, shell.Comp.ShardSlotId, false);
            args.Cancel();
        }
    }

    private void OnUiClosed(Entity<ConstructShellComponent> shell, ref BoundUIClosedEvent args)
    {
        if (!TerminatingOrDeleted(shell.Owner) && args.UiKey.Equals(RadialSelectorUiKey.Key))
            _slots.SetLock(shell, shell.Comp.ShardSlotId, false);
    }

    private void OnConstructSelected(Entity<ConstructShellComponent> shell, ref RadialSelectorSelectedMessage args)
    {
        var shard = _slots.GetItemOrNull(shell, shell.Comp.ShardSlotId);
        if (args.Actor != shell.Owner && args.Actor != shard)
            return;

        var selectedItem = args.SelectedItem;
        var isBlessed = shard != null && TryComp(shard, out SoulShardComponent? soulShard) && soulShard.IsBlessed;
        var allowed = isBlessed ? shell.Comp.PurifiedConstructs : shell.Comp.Constructs;
        if (!allowed.Any(e => e.Prototype == selectedItem))
            return;

        if (!_mind.TryGetMind(args.Actor, out var mindId, out _))
            return;

        _ui.CloseUi(shell.Owner, RadialSelectorUiKey.Key, args.Actor);
        var construct = Spawn(args.SelectedItem, _transform.GetMapCoordinates(shell));
        _mind.TransferTo(mindId, construct);
        QueueDel(shell);
    }

    private void OnShellRemove(Entity<ConstructShellComponent> shell, ref ComponentRemove args)
    {
        _slots.RemoveItemSlot(shell, shell.Comp.ShardSlot);
    }
}
