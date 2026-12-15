using uAudio.Audio.Rendering;
using Xunit;

namespace uAudio.Audio.Tests;

public sealed class MixerRendererTests
{
    private readonly MixerRenderer _renderer = new();

    private static TimelineSnapshot Snapshot(float volume, bool muted, double clipStart = 0)
    {
        var buffer = WavFixture.ConstantBuffer(0.5f);
        return new TimelineSnapshot(
            new[] { new TrackRenderData(volume, muted, new[] { new ClipRenderData(buffer, clipStart, 0, buffer.DurationSeconds) }) },
            DurationSeconds: 1);
    }

    [Fact]
    public void Render_AppliesTrackVolume()
    {
        var output = new float[44100 * 2];
        _renderer.Render(Snapshot(volume: 0.5f, muted: false), 0, output);
        Assert.Equal(0.25f, output[1000], precision: 4);
    }

    [Fact]
    public void Render_MutedTrackIsSilent()
    {
        var output = new float[44100 * 2];
        _renderer.Render(Snapshot(volume: 1f, muted: true), 0, output);
        Assert.All(output, sample => Assert.Equal(0f, sample));
    }

    [Fact]
    public void Render_BeforeClipStartIsSilent()
    {
        var output = new float[44100 * 2];
        _renderer.Render(Snapshot(volume: 1f, muted: false, clipStart: 0.5), 0, output);
        Assert.Equal(0f, output[1000]);
        Assert.Equal(0.5f, output[(int)(0.75 * 44100) * 2], precision: 4);
    }
}
