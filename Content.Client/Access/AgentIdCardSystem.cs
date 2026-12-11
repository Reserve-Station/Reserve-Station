using Content.Shared._DV.NanoChat;
using Content.Shared.Access.Components;
using Content.Shared.Access.Systems;
using Robust.Client.GameObjects;

namespace Content.Client.Access;

/// <inheritdoc />
public sealed partial class AgentIdCardSystem : SharedAgentIdCardSystem
{
    [Dependency] private readonly UserInterfaceSystem _ui = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<NanoChatCardComponent, AfterAutoHandleStateEvent>(OnNanoChatHandleState);
    }

    private void OnNanoChatHandleState(Entity<NanoChatCardComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        if (HasComp<AgentIDCardComponent>(ent))
            UpdateUi(ent);
    }

    public override void UpdateUi(EntityUid entity)
    {
        if (_ui.TryGetOpenUi(entity, AgentIDCardUiKey.Key, out var bui))
        {
            bui.Update();
        }
    }
}
