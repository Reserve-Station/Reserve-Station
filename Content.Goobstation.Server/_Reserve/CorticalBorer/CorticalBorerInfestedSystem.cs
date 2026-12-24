// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Shared._Reserve.CorticalBorer.Components;
using Content.Shared.Body.Part;
using Content.Shared.Examine;
using Content.Shared.Mind.Components;
using Content.Shared.Mobs;
using Robust.Server.Containers;
using Robust.Shared.Containers;
using Robust.Shared.Timing;

namespace Content.Goobstation.Server._Reserve.CorticalBorer;

public sealed partial class CorticalBorerInfestedSystem : EntitySystem
{
    [Dependency] private ContainerSystem _container = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private CorticalBorerSystem _borer = default!;

    private readonly List<EntityUid> _abandonedHosts = new();

    /// <inheritdoc/>
    public override void Initialize()
    {
        SubscribeLocalEvent<CorticalBorerInfestedComponent, MapInitEvent>(OnInit);
        SubscribeLocalEvent<CorticalBorerInfestedComponent, ExaminedEvent>(OnExaminedInfested);

        SubscribeLocalEvent<CorticalBorerInfestedComponent, BodyPartRemovedEvent>(OnBodyPartRemoved);
        SubscribeLocalEvent<CorticalBorerInfestedComponent, MobStateChangedEvent>(OnStateChange);
        SubscribeLocalEvent<CorticalBorerInfestedComponent, MindRemovedMessage>(OnMindRemoved);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        foreach (var host in _abandonedHosts)
        {
            if (!TryComp<CorticalBorerInfestedComponent>(host, out var infested) || TerminatingOrDeleted(host))
                continue;

            _borer.EndControl((host, infested));
            _borer.TryEjectBorer(infested.Borer);
        }
        _abandonedHosts.Clear();
    }

    private void OnInit(Entity<CorticalBorerInfestedComponent> infested, ref MapInitEvent args)
    {
        infested.Comp.ControlContainer = _container.EnsureContainer<Container>(infested, "ControlContainer");
        infested.Comp.InfestationContainer = _container.EnsureContainer<Container>(infested, "InfestationContainer");
    }

    private void OnExaminedInfested(Entity<CorticalBorerInfestedComponent> infected, ref ExaminedEvent args)
    {
        if (!args.IsInDetailsRange)
            return;

        if (!infected.Comp.Borer.Comp.ControlingHost)
            return;

        args.PushMarkup(Loc.GetString("cortical-borer-infested-examine"));

        if (args.Examined != args.Examiner)
            return;

        if (infected.Comp.ControlTimeEnd is { } cte)
        {
            var timeRemaining = Math.Floor((cte - _timing.CurTime).TotalSeconds);
            args.PushMarkup(Loc.GetString("infested-control-examined", ("timeremaining", timeRemaining)));
        }

        args.PushMarkup(Loc.GetString("cortical-borer-self-examine", ("chempoints", infected.Comp.Borer.Comp.ChemicalPoints)));
    }

    private void OnStateChange(Entity<CorticalBorerInfestedComponent> infected, ref MobStateChangedEvent args)
    {
        if (args.NewMobState != MobState.Dead)
            return;

        if(infected.Comp.Borer.Comp.ControlingHost)
            _borer.EndControl(infected);
    }

    private void OnBodyPartRemoved(Entity<CorticalBorerInfestedComponent> infected, ref BodyPartRemovedEvent args)
    {
        if (!TryComp<BodyPartComponent>(args.Part, out var part) ||
            part.PartType != BodyPartType.Head)
            return;

        _borer.EndControl(infected);
        _borer.TryEjectBorer(infected.Comp.Borer);
    }

    private void OnMindRemoved(Entity<CorticalBorerInfestedComponent> infected, ref MindRemovedMessage args)
    {
        // Host deletion is handled by CorticalBorerSystem, which returns the borer's mind to the worm.
        if (!infected.Comp.Borer.Comp.ControlingHost || TerminatingOrDeleted(infected))
            return;

        // The borer's player left for good, so their mind must not be pulled back into the worm.
        infected.Comp.BorerMindId = EntityUid.Invalid;
        // The leaving player is still attached to the host here, so the host can't get its mind back until the transfer is over.
        _abandonedHosts.Add(infected);
    }
}
