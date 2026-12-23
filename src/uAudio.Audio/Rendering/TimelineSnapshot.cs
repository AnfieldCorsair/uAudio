namespace uAudio.Audio.Rendering;

public sealed record ClipRenderData(AudioBuffer Buffer, double StartTime, double OffsetInFile, double Duration)
{
    public double EndTime => StartTime + Duration;
}

public sealed record TrackRenderData(float Volume, bool IsMuted, IReadOnlyList<ClipRenderData> Clips);

/// <summary>Immutable render input. Swapped atomically so the audio thread never sees a half-edited project.</summary>
public sealed record TimelineSnapshot(IReadOnlyList<TrackRenderData> Tracks, double DurationSeconds)
{
    public static readonly TimelineSnapshot Empty = new(Array.Empty<TrackRenderData>(), 0d);
}
