using Content.Client._Shitcode.Heretic.UI;
using Content.Client._Shitcode.Heretic;
using Robust.Client.UserInterface;
using Content.Shared.Heretic.Messages;
using JetBrains.Annotations;

namespace Content.Client._Reserve.Heretic.UI;

[UsedImplicitly]
public sealed partial class FeastOfOwlsBoundUserInterface(EntityUid owner, Enum uiKey)
    : BoundUserInterface(owner, uiKey)
{
    private FeastOfOwlsMenu? _menu;

    protected override void Open()
    {
        base.Open();

        _menu = this.CreateWindow<FeastOfOwlsMenu>();
        _menu.AcceptButton.OnPressed += _ =>
        {
            SendMessage(new FeastOfOwlsMessage(true));
            Close();
        };
        _menu.DenyButton.OnPressed += _ =>
        {
            SendMessage(new FeastOfOwlsMessage(false));
            Close();
        };

        _menu.OpenCentered();
    }
}
