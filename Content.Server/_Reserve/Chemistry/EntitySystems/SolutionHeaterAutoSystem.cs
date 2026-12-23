// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server._Reserve.Chemistry.Components;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.Chemistry;
using Content.Shared.Chemistry.Components.SolutionManager;

namespace Content.Server._Reserve.Chemistry.EntitySystems;

public sealed class SolutionHeaterAutoSystem : EntitySystem
{
    [Dependency] private readonly SharedSolutionContainerSystem _solutionContainer = default!;

    private const float UpdateInterval = 1f;
    private float _updateTimer;

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        _updateTimer += frameTime;
        if (_updateTimer < UpdateInterval)
            return;

        var dt = _updateTimer;
        _updateTimer = 0f;

        var query = EntityQueryEnumerator<SolutionHeaterAutoComponent, SolutionContainerManagerComponent>();
        while (query.MoveNext(out var uid, out var heater, out var container))
        {
            if (string.IsNullOrEmpty(heater.Solution))
                continue;

            if (!_solutionContainer.TryGetSolution((uid, container), heater.Solution, out var soln))
                continue;

            var solution = soln.Value.Comp.Solution;
            if (solution.Volume == 0 || solution.Temperature >= heater.MaxHeat)
                continue;

            _solutionContainer.AddThermalEnergyClamped(soln.Value, heater.HeatPerSecond * dt, 0f, heater.MaxHeat);
        }
    }
}
