using uAudio.Core.Services;
using Xunit;

namespace uAudio.Core.Tests;

public sealed class AudioFileTypesTests
{
    [Theory]
    [InlineData("song.wav")]
    [InlineData("song.mp3")]
    [InlineData("song.flac")]
    [InlineData("SONG.WAV")]
    public void IsSupportedExtension_AcceptsDecodableTypes(string fileName)
    {
        Assert.True(AudioFileTypes.IsSupportedExtension(fileName));
    }

    [Theory]
    [InlineData("song.wma")] // was supported only via Windows Media Foundation; dropped with the backend
    [InlineData("song.aac")]
    [InlineData("song.txt")]
    [InlineData("song")]
    public void IsSupportedExtension_RejectsOthers(string fileName)
    {
        Assert.False(AudioFileTypes.IsSupportedExtension(fileName));
    }
}
