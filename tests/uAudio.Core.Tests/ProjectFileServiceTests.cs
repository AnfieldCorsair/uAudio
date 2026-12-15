using uAudio.Core;
using uAudio.Core.Models;
using uAudio.Core.Services;
using Xunit;

namespace uAudio.Core.Tests;

public sealed class ProjectFileServiceTests
{
    private readonly ProjectFileService _service = new();

    [Fact]
    public void SaveAndLoad_ResolvesRelativeClipPaths()
    {
        var root = CreateTempDirectory();
        try
        {
            var audioPath = Path.Combine(root, "clip.wav");
            File.WriteAllBytes(audioPath, new byte[] { 0, 1, 2, 3 });
            var projectPath = Path.Combine(root, "project.uaudioproj");

            var project = new ProjectDocument
            {
                Tracks =
                {
                    new TrackModel
                    {
                        Name = "Track 1",
                        Clips = { new AudioClip { FilePath = audioPath, StartTime = 0, Duration = 1 } }
                    }
                }
            };

            _service.Save(projectPath, project);
            var loaded = _service.Load(projectPath);

            Assert.False(loaded.ImportedFromLegacyFormat);
            Assert.Empty(loaded.MissingFiles);
            Assert.Equal(AppConstants.ProjectFormatVersion, loaded.Project.FormatVersion);
            Assert.Equal(Path.GetFullPath(audioPath), loaded.Project.Tracks[0].Clips[0].FilePath);
            Assert.Contains("\"isRelativePath\": true", File.ReadAllText(projectPath));
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void Load_ImportsLegacyV1Project()
    {
        var root = CreateTempDirectory();
        try
        {
            var audioPath = Path.Combine(root, "legacy.wav");
            File.WriteAllBytes(audioPath, new byte[] { 0, 1 });
            var projectPath = Path.Combine(root, "old.uaudioproj");
            var clipId = Guid.NewGuid();

            // Exact shape the WPF version wrote.
            File.WriteAllText(projectPath, $$"""
            {
              "formatVersion": 1,
              "appName": "uAudio",
              "pixelsPerSecond": 100,
              "editAllTracks": false,
              "currentTime": 0,
              "tracks": [
                {
                  "trackName": "Drums",
                  "volume": 0.8,
                  "isMuted": false,
                  "clips": [
                    { "id": "{{clipId}}", "filePath": "legacy.wav", "isRelativePath": true, "startTime": 1.5, "offsetInFile": 0.25, "duration": 3 }
                  ]
                }
              ],
              "savedUtc": "2026-01-01T00:00:00Z"
            }
            """);

            var loaded = _service.Load(projectPath);

            Assert.True(loaded.ImportedFromLegacyFormat);
            Assert.Equal(AppConstants.ProjectFormatVersion, loaded.Project.FormatVersion);
            var track = Assert.Single(loaded.Project.Tracks);
            Assert.Equal("Drums", track.Name);
            Assert.Equal(0.8f, track.Volume);
            var clip = Assert.Single(track.Clips);
            Assert.Equal(clipId, clip.Id);
            Assert.Equal(Path.GetFullPath(audioPath), clip.FilePath);
            Assert.Equal(1.5, clip.StartTime);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    [Fact]
    public void CreateStateSignature_IgnoresCurrentPlaybackTime()
    {
        var a = new ProjectDocument { CurrentTime = 1 };
        var b = new ProjectDocument { CurrentTime = 99 };
        Assert.Equal(_service.CreateStateSignature(a), _service.CreateStateSignature(b));
    }

    private static string CreateTempDirectory()
    {
        var root = Path.Combine(Path.GetTempPath(), "uaudio-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        return root;
    }
}
