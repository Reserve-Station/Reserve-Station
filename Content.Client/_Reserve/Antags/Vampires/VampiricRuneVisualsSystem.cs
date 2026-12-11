using Content.Shared._Reserve.Antags.Vampires.Components;
using Robust.Client.GameObjects;

namespace Content.Client._Reserve.Antags.Vampires;

public sealed class VampiricRuneVisualsSystem : VisualizerSystem<VampiricRuneVisualsComponent>
{
    protected override void OnAppearanceChange(EntityUid uid, VampiricRuneVisualsComponent component, ref AppearanceChangeEvent args)
    {
        if (args.Sprite == null)
            return;

        if (!AppearanceSystem.TryGetData<Color>(uid, VampiricRuneVisuals.Color, out var color, args.Component))
            return;

        SpriteSystem.SetColor((uid, args.Sprite), color);
    }
}
