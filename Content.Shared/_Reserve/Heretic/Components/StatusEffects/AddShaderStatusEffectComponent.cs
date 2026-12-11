namespace Content.Shared._Reserve.Heretic.Components.StatusEffects;

[RegisterComponent]
public sealed partial class AddShaderStatusEffectComponent : Component
{
    [DataField(required: true)]
    public string Shader = string.Empty;
}
