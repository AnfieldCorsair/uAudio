using uAudio.Core.Models;
using uAudio.Core.Services;
using Xunit;

namespace uAudio.Core.Tests;

public sealed class ClipEditingTests
{
    private static TrackModel TrackWithClip(double start = 0, double offset = 0, double duration = 10) => new()
    {
        Clips = { new AudioClip { FilePath = "a.wav", StartTime = start, OffsetInFile = offset, Duration = duration } }
    };

    [Fact]
    public void Cut_Middle_SplitsClipAndShiftsRightOffset()
    {
        var track = TrackWithClip();
        ClipEditing.Cut(track, 3, 5);

        Assert.Equal(2, track.Clips.Count);
        Assert.Equal((0d, 0d, 3d), (track.Clips[0].StartTime, track.Clips[0].OffsetInFile, track.Clips[0].Duration));
        Assert.Equal((5d, 5d, 5d), (track.Clips[1].StartTime, track.Clips[1].OffsetInFile, track.Clips[1].Duration));
    }

    [Fact]
    public void Cut_OutsideClip_LeavesItUntouched()
    {
        var track = TrackWithClip(start: 5, duration: 2);
        ClipEditing.Cut(track, 0, 3);
        var clip = Assert.Single(track.Clips);
        Assert.Equal(5, clip.StartTime);
        Assert.Equal(2, clip.Duration);
    }

    [Fact]
    public void Trim_KeepsOnlyIntersection()
    {
        var track = TrackWithClip();
        ClipEditing.Trim(track, 2, 4);

        var clip = Assert.Single(track.Clips);
        Assert.Equal((2d, 2d, 2d), (clip.StartTime, clip.OffsetInFile, clip.Duration));
    }

    [Fact]
    public void Trim_WithoutIntersection_RemovesClip()
    {
        var track = TrackWithClip();
        ClipEditing.Trim(track, 20, 30);
        Assert.Empty(track.Clips);
    }
}
