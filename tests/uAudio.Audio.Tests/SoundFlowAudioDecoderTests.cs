using uAudio.Audio.Decoding;
using Xunit;

namespace uAudio.Audio.Tests;

public sealed class SoundFlowAudioDecoderTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "uaudio-audio-tests", Guid.NewGuid().ToString("N"));
    private readonly SoundFlowAudioDecoder _decoder = new();

    [Fact]
    public async Task DecodeAsync_ResamplesMonoWavToOutputFormat()
    {
        var path = WavFixture.WriteSineWav(_directory, "tone.wav", sampleRate: 22050, channels: 1);

        var buffer = await _decoder.DecodeAsync(path);

        Assert.Equal(44100, buffer.SampleRate);
        Assert.Equal(2, buffer.Channels);
        Assert.InRange(buffer.FrameCount, 44100 - 64, 44100 + 64);
        Assert.InRange(buffer.Samples.Max(Math.Abs), 0.33f, 0.40f);
    }

    [Fact]
    public async Task DecodeAsync_RejectsUnsupportedExtension()
    {
        var path = Path.Combine(_directory, "notes.txt");
        Directory.CreateDirectory(_directory);
        await File.WriteAllTextAsync(path, "not audio");

        await Assert.ThrowsAsync<NotSupportedException>(() => _decoder.DecodeAsync(path));
    }

    public void Dispose()
    {
        _decoder.Dispose();
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }
}
