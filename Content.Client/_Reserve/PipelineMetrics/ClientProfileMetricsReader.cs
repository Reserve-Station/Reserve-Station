using System.Globalization;
using System.IO;
using System.Text;
using Content.Shared._Reserve.PipelineMetrics;
using Nett;
using Robust.Shared.ContentPack;
using Robust.Shared.Utility;

namespace Content.Client._Reserve.PipelineMetrics;

/// <summary>
/// Read-only snapshot of persisted UserData configuration and asset metadata.
/// </summary>
public sealed class ClientProfileMetricsSnapshot
{
    public bool HasProfileData { get; init; }
    public string KeymapDigest { get; init; } = string.Empty;
    public string SettingsDigest { get; init; } = string.Empty;
    public string ServerMarkersDigest { get; init; } = string.Empty;
    public int ServerMarkersCount { get; init; }
    public string LocalAssetsDigest { get; init; } = string.Empty;
}

/// <summary>
/// Reads UserData keybinds, settings, changelog markers, and local asset metadata digests.
/// </summary>
public sealed class ClientProfileMetricsReader
{
    private const string ChangelogPrefix = "changelog_last_seen_";
    private const int MaxAssetEntries = 2000;
    private const int MaxAssetDirectoryDepth = 16;
    private const int MaxAssetDirectoriesVisited = 512;

    private static readonly ResPath KeybindsPath = new("/keybinds.yml");
    private static readonly ResPath ConfigPath = new("/client_config.toml");

    private static readonly string[] AssetDirectoryNames =
    {
        "Screenshots",
        "Replays",
        "Soundfonts",
    };

    private readonly IResourceManager _resource;
    private readonly ISawmill _sawmill;

    public ClientProfileMetricsReader(IResourceManager resource, ISawmill sawmill)
    {
        _resource = resource;
        _sawmill = sawmill;
    }

    public ClientProfileMetricsSnapshot Collect(string salt, string currentServerId)
    {
        var userData = _resource.UserData;

        var (hasKeybinds, keymapDigest) = ReadKeymapDigest(userData, salt);
        var (hasConfig, settingsDigest) = ReadSettingsDigest(userData, salt);
        var (hasAnyChangelog, serverMarkersDigest, serverMarkersCount) =
            ReadServerMarkers(userData, salt, currentServerId);
        var localAssetsDigest = ReadLocalAssetsDigest(userData, salt);

        return new ClientProfileMetricsSnapshot
        {
            HasProfileData = hasKeybinds || hasConfig || hasAnyChangelog,
            KeymapDigest = keymapDigest,
            SettingsDigest = settingsDigest,
            ServerMarkersDigest = serverMarkersDigest,
            ServerMarkersCount = serverMarkersCount,
            LocalAssetsDigest = localAssetsDigest,
        };
    }

    private (bool Exists, string Digest) ReadKeymapDigest(IWritableDirProvider userData, string salt)
    {
        try
        {
            if (!userData.Exists(KeybindsPath) || userData.IsDir(KeybindsPath))
                return (false, string.Empty);

            var bytes = ReadAllBytesShared(userData, KeybindsPath);
            if (bytes.Length == 0)
                return (true, string.Empty);

            return (true, PipelineDigestHelper.ComputeBlake2BHex(bytes, Encoding.UTF8.GetBytes(salt)));
        }
        catch (Exception ex)
        {
            _sawmill.Debug($"ClientProfileMetricsReader keymap read failed: {ex.Message}");
            return (false, string.Empty);
        }
    }

    private (bool Exists, string Digest) ReadSettingsDigest(IWritableDirProvider userData, string salt)
    {
        try
        {
            if (!userData.Exists(ConfigPath) || userData.IsDir(ConfigPath))
                return (false, string.Empty);

            var text = ReadAllTextShared(userData, ConfigPath);
            if (string.IsNullOrWhiteSpace(text))
                return (true, string.Empty);

            var canonicalLines = ExtractSettingsLines(text);
            if (canonicalLines.Count == 0)
                return (true, string.Empty);

            canonicalLines.Sort(StringComparer.Ordinal);
            var digest = PipelineDigestHelper.ComputeBlake2BHex(string.Join('\n', canonicalLines), salt);
            return (true, digest);
        }
        catch (Exception ex)
        {
            _sawmill.Debug($"ClientProfileMetricsReader settings read failed: {ex.Message}");
            return (false, string.Empty);
        }
    }

    private static List<string> ExtractSettingsLines(string tomlText)
    {
        var lines = new List<string>();

        try
        {
            var table = Toml.ReadString(tomlText);
            FlattenDictionary(table.ToDictionary(), string.Empty, lines);
            return lines;
        }
        catch
        {
            lines.Clear();
            var currentSection = string.Empty;
            using var reader = new StringReader(tomlText);
            while (reader.ReadLine() is { } rawLine)
            {
                var line = rawLine.Trim();
                if (line.Length == 0 || line.StartsWith('#'))
                    continue;

                if (line.StartsWith('[') && line.EndsWith(']'))
                {
                    currentSection = line[1..^1].Trim();
                    continue;
                }

                var eqIdx = line.IndexOf('=');
                if (eqIdx <= 0)
                    continue;

                var key = line[..eqIdx].Trim();
                var fullKey = string.IsNullOrEmpty(currentSection) ? key : $"{currentSection}.{key}";
                if (IsCacheRevisionKey(fullKey))
                    continue;

                lines.Add($"{fullKey}={line[(eqIdx + 1)..].Trim()}");
            }

            return lines;
        }
    }

    private static void FlattenDictionary(Dictionary<string, object> dict, string prefix, List<string> output)
    {
        foreach (var pair in dict)
        {
            var fullKey = string.IsNullOrEmpty(prefix) ? pair.Key : $"{prefix}.{pair.Key}";
            if (IsCacheRevisionKey(fullKey))
                continue;

            FlattenValue(pair.Value, fullKey, output);
        }
    }

    private static void FlattenValue(object? value, string fullKey, List<string> output)
    {
        switch (value)
        {
            case Dictionary<string, object> subDict:
                FlattenDictionary(subDict, fullKey, output);
                break;
            case Array array:
                var serialized = new List<string>(array.Length);
                for (var i = 0; i < array.Length; i++)
                {
                    var elem = array.GetValue(i);
                    if (elem is Dictionary<string, object> elemDict)
                    {
                        FlattenDictionary(elemDict, $"{fullKey}[{i}]", output);
                    }
                    else
                    {
                        serialized.Add(FormatScalar(elem));
                    }
                }

                if (serialized.Count > 0 || array.Length == 0)
                    output.Add($"{fullKey}=[{string.Join(',', serialized)}]");
                break;
            default:
                output.Add($"{fullKey}={FormatScalar(value)}");
                break;
        }
    }

    private static string FormatScalar(object? value)
    {
        return value switch
        {
            null => string.Empty,
            string s => s,
            IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString() ?? string.Empty,
        };
    }

    private static bool IsCacheRevisionKey(string fullKey)
    {
        return string.Equals(fullKey, PipelineMetricsCVars.HudCacheRevisionTag.Name, StringComparison.OrdinalIgnoreCase) ||
               string.Equals(fullKey, PipelineMetricsCVars.AudioDspCalibrationTag.Name, StringComparison.OrdinalIgnoreCase);
    }

    private (bool HasAnyChangelog, string OtherDigest, int OtherCount) ReadServerMarkers(
        IWritableDirProvider userData,
        string salt,
        string currentServerId)
    {
        var hasAny = false;
        var otherEntries = new List<string>();

        try
        {
            foreach (var entry in userData.DirectoryEntries(ResPath.Root))
            {
                if (!entry.StartsWith(ChangelogPrefix, StringComparison.Ordinal))
                    continue;

                var path = new ResPath($"/{entry}");
                if (userData.IsDir(path))
                    continue;

                hasAny = true;

                var serverId = entry[ChangelogPrefix.Length..];
                if (string.Equals(serverId, currentServerId, StringComparison.Ordinal))
                    continue;

                var val = ReadAllTextShared(userData, path).Trim();
                otherEntries.Add($"{serverId}={val}");
            }
        }
        catch (Exception ex)
        {
            _sawmill.Debug($"ClientProfileMetricsReader server marker scan failed: {ex.Message}");
        }

        if (otherEntries.Count == 0)
            return (hasAny, string.Empty, 0);

        otherEntries.Sort(StringComparer.Ordinal);
        var digest = PipelineDigestHelper.ComputeBlake2BHex(string.Join('\n', otherEntries), salt);
        return (hasAny, digest, otherEntries.Count);
    }

    private string ReadLocalAssetsDigest(IWritableDirProvider userData, string salt)
    {
        var metadata = new List<string>();

        try
        {
            var matchedDirs = new SortedSet<string>(StringComparer.Ordinal);

            foreach (var rootEntry in userData.DirectoryEntries(ResPath.Root))
            {
                foreach (var targetName in AssetDirectoryNames)
                {
                    if (!string.Equals(rootEntry, targetName, StringComparison.OrdinalIgnoreCase))
                        continue;

                    var dirPath = new ResPath($"/{rootEntry}");
                    if (userData.IsDir(dirPath))
                        matchedDirs.Add(rootEntry);
                }
            }

            foreach (var dirName in matchedDirs)
            {
                var rootDirPath = new ResPath($"/{dirName}");
                var canonicalPrefix = dirName.ToLowerInvariant();
                CollectDirectoryMetadata(userData, rootDirPath, canonicalPrefix, metadata);
            }
        }
        catch (Exception ex)
        {
            _sawmill.Debug($"ClientProfileMetricsReader asset scan failed: {ex.Message}");
        }

        if (metadata.Count == 0)
            return string.Empty;

        metadata.Sort(StringComparer.Ordinal);
        return PipelineDigestHelper.ComputeBlake2BHex(string.Join('\n', metadata), salt);
    }

    private static void CollectDirectoryMetadata(
        IWritableDirProvider userData,
        ResPath rootDirPath,
        string canonicalPrefix,
        List<string> metadata)
    {
        var pending = new Stack<(ResPath Path, string RelPath, int Depth)>();
        var visitedDirs = new HashSet<ResPath>();
        var directoriesVisited = 0;
        pending.Push((rootDirPath, string.Empty, 0));

        while (pending.Count > 0)
        {
            if (metadata.Count >= MaxAssetEntries || directoriesVisited >= MaxAssetDirectoriesVisited)
                return;

            var (currentPath, currentRel, depth) = pending.Pop();
            if (!visitedDirs.Add(currentPath))
                continue;

            directoriesVisited++;

            var entries = new List<string>();
            foreach (var entry in userData.DirectoryEntries(currentPath))
            {
                entries.Add(entry);
            }

            entries.Sort(StringComparer.Ordinal);
            for (var i = entries.Count - 1; i >= 0; i--)
            {
                var entry = entries[i];
                var childPath = currentPath / entry;
                var childRel = string.IsNullOrEmpty(currentRel) ? $"/{entry}" : $"{currentRel}/{entry}";

                if (userData.IsDir(childPath))
                {
                    if (depth + 1 < MaxAssetDirectoryDepth)
                        pending.Push((childPath, childRel, depth + 1));
                    continue;
                }

                if (metadata.Count >= MaxAssetEntries)
                    return;

                try
                {
                    using var stream = userData.Open(childPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
                    var length = stream.Length;
                    metadata.Add($"{canonicalPrefix}{childRel}|{length}");
                }
                catch
                {
                    // Skip exclusively locked files.
                }
            }
        }
    }

    private static byte[] ReadAllBytesShared(IWritableDirProvider userData, ResPath path)
    {
        using var stream = userData.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var ms = new MemoryStream();
        stream.CopyTo(ms);
        return ms.ToArray();
    }

    private static string ReadAllTextShared(IWritableDirProvider userData, ResPath path)
    {
        using var stream = userData.Open(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        using var reader = new StreamReader(stream, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
