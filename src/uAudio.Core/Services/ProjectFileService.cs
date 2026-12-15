using System.Text.Json;
using System.Text.Json.Serialization;
using uAudio.Core.Models;

namespace uAudio.Core.Services;

public sealed record ProjectLoadResult(ProjectDocument Project, IReadOnlyList<string> MissingFiles, bool ImportedFromLegacyFormat);

/// <summary>
/// Project persistence. Format v2 is written; format v1 (WPF version) is still
/// readable on load and transparently upgraded — the user allowed breaking the
/// format, but silently losing old projects would be a worse break.
/// On-disk clip DTO carries IsRelativePath; the in-memory document always holds absolute paths.
/// </summary>
public sealed class ProjectFileService
{
    internal static readonly JsonSerializerOptions SerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    private sealed class PersistedProject
    {
        public int FormatVersion { get; set; }
        public string AppName { get; set; } = AppConstants.AppName;
        public double PixelsPerSecond { get; set; }
        public bool EditAllTracks { get; set; }
        public double CurrentTime { get; set; }
        public DateTime SavedUtc { get; set; }
        public List<PersistedTrack> Tracks { get; set; } = new();
    }

    private sealed class PersistedTrack
    {
        // v2 name; "trackName" from v1 is mapped through the alias below.
        public string Name { get; set; } = string.Empty;
        [JsonPropertyName("trackName")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? LegacyTrackName { get; set; }
        public float Volume { get; set; } = AppConstants.DefaultVolume;
        public bool IsMuted { get; set; }
        public List<PersistedClip> Clips { get; set; } = new();
    }

    private sealed class PersistedClip
    {
        public Guid Id { get; set; } = Guid.NewGuid();
        public string FilePath { get; set; } = string.Empty;
        public bool IsRelativePath { get; set; }
        public double StartTime { get; set; }
        public double OffsetInFile { get; set; }
        public double Duration { get; set; }
    }

    public void Save(string projectFilePath, ProjectDocument project)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectFilePath);
        ArgumentNullException.ThrowIfNull(project);

        var fullProjectPath = Path.GetFullPath(projectFilePath);
        var projectDirectory = Path.GetDirectoryName(fullProjectPath)
            ?? throw new InvalidOperationException("Project directory could not be resolved.");
        Directory.CreateDirectory(projectDirectory);

        var persisted = ToPersisted(project, projectDirectory);
        persisted.SavedUtc = DateTime.UtcNow;

        // Atomic replace so a crash mid-save cannot truncate the previous project.
        var tempPath = fullProjectPath + ".tmp";
        File.WriteAllText(tempPath, JsonSerializer.Serialize(persisted, SerializerOptions));
        File.Move(tempPath, fullProjectPath, overwrite: true);
    }

    public ProjectLoadResult Load(string projectFilePath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(projectFilePath);

        var fullProjectPath = Path.GetFullPath(projectFilePath);
        if (!File.Exists(fullProjectPath))
            throw new FileNotFoundException("Project file not found.", fullProjectPath);

        var persisted = JsonSerializer.Deserialize<PersistedProject>(File.ReadAllText(fullProjectPath), SerializerOptions)
            ?? throw new InvalidOperationException("Project file is empty or invalid.");
        if (persisted.FormatVersion is not (AppConstants.LegacyProjectFormatVersion or AppConstants.ProjectFormatVersion))
            throw new InvalidOperationException($"Unsupported project format version: {persisted.FormatVersion}");

        var projectDirectory = Path.GetDirectoryName(fullProjectPath) ?? Directory.GetCurrentDirectory();
        var missingFiles = new List<string>();

        var document = new ProjectDocument
        {
            FormatVersion = AppConstants.ProjectFormatVersion,
            AppName = string.IsNullOrWhiteSpace(persisted.AppName) ? AppConstants.AppName : persisted.AppName,
            PixelsPerSecond = Math.Clamp(persisted.PixelsPerSecond, AppConstants.MinPixelsPerSecond, AppConstants.MaxPixelsPerSecond),
            EditAllTracks = persisted.EditAllTracks,
            CurrentTime = Math.Max(0d, persisted.CurrentTime),
            SavedUtc = persisted.SavedUtc,
            Tracks = persisted.Tracks.Select(track => new TrackModel
            {
                Name = track.Name is { Length: > 0 } ? track.Name : track.LegacyTrackName ?? string.Empty,
                Volume = Math.Clamp(track.Volume, AppConstants.MinVolume, AppConstants.MaxVolume),
                IsMuted = track.IsMuted,
                Clips = track.Clips.Select(clip =>
                {
                    var resolvedPath = ResolveClipPath(projectDirectory, clip.FilePath, clip.IsRelativePath);
                    if (!string.IsNullOrWhiteSpace(resolvedPath) && !File.Exists(resolvedPath))
                        missingFiles.Add(resolvedPath);

                    return new AudioClip
                    {
                        Id = clip.Id == Guid.Empty ? Guid.NewGuid() : clip.Id,
                        FilePath = resolvedPath,
                        StartTime = clip.StartTime,
                        OffsetInFile = clip.OffsetInFile,
                        Duration = clip.Duration
                    };
                }).ToList()
            }).ToList()
        };

        return new ProjectLoadResult(
            document,
            missingFiles.Where(p => !string.IsNullOrWhiteSpace(p)).Distinct(PathComparer.Instance).OrderBy(p => p, PathComparer.Instance).ToList(),
            ImportedFromLegacyFormat: persisted.FormatVersion == AppConstants.LegacyProjectFormatVersion);
    }

    /// <summary>Stable fingerprint of the editable state, ignoring playback position and save time.</summary>
    public string CreateStateSignature(ProjectDocument project)
    {
        ArgumentNullException.ThrowIfNull(project);
        var normalized = project.Clone();
        normalized.CurrentTime = 0d;
        normalized.SavedUtc = DateTime.MinValue;
        normalized.PixelsPerSecond = Math.Round(normalized.PixelsPerSecond, 3);
        foreach (var clip in normalized.Tracks.SelectMany(t => t.Clips))
        {
            clip.FilePath = NormalizePath(clip.FilePath);
            clip.StartTime = Math.Round(clip.StartTime, 6);
            clip.OffsetInFile = Math.Round(clip.OffsetInFile, 6);
            clip.Duration = Math.Round(clip.Duration, 6);
        }
        return JsonSerializer.Serialize(normalized, SerializerOptions);
    }

    private static PersistedProject ToPersisted(ProjectDocument project, string projectDirectory) => new()
    {
        FormatVersion = AppConstants.ProjectFormatVersion,
        AppName = string.IsNullOrWhiteSpace(project.AppName) ? AppConstants.AppName : project.AppName,
        PixelsPerSecond = Math.Clamp(project.PixelsPerSecond, AppConstants.MinPixelsPerSecond, AppConstants.MaxPixelsPerSecond),
        EditAllTracks = project.EditAllTracks,
        CurrentTime = Math.Max(0d, project.CurrentTime),
        SavedUtc = project.SavedUtc,
        Tracks = project.Tracks.Select(track => new PersistedTrack
        {
            Name = track.Name ?? string.Empty,
            Volume = Math.Clamp(track.Volume, AppConstants.MinVolume, AppConstants.MaxVolume),
            IsMuted = track.IsMuted,
            Clips = track.Clips.Select(clip =>
            {
                var (storedPath, isRelative) = CreateStoredClipPath(projectDirectory, clip.FilePath);
                return new PersistedClip
                {
                    Id = clip.Id,
                    FilePath = storedPath,
                    IsRelativePath = isRelative,
                    StartTime = clip.StartTime,
                    OffsetInFile = clip.OffsetInFile,
                    Duration = clip.Duration
                };
            }).ToList()
        }).ToList()
    };

    private static (string StoredPath, bool IsRelative) CreateStoredClipPath(string projectDirectory, string clipPath)
    {
        if (string.IsNullOrWhiteSpace(clipPath) || !Path.IsPathFullyQualified(clipPath))
            return (clipPath ?? string.Empty, false);

        var relativePath = Path.GetRelativePath(projectDirectory, Path.GetFullPath(clipPath));
        // Only store relative when it does not escape to another root/drive ("..\" within same tree is fine).
        return Path.IsPathFullyQualified(relativePath) ? (clipPath, false) : (relativePath, true);
    }

    private static string ResolveClipPath(string projectDirectory, string clipPath, bool isRelativePath)
    {
        if (string.IsNullOrWhiteSpace(clipPath))
            return string.Empty;
        return NormalizePath(isRelativePath ? Path.Combine(projectDirectory, clipPath) : clipPath);
    }

    internal static string NormalizePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return string.Empty;
        try
        {
            return Path.GetFullPath(path);
        }
        catch (Exception ex)
        {
            AppLogger.Warning($"Could not normalize project path: {path}", ex);
            return path.Trim();
        }
    }

    /// <summary>Path equality that respects the host filesystem (fix for the WPF version's blanket OrdinalIgnoreCase).</summary>
    internal sealed class PathComparer : IEqualityComparer<string>, IComparer<string>
    {
        public static readonly PathComparer Instance = new();
        private static StringComparison Comparison => OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        public bool Equals(string? x, string? y) => string.Equals(x, y, Comparison);
        public int GetHashCode(string obj) => obj.GetHashCode(Comparison);
        public int Compare(string? x, string? y) => string.Compare(x, y, Comparison);
    }
}
