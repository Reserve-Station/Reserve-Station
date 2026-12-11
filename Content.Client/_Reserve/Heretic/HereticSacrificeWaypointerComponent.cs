namespace Content.Client._Reserve.Heretic;

[RegisterComponent]
public sealed partial class HereticSacrificeTargetComponent : Component
{
    public TimeSpan RemovalTimer;

    public TimeSpan RemovalTime = TimeSpan.FromSeconds(2);
}
