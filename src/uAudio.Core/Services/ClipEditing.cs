using uAudio.Core.Models;

namespace uAudio.Core.Services;

/// <summary>
/// Non-destructive range editing. Ported 1-to-1 from the WPF TrackRowControl
/// (cut/trim semantics are identical), but pure and testable: no UI, no providers.
/// </summary>
public static class ClipEditing
{
    private const double Epsilon = AppConstants.TimeComparisonEpsilonSeconds;

    /// <summary>Removes [start, end) from every clip, splitting clips that straddle the range.</summary>
    public static void Cut(TrackModel track, double start, double end)
    {
        ArgumentNullException.ThrowIfNull(track);
        (start, end) = Normalize(start, end);
        if (end - start <= Epsilon)
            return;

        var result = new List<AudioClip>();
        foreach (var clip in track.Clips.OrderBy(c => c.StartTime).ThenBy(c => c.Id))
        {
            if (clip.EndTime <= start + Epsilon || clip.StartTime >= end - Epsilon)
            {
                result.Add(clip.Clone());
                continue;
            }

            var leftEnd = Math.Min(clip.EndTime, start);
            if (leftEnd - clip.StartTime > Epsilon)
            {
                var left = clip.Clone();
                left.Id = Guid.NewGuid();
                left.Duration = leftEnd - clip.StartTime;
                result.Add(left);
            }

            var rightStart = Math.Max(clip.StartTime, end);
            if (clip.EndTime - rightStart > Epsilon)
            {
                var right = clip.Clone();
                right.Id = Guid.NewGuid();
                right.StartTime = rightStart;
                right.OffsetInFile = clip.OffsetInFile + (rightStart - clip.StartTime);
                right.Duration = clip.EndTime - rightStart;
                result.Add(right);
            }
        }

        track.Clips = result.Where(c => c.Duration > Epsilon).OrderBy(c => c.StartTime).ThenBy(c => c.Id).ToList();
    }

    /// <summary>Keeps only the parts of clips inside [start, end), discards the rest.</summary>
    public static void Trim(TrackModel track, double start, double end)
    {
        ArgumentNullException.ThrowIfNull(track);
        (start, end) = Normalize(start, end);
        if (end - start <= Epsilon)
            return;

        var result = new List<AudioClip>();
        foreach (var clip in track.Clips.OrderBy(c => c.StartTime).ThenBy(c => c.Id))
        {
            var intersectionStart = Math.Max(clip.StartTime, start);
            var intersectionEnd = Math.Min(clip.EndTime, end);
            if (intersectionEnd - intersectionStart <= Epsilon)
                continue;

            var trimmed = clip.Clone();
            trimmed.Id = Guid.NewGuid();
            trimmed.StartTime = intersectionStart;
            trimmed.OffsetInFile = clip.OffsetInFile + (intersectionStart - clip.StartTime);
            trimmed.Duration = intersectionEnd - intersectionStart;
            result.Add(trimmed);
        }

        track.Clips = result.OrderBy(c => c.StartTime).ThenBy(c => c.Id).ToList();
    }

    private static (double Start, double End) Normalize(double start, double end) =>
        (Math.Max(0d, Math.Min(start, end)), Math.Max(0d, Math.Max(start, end)));
}
