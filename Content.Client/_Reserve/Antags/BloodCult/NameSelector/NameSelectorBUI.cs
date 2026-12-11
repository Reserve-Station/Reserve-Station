// Based on wwdpublic (White Dream) Blood Cult
using Content.Client.UserInterface.Controls;
using Content.Shared._Reserve.Antags.BloodCult.UI;
using JetBrains.Annotations;
using Robust.Client.UserInterface.Controls;

// ReSharper disable InconsistentNaming

namespace Content.Client._Reserve.Antags.BloodCult.NameSelector;

[UsedImplicitly]
public sealed class NameSelectorBUI : BoundUserInterface
{
    private readonly FancyWindow _window = new();

    public NameSelectorBUI(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
        FormWindow();
        _window.OnClose += Close;
    }

    protected override void Open()
    {
        base.Open();
        _window.OpenCentered();
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
            _window.Dispose();
    }

    private void FormWindow()
    {
        var container = new BoxContainer
        {
            Orientation = BoxContainer.LayoutOrientation.Vertical
        };

        var label = new Label
        {
            Text = Loc.GetString("name-selector-title")
        };

        var lineEdit = new LineEdit
        {
            HorizontalExpand = true
        };

        var button = new Button
        {
            Text = Loc.GetString("name-selector-accept-button")
        };

        button.OnButtonUp += _ =>
        {
            var msg = new NameSelectedMessage(lineEdit.Text);
            SendMessage(msg);
            Close();
        };

        container.AddChild(label);
        container.AddChild(lineEdit);
        container.AddChild(button);

        _window.AddChild(container);
    }
}
