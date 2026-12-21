using Content.Shared._Reserve.Borer;
using Robust.Client.GameObjects;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using Robust.Shared.Prototypes;
using Content.Shared.Chemistry.Reagent;

namespace Content.Client._Reserve.Borer;

public sealed class BorerBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    [Dependency] private readonly IPrototypeManager _prototypes = default!;
    private DefaultWindow? _window;
    private BoxContainer? _body;

    protected override void Open()
    {
        base.Open();
        _window = new DefaultWindow { MinSize = new(280, 220) };
        _window.OnClose += Close;
        _body = new BoxContainer { Orientation = BoxContainer.LayoutOrientation.Vertical };
        var scroll = new ScrollContainer();
        scroll.AddChild(_body);
        _window.Contents.AddChild(scroll);
        _window.OpenCentered();
        if (State is BorerUiState state)
            Render(state);
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);
        if (state is BorerUiState borer)
            Render(borer);
    }

    private void Render(BorerUiState state)
    {
        if (_window == null || _body == null)
            return;
        _window.Title = Loc.GetString(state.Scan ? "borer-ui-scan-title" : "borer-ui-secrete-title");
        _body.DisposeAllChildren();
        _body.AddChild(new Label { Text = Loc.GetString("borer-points-label", ("points", state.Points)) });
        if (state.Scan)
        {
            foreach (var (id, amount) in state.Blood)
                _body.AddChild(new Label { Text = $"{ReagentName(id)}: {amount}u" });
            return;
        }
        foreach (var (id, cost) in state.Reagents)
        {
            var button = new Button
            {
                Text = Loc.GetString("borer-ui-secrete-inject-label", ("reagent", ReagentName(id)), ("amount", state.Amount.ToString()), ("cost", cost)),
                Disabled = state.Points < cost
            };
            button.OnPressed += _ => SendMessage(new BorerInjectMessage(id));
            _body.AddChild(button);
        }
    }

    private string ReagentName(string id) =>
        _prototypes.TryIndex<ReagentPrototype>(id, out var proto) ? proto.LocalizedName : id;

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing)
            _window?.Dispose();
    }
}
