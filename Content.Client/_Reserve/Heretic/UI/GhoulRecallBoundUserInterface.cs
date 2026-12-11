using Robust.Client.UserInterface;
using Content.Shared._Reserve.Heretic.Ui;
using JetBrains.Annotations;

namespace Content.Client._Reserve.Heretic.UI;

[UsedImplicitly]
public sealed partial class GhoulRecallBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private GhoulRecallWindow? _window;

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<GhoulRecallWindow>();
        _window.OnClose += Close;
        _window.OnItemSelected += SendMessage;
        _window.OpenCentered();
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);
        if (state is not HereticGhoulRecallUiState recallState)
            return;

        _window?.Populate(recallState.Ghouls);
    }

    private void SendMessage(NetEntity ghoul)
    {
        SendPredictedMessage(new HereticGhoulRecallMessage(ghoul));
    }
}
