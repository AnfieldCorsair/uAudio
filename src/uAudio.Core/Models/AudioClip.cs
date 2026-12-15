namespace uAudio.Core.Models;

public sealed class AudioClip
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string FilePath { get; set; } = string.Empty;
    public double StartTime { get; set; }
    public double OffsetInFile { get; set; }
    public double Duration { get; set; }

    public double EndTime => StartTime + Duration;

    public AudioClip Clone() => new()
    {
        Id = Id,
        FilePath = FilePath,
        StartTime = StartTime,
        OffsetInFile = OffsetInFile,
        Duration = Duration
    };
}
