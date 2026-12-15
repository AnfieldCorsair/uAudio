namespace uAudio.Core.Models;

public sealed class ProjectDocument
{
    public int FormatVersion { get; set; } = AppConstants.ProjectFormatVersion;
    public string AppName { get; set; } = AppConstants.AppName;
    public double PixelsPerSecond { get; set; } = AppConstants.DefaultPixelsPerSecond;
    public bool EditAllTracks { get; set; }
    public double CurrentTime { get; set; }
    public List<TrackModel> Tracks { get; set; } = new();
    public DateTime SavedUtc { get; set; } = DateTime.UtcNow;

    public double Duration => Tracks.SelectMany(t => t.Clips).Select(c => c.EndTime).DefaultIfEmpty(0d).Max();

    public ProjectDocument Clone() => new()
    {
        FormatVersion = FormatVersion,
        AppName = AppName,
        PixelsPerSecond = PixelsPerSecond,
        EditAllTracks = EditAllTracks,
        CurrentTime = CurrentTime,
        SavedUtc = SavedUtc,
        Tracks = Tracks.Select(t => t.Clone()).ToList()
    };
}
