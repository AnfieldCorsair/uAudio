namespace uAudio.Audio.Tests;

internal static class WavFixture
{
    /// <summary>Writes a 16-bit PCM sine WAV and returns its path.</summary>
    public static string WriteSineWav(string directory, string fileName, int sampleRate = 22050, int channels = 1, double seconds = 1, double frequency = 440, double amplitude = 0.366)
    {
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, fileName);
        var frames = (int)(sampleRate * seconds);
        using var stream = new FileStream(path, FileMode.Create, FileAccess.Write);
        using var writer = new BinaryWriter(stream);

        var dataSize = frames * channels * 2;
        writer.Write("RIFF"u8);
        writer.Write(36 + dataSize);
        writer.Write("WAVE"u8);
        writer.Write("fmt "u8);
        writer.Write(16);
        writer.Write((short)1);
        writer.Write((short)channels);
        writer.Write(sampleRate);
        writer.Write(sampleRate * channels * 2);
        writer.Write((short)(channels * 2));
        writer.Write((short)16);
        writer.Write("data"u8);
        writer.Write(dataSize);

        for (var i = 0; i < frames; i++)
        {
            var sample = (short)(Math.Sin(2 * Math.PI * frequency * i / sampleRate) * amplitude * short.MaxValue);
            for (var channel = 0; channel < channels; channel++)
                writer.Write(sample);
        }

        return path;
    }

    public static AudioBuffer ConstantBuffer(float value, double seconds = 1)
    {
        var frames = (int)(44100 * seconds);
        var samples = new float[frames * 2];
        Array.Fill(samples, value);
        return new AudioBuffer(samples, 44100, 2);
    }
}
