using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Shitcode.Heretic.SpriteOverlay;
using Content.Shared.Heretic;
using Content.Shared.Popups;
using Content.Shared.StatusEffectNew;
using Content.Shared.StatusEffectNew.Components;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Network;
using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;
using Robust.Shared.Utility;
using Content.Shared._Reserve.Heretic.Components.StatusEffects;
using Content.Shared.Heretic.Prototypes;

namespace Content.Shared._Shitcode.Heretic.Systems;

public sealed partial class HereticCloakSystem : EntitySystem // Reserve: Trauma heretic
{
    // Reserve start: Trauma heretic
    [Dependency] private INetManager _net = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private StatusEffectsSystem _status = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    // Reserve end

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<HereticCloakedStatusEffectComponent, StatusEffectAppliedEvent>(OnApply);
        SubscribeLocalEvent<HereticCloakedStatusEffectComponent, StatusEffectRemovedEvent>(OnRemove);
        SubscribeLocalEvent<StatusEffectContainerComponent, HereticLostFocusEvent>(OnLoseFocus);
    }

    private void OnLoseFocus(Entity<StatusEffectContainerComponent> ent, ref HereticLostFocusEvent args)
    {
        if (!_status.TryEffectsWithComp<HereticCloakedStatusEffectComponent>(ent, out var effects))
            return;

        foreach (var effect in effects)
        {
            if (effect.Comp1.LoseFocusMessage is { } message)
                _popup.PopupEntity(Loc.GetString(message), ent, ent); // Reserve: Trauma heretic
            if (effect.Comp1.RequiresFocus)
                QueueDel(effect.Owner); // Reserve: Trauma heretic
        }
    }

    private void OnRemove(Entity<HereticCloakedStatusEffectComponent> ent, ref StatusEffectRemovedEvent args)
    {
        if (_net.IsServer)
            _audio.PlayPvs(ent.Comp.UncloakSound, args.Target);
    }

    private void OnApply(Entity<HereticCloakedStatusEffectComponent> ent, ref StatusEffectAppliedEvent args)
    {
        if (_net.IsServer)
            _audio.PlayPvs(ent.Comp.CloakSound, args.Target);
    }
}
