// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text;
using Content.Server.Mind;
using Content.Server.Objectives;
using Content.Server.Roles;
using Content.Shared.Antag;
using Content.Shared.GameTicking;
using Content.Shared.GameTicking.Components;
using Content.Shared.GameTicking.Rules;
using Content.Shared.Mind;
using Content.Shared.Roles;
using Content.Shared.Station.Components;
using Content.Server.Station.Systems;
using Content.Server._Reserve.Heretic.Components;
using Content.Server._Goobstation.Objectives.Components;
using Content.Server.GameTicking.Rules.Components;
using Content.Shared._Shitcode.Heretic.Components;
using Content.Shared._Reserve.Heretic.Events;
using Content.Shared._Shitcode.Heretic.Systems;
using Content.Shared._Shitcode.Roles;
using Robust.Shared.Audio;
using Robust.Shared.Timing;

using System.Numerics;
using Robust.Shared.Prototypes;
using Content.Shared.Heretic;
using Content.Shared.Heretic.Prototypes;
using Content.Shared._Goobstation.Heretic.Components;
using Content.Goobstation.Common.Physics;
using Content.Server.Body.Systems;
using Content.Server.Antag;

using Content.Server.Heretic.EntitySystems;

namespace Content.Server.GameTicking.Rules;

/* Reserve: removed
public sealed class HereticRuleSystem : GameRuleSystem<HereticRuleComponent>
*/
public sealed partial class HereticRuleSystem : GameRuleSystem<HereticRuleComponent> // Reserve: Trauma heretic
{
/* Reserve: removed
    [Dependency] private readonly MindSystem _mind = default!;
    [Dependency] private readonly AntagSelectionSystem _antag = default!;
    [Dependency] private readonly SharedRoleSystem _role = default!;
    [Dependency] private readonly ObjectivesSystem _objective = default!;
    [Dependency] private readonly UserInterfaceSystem _ui = default!;
    [Dependency] private readonly IRobustRandom _rand = default!;
    // [Dependency] private readonly PopupSystem _popup = default!; // Reserve edit: Fix warnings
*/
    // Reserve start: Trauma heretic
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedHereticSystem _heretic = default!;
    [Dependency] private MindSystem _mind = default!;
    [Dependency] private AntagSelectionSystem _antag = default!;
    [Dependency] private SharedRoleSystem _role = default!;
    [Dependency] private ObjectivesSystem _objective = default!;
    [Dependency] private SharedUserInterfaceSystem _ui = default!;
    [Dependency] private StationSystem _station = default!;
    [Dependency] private GameTicker _ticker = default!;
    // Reserve end

/* Reserve: removed
    public static readonly SoundSpecifier BriefingSound =
*/
    private static readonly SoundSpecifier BriefingSound = // Reserve: Trauma heretic
        new SoundPathSpecifier("/Audio/_Goobstation/Heretic/Ambience/Antag/Heretic/heretic_gain.ogg");

/* Reserve: removed
    public static readonly SoundSpecifier BriefingSoundIntense =
        new SoundPathSpecifier("/Audio/_Goobstation/Heretic/Ambience/Antag/Heretic/heretic_gain_intense.ogg");
*/
    // Reserve start: Trauma heretic
    private static EntProtoId MindRole = "MindRoleHeretic";
    private static EntProtoId RealityShift = "EldritchInfluence";
    // Reserve end

/* Reserve: removed
    public static readonly ProtoId<CurrencyPrototype> Currency = "KnowledgePoint";
*/
    // Reserve start: Trauma heretic
    protected override void Started(EntityUid uid, HereticRuleComponent component, GameRuleComponent gameRule, GameRuleStartedEvent args)
    {
        base.Started(uid, component, gameRule, args);
    // Reserve end

        component.NextPassivePointUpdate = _timing.CurTime + component.PassivePointCooldown; // Reserve: Trauma heretic
    }

    // Reserve start: Trauma heretic
    protected override void ActiveTick(EntityUid uid, HereticRuleComponent component, GameRuleComponent gameRule, float frameTime)
    {
        base.ActiveTick(uid, component, gameRule, frameTime);

        var now = _timing.CurTime;

        if (now < component.NextPassivePointUpdate)
            return;

        component.NextPassivePointUpdate = now + component.PassivePointCooldown;

        for (var i = component.Minds.Count - 1; i >= 0; i--)
        {
            var mind = component.Minds[i];
            if (!TryComp<HereticComponent>(mind, out var heretic) || !TryComp<MindComponent>(mind, out var mindComp))
            {
                component.Minds.RemoveAt(i);
                continue;
            }

            _heretic.UpdateMindKnowledge((mind, heretic, mindComp), null, SharedHereticSystem.OneKnowledgePoint);
        }
    }

    [SubscribeLocalEvent]
    private void OnGetBriefing(Entity<HereticRoleComponent> ent, ref GetBriefingEvent args)
    {
        var uid = args.Mind.Comp.OwnedEntity;

        if (uid == null)
            return;

        var briefingShort = Loc.GetString("heretic-role-greeting-short");
        args.Append(briefingShort);
    }

    [SubscribeLocalEvent]
    private void OnAntagSelect(Entity<HereticRuleComponent> ent, ref AfterAntagEntitySelectedEvent args)
    {
        TryMakeHeretic(args.EntityUid, ent.Comp);
    // Reserve end

/* Reserve: removed
        if (!TryGetRandomStation(out var station))
*/
        // Reserve start: Trauma heretic
        SpawnInfluence(ent.Comp.RealityShiftPerHeretic);
    }

    public void SpawnInfluence(int amount)
    {
        if (amount <= 0 ||
            !TryGetRandomStation(out var station) ||
            GetStationMainGrid(Comp<StationDataComponent>(station.Value)) is not { } grid)
            return;

        for (var i = 0; i < amount; i++)
        {
            if (TryFindTileOnGrid(grid, out _, out var coords))
                Spawn(RealityShift, coords);
        }
    }
    // Reserve end

    public bool TryMakeHeretic(EntityUid target, HereticRuleComponent rule)
    {
        if (!_mind.TryGetMind(target, out var mindId, out var mind))
            return false;

        _role.MindAddRole(mindId, MindRole.Id, mind, true);

        // briefing
        if (HasComp<MetaDataComponent>(target))
        {
/* Reserve: removed
            var briefingShort = Loc.GetString("heretic-role-greeting-short");

*/
            _antag.SendBriefing(target, Loc.GetString("heretic-role-greeting-fluff"), Color.MediumPurple, null);
            _antag.SendBriefing(target, Loc.GetString("heretic-role-greeting"), Color.Red, BriefingSound);
/* Reserve: removed

            if (_role.MindHasRole<HereticRoleComponent>(mindId, out var mr))
                AddComp(mr.Value, new RoleBriefingComponent { Briefing = briefingShort }, overwrite: true);
*/
        }

        // heretic after role because it requires store on startup // Reserve: Trauma heretic
        EnsureComp<HereticComponent>(mindId);
/* Reserve: removed

        // add store
        var store = EnsureComp<StoreComponent>(mindId);
        foreach (var category in rule.StoreCategories)
        {
            store.Categories.Add(category);
        }
        store.CurrencyWhitelist.Add(Currency);
        store.Balance.Add(Currency, 2);
        store.Tree = rule.StoreTree;
*/

        rule.Minds.Add(mindId);

/* Reserve: removed
        _ui.SetUi(mindId, StoreUiKey.Key, new InterfaceData("StoreTreeBoundUserInterface", -1));
*/
        _ui.SetUi(mindId, HereticLivingHeartKey.Key, new InterfaceData("LivingHeartMenuBoundUserInterface", -1));

        return true;
    }

/* Reserve: removed
    public void OnTextPrepend(Entity<HereticRuleComponent> ent, ref ObjectivesTextPrependEvent args)
*/
    // Reserve start: Trauma heretic
    [SubscribeLocalEvent]
    private void OnTextPrepend(Entity<HereticRuleComponent> ent, ref ObjectivesTextPrependEvent args)
    // Reserve end
    {
        var sb = new StringBuilder();

        var mostKnowledge = 0f;
        var mostKnowledgeName = string.Empty;

        var query = EntityQueryEnumerator<HereticComponent, MindComponent>();
        while (query.MoveNext(out var mindId, out var heretic, out var mind))
        {
            var name = _objective.GetTitle((mindId, mind), Name(mind.OwnedEntity ?? mindId));
            if (_mind.TryGetObjectiveComp<HereticKnowledgeConditionComponent>(mindId, out var objective, mind))
            {
/* Reserve: removed
                if (objective.Researched > mostKnowledge)
                    mostKnowledge = objective.Researched;
*/
                // Reserve start: Trauma heretic
                if (objective.Researched > mostKnowledge)
                {
                    mostKnowledge = objective.Researched;
                    mostKnowledgeName = name;
                }
                // Reserve end
            }

            var message =
                $"roundend-prepend-heretic-ascension-{(heretic.Ascended ? "success" : heretic.CanAscend ? "fail" : "fail-owls")}";
            var str = Loc.GetString(message, ("name", name));
            sb.AppendLine(str);
        }

/* Reserve: removed
        sb.AppendLine("\n" + Loc.GetString("roundend-prepend-heretic-knowledge-named", ("name", mostKnowledgeName), ("number", mostKnowledge)));
*/
        // Reserve start: Trauma heretic
        sb.AppendLine("\n" + Loc.GetString("roundend-prepend-heretic-knowledge-named",
            ("name", mostKnowledgeName),
            ("number", mostKnowledge)));
        // Reserve end

        args.Text = sb.ToString();
    }

// Reserve start: Trauma heretic

    public void SpawnERTOnAscension()
    {
        var query = QueryActiveRules();
        while (query.MoveNext(out _, out _, out var rule, out _))
        {
            if (rule.HasAHereticAscended)
                continue;

            rule.HasAHereticAscended = true;
            _ticker.StartGameRule(rule.ERTEvent);
            break;
        }
    }

// Reserve end
}
