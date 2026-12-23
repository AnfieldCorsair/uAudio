namespace uAudio.Audio.Rendering;

/// <summary>Fixed-resolution waveform peaks computed once per decoded buffer (async, off the UI thread).</summary>
public static class PeakCalculator
{
    public static float[] Compute(AudioBuffer buffer, int peakCount)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        peakCount = Math.Clamp(peakCount, 1, 8192);

        var peaks = new float[peakCount];
        if (buffer.FrameCount == 0)
            return peaks;

        var framesPerPeak = Math.Max(1d, (double)buffer.FrameCount / peakCount);
        for (var peakIndex = 0; peakIndex < peakCount; peakIndex++)
        {
            var fromFrame = (long)(peakIndex * framesPerPeak);
            var toFrame = Math.Min(buffer.FrameCount, (long)((peakIndex + 1) * framesPerPeak));
            var max = 0f;
            for (var frame = fromFrame; frame < toFrame; frame++)
            {
                var index = (int)(frame * buffer.Channels);
                for (var channel = 0; channel < buffer.Channels; channel++)
                {
                    var value = Math.Abs(buffer.Samples[index + channel]);
                    if (value > max)
                        max = value;
                }
            }
            peaks[peakIndex] = max;
        }
        return peaks;
    }

    /// <summary>Peaks for the visible part of a clip (file offset + duration), sampled from whole-file peaks.</summary>
    public static float[] SliceForClip(float[] filePeaks, AudioBuffer buffer, double offsetInFile, double duration, int peakCount)
    {
        ArgumentNullException.ThrowIfNull(filePeaks);
        peakCount = Math.Max(1, peakCount);
        var result = new float[peakCount];
        if (filePeaks.Length == 0 || buffer.DurationSeconds <= 0d)
            return result;

        for (var i = 0; i < peakCount; i++)
        {
            var time = offsetInFile + duration * (i + 0.5d) / peakCount;
            var index = (int)(time / buffer.DurationSeconds * filePeaks.Length);
            result[i] = filePeaks[Math.Clamp(index, 0, filePeaks.Length - 1)];
        }
        return result;
    }
}
