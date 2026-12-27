// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Common.Weapons.Ranged;
using Content.Shared._Lavaland.Weapons.Ranged.Events;
// Reserve edit start: Surgery fixes
using Content.Shared.Body.Part;
using Content.Shared.Body.Components;
// Reserve edit end: Surgery fixes
using Content.Shared._Shitmed.Medical.Surgery.Wounds.Systems;
using Content.Shared._Shitmed.Targeting;
using Content.Shared._Shitmed.Targeting.Events;
using Content.Shared.Mobs;

namespace Content.Server._Shitmed.Targeting;
public sealed class TargetingSystem : SharedTargetingSystem
{
    [Dependency] private readonly WoundSystem _woundSystem = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeNetworkEvent<TargetChangeEvent>(OnTargetChange);
        SubscribeLocalEvent<TargetingComponent, MobStateChangedEvent>(OnMobStateChange);
        // Reserve edit start: Surgery fixes
        SubscribeLocalEvent<TargetingComponent, ComponentStartup>(OnStartup);
        SubscribeLocalEvent<TargetingComponent, MapInitEvent>(OnMapInit);
        SubscribeLocalEvent<TargetingComponent, BodyPartAddedEvent>(OnPartAdded);
        SubscribeLocalEvent<TargetingComponent, BodyPartRemovedEvent>(OnPartRemoved);
        // Reserve edit end: Surgery fixes
    }

    private void OnTargetChange(TargetChangeEvent message, EntitySessionEventArgs args)
    {
        // Reserve edit start: Network input validation
        if (args.SenderSession.AttachedEntity is not { } player
            || message.Uid != GetNetEntity(player)
            || Array.IndexOf(GetValidParts(), message.BodyPart) < 0
            || !TryComp<TargetingComponent>(player, out var target))
            return;

        target.Target = message.BodyPart;
        Dirty(player, target);
        // Reserve edit end
    }

    // Reserve edit start: Surgery fixes
    // Recalculate after anatomy changes and revival, not only after wound changes.
    private void OnStartup(Entity<TargetingComponent> ent, ref ComponentStartup args)
        => RefreshIfBodyPresent(ent);

    private void OnMapInit(Entity<TargetingComponent> ent, ref MapInitEvent args)
        => RefreshIfBodyPresent(ent);

    private void RefreshIfBodyPresent(EntityUid bodyEntity)
    {
        if (TryComp<BodyComponent>(bodyEntity, out var body) && body.RootContainer?.ContainedEntity != null)
            _woundSystem.RefreshBodyStatus(bodyEntity);
    }

    private void OnPartAdded(Entity<TargetingComponent> ent, ref BodyPartAddedEvent args)
        => _woundSystem.RefreshBodyStatus(ent);

    private void OnPartRemoved(Entity<TargetingComponent> ent, ref BodyPartRemovedEvent args)
        => _woundSystem.RefreshBodyStatus(ent);

    private void OnMobStateChange(EntityUid uid, TargetingComponent component, MobStateChangedEvent args)
    {
        if (args.NewMobState == MobState.Dead || args.OldMobState == MobState.Dead)
            _woundSystem.RefreshBodyStatus(uid);
    // Reserve edit end: Surgery fixes
    }
}
