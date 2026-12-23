using uAudio.Core;

namespace uAudio.Audio.Rendering;

/// <summary>
/// Sample-accurate offline/real-time mixer. All buffers are pre-decoded at the
/// output format, so rendering is pure copying with per-track gain — the role
/// NAudio's MixingSampleProvider + TrackSampleProvider played in the WPF version,
/// minus per-read file I/O, seeking heuristics and provider rebuilds.
/// </summary>
public sealed class MixerRenderer
{
    public int SampleRate { get; } = AppConstants.OutputSampleRate;
    public int Channels { get; } = AppConstants.OutputChannelCount;

    /// <summary>Renders frames [startFrame, startFrame + frameCount) of the snapshot into an interleaved buffer.</summary>
    public void Render(TimelineSnapshot snapshot, long startFrame, Span<float> output)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        output.Clear();
        if (snapshot.Tracks.Count == 0 || output.Length == 0)
            return;

        var frameCount = output.Length / Channels;
        var startSeconds = (double)startFrame / SampleRate;
        var endSeconds = startSeconds + (double)frameCount / SampleRate;

        foreach (var track in snapshot.Tracks)
        {
            if (track.IsMuted || track.Volume <= 0f)
                continue;

            foreach (var clip in track.Clips)
            {
                if (clip.EndTime <= startSeconds || clip.StartTime >= endSeconds)
                    continue;

                RenderClip(clip, track.Volume, startFrame, output);
            }
        }
    }

    private void RenderClip(ClipRenderData clip, float volume, long outputStartFrame, Span<float> output)
    {
        var buffer = clip.Buffer;
        var outputFrameCount = output.Length / Channels;

        var clipStartFrame = (long)Math.Round(clip.StartTime * SampleRate);
        var clipEndFrame = clipStartFrame + (long)Math.Round(clip.Duration * SampleRate);
        var fromFrame = Math.Max(clipStartFrame, outputStartFrame);
        var toFrame = Math.Min(clipEndFrame, outputStartFrame + outputFrameCount);
        if (toFrame <= fromFrame)
            return;

        var sourceStartFrame = (long)Math.Round(clip.OffsetInFile * SampleRate) + (fromFrame - clipStartFrame);
        for (var frame = fromFrame; frame < toFrame; frame++)
        {
            var sourceFrame = sourceStartFrame + (frame - fromFrame);
            if (sourceFrame < 0 || sourceFrame >= buffer.FrameCount)
                continue;

            var sourceIndex = (int)(sourceFrame * Channels);
            var targetIndex = (int)((frame - outputStartFrame) * Channels);
            for (var channel = 0; channel < Channels; channel++)
            {
                var sourceChannel = Math.Min(channel, buffer.Channels - 1);
                output[targetIndex + channel] += buffer.Samples[sourceIndex + sourceChannel] * volume;
            }
        }
    }
}
