using Content.Client.Graphics;
using Content.Shared._Reserve.Heretic.Components.StatusEffects;
using Content.Shared.StatusEffectNew;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Shared.Prototypes;

namespace Content.Client._Reserve.Heretic.Systems;

public sealed partial class AddShaderStatusEffectSystem : EntitySystem
{
    [Dependency] private readonly SpriteSystem _sprite = default!;
    [Dependency] private readonly IPrototypeManager _proto = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<AddShaderStatusEffectComponent, StatusEffectAppliedEvent>(OnApplied);
        SubscribeLocalEvent<AddShaderStatusEffectComponent, StatusEffectRemovedEvent>(OnRemoved);
    }

    private void OnApplied(Entity<AddShaderStatusEffectComponent> ent, ref StatusEffectAppliedEvent args)
    {
        var id = ent.Comp.Shader;
        var shader = _proto.Index<ShaderPrototype>(id).Instance();
        var data = new SpriteComponent.PostShaderArgs(id, shader)
        {
            Before = ContentPostShaderIds.BeforeOutlines,
        };
        _sprite.SetPostShader(args.Target, data);
    }

    private void OnRemoved(Entity<AddShaderStatusEffectComponent> ent, ref StatusEffectRemovedEvent args)
    {
        if (!Terminating(args.Target))
            _sprite.RemovePostShader(args.Target, ent.Comp.Shader);
    }
}
