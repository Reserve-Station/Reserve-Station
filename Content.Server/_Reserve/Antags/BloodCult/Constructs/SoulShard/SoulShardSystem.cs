// Based on wwdpublic (White Dream) Blood Cult
using Content.Goobstation.Shared.Bible;
using Content.Server.Mind;
using Content.Server.Popups;
using Content.Shared._Reserve.Antags.BloodCult;
using Content.Shared._Reserve.Antags.BloodCult.BloodCultist;
using Content.Shared.Interaction;
using Content.Shared.Mind.Components;
using Content.Shared.Mobs.Systems;
using Content.Shared.Roles;
using Content.Shared.Roles.Components;
using Robust.Server.Audio;
using Robust.Server.GameObjects;
using Robust.Shared.Prototypes;

namespace Content.Server._Reserve.Antags.BloodCult.Constructs.SoulShard;

public sealed class SoulShardSystem : EntitySystem
{
    [Dependency] private readonly AppearanceSystem _appearanceSystem = default!;
    [Dependency] private readonly AudioSystem _audio = default!;
    [Dependency] private readonly SharedPointLightSystem _lightSystem = default!;
    [Dependency] private readonly TransformSystem _transform = default!;
    [Dependency] private readonly MindSystem _mind = default!;
    [Dependency] private readonly MobStateSystem _mobState = default!;
    [Dependency] private readonly SharedRoleSystem _roleSystem = default!;
    [Dependency] private readonly PopupSystem _popup = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<SoulShardComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<SoulShardComponent, InteractUsingEvent>(OnInteractUsing);
        SubscribeLocalEvent<SoulShardComponent, ActivateInWorldEvent>(OnActivate);
        SubscribeLocalEvent<SoulShardComponent, MindAddedMessage>(OnShardMindAdded);
        SubscribeLocalEvent<SoulShardComponent, MindRemovedMessage>(OnShardMindRemoved);
    }

    private void OnMapInit(Entity<SoulShardComponent> shard, ref MapInitEvent args)
    {
        if (!shard.Comp.IsBlessed)
            return;

        _appearanceSystem.SetData(shard, SoulShardVisualState.Blessed, true);
        _lightSystem.SetColor(shard, shard.Comp.BlessedLightColor);
    }

    private void OnActivate(Entity<SoulShardComponent> shard, ref ActivateInWorldEvent args)
    {
        if (!shard.Comp.IsBlessed && !HasComp<BloodCultistComponent>(args.User))
            return;

        if (shard.Comp.ShadeUid is { } existingShade)
        {
            if (!Exists(existingShade) || TerminatingOrDeleted(existingShade))
            {
                shard.Comp.ShadeUid = null;
            }
            else if (_mobState.IsDead(existingShade))
            {
                return;
            }
            else
            {
                DespawnShade(shard);
                args.Handled = true;
                return;
            }
        }

        if (!_mind.TryGetMind(shard, out var mindId, out _))
            return;

        SpawnShade(shard, shard.Comp.IsBlessed ? shard.Comp.PurifiedShadeProto : shard.Comp.ShadeProto, mindId);
        args.Handled = true;
    }

    private void OnInteractUsing(Entity<SoulShardComponent> shard, ref InteractUsingEvent args)
    {
        if (shard.Comp.IsBlessed || !TryComp(args.Used, out BibleComponent? bible))
            return;

        _popup.PopupEntity(Loc.GetString("bible-sizzle"), args.User, args.User);
        _audio.PlayPvs(bible.HealSoundPath, args.User);
        _appearanceSystem.SetData(shard, SoulShardVisualState.Blessed, true);
        _lightSystem.SetColor(shard, shard.Comp.BlessedLightColor);
        shard.Comp.IsBlessed = true;
    }

    private void OnShardMindAdded(Entity<SoulShardComponent> shard, ref MindAddedMessage args)
    {
        if (!TryComp<MindContainerComponent>(shard, out var mindContainer) || !mindContainer.HasMind)
            return;

        var mindId = mindContainer.Mind.Value;
        if (TryComp<Content.Shared.Mind.MindComponent>(mindId, out var mind))
        {
            var rolesToRemove = new List<EntProtoId<MindRoleComponent>>();
            foreach (var role in mind.MindRoleContainer.ContainedEntities)
            {
                if (TryComp<MindRoleComponent>(role, out var roleComp)
                    && roleComp.Antag
                    && MetaData(role).EntityPrototype is { } proto)
                    rolesToRemove.Add(proto.ID);
            }

            foreach (var protoId in rolesToRemove)
                _roleSystem.MindRemoveRole((mindId, mind), protoId);
        }

        UpdateGlowVisuals(shard, true);
    }

    private void OnShardMindRemoved(Entity<SoulShardComponent> shard, ref MindRemovedMessage args) =>
        UpdateGlowVisuals(shard, false);

    private void SpawnShade(Entity<SoulShardComponent> shard, EntProtoId proto, EntityUid mindId)
    {
        var position = _transform.GetMapCoordinates(shard);
        var shadeUid = Spawn(proto, position);
        _mind.TransferTo(mindId, shadeUid);
        _mind.UnVisit(mindId);
        shard.Comp.ShadeUid = shadeUid;
    }

    private void DespawnShade(Entity<SoulShardComponent> shard)
    {
        if (shard.Comp.ShadeUid is not { } shadeUid)
            return;

        if (!Exists(shadeUid) || TerminatingOrDeleted(shadeUid))
        {
            shard.Comp.ShadeUid = null;
            return;
        }

        if (_mobState.IsDead(shadeUid))
            return;

        if (_mind.TryGetMind(shadeUid, out var mindId, out _))
        {
            _mind.TransferTo(mindId, shard);
            _mind.UnVisit(mindId);
        }

        QueueDel(shadeUid);
        shard.Comp.ShadeUid = null;
    }

    private void UpdateGlowVisuals(Entity<SoulShardComponent> shard, bool state)
    {
        _appearanceSystem.SetData(shard, SoulShardVisualState.HasMind, state);
        _lightSystem.SetEnabled(shard, state);
    }
}
