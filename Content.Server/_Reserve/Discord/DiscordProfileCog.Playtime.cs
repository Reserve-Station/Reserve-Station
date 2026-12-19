// SPDX-FileCopyrightText: Made by Ceterai on GitHub for Reserve Station.
//
// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Content.Shared.Localizations;
using Content.Shared.Players.PlayTimeTracking;
using Content.Shared.Preferences;
using Content.Shared.Roles;
using Robust.Shared.Network;

namespace Content.Server._Reserve.Discord;

public sealed partial class DiscordProfileCog
{
    /// <summary>
    /// Gets a player's tracker times, preferring the in-memory values of a connected player (they include unsaved time).
    /// </summary>
    private async Task<Dictionary<string, TimeSpan>> GetPlayTimes(NetUserId userId)
    {
        if (_players.TryGetSessionById(userId, out var session)
            && _playTime.TryGetTrackerTimes(session, out var times))
            return new Dictionary<string, TimeSpan>(times);

        return await _playTime.GetTrackerTimesById(userId);
    }

    /// <summary>
    /// Appends overall and per-department playtime. When <paramref name="detailed"/> is set,
    /// also lists every job within a department and any trackers that don't belong to one.
    /// Jobs are named with the player's alternate titles where they picked one.
    /// </summary>
    private void AppendPlaytime(StringBuilder output, Dictionary<string, TimeSpan> times, PlayerPreferences? preferences, bool detailed)
    {
        output.AppendLine($"### {Loc.GetString("discord-profile-playtime")}");

        var overall = times.GetValueOrDefault(PlayTimeTrackingShared.TrackerOverall);
        if (overall <= TimeSpan.Zero)
        {
            output.AppendLine(Loc.GetString("discord-profile-no-playtime"));
            return;
        }

        output.AppendLine(Loc.GetString("discord-profile-playtime-overall",
            ("time", ContentLocalizationManager.FormatPlaytime(overall))));

        var profiles = GetProfilesForTitles(preferences);

        // Goob has a pseudo-job "Overall" on the overall tracker, so skip the non-role trackers.
        var trackerNames = new Dictionary<string, string>();
        foreach (var job in _prototypes.EnumeratePrototypes<JobPrototype>())
        {
            if (job.PlayTimeTracker == PlayTimeTrackingShared.TrackerOverall
                || job.PlayTimeTracker == PlayTimeTrackingShared.TrackerAdmin)
                continue;

            trackerNames.TryAdd(job.PlayTimeTracker, GetJobName(job, profiles));
        }

        // The detailed view lists every role anyway, so the favorite is only worth a line in the short one.
        if (!detailed)
        {
            var favorite = times
                .Where(pair => pair.Value > TimeSpan.Zero && trackerNames.ContainsKey(pair.Key))
                .OrderByDescending(pair => pair.Value)
                .FirstOrDefault();

            if (favorite.Key != null)
            {
                output.AppendLine(Loc.GetString("discord-profile-playtime-favorite",
                    ("job", trackerNames[favorite.Key]),
                    ("time", ContentLocalizationManager.FormatPlaytime(favorite.Value))));
            }
        }

        var departmentTrackers = new HashSet<string>();
        var departments = _prototypes.EnumeratePrototypes<DepartmentPrototype>()
            .Where(department => !department.EditorHidden)
            .Order(DepartmentUIComparer.Instance);

        foreach (var department in departments)
        {
            var jobs = new List<(string Name, TimeSpan Time)>();
            var seenTrackers = new HashSet<string>();
            foreach (var role in department.Roles)
            {
                if (!_prototypes.TryIndex(role, out var job))
                    continue;

                departmentTrackers.Add(job.PlayTimeTracker);
                if (!seenTrackers.Add(job.PlayTimeTracker)
                    || !times.TryGetValue(job.PlayTimeTracker, out var time)
                    || time <= TimeSpan.Zero)
                    continue;

                jobs.Add((GetJobName(job, profiles), time));
            }

            if (jobs.Count == 0)
                continue;

            var total = jobs.Aggregate(TimeSpan.Zero, (sum, job) => sum + job.Time);
            output.AppendLine(Loc.GetString("discord-profile-playtime-department",
                ("department", Loc.GetString(department.Name)),
                ("time", ContentLocalizationManager.FormatPlaytime(total))));

            if (!detailed)
                continue;

            foreach (var (name, time) in jobs.OrderByDescending(job => job.Time))
                AppendPlaytimeEntry(output, name, time);
        }

        if (!detailed)
            return;

        // Trackers outside of any department: jobs not listed in one, antag roles, etc.
        var others = times
            .Where(pair => pair.Value > TimeSpan.Zero
                           && pair.Key != PlayTimeTrackingShared.TrackerOverall
                           && pair.Key != PlayTimeTrackingShared.TrackerAdmin
                           && !departmentTrackers.Contains(pair.Key))
            .OrderByDescending(pair => pair.Value)
            .ToList();

        if (others.Count == 0)
            return;

        output.AppendLine(Loc.GetString("discord-profile-playtime-other"));
        foreach (var (tracker, time) in others)
            AppendPlaytimeEntry(output, trackerNames.GetValueOrDefault(tracker, tracker), time);
    }

    /// <summary>
    /// The player's humanoid characters to take alternate job titles from: the selected one first, then by slot.
    /// </summary>
    private static List<HumanoidCharacterProfile> GetProfilesForTitles(PlayerPreferences? preferences)
    {
        if (preferences == null)
            return [];

        return preferences.Characters
            .OrderBy(pair => pair.Key == preferences.SelectedCharacterIndex ? 0 : 1)
            .ThenBy(pair => pair.Key)
            .Select(pair => pair.Value)
            .OfType<HumanoidCharacterProfile>()
            .ToList();
    }

    /// <summary>
    /// A job's name, or the first alternate title the player picked for it on one of their characters.
    /// </summary>
    private string GetJobName(JobPrototype job, List<HumanoidCharacterProfile> profiles)
    {
        foreach (var profile in profiles)
        {
            if (profile.GetLocalizedAlternateTitle(job.ID, _prototypes, _configuration) is { } title)
                return title;
        }

        return job.LocalizedName;
    }

    private static void AppendPlaytimeEntry(StringBuilder output, string name, TimeSpan time)
    {
        output.AppendLine(Loc.GetString("discord-profile-playtime-job",
            ("job", name),
            ("time", ContentLocalizationManager.FormatPlaytime(time))));
    }
}
