namespace uAudio.Audio;

/// <summary>Decoded audio in memory, interleaved float samples at the output rate/format.</summary>
public sealed class AudioBuffer
{
    public AudioBuffer(float[] samples, int sampleRate, int channels)
    {
        ArgumentNullException.ThrowIfNull(samples);
        if (sampleRate <= 0) throw new ArgumentOutOfRangeException(nameof(sampleRate));
        if (channels <= 0) throw new ArgumentOutOfRangeException(nameof(channels));
        Samples = samples;
        SampleRate = sampleRate;
        Channels = channels;
    }

    public float[] Samples { get; }
    public int SampleRate { get; }
    public int Channels { get; }
    public long FrameCount => Channels == 0 ? 0 : Samples.Length / Channels;
    public double DurationSeconds => SampleRate == 0 ? 0 : (double)FrameCount / SampleRate;
}
