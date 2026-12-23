// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Shared.Body.Components;
using Content.Shared.Body.Part;
using Content.Shared._Shitmed.Body.Part;
using Content.Shared.Humanoid;
using Content.Shared.Humanoid.Markings;
using Content.Shared.Humanoid.Prototypes;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;

namespace Content.Shared.Body.Systems;
public partial class SharedBodySystem
{
    [Dependency] private readonly SharedHumanoidAppearanceSystem _humanoid = default!;
    [Dependency] private readonly MarkingManager _markingManager = default!;
    [Dependency] private readonly INetManager _net = default!;

    private void InitializePartAppearances()
    {
        base.Initialize();

        SubscribeLocalEvent<BodyPartAppearanceComponent, ComponentStartup>(OnPartAppearanceStartup);
        SubscribeLocalEvent<BodyPartAppearanceComponent, AfterAutoHandleStateEvent>(HandleState);
        SubscribeLocalEvent<BodyComponent, BodyPartAddedEvent>(OnPartAttachedToBody);
        SubscribeLocalEvent<BodyComponent, BodyPartRemovedEvent>(OnPartDroppedFromBody);
    }

    private void OnPartAppearanceStartup(EntityUid uid, BodyPartAppearanceComponent component, ComponentStartup args)
    {
        // Reserve edit start: Scav experiment
        if (!TryComp(uid, out BodyPartComponent? part)
            || (component.Type ?? part.ToHumanoidLayers()) is not { } relevantLayer)
            return;
        // Reserve edit end: Scav experiment

        if (part.BaseLayerId != null)
        {
            component.ID = part.BaseLayerId;
            component.Type = relevantLayer;
            return;
        }

        if (part.Body is not { Valid: true } body
            || !TryComp(body, out HumanoidAppearanceComponent? bodyAppearance))
            return;

        var customLayers = bodyAppearance.CustomBaseLayers;
        var spriteLayers = bodyAppearance.BaseLayers;
        component.Type = relevantLayer;

        part.Species = bodyAppearance.Species;

        // Reserve edit start: Scav experiment
        if (customLayers.ContainsKey(relevantLayer))
        {
            component.ID = customLayers[relevantLayer].Id;
            component.Color = customLayers[relevantLayer].Color;
        }
        else if (spriteLayers.ContainsKey(relevantLayer))
        {
            component.ID = spriteLayers[relevantLayer].ID;
        // Reserve edit end: Scav experiment
            component.Color = bodyAppearance.SkinColor;
        }
        else
        {
            component.ID = CreateIdFromPart(bodyAppearance, relevantLayer);
            component.Color = bodyAppearance.SkinColor;
        }

        // I HATE HARDCODED CHECKS I HATE HARDCODED CHECKS I HATE HARDCODED CHECKS
        if (part.PartType == BodyPartType.Head)
            component.EyeColor = bodyAppearance.EyeColor;

        var markingsByLayer = new Dictionary<HumanoidVisualLayers, List<Marking>>();

        foreach (var layer in HumanoidVisualLayersExtension.Sublayers(relevantLayer))
        {
            var category = MarkingCategoriesConversion.FromHumanoidVisualLayers(layer);
            if (bodyAppearance.MarkingSet.Markings.TryGetValue(category, out var markingList))
                markingsByLayer[layer] = markingList.Select(m => new Marking(m.MarkingId, m.MarkingColors.ToList())).ToList();
        }

        component.Markings = markingsByLayer;
        Dirty(uid, component);
    }

    private string? CreateIdFromPart(HumanoidAppearanceComponent bodyAppearance, HumanoidVisualLayers part)
    {
        var speciesProto = Prototypes.Index(bodyAppearance.Species);
        var baseSprites = Prototypes.Index<HumanoidSpeciesBaseSpritesPrototype>(speciesProto.SpriteSet);

        return baseSprites.Sprites.TryGetValue(part, out var value)
            ? HumanoidVisualLayersExtension.GetSexMorph(part, bodyAppearance.Sex, value)
            : null;
    }

    public void ModifyMarkings(EntityUid uid,
        Entity<BodyPartAppearanceComponent?> partAppearance,
        HumanoidAppearanceComponent bodyAppearance,
        HumanoidVisualLayers targetLayer,
        string markingId,
        bool remove = false)
    {

        if (!Resolve(partAppearance, ref partAppearance.Comp))
            return;

        if (!remove)
        {

            if (!_markingManager.Markings.TryGetValue(markingId, out var prototype))
                return;

            var markingColors = MarkingColoring.GetMarkingLayerColors(
                    prototype,
                    bodyAppearance.SkinColor,
                    bodyAppearance.EyeColor,
                    bodyAppearance.MarkingSet
                );

            var marking = new Marking(markingId, markingColors);

            _humanoid.SetLayerVisibility((uid, bodyAppearance), targetLayer, true);
            _humanoid.AddMarking(uid, markingId, markingColors, true, true, bodyAppearance);
            if (!partAppearance.Comp.Markings.ContainsKey(targetLayer))
                partAppearance.Comp.Markings[targetLayer] = new List<Marking>();

            partAppearance.Comp.Markings[targetLayer].Add(marking);
        }
        //else
            //RemovePartMarkings(uid, component, bodyAppearance);
    }

    private void HandleState(EntityUid uid, BodyPartAppearanceComponent component, ref AfterAutoHandleStateEvent args) =>
        ApplyPartMarkings(uid, component);

    private void OnPartAttachedToBody(EntityUid uid, BodyComponent component, ref BodyPartAddedEvent args)
    {
        if (!TryComp(uid, out HumanoidAppearanceComponent? bodyAppearance)
            || _net.IsClient
            || !bodyAppearance.ProfileLoaded)
            return;

        BodyPartAppearanceComponent? partAppearance = null;

        if (!TryComp(args.Part, out partAppearance))
            partAppearance = EnsureComp<BodyPartAppearanceComponent>(args.Part);

        if (partAppearance.ID != null && partAppearance.Type is { } type) // Reserve edit: Scav experiment
            _humanoid.SetBaseLayerId(uid, type, partAppearance.ID, sync: true, bodyAppearance); // Reserve edit: Scav experiment

        // Reserve edit start: Scav experiment - a fresh extra limb gets the species' default markings
        if (IsExtraLimb(args.Part, partAppearance) && partAppearance.Markings.Count == 0)
            partAppearance.Markings = GetDefaultExtraLimbMarkings(partAppearance.Type!.Value, bodyAppearance);
        // Reserve edit end: Scav experiment

        UpdateAppearance(uid, partAppearance);
    }

    private void OnPartDroppedFromBody(EntityUid uid, BodyComponent component, ref BodyPartRemovedEvent args)
    {
        if (TerminatingOrDeleted(uid)
            || TerminatingOrDeleted(args.Part)
            || !TryComp(uid, out HumanoidAppearanceComponent? bodyAppearance)
            || _timing.ApplyingState)
            return;

        BodyPartAppearanceComponent? partAppearance = null;
        // We check for this conditional here since some entities may not have a profile... If they dont
        // have one, and their part is gibbed, the markings will not be removed or applied properly.
        if (!TryComp<BodyPartAppearanceComponent>(args.Part, out partAppearance))
            partAppearance = EnsureComp<BodyPartAppearanceComponent>(args.Part);

        // Reserve edit start: Scav experiment - extra limbs start before the markings load, so take what is drawn now
        if (IsExtraLimb(args.Part, partAppearance) && partAppearance.Type is { } extraLayer)
        {
            partAppearance.Markings.Clear();
            foreach (var layer in HumanoidVisualLayersExtension.Sublayers(extraLayer))
            {
                var category = MarkingCategoriesConversion.FromHumanoidVisualLayers(layer);
                if (bodyAppearance.MarkingSet.Markings.TryGetValue(category, out var markingList))
                    partAppearance.Markings[layer] = markingList.Select(m => new Marking(m.MarkingId, m.MarkingColors.ToList())).ToList();
            }

            Dirty(args.Part, partAppearance);
        }
        // Reserve edit end: Scav experiment

        RemoveAppearance(uid, partAppearance, args.Part);
    }

    protected void UpdateAppearance(EntityUid target,
        BodyPartAppearanceComponent component)
    {
        if (!TryComp(target, out HumanoidAppearanceComponent? bodyAppearance))
            return;

        if (component.EyeColor != null)
        {
            bodyAppearance.EyeColor = component.EyeColor.Value;
            _humanoid.SetLayerVisibility((target, bodyAppearance), HumanoidVisualLayers.Eyes, true);
        }

        // Reserve edit start: Scav experiment
        if (component.Type is { } type)
        {
            if (component.Color != null)
                _humanoid.SetBaseLayerColor(target, type, component.Color, true, bodyAppearance);

            _humanoid.SetLayerVisibility((target, bodyAppearance), type, true);
        }
        // Reserve edit end: Scav experiment

        foreach (var (visualLayer, markingList) in component.Markings)
        {
            _humanoid.SetLayerVisibility((target, bodyAppearance), visualLayer, true);
            foreach (var marking in markingList)
            {
                _humanoid.AddMarking(target, marking.MarkingId, marking.MarkingColors, true, true, bodyAppearance);
            }
        }

        Dirty(target, bodyAppearance);
    }

    protected void RemoveAppearance(EntityUid entity, BodyPartAppearanceComponent component, EntityUid partEntity)
    {
        if (!TryComp(entity, out HumanoidAppearanceComponent? bodyAppearance))
            return;

        if (component.Type is { } type) // Reserve edit: Scav experiment
            _humanoid.SetLayerVisibility(entity, type, false);
        foreach (var (visualLayer, markingList) in component.Markings)
        {
            _humanoid.SetLayerVisibility((entity, bodyAppearance), visualLayer, false);
        }
        RemoveBodyMarkings(entity, component, bodyAppearance);
    }

    // Reserve edit start: Scav experiment
    /// <summary>
    /// Whether the part is drawn on its own layer instead of the usual one for its type, like the lower arms of SCAV-2.
    /// </summary>
    public bool IsExtraLimb(EntityUid part, BodyPartAppearanceComponent? appearance = null, BodyPartComponent? partComp = null)
    {
        return Resolve(part, ref appearance, false)
            && Resolve(part, ref partComp, false)
            && appearance.Type is { } type
            && type != partComp.ToHumanoidLayers();
    }

    private Dictionary<HumanoidVisualLayers, List<Marking>> GetDefaultExtraLimbMarkings(HumanoidVisualLayers layer, HumanoidAppearanceComponent bodyAppearance)
    {
        var result = new Dictionary<HumanoidVisualLayers, List<Marking>>();
        var category = MarkingCategoriesConversion.FromHumanoidVisualLayers(layer);
        var species = Prototypes.Index(bodyAppearance.Species);
        if (!Prototypes.Index(species.MarkingPoints).Points.TryGetValue(category, out var points))
            return result;

        var markings = new List<Marking>();
        foreach (var markingId in points.DefaultMarkings)
        {
            if (!_markingManager.Markings.TryGetValue(markingId, out var prototype))
                continue;

            var colors = MarkingColoring.GetMarkingLayerColors(prototype, bodyAppearance.SkinColor, bodyAppearance.EyeColor, bodyAppearance.MarkingSet);
            markings.Add(new Marking(markingId, colors));
        }

        result[layer] = markings;
        return result;
    }
    // Reserve edit end: Scav experiment

    protected abstract void ApplyPartMarkings(EntityUid target, BodyPartAppearanceComponent component);

    protected abstract void RemoveBodyMarkings(EntityUid target, BodyPartAppearanceComponent partAppearance, HumanoidAppearanceComponent bodyAppearance);
}
