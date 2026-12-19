// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Examine;
using Content.Shared.GameTicking;
using Robust.Shared.Utility;

namespace Content.Shared._Reserve.PersonalizedItem;

public sealed class PersonalizedItemSystem : EntitySystem
{
    private EntityQuery<PersonalizedItemComponent> _itemQuery;

    public override void Initialize()
    {
        base.Initialize();

        _itemQuery = GetEntityQuery<PersonalizedItemComponent>();

        SubscribeLocalEvent<PlayerSpawnCompleteEvent>(OnPlayerSpawn);
        SubscribeLocalEvent<PersonalizedItemComponent, ExaminedEvent>(OnExamined);
    }

    private void OnPlayerSpawn(PlayerSpawnCompleteEvent ev)
    {
        PersonalizeItems(ev.Mob);
    }

    /// <summary>
    /// Writes the mob's name on every unnamed personalized item it carries, including items inside its bags.
    /// </summary>
    public void PersonalizeItems(EntityUid mob)
    {
        // An exception here would abort the whole round start, and another spawn handler could have deleted the mob already.
        if (TerminatingOrDeleted(mob))
            return;

        PersonalizeContents(mob, Name(mob));
    }

    private void PersonalizeContents(EntityUid uid, string name)
    {
        var children = Transform(uid).ChildEnumerator;
        while (children.MoveNext(out var child))
        {
            if (_itemQuery.TryComp(child, out var item) && item.OwnerName == null)
            {
                item.OwnerName = name;
                Dirty(child, item);
            }

            PersonalizeContents(child, name);
        }
    }

    private void OnExamined(Entity<PersonalizedItemComponent> ent, ref ExaminedEvent args)
    {
        if (!args.IsInDetailsRange || ent.Comp.OwnerName is not { } name)
            return;

        args.PushMarkup(Loc.GetString(ent.Comp.ExamineText, ("name", FormattedMessage.EscapeText(name))));
    }
}
