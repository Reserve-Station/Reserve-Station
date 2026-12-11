// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Goobstation.Shared.LightDetection.Components;
using Content.Server.Light.Components;
using Content.Server.Light.EntitySystems;
using Content.Shared._Reserve.Antags.Vampires.Components;
using Content.Shared.Damage.Systems;
using Content.Shared.Ensnaring;
using Content.Shared.Ensnaring.Components;
using Content.Shared.Flash;
using Content.Shared.Humanoid;
using Content.Shared.Inventory;
using Content.Shared.Light.Components;
using Content.Shared.Light.EntitySystems;
using Content.Shared.StepTrigger.Systems;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;

namespace Content.Server._Reserve.Antags.Vampires.Systems;

public sealed class ShadowSnareSystem : EntitySystem
{
    [Dependency] private readonly SharedAudioSystem _audio = default!;
    [Dependency] private readonly DamageableSystem _damageable = default!;
    [Dependency] private readonly SharedEnsnareableSystem _ensnare = default!;
    [Dependency] private readonly SharedFlashSystem _flash = default!;
    [Dependency] private readonly HandheldLightSystem _handheldLight = default!;
    [Dependency] private readonly InventorySystem _inventory = default!;
    [Dependency] private readonly EntityLookupSystem _lookup = default!;
    [Dependency] private readonly PoweredLightSystem _poweredLightSystem = default!;
    [Dependency] private readonly UnpoweredFlashlightSystem _unpoweredLight = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ShadowSnareComponent, StepTriggerAttemptEvent>(OnShadowSnareStepAttempt);
        SubscribeLocalEvent<ShadowSnareComponent, StepTriggeredOffEvent>(OnShadowSnareTriggered);
        SubscribeLocalEvent<ShadowSnareComponent, AfterFlashedEvent>(OnShadowSnareFlashed);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<ShadowSnareComponent, LightDetectionComponent>();
        while (query.MoveNext(out var uid, out var comp, out var light))
        {
            if (light.OnLight)
            {
                comp.ExposedLightDuration += frameTime;
                if (comp.ExposedLightDuration >= comp.LightExposeTimeToDestroy)
                    QueueDel(uid);
            }
            else
            {
                comp.ExposedLightDuration = 0f;
            }
        }
    }

    private void OnShadowSnareStepAttempt(EntityUid uid, ShadowSnareComponent component, ref StepTriggerAttemptEvent args)
        => args.Continue = true;

    private void OnShadowSnareTriggered(EntityUid uid, ShadowSnareComponent component, ref StepTriggeredOffEvent args)
    {
        var target = args.Tripper;

        // Only trigger on humanoids
        if (!HasComp<HumanoidAppearanceComponent>(target))
            return;

        // Don't trigger on vampires or thralls
        if (HasComp<VampireComponent>(target) || HasComp<VampireThrallComponent>(target))
            return;

        // Apply brute damage
        _damageable.TryChangeDamage(target, component.Damage, true, origin: uid);

        // Apply temporary blindness using flash system
        var blindDuration = TimeSpan.FromSeconds(component.BlindDuration);
        _flash.Flash(target, null, null, blindDuration, slowTo: 1f, displayPopup: false);

        // Extinguish nearby lights and disable personal lights on target
        ExtinguishNearbyLights(uid, component.LightExtinguishRadius);
        DisableTargetLights(target);

        // Spawn ensnare entity and apply to target
        var ensnareEnt = Spawn(component.EnsnarePrototype, Transform(target).Coordinates);
        if (TryComp<EnsnaringComponent>(ensnareEnt, out var ensnaring))
        {
            ensnaring.WalkSpeed = component.WalkSpeed;
            ensnaring.SprintSpeed = component.SprintSpeed;
            ensnaring.FreeTime = component.FreeTime;
            ensnaring.BreakoutTime = component.BreakoutTime;
            Dirty(ensnareEnt, ensnaring);
            if (!_ensnare.TryEnsnare(target, ensnareEnt, ensnaring))
                QueueDel(ensnareEnt);
        }
        else
        {
            QueueDel(ensnareEnt);
        }

        // Play trigger sound
        _audio.PlayPvs(component.TriggerSound, uid, AudioParams.Default.WithVolume(1f));

        QueueDel(uid);
    }

    private void OnShadowSnareFlashed(EntityUid uid, ShadowSnareComponent component, ref AfterFlashedEvent args)
        => QueueDel(uid);

    private void DisableTargetLights(EntityUid target)
    {
        foreach (var item in _inventory.GetHandOrInventoryEntities(target))
        {
            if (TryComp<HandheldLightComponent>(item, out var handheld) && handheld.Activated)
                _handheldLight.TurnOff((item, handheld), makeNoise: false);

            if (TryComp<UnpoweredFlashlightComponent>(item, out var unpowered) && unpowered.LightOn)
                _unpoweredLight.SetLight((item, unpowered), false, quiet: true);
        }
    }

    private void ExtinguishNearbyLights(EntityUid uid, float radius)
    {
        var center = Transform(uid).Coordinates;

        foreach (var ent in _lookup.GetEntitiesInRange(center, radius))
        {
            if (TryComp<PoweredLightComponent>(ent, out var light))
                _poweredLightSystem.SetState(ent, false, light);
        }
    }
}
