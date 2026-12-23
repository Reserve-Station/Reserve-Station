// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared._Reserve.ChemiCompiler;
using Robust.Client.UserInterface;
using Robust.Client.GameObjects;

namespace Content.Client._Reserve.ChemiCompiler.UI;

public sealed class ChemiCompilerBUI : BoundUserInterface
{
    public ChemiCompilerWindow? Window { get; private set; }

    public ChemiCompilerBUI(EntityUid owner, Enum key) : base(owner, key)
    {
    }

    protected override void Open()
    {
        base.Open();

        var window = this.CreateWindow<ChemiCompilerWindow>();
        Window = window;

        // the material list reads the machine's storage itself, it isn't part of the ui state
        window.SetOwner(Owner);

        // programs only exist on the server, so none of these can be predicted
        window.OnSave += (slot, code) => SendMessage(new ChemiCompilerSaveMessage(slot, code));
        window.OnLoad += slot => SendMessage(new ChemiCompilerLoadMessage(slot));
        window.OnRun += slot => SendMessage(new ChemiCompilerRunMessage(slot));
        window.OnHalt += () => SendMessage(new ChemiCompilerHaltMessage());

        // inserting and ejecting beakers goes through item slots, which are predicted
        window.OnReservoir += reservoir => SendPredictedMessage(new ChemiCompilerReservoirMessage(reservoir));
    }

    protected override void ReceiveMessage(BoundUserInterfaceMessage message)
    {
        base.ReceiveMessage(message);

        if (message is ChemiCompilerProgramLoadedMessage loaded && Window is { } window)
            window.Code = loaded.Code;
    }

    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);

        if (state is ChemiCompilerState cast)
            Window?.UpdateState(cast);
    }
}
