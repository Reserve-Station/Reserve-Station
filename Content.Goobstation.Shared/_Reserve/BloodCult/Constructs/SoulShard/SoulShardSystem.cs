// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Goobstation.Shared.Bible;
using Content.Goobstation.Common.Religion;
using Content.Shared.Interaction;
using Content.Shared.Mind;
using Content.Shared.Mind.Components;
using Content.Shared.Popups;
using Content.Shared.Roles;
using Content.Shared.Roles.Components;
using System.Linq;
using Content.Shared.Timing;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Map;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Constructs.SoulShard;

public abstract partial class SoulShardSystem : EntitySystem
{
    [Dependency] private INetManager _net = default!;
    [Dependency] private BloodCultSystem _cult = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedMindSystem _mind = default!;
    [Dependency] private SharedPointLightSystem _light = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedRoleSystem _role = default!;
    [Dependency] private UseDelaySystem _delay = default!;
    [Dependency] private EntityQuery<SoulShardComponent> _shardQuery = default!;

    private static readonly EntProtoId PurifiedRole = "MindRolePurifiedConstruct";
    private static readonly EntProtoId SoulShard = "SoulShard";

    [SubscribeLocalEvent]
    private void OnInteractUsing(Entity<SoulShardComponent> shard, ref AfterInteractUsingEvent args)
    {
        var user = args.User;

        if (shard.Comp.IsBlessed || !args.CanReach || args.Handled ||
            !TryComp(args.Used, out BibleComponent? bible) || !HasComp<BibleUserComponent>(user) ||
            !_delay.TryResetDelay(args.Used, checkDelayed: true))
            return;

        args.Handled = true;

        if (_net.IsServer)
            _popup.PopupEntity(Loc.GetString("cult-shard-purified"), shard, PopupType.Medium);
        _audio.PlayPredicted(bible.HealSoundPath, user, user);
        _appearance.SetData(shard.Owner, SoulShardVisualState.Blessed, true);
        _light.SetColor(shard.Owner, shard.Comp.BlessedLightColor);
        shard.Comp.IsBlessed = true;
        shard.Comp.CultRule = null;
        Dirty(shard);

        // life is gem
        _cult.DeconvertConstruct(shard.Owner);
        if (_mind.GetMind(shard.Owner) is { } mind && mind.Valid)
        {
            _mind.ClearObjectives(mind);
            ClearRoles(mind);
            _role.MindAddRole(mind, PurifiedRole);
        }

        PurifyGhostRole(shard);
    }

    [SubscribeLocalEvent]
    private void OnShardMindAdded(Entity<SoulShardComponent> shard, ref MindAddedMessage args)
    {
        var mind = args.Mind.AsNullable();
        ClearRoles(mind);
        UpdateGlowVisuals(shard, true);

        if (shard.Comp.IsBlessed)
            _role.MindAddRole(mind, PurifiedRole);
        else if (shard.Comp.CultRule is { } rule)
            _cult.ConvertConstruct(rule, shard.Owner);
    }

    [SubscribeLocalEvent]
    private void OnShardMindRemoved(Entity<SoulShardComponent> shard, ref MindRemovedMessage args)
    {
        UpdateGlowVisuals(shard, false);
        if (_cult.GetRule(shard) is { } rule)
            rule.Comp.Constructs.RemoveAll(uid => uid == shard.Owner);
    }

    private void ClearRoles(Entity<MindComponent?> mind)
    {
        if (!Resolve(mind, ref mind.Comp, false))
            return;
        var prototypes = mind.Comp.MindRoleContainer.ContainedEntities
            .Select(uid => MetaData(uid).EntityPrototype?.ID)
            .Where(id => id != null)
            .Distinct()
            .ToArray();
        foreach (var id in prototypes)
            _role.MindRemoveRole(mind, new EntProtoId<MindRoleComponent>(id!));
    }

    private void UpdateGlowVisuals(Entity<SoulShardComponent> shard, bool state)
    {
        _appearance.SetData(shard.Owner, SoulShardVisualState.HasMind, state);
        _light.SetEnabled(shard.Owner, state);
    }

    protected virtual void PurifyGhostRole(EntityUid uid)
    {
        // W ghost role comp still being in server
    }

    public EntityUid SpawnShard(EntityCoordinates coords, EntityUid rule)
    {
        var shard = PredictedSpawnAtPosition(SoulShard, coords);
        if (_shardQuery.TryComp(shard, out var comp))
            comp.CultRule = rule;
        return shard;
    }
}
