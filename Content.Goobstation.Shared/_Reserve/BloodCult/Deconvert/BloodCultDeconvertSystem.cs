// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Shared.Body;
using Content.Shared.Body.Components;
using Content.Shared.Body.Systems;
using Content.Shared.Chat;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.Effects;
using Content.Shared.EntityEffects;
using Content.Shared.IdentityManagement;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Components;
using Content.Shared.Popups;
using Content.Shared.Weapons.Melee.Events;
using Content.Goobstation.Shared._Reserve.BloodCult.Runes;
using Content.Goobstation.Shared._Reserve.BloodCult.Spells;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Timing;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Deconvert;

public sealed partial class BloodCultDeconvertSystem : EntitySystem
{
    [Dependency] private INetManager _net = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedColorFlashEffectSystem _color = default!;
    [Dependency] private BloodCultSystem _cult = default!;
    [Dependency] private SharedEntityEffectsSystem _effects = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedBodySystem _body = default!;
    [Dependency] private SharedSolutionContainerSystem _solution = default!;

    private static readonly ProtoId<ReagentPrototype> Holywater = "Holywater";

    private void PurgeHolywater(EntityUid target)
    {
        foreach (var (organ, _) in _body.GetBodyOrgans(target))
        {
            if (!TryComp<StomachComponent>(organ, out var stomach) ||
                !_solution.ResolveSolution(organ, StomachSystem.DefaultSolutionName, ref stomach.Solution, out var sol))
                continue;

            sol.RemoveReagent(Holywater, 5);
            _solution.UpdateChemicals(stomach.Solution.Value);
        }
    }

    [SubscribeLocalEvent]
    private void OnStartup(Entity<BloodCultDeconvertComponent> ent, ref ComponentStartup args)
    {
        // A replicated component is not a second application of holy water.
        if (_net.IsClient)
            return;

        ent.Comp.DeconversionStartTime = _timing.CurTime;
        ent.Comp.DeconversionEndTime = ent.Comp.DeconversionStartTime + ent.Comp.DeconversionTime;
        Dirty(ent);

        _effects.TryApplyEffect(ent, ent.Comp.EffectOnStart);
    }

    [SubscribeLocalEvent]
    private void OnBeforeHarmfulAction(EntityUid uid, BloodCultistComponent component, BeforeHarmfulActionEvent args)
    {
        Entity<BloodCultistComponent> ent = (uid, component);
        // Cult dagger purges holy water and reduces deconversion progress
        if (args.Cancelled || !HasComp<RuneDrawerComponent>(args.Used) || !_cult.IsCultist(args.User)
            || _cult.GetRule(ent)?.Owner != _cult.GetRule(args.User)?.Owner)
            return;

        args.Cancel();
        ReduceProgress(ent.Owner, args.User);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (_net.IsClient)
            return;

        var now = _timing.CurTime;

        var query = EntityQueryEnumerator<BloodCultDeconvertComponent, MobStateComponent>();
        while (query.MoveNext(out var uid, out var comp, out var mobState))
        {
            if (now < comp.NextUpdate || mobState.CurrentState == MobState.Dead)
                continue;

            comp.NextUpdate = now + comp.UpdateTime;

            if (now > comp.DeconversionEndTime)
            {
                _popup.PopupEntity(Loc.GetString("blood-cult-deconverted-message-others", ("target", Identity.Entity(uid, EntityManager))), uid, Filter.PvsExcept(uid), true, PopupType.Medium);
                var msg = Loc.GetString("blood-cult-deconverted-message-self");
                _popup.PopupEntity(msg, uid, uid, PopupType.Medium);

                _cult.Deconvert(uid);

                RemCompDeferred(uid, comp);
                continue;
            }

            Dirty(uid, comp);

            _effects.TryApplyEffect(uid, comp.EffectOnProgress);
        }
    }

    public void ReduceProgress(Entity<BloodCultDeconvertComponent?> ent, EntityUid? user)
    {
        if (_net.IsClient)
            return;

        PurgeHolywater(ent);

        if (!Resolve(ent, ref ent.Comp, false))
            return;

        var filter = Filter.Pvs(ent);
        if (user != null)
            filter.RemovePlayerByAttachedEntity(user.Value);

        _color.RaiseEffect(Color.Blue, new() { ent }, filter);

        ent.Comp.DeconversionEndTime += ent.Comp.ProgressReductionRate;
        if (ent.Comp.DeconversionEndTime - _timing.CurTime < ent.Comp.DeconversionTime)
        {
            Dirty(ent);
            return;
        }

        var name = Identity.Name(ent, EntityManager);
        _popup.PopupEntity(Loc.GetString("cult-deconvert-ended"), ent, ent, PopupType.Medium);
        _popup.PopupEntity(Loc.GetString("cult-deconvert-ended-others", ("target", name)), ent, Filter.PvsExcept(ent), true, PopupType.Medium);
        RemCompDeferred(ent, ent.Comp);
    }
}
