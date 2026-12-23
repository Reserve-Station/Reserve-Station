// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Goobstation.Common.Patrons;
using Content.Shared.Preferences.Loadouts;
using Content.Shared.Preferences.Loadouts.Effects;
using Content.Shared.Roles;
using Robust.Shared.Prototypes;

namespace Content.Shared._Reserve.Maecenas;

/// <summary>
/// Personal (ckey-restricted) perks: loadout items, OOC icons, ghosts and job titles.
/// Shared by the Maecenas menu and the Discord profile command.
/// </summary>
public static class MaecenasPersonal
{
    /// <summary>
    /// Saved personal ghost choice meaning the player picked the standard ghost.
    /// </summary>
    public const string DefaultGhost = "default";

    private const string LocalhostPrefix = "localhost@";

    public static bool MatchesCkey(IEnumerable<string> ckeys, string ckey)
    {
        if (ckey.StartsWith(LocalhostPrefix, StringComparison.OrdinalIgnoreCase))
            ckey = ckey[LocalhostPrefix.Length..];

        foreach (var test in ckeys)
        {
            if (string.Equals(test, ckey, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    public static List<string> GetPersonalItems(IPrototypeManager prototypes, string ckey)
    {
        return GetPersonalLoadouts(prototypes, ckey)
            .SelectMany(loadout => GetLoadoutItems(prototypes, loadout))
            .Distinct()
            .Select(id => prototypes.TryIndex<EntityPrototype>(id, out var entity) ? entity.Name : id)
            .Distinct()
            .ToList();
    }

    private static IEnumerable<LoadoutPrototype> GetPersonalLoadouts(IPrototypeManager prototypes, string ckey)
    {
        return prototypes.EnumeratePrototypes<LoadoutPrototype>()
            .Where(loadout => loadout.Effects.OfType<CkeyRequirementLoadoutEffect>().Any(effect => MatchesCkey(effect.Ckey, ckey)));
    }

    public static List<OocIconPrototype> GetPersonalOocIcons(IPrototypeManager prototypes, string ckey)
    {
        return prototypes.EnumeratePrototypes<OocIconPrototype>()
            .Where(icon => MatchesCkey(icon.Ckey, ckey))
            .OrderBy(icon => icon.ID)
            .ToList();
    }

    public static List<PersonalGhostPrototype> GetPersonalGhosts(IPrototypeManager prototypes, string ckey)
    {
        return prototypes.EnumeratePrototypes<PersonalGhostPrototype>()
            .Where(ghost => MatchesCkey(ghost.Ckey, ckey))
            .OrderBy(ghost => ghost.ID)
            .ToList();
    }

    /// <summary>
    /// Personal job titles of the ckey, only those usable for <paramref name="job"/> if it's given.
    /// </summary>
    public static List<JobAlternateTitlePrototype> GetPersonalJobTitles(IPrototypeManager prototypes, string ckey, JobPrototype? job = null)
    {
        return prototypes.EnumeratePrototypes<JobAlternateTitlePrototype>()
            .Where(title => title.IsPersonal && (job == null ? MatchesCkey(title.Ckey, ckey) : job.CanUseAlternateTitle(title, ckey)))
            .OrderBy(title => title.ID)
            .ToList();
    }

    /// <summary>
    /// Alternate titles the ckey can pick for a job: the job's own titles, then their personal ones.
    /// </summary>
    public static IEnumerable<ProtoId<JobAlternateTitlePrototype>> GetSelectableAlternateTitles(IPrototypeManager prototypes, JobPrototype job, string? ckey)
    {
        var titles = job.AlternateTitles.AsEnumerable();
        if (ckey == null)
            return titles;

        return titles.Concat(GetPersonalJobTitles(prototypes, ckey, job).Select(title => new ProtoId<JobAlternateTitlePrototype>(title.ID)));
    }

    /// <summary>
    /// Ghosts the player can pick: their personal ghosts, then ones unlocked by their tiers.
    /// </summary>
    public static List<PersonalGhostPrototype> GetAvailableGhosts(IPrototypeManager prototypes, string ckey, IReadOnlyCollection<ProtoId<PatronTierPrototype>> tiers)
    {
        var tierGhosts = prototypes.EnumeratePrototypes<PersonalGhostPrototype>()
            .Where(ghost => !MatchesCkey(ghost.Ckey, ckey) && ghost.Tiers.Any(tiers.Contains))
            .OrderBy(ghost => ghost.ID);

        return GetPersonalGhosts(prototypes, ckey).Concat(tierGhosts).ToList();
    }

    /// <summary>
    /// The ghost to show for a player: the saved choice if they can still use it,
    /// none if they chose the standard ghost, otherwise their first personal ghost (tier ghosts are never a default).
    /// </summary>
    public static PersonalGhostPrototype? ResolveGhost(IPrototypeManager prototypes, string ckey, IReadOnlyCollection<ProtoId<PatronTierPrototype>> tiers, string? selection)
    {
        if (selection == DefaultGhost)
            return null;

        if (selection != null && GetAvailableGhosts(prototypes, ckey, tiers).FirstOrDefault(ghost => ghost.ID == selection) is { } chosen)
            return chosen;

        return GetPersonalGhosts(prototypes, ckey).FirstOrDefault();
    }

    public static bool HasPersonalPerks(IPrototypeManager prototypes, string ckey)
    {
        return GetPersonalLoadouts(prototypes, ckey).Any()
               || prototypes.EnumeratePrototypes<OocIconPrototype>().Any(icon => MatchesCkey(icon.Ckey, ckey))
               || prototypes.EnumeratePrototypes<PersonalGhostPrototype>().Any(ghost => MatchesCkey(ghost.Ckey, ckey))
               || prototypes.EnumeratePrototypes<JobAlternateTitlePrototype>().Any(title => title.IsPersonal && MatchesCkey(title.Ckey, ckey));
    }

    /// <summary>
    /// One localized line per kind of personal perk the ckey has, without markup.
    /// </summary>
    public static List<string> GetPersonalLines(IPrototypeManager prototypes, string ckey)
    {
        var lines = new List<string>();

        var items = GetPersonalItems(prototypes, ckey);
        if (items.Count > 0)
            lines.Add(Loc.GetString("maecenas-personal-items", ("items", string.Join(", ", items))));

        var icons = GetPersonalOocIcons(prototypes, ckey);
        if (icons.Count > 0)
            lines.Add(Loc.GetString("maecenas-personal-ooc-icons", ("icons", string.Join(", ", icons.Select(icon => Loc.GetString(icon.Name))))));

        var ghosts = GetPersonalGhosts(prototypes, ckey);
        if (ghosts.Count > 0)
            lines.Add(Loc.GetString("maecenas-personal-ghosts", ("ghosts", string.Join(", ", ghosts.Select(ghost => Loc.GetString(ghost.Name))))));

        var titles = GetPersonalJobTitles(prototypes, ckey);
        if (titles.Count > 0)
            lines.Add(Loc.GetString("maecenas-personal-job-titles", ("titles", string.Join(", ", titles.Select(title => FormatJobTitle(prototypes, title))))));

        return lines;
    }

    private static string FormatJobTitle(IPrototypeManager prototypes, JobAlternateTitlePrototype title)
    {
        var name = title.LocalizedName(null);
        if (title.Jobs.Count == 0)
            return name;

        var jobs = title.Jobs.Select(job => prototypes.TryIndex(job, out var proto) ? proto.LocalizedName : job.Id);
        return $"{name} ({string.Join(", ", jobs)})";
    }

    private static IEnumerable<string> GetLoadoutItems(IPrototypeManager prototypes, LoadoutPrototype loadout)
    {
        var sources = new List<IEquipmentLoadout> { loadout };
        if (loadout.StartingGear is { } gearId && prototypes.TryIndex(gearId, out var gear))
            sources.Add(gear);

        foreach (var source in sources)
        {
            foreach (var item in source.Equipment.Values)
                yield return item.Id;
            foreach (var item in source.Storage.Values.SelectMany(items => items))
                yield return item.Id;
            foreach (var item in source.Inhand)
                yield return item.Id;
        }
    }
}
