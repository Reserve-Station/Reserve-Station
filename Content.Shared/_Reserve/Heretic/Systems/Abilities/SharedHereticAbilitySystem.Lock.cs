using Content.Shared._Starlight.CollectiveMind;
using Content.Shared.Heretic;

namespace Content.Shared._Shitcode.Heretic.Systems.Abilities;

public abstract partial class SharedHereticAbilitySystem
{
    [SubscribeLocalEvent]
    private void OnAscensionLock(HereticAscensionLockEvent args)
    {
        var collectiveMind = EnsureComp<CollectiveMindComponent>(args.Heretic);
        if (args.Negative)
            collectiveMind.Channels.Remove(MansusLinkMind);
        else
            collectiveMind.Channels.Add(MansusLinkMind);
    }
}
