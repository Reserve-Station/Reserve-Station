// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Ghost;
using Content.Shared._Reserve.CCCVars;
using Content.Shared._Reserve.Ghost.Warps;
using Content.Shared.Ghost;
using Robust.Client.UserInterface.Controllers;
using Robust.Shared.Configuration;

namespace Content.Client._Reserve.Ghost.Warps;

public sealed class GhostWarpMenuUIController : UIController, IOnSystemChanged<GhostSystem>
{
    [Dependency] private readonly IConfigurationManager _cfg = default!;
    [Dependency] private readonly IEntityManager _entManager = default!;
    [Dependency] private readonly IEntityNetworkManager _net = default!;

    private GhostWarpMenuWindow? _window;

    public override void Initialize()
    {
        base.Initialize();

        _entManager.EventBus.SubscribeEvent<GhostWarpMenuStateEvent>(EventSource.Network, this, OnState);
    }

    public void OnSystemLoaded(GhostSystem system)
    {
        system.PlayerRemoved += OnPlayerRemoved;
        system.PlayerDetached += CloseWindow;
    }

    public void OnSystemUnloaded(GhostSystem system)
    {
        system.PlayerRemoved -= OnPlayerRemoved;
        system.PlayerDetached -= CloseWindow;
    }

    /// <summary>
    /// Opens or closes the menu. Returns false if the menu is disabled and the upstream window should be used.
    /// </summary>
    public bool TryToggleWindow()
    {
        if (!_cfg.GetCVar(CCCVars.GhostWarpMenuEnabled))
            return false;

        if (_window is { IsOpen: true })
        {
            _window.Close();
            return true;
        }

        _window ??= CreateWindow();
        RequestState();
        _window.OpenCentered();
        return true;
    }

    private GhostWarpMenuWindow CreateWindow()
    {
        var window = new GhostWarpMenuWindow();
        window.WarpClicked += target => _net.SendSystemNetworkMessage(new GhostWarpToTargetRequestEvent(target));
        window.GridWarpClicked += grid => _net.SendSystemNetworkMessage(new GhostWarpMenuGridWarpRequestEvent(grid));
        window.GhostnadoClicked += () => _net.SendSystemNetworkMessage(new GhostnadoRequestEvent());
        window.RefreshClicked += RequestState;
        return window;
    }

    private void RequestState()
    {
        _net.SendSystemNetworkMessage(new GhostWarpMenuRequestEvent());
    }

    private void OnState(GhostWarpMenuStateEvent msg)
    {
        _window?.UpdateState(msg);
    }

    private void OnPlayerRemoved(GhostComponent component)
    {
        CloseWindow();
    }

    private void CloseWindow()
    {
        _window?.Close();
    }
}
