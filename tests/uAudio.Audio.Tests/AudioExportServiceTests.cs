using uAudio.Audio.Decoding;
using uAudio.Audio.Export;
using uAudio.Audio.Rendering;
using Xunit;

namespace uAudio.Audio.Tests;

public sealed class AudioExportServiceTests : IDisposable
{
    private readonly string _directory = Path.Combine(Path.GetTempPath(), "uaudio-export-tests", Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task ExportWaveAsync_WritesReadableWav()
    {
        Directory.CreateDirectory(_directory);
        var buffer = WavFixture.ConstantBuffer(0.5f);
        var snapshot = new TimelineSnapshot(
            new[] { new TrackRenderData(1f, false, new[] { new ClipRenderData(buffer, 0, 0, 1) }) },
            DurationSeconds: 1);
        var outputPath = Path.Combine(_directory, "mix.wav");

        var result = await new AudioExportService().ExportWaveAsync(snapshot, outputPath);

        Assert.Equal(1, result.DurationSeconds);
        Assert.Equal(44 + 44100 * 2 * 2, new FileInfo(outputPath).Length);

        using var decoder = new SoundFlowAudioDecoder();
        var decoded = await decoder.DecodeAsync(outputPath);
        Assert.InRange(decoded.Samples.Max(Math.Abs), 0.48f, 0.51f);
    }

    public void Dispose()
    {
        if (Directory.Exists(_directory))
            Directory.Delete(_directory, recursive: true);
    }
}
