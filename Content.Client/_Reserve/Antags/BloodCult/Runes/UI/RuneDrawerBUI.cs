// Based on wwdpublic (White Dream) Blood Cult
using System.Numerics;
using Content.Client.UserInterface.Controls;
using Content.Shared._Reserve.Antags.BloodCult.Runes;
using JetBrains.Annotations;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.Input;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;

// ReSharper disable InconsistentNaming

namespace Content.Client._Reserve.Antags.BloodCult.Runes.UI;

[UsedImplicitly]
public sealed class RuneDrawerBUI : BoundUserInterface
{
    [Dependency] private readonly EntityManager _entManager = default!;
    [Dependency] private readonly IClyde _displayManager = default!;
    [Dependency] private readonly IPrototypeManager _protoManager = default!;
    [Dependency] private readonly IInputManager _inputManager = default!;

    private readonly SpriteSystem _spriteSystem;
    private readonly RadialMenu _menu;
    private RadialContainer? _container;

    public RuneDrawerBUI(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
        _spriteSystem = _entManager.System<SpriteSystem>();
        _menu = new()
        {
            HorizontalExpand = true,
            VerticalExpand = true,
            BackButtonStyleClass = "RadialMenuBackButton",
            CloseButtonStyleClass = "RadialMenuCloseButton"
        };
        _menu.OnClose += Close;
    }

    protected override void Open()
    {
        base.Open();
        _menu.OpenCenteredAt(_inputManager.MouseScreenPosition.Position / _displayManager.ScreenSize);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _menu.Dispose();
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        if (state is RuneDrawerMenuState runeDrawerState)
            FillMenu(runeDrawerState.AvailableRunes);
    }

    private void FillMenu(List<ProtoId<BloodCultRunePrototype>>? runes = null)
    {
        if (runes is null)
            return;

        if (_container is not null)
            _container.RemoveAllChildren();
        else
        {
            _container = new RadialContainer();
            _menu.AddChild(_container);
        }

        foreach (var runeSelector in runes)
        {
            if (!_protoManager.TryIndex(runeSelector, out var runeSelectorProto) ||
                !_protoManager.TryIndex(runeSelectorProto.Prototype, out var runeProto))
                continue;

            var itemSize = new Vector2(64f, 64f);
            var button = new RadialMenuButton
            {
                ToolTip = runeProto.Name,
                StyleClasses = { "RadialMenuButton" },
                SetSize = itemSize
            };

            var runeIcon = _spriteSystem.Frame0(runeProto);
            var runeScale = runeIcon.Size.X > 0 && runeIcon.Size.Y > 0 ? itemSize / runeIcon.Size : Vector2.One;

            var texture = new TextureRect
            {
                VerticalAlignment = Control.VAlignment.Center,
                HorizontalAlignment = Control.HAlignment.Center,
                Texture = runeIcon,
                TextureScale = runeScale
            };

            button.AddChild(texture);

            button.OnButtonUp += _ =>
            {
                SendMessage(new RuneDrawerSelectedMessage(runeSelector));
                Close();
            };

            _container.AddChild(button);
        }
    }
}
