// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Shared._Reserve.Maecenas; // Reserve edit: Maecenas System
using Content.Shared.CCVar;
using Content.Shared.Preferences;
using Robust.Shared.Configuration;
using Robust.Shared.Enums;
using Robust.Shared.Prototypes;
using Robust.Shared.Serialization;

namespace Content.Shared.Roles;

[Prototype]
public sealed partial class JobAlternateTitlePrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField]
    public string Name = default!;

    [DataField]
    public string? FemaleName = default!;

    [DataField]
    public string? MaleName = default!;

    public string LocalizedName(Gender? gender)
    {
        switch (gender)
        {
            case Gender.Female:
                return Loc.GetString(FemaleName ?? Name);
            case Gender.Male:
                return Loc.GetString(MaleName ?? Name);
            default:
                return Loc.GetString(Name);
        }
    }

    /// <summary>
    /// All localized variants of this title, regardless of gender.
    /// </summary>
    public IEnumerable<string> AllLocalizedNames()
    {
        var neutral = Loc.GetString(Name);
        yield return neutral;

        if (FemaleName != null && Loc.GetString(FemaleName) is var female && female != neutral)
            yield return female;

        if (MaleName != null && Loc.GetString(MaleName) is var male && male != neutral)
            yield return male;
    }

    [DataField]
    public HashSet<JobRequirement>? Requirements;

    // Reserve edit start: Maecenas System
    /// <summary>
    /// Ckeys this title is personal to. A personal title isn't listed in a job's alternate titles,
    /// it's offered to these ckeys for every job in <see cref="Jobs"/>.
    /// </summary>
    [DataField]
    public List<string> Ckey = new();

    /// <summary>
    /// Jobs a personal title can be picked for. Empty means every job.
    /// </summary>
    [DataField]
    public List<ProtoId<JobPrototype>> Jobs = new();

    public bool IsPersonal => Ckey.Count > 0;
    // Reserve edit end: Maecenas System
}

/// <summary>
/// An alternate job title selected by a character, sent over the network so it can be localized on the client.
/// </summary>
[Serializable, NetSerializable]
public readonly record struct AlternateJobTitle(ProtoId<JobAlternateTitlePrototype> Id, Gender Gender)
{
    public string? Localize(IPrototypeManager prototypes)
    {
        return prototypes.TryIndex(Id, out var proto) ? proto.LocalizedName(Gender) : null;
    }
}

public static class JobAlternateTitleExtensions
{
    // Reserve edit start: Maecenas System
    /// <summary>
    /// Whether the title can be picked for this job: one of the job's alternate titles,
    /// or a personal title allowed for it and, if <paramref name="ckey"/> is given, belonging to that ckey.
    /// </summary>
    public static bool CanUseAlternateTitle(this JobPrototype job, JobAlternateTitlePrototype title, string? ckey = null)
    {
        if (job.AlternateTitles.Contains(title.ID))
            return true;

        if (!title.IsPersonal || title.Jobs.Count > 0 && !title.Jobs.Contains(job.ID))
            return false;

        return ckey == null || MaecenasPersonal.MatchesCkey(title.Ckey, ckey);
    }
    // Reserve edit end: Maecenas System

    /// <summary>
    /// Gets the alternate title the profile selected for this job,
    /// or null if none is selected, it doesn't belong to the job, or alternate titles are disabled.
    /// </summary>
    public static AlternateJobTitle? TryGetAlternateTitle(
        this HumanoidCharacterProfile? profile,
        ProtoId<JobPrototype> job,
        IPrototypeManager prototypes,
        IConfigurationManager cfg)
    {
        if (profile == null || !cfg.GetCVar(CCVars.ICAlternateJobTitlesEnable))
            return null;

        if (!profile.JobAlternateTitles.TryGetValue(job, out var altTitleId)
            || !prototypes.TryIndex(job, out var jobProto)
            || !prototypes.TryIndex(altTitleId, out var altTitle) // Reserve edit: Maecenas System
            || !jobProto.CanUseAlternateTitle(altTitle)) // Reserve edit: Maecenas System
            return null;

        return new AlternateJobTitle(altTitleId, profile.Gender);
    }

    /// <summary>
    /// Gets the localized alternate title the profile selected for this job,
    /// or null if none is selected, it doesn't belong to the job, or alternate titles are disabled.
    /// Used for ID cards, PDAs and station records (crew manifest).
    /// </summary>
    public static string? GetLocalizedAlternateTitle(
        this HumanoidCharacterProfile? profile,
        ProtoId<JobPrototype> job,
        IPrototypeManager prototypes,
        IConfigurationManager cfg)
    {
        return profile.TryGetAlternateTitle(job, prototypes, cfg)?.Localize(prototypes);
    }

    /// <summary>
    /// Checks whether a (localized) job title, e.g. from an ID card, matches this job's name or any of its alternate titles.
    /// </summary>
    public static bool MatchesJobTitle(this JobPrototype job, string? title, IPrototypeManager prototypes)
    {
        if (string.IsNullOrWhiteSpace(title))
            return false;

        if (job.LocalizedName == title)
            return true;

        foreach (var altTitleId in job.AlternateTitles)
        {
            if (prototypes.TryIndex(altTitleId, out var altTitle) && altTitle.AllLocalizedNames().Contains(title))
                return true;
        }

        // Reserve edit start: Maecenas System
        // Personal titles for every job can't tell which job it is, so only ones listing jobs count.
        foreach (var personal in prototypes.EnumeratePrototypes<JobAlternateTitlePrototype>())
        {
            if (personal.IsPersonal && personal.Jobs.Contains(job.ID) && personal.AllLocalizedNames().Contains(title))
                return true;
        }
        // Reserve edit end: Maecenas System

        return false;
    }
}
