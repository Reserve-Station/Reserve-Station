using Robust.Client.GameObjects;
using Content.Goobstation.Shared._Reserve.Heretic.Systems.PathSpecific.Lock;
using Content.Shared._Reserve.Heretic.Components.PathSpecific.Lock;

namespace Content.Client._Reserve.Heretic.Systems;

public sealed partial class EldritchIdCardSystem : SharedEldritchIdCardSystem
{
    [Dependency] private SpriteSystem _sprite = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<EldritchIdCardComponent, ComponentStartup>(OnStartup);
    }

    private void OnStartup(Entity<EldritchIdCardComponent> ent, ref ComponentStartup args)
    {
        UpdateSprite(ent);
    }

    protected override void UpdateSprite(Entity<EldritchIdCardComponent> ent)
    {
        if (ent.Comp.CurrentProto == null)
            return;

        var dummy = Spawn(ent.Comp.CurrentProto);
        _sprite.CopySprite(dummy, ent.Owner);
        Del(dummy);
    }
}
