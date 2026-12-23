// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Server.Chat.Systems;
using Content.Server.RoundEnd;
using Content.Server.Shuttles.Systems;
using Content.Shared.Random.Helpers;
using Content.Shared.Popups;
using Content.Goobstation.Shared._Reserve.BloodCult.Gamerule;
using Content.Goobstation.Shared._Reserve.BloodCult.Items;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Random;

namespace Content.Server._Reserve.BloodCult.Items;

public sealed partial class ServerShuttleCurseSystem : ShuttleCurseSystem
{
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private ChatSystem _chat = default!;
    [Dependency] private EmergencyShuttleSystem _evac = default!;
    [Dependency] private RoundEndSystem _roundEnd = default!;
    [Dependency] private SharedAudioSystem _audio = default!;

    protected override void DelayShuttle(Entity<ShuttleCurseComponent> ent, Entity<BloodCultRuleComponent> rule, EntityUid user)
    {
        if (_evac.EmergencyShuttleArrived)
        {
            Popup.PopupEntity(Loc.GetString("shuttle-curse-shuttle-arrived"), ent, user, PopupType.MediumCaution);
            return;
        }

        if (_roundEnd.ExpectedCountdownEnd is null)
        {
            Popup.PopupEntity(Loc.GetString("shuttle-curse-shuttle-not-called"), ent, user, PopupType.MediumCaution);
            return;
        }

        if (!_roundEnd.TryDelayShuttle(ent.Comp.DelayTime))
            return;

        var messages = ProtoMan.Index(ent.Comp.CurseMessages);
        var cursedMessage = string.Concat(Loc.GetString(_random.Pick(messages)),
            " ",
            Loc.GetString("shuttle-curse-success-global", ("time", ent.Comp.DelayTime.TotalMinutes)));

        _chat.DispatchGlobalAnnouncement(cursedMessage,
            Loc.GetString("shuttle-curse-system-failure"),
            colorOverride: Color.Gold);

        rule.Comp.ShuttleDelays--;
        DirtyField(rule, rule.Comp, nameof(BloodCultRuleComponent.ShuttleDelays));

        _audio.PlayPvs(ent.Comp.ScatterSound, Transform(ent).Coordinates);
        Del(ent);
    }
}
