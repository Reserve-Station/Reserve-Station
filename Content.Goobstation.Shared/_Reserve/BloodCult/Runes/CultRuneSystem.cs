// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using System.Linq;
using Robust.Shared.GameStates;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;
using Robust.Shared.Serialization;
using Content.Goobstation.Shared.Bible;
using Content.Goobstation.Common.Religion;
using Content.Shared.Chat;
using Content.Shared.Construction.EntitySystems;
using Content.Shared.Coordinates.Helpers;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.DoAfter;
using Content.Shared.Examine;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.ActionBlocker;
using Content.Shared.Interaction;
using Content.Shared.Physics;
using Content.Shared.Popups;
using Content.Shared.Station.Components;
using Content.Shared.Station;
using Content.Shared.Timing;
using Content.Goobstation.Shared._Reserve.BloodCult.Empower;
using Content.Goobstation.Shared._Reserve.BloodCult.Examine;
using Content.Goobstation.Shared._Reserve.BloodCult.Gamerule;
using Content.Goobstation.Shared._Reserve.BloodCult.Spells;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Timing;

namespace Content.Goobstation.Shared._Reserve.BloodCult.Runes;

public sealed partial class CultRuneSystem : EntitySystem
{
    [Dependency] private AnchorableSystem _anchorable = default!;
    [Dependency] private SharedHandsSystem _hands = default!;
    [Dependency] private ActionBlockerSystem _blocker = default!;
    [Dependency] private BloodCultAreaSystem _area = default!;
    [Dependency] private BloodCultSystem _cult = default!;
    [Dependency] private BloodCultExamineSystem _cultExamine = default!;
    [Dependency] private BloodCultSpellsSystem _cultSpells = default!;
    [Dependency] private DamageableSystem _damage = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private INetManager _net = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private SharedChatSystem _chat = default!;
    [Dependency] private SharedDoAfterSystem _doAfter = default!;
    [Dependency] private SharedMapSystem _map = default!;
    [Dependency] private SharedPopupSystem _popup = default!;
    [Dependency] private SharedStationSystem _station = default!;
    [Dependency] private UseDelaySystem _useDelay = default!;
    [Dependency] private EntityQuery<MapGridComponent> _gridQuery = default!;

    [SubscribeLocalEvent]
    private void OnRuneSelected(Entity<RuneDrawerComponent> ent, ref RuneDrawerSelectedMessage args)
    {
        var user = args.Actor;
        if (!_cult.IsCultist(user) || !_hands.IsHolding(user, ent.Owner) || !_blocker.CanConsciouslyPerformAction(user)
            || !ProtoMan.TryIndex(args.Rune, out var rune) || !CanDrawRune(user, rune))
            return;

        var timeToDraw = rune.DrawTime;
        if (TryComp(user, out BloodCultEmpoweredComponent? empowered))
        {
            timeToDraw -= empowered.RuneTimeDiscount;
            if (timeToDraw < TimeSpan.FromSeconds(1))
                timeToDraw = TimeSpan.FromSeconds(1);
        }
        // if you want to modify this any more, make an event

        DealDamage(user, rune.DrawDamage); // damage upfront so you can't spam them everywhere
        _audio.PlayPredicted(ent.Comp.StartDrawingSound, user, user);

        var pos = Transform(user).Coordinates.SnapToGrid(EntityManager);
        var uid = PredictedSpawnAtPosition(rune.Unfinished, pos);
        var comp = Comp<CultRuneDrawingComponent>(uid);
        comp.Rune = args.Rune;
        comp.FootprintSize = rune.Size;
        comp.TimeRemaining = timeToDraw;
        Dirty(uid, comp);

        _cult.CopyMember(user, uid); // set member immediately so it counts against rune limits

        if (_net.IsServer)
            _popup.PopupEntity(Loc.GetString("cult-rune-carve-hint"), ent, user);
    }

    [SubscribeLocalEvent]
    private void OnDrawingInteract(Entity<CultRuneDrawingComponent> ent, ref AfterInteractUsingEvent args)
    {
        if (args.CanReach && !args.Handled && BibleClearRune(ent, args.User, args.Used))
            args.Handled = true;
    }

    [SubscribeLocalEvent]
    private void OnRuneInteract(Entity<CultRuneComponent> ent, ref AfterInteractUsingEvent args)
    {
        if (args.CanReach && !args.Handled && BibleClearRune(ent, args.User, args.Used))
            args.Handled = true;
    }

    private bool BibleClearRune(EntityUid ent, EntityUid user, EntityUid item)
    {
        if (!TryComp<BibleComponent>(item, out var bible) || !HasComp<BibleUserComponent>(user) ||
            !_useDelay.TryResetDelay(item, checkDelayed: true))
            return false;

        EraseRune(ent, user);
        _audio.PlayPredicted(bible.HealSoundPath, user, user);
        return true;
    }

    [SubscribeLocalEvent]
    private void OnInteractUsing(Entity<CultRuneDrawingComponent> ent, ref InteractUsingEvent args)
    {
        if (args.Handled)
            return;

        var user = args.User;
        var item = args.Used;

        if (!TryComp<RuneDrawerComponent>(item, out var runeDrawer) ||
            !_cult.IsCultist(user) || !_hands.IsHolding(user, item) || !_blocker.CanConsciouslyPerformAction(user))
            return;

        DoAfterArgs doAfter = default!;
        string msg = default!;
        if (ent.Comp.Rune is { } rune)
        {
            if (_cult.GetRule(user)?.Owner != _cult.GetRule(ent)?.Owner)
                return;
            if (ent.Comp.DrawingUser is { } current && !TerminatingOrDeleted(current))
            {
                args.Handled = true;
                return;
            }
            var ev = new DrawRuneDoAfterEvent();
            doAfter = new(EntityManager, user, ent.Comp.TimeRemaining, ev, ent, ent, used: item)
            {
                BreakOnMove = true,
                BreakOnDamage = true,
                NeedHand = true
            };
            msg = Loc.GetString("cult-rune-carve-start");

        }
        else
        {
            var ev = new RuneEraseDoAfterEvent();
            doAfter = new(EntityManager, user, runeDrawer.EraseTime, ev, ent, ent, used: item)
            {
                BreakOnMove = true,
                BreakOnDamage = true,
                NeedHand = true
            };
            msg = Loc.GetString("cult-rune-erase-start");
        }

        args.Handled = true;
        var drawing = ent.Comp.Rune != null;
        if (drawing)
        {
            // Instant DoAfters may complete synchronously inside TryStartDoAfter.
            ent.Comp.DrawingUser = user;
            ent.Comp.StartedDrawing = _timing.CurTime;
            Dirty(ent);
        }

        if (!_doAfter.TryStartDoAfter(doAfter))
        {
            if (drawing && !TerminatingOrDeleted(ent))
            {
                ent.Comp.DrawingUser = null;
                Dirty(ent);
            }
            return;
        }

        if (!TerminatingOrDeleted(ent))
            if (_net.IsServer)
                _popup.PopupEntity(msg, ent, user);
    }

    [SubscribeLocalEvent]
    private void OnDrawRune(Entity<CultRuneDrawingComponent> ent, ref DrawRuneDoAfterEvent args)
    {
        if (ent.Comp.DrawingUser != args.User || !ProtoMan.Resolve(ent.Comp.Rune, out var rune))
            return;

        ent.Comp.DrawingUser = null;
        Dirty(ent);
        if (args.Cancelled)
        {
            var spent = _timing.CurTime - ent.Comp.StartedDrawing;
            // recover half the spent time so failing at 39.9s doesnt fully cuck you, but attacking can still make progress
            ent.Comp.TimeRemaining = TimeSpan.FromTicks(Math.Max(0, (ent.Comp.TimeRemaining - spent * 0.5).Ticks));
            Dirty(ent);
            return;
        }

        var user = args.User;
        var pos = Transform(ent).Coordinates;

        if (!_cult.IsCultist(user) || _cult.GetRule(user)?.Owner != _cult.GetRule(ent)?.Owner
            || args.Used is not { } dagger || !_hands.IsHolding(user, dagger) || !HasComp<RuneDrawerComponent>(dagger)
            || Transform(ent).GridUid is not { } gridUid || !_gridQuery.TryComp(gridUid, out var grid))
            return;

        var tile = _map.GetTileRef((gridUid, grid), pos);
        if (HasOverlappingRune((gridUid, grid), tile, rune.Size, ent))
        {
            if (_net.IsServer)
                _popup.PopupEntity(Loc.GetString("cult-rune-other-runes"), user, user);
            return;
        }

        if (!CanOccupyRuneFootprint((gridUid, grid), tile, rune, user) || TrySpawnRune(user, pos, rune) == null)
            return;

        _audio.PlayPredicted(ent.Comp.EndDrawingSound, user, user);

        Del(ent.Owner);
    }

    [SubscribeLocalEvent]
    private void OnSummonRune(BloodCultSummonRuneEvent args)
    {
        if (args.Handled || !ProtoMan.Resolve(args.Rune, out var rune))
            return;

        var user = args.Performer;
        var xform = Transform(user);
        var pos = xform.Coordinates.SnapToGrid(EntityManager);
        if (xform.GridUid is { } gridUid && _gridQuery.TryComp(gridUid, out var grid)
            && HasOverlappingRune((gridUid, grid), _map.GetTileRef((gridUid, grid), pos), rune.Size))
        {
            if (_net.IsServer)
                _popup.PopupEntity(Loc.GetString("cult-rune-other-runes"), user, user);
            return;
        }

        // Leaving the event unhandled keeps the action off cooldown.
        args.Handled = TrySpawnRune(user, pos, rune) != null;
    }

    public EntityUid? TrySpawnRune(EntityUid user, EntityCoordinates pos, [ForbidLiteral] ProtoId<BloodRunePrototype> id)
        => ProtoMan.Resolve(id, out var rune) ? TrySpawnRune(user, pos, rune) : null;

    public EntityUid? TrySpawnRune(EntityUid user, EntityCoordinates pos, BloodRunePrototype rune)
    {
        if (_cult.GetRule(user) is not { } rule)
            return null;
        EntProtoId? areaId = null;
        if (rune.AreaLimited)
        {
            areaId = _area.GetArea(pos, rule);
            if (areaId == null)
                return null;
        }

        var uid = PredictedSpawnAtPosition(rune.Prototype, pos);

        var drawing = Comp<CultRuneDrawingComponent>(uid);
        drawing.FootprintSize = rune.Size;
        Dirty(uid, drawing);
        _cult.SetCultRule(uid, rule);
        // Consume exactly the selected available area before notifying rune listeners.
        if (areaId is { } selected)
        {
            rule.Comp.RitualAreas.Remove(selected);
            DirtyField(rule, rule.Comp, nameof(BloodCultRuleComponent.RitualAreas));
        }
        var ev = new RunePlacedEvent(user, rune, rule, areaId);
        RaiseLocalEvent(uid, ref ev);
        return uid;
    }

    [SubscribeLocalEvent]
    private void OnDrawingExamined(Entity<CultRuneDrawingComponent> ent, ref ExaminedEvent args)
    {
        if (ent.Comp.Rune is not { } id)
            return;

        var rune = ProtoMan.Index(id).Prototype;
        var name = ProtoMan.Index(rune).Name;
        _cultExamine.PushExamine(Loc.GetString("cult-rune-drawing-examine", ("name", name)), ref args);
    }

    [SubscribeLocalEvent]
    private void OnRuneErase(Entity<CultRuneDrawingComponent> ent, ref RuneEraseDoAfterEvent args)
    {
        if (!args.Cancelled && _cult.IsCultist(args.User) &&
            args.Used is { } dagger && _hands.IsHolding(args.User, dagger) && HasComp<RuneDrawerComponent>(dagger))
            EraseRune(ent, args.User);
    }

    public void EraseRune(EntityUid rune, EntityUid user)
    {
        if (_net.IsServer)
            _popup.PopupEntity(Loc.GetString("cult-rune-erased"), rune, user);
        QueueDel(rune);
    }

    [SubscribeLocalEvent]
    private void OnRuneActivate(Entity<CultRuneComponent> ent, ref ActivateInWorldEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;
        // Only the server knows the other cultists' minds and can validate the invocation.
        if (_net.IsClient)
            return;

        if (InvokeRune(ent, args.User) is { } reason)
            _popup.PopupEntity(reason, ent, args.User, PopupType.SmallCaution);
    }

    /// <summary>
    /// Tries to invoke a rune, returning null if it succeeded, otherwise a failure message.
    /// </summary>
    public string? InvokeRune(Entity<CultRuneComponent> ent, EntityUid user)
    {
        if (!CanInvokeRune(ent, user))
            return Loc.GetString("cult-rune-not-authorized");

        var userPos = Transform(user).Coordinates;
        var runePos = Transform(ent).Coordinates;
        if (!userPos.TryDistance(EntityManager, runePos, out var distance) ||
            distance > ent.Comp.RuneActivationRange)
            return Loc.GetString("cult-rune-too-far");

        if (!_useDelay.TryGetDelayInfo(ent.Owner, out _) || _useDelay.IsDelayed(ent.Owner))
            return Loc.GetString("cult-rune-cooldown");

        var cultists = _cult.GetRuneInvokers(ent, ent.Comp.RuneActivationRange);
        if (!cultists.Any(cultist => cultist.Owner == user))
            return Loc.GetString("cult-rune-not-authorized");
        if (cultists.Count < ent.Comp.RequiredInvokers)
        {
            var diff = ent.Comp.RequiredInvokers - cultists.Count;
            return Loc.GetString("cult-rune-more-invokers", ("count", diff));
        }

        // Some rune handlers perform a second cultist lookup, which reuses the query buffer.
        var invokers = new HashSet<Entity<BloodCultMemberComponent>>(cultists);
        var ev = new RuneInvokeEvent(user, invokers);
        RaiseLocalEvent(ent, ref ev);
        if (ev.Popup is {} msg)
            return msg;

        if (!ev.Handled)
            return Loc.GetString("cult-rune-failed");

        // A refused invocation must not lock the rune while the group corrects the problem.
        if (!TerminatingOrDeleted(ent.Owner))
            _useDelay.TryResetDelay(ent.Owner);

        foreach (var cultist in invokers)
        {
            DealDamage(cultist, ent.Comp.ActivationDamage);
            _chat.TrySendInGameICMessage(cultist,
                ent.Comp.InvokePhrase,
                ent.Comp.InvokeChatType,
                false,
                checkRadioPrefix: false);
        }

        return null;
    }

    public bool CanInvokeRune(EntityUid rune, EntityUid user)
    {
        return _cult.IsCultist(user) && _cult.GetRule(rune) is { } rule
            && _cult.GetRule(user)?.Owner == rule.Owner
            && _blocker.CanConsciouslyPerformAction(user) && _blocker.CanSpeak(user);
    }

    public bool CanCompleteRune(EntityUid rune, EntityUid user)
    {
        if (!TryComp<CultRuneComponent>(rune, out var comp) || !CanInvokeRune(rune, user))
            return false;

        // The quorum is required to begin. Only the lead invoker must stay to finish.
        return _cult.GetRuneInvokers(rune, comp.RuneActivationRange).Any(member => member.Owner == user);
    }

    private bool CanDrawRune(EntityUid uid, BloodRunePrototype rune)
    {
        var xform = Transform(uid);
        if (xform.GridUid is not {} gridUid || !_gridQuery.TryComp(gridUid, out var grid))
        {
            if (_net.IsServer)
                _popup.PopupEntity(Loc.GetString("cult-rune-cant-draw"), uid, uid);
            return false;
        }

        if (_cult.GetRule(uid) is not { } rule)
        {
            if (_net.IsServer)
                _popup.PopupEntity(Loc.GetString("cult-rune-not-cultist"), uid, uid);
            return false;
        }

        var gridEnt = new Entity<MapGridComponent>(gridUid, grid);
        var tile = _map.GetTileRef(gridEnt, xform.Coordinates);
        if (tile == TileRef.Zero || tile.Tile.IsEmpty)
        {
            if (_net.IsServer)
                _popup.PopupEntity(Loc.GetString("cult-rune-cant-draw"), uid, uid);
            return false;
        }

        // Large runes occupy tiles outside their interaction fixture.
        if (HasOverlappingRune(gridEnt, tile, rune.Size))
        {
            if (_net.IsServer)
                _popup.PopupEntity(Loc.GetString("cult-rune-other-runes"), uid, uid);
            return false;
        }

        if (!CanOccupyRuneFootprint(gridEnt, tile, rune, uid))
            return false;

        // have to make your base on station not lavaland vgroid shittle etc
        if (_station.GetOwningStation(uid, xform) is not { } station ||
            station != rule.Comp.Station ||
            _station.GetOwningStation(gridUid) != station)
        {
            if (_net.IsServer)
                _popup.PopupEntity(Loc.GetString("cult-rune-station-only"), uid, uid);
            return false;
        }

        if (rune.RequireTarget && !rule.Comp.TargetSacrificed)
        {
            if (_net.IsServer)
                _popup.PopupEntity(Loc.GetString("cult-rune-target-required"), uid, uid);
            return false;
        }

        if (rune.Limit > 0)
        {
            if (GetRuneCount(rule, rune) >= rune.Limit)
            {
                if (_net.IsServer)
                    _popup.PopupEntity(Loc.GetString("cult-rune-limit"), uid, uid);
                return false;
            }
        }

        if (rune.AreaLimited &&
            (_area.GetArea(uid, rule) is not { } areaId ||
            !rule.Comp.RitualAreas.Contains(areaId)))
        {
            if (_net.IsServer)
                _popup.PopupEntity(Loc.GetString("cult-rune-area-required"), uid, uid);
            return false;
        }

        return true;
    }

    private bool HasOverlappingRune(Entity<MapGridComponent> grid, TileRef center, int size, EntityUid? ignore = null)
    {
        var query = EntityQueryEnumerator<CultRuneDrawingComponent, TransformComponent>();
        while (query.MoveNext(out var uid, out var drawing, out var transform))
        {
            if (uid == ignore || TerminatingOrDeleted(uid) || transform.GridUid != grid.Owner)
                continue;

            var otherCenter = _map.GetTileRef(grid, transform.Coordinates).GridIndices;
            var distance = otherCenter - center.GridIndices;
            var combinedRadius = size / 2 + drawing.FootprintSize / 2;
            if (Math.Abs(distance.X) <= combinedRadius && Math.Abs(distance.Y) <= combinedRadius)
                return true;
        }

        return false;
    }

    private bool CanOccupyRuneFootprint(Entity<MapGridComponent> grid, TileRef center, BloodRunePrototype rune, EntityUid user)
    {
        if (center.Tile.IsEmpty)
            return false;

        var radius = rune.Size / 2;
        for (var y = -radius; y <= radius; y++)
        {
            for (var x = -radius; x <= radius; x++)
            {
                var position = center.GridIndices + new Vector2i(x, y);
                if (!_map.TryGetTileRef(grid, grid.Comp, position, out var tile) || tile.Tile.IsEmpty)
                {
                    if (_net.IsServer)
                        _popup.PopupEntity(Loc.GetString("cult-rune-cant-draw"), user, user);
                    return false;
                }

                if (!_anchorable.TileFree(grid, position, (int) CollisionGroup.WallLayer))
                {
                    if (_net.IsServer)
                        _popup.PopupEntity(Loc.GetString("cult-rune-obstacles"), user, user);
                    return false;
                }
            }
        }

        return true;
    }

    public int GetRuneCount(EntityUid rule, BloodRunePrototype proto)
    {
        var count = 0;
        foreach (var rune in EntityQueryEnumerator<CultRuneDrawingComponent>())
        {
            if (_cult.GetRule(rune)?.Owner != rule)
                continue;

            // unfinished vs finished runes, count both to prevent cheese
            if (rune.Comp.Rune == proto.ID || Prototype(rune)?.ID == proto.Prototype.Id)
                count++;
        }

        return count;
    }

    private void DealDamage(EntityUid user, DamageSpecifier? damage = null)
    {
        if (damage is null)
            return;

        // Create a new one so the original DamageSpecifier can't be changed.
        var newDamage = new DamageSpecifier(damage);
        if (TryComp(user, out BloodCultEmpoweredComponent? empowered))
        {
            newDamage *= empowered.RuneDamageMultiplier;
        }

        var targetArm = _cultSpells.ChooseTargetArm(user);
        _damage.ChangeDamage(user, newDamage, targetPart: targetArm, canMiss: false);
    }
}
