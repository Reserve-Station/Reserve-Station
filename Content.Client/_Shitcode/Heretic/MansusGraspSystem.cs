// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client._Reserve.Heretic;
using Content.Shared._Shitcode.Heretic.Systems;
using Robust.Client.Graphics;

namespace Content.Client._Shitcode.Heretic;

public sealed class MansusGraspSystem : SharedMansusGraspSystem
{
    // Reserve start: area mansus grasp overlay
    [Dependency] private readonly IOverlayManager _overlay = default!;

    public override void Initialize()
    {
        base.Initialize();

        _overlay.AddOverlay(new AreaMansusGraspOverlay());
    }

    public override void Shutdown()
    {
        base.Shutdown();

        _overlay.RemoveOverlay<AreaMansusGraspOverlay>();
    }
    // Reserve end
}
