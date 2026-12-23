using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace uAudio.App.Services;

public sealed class FilePickerService(Func<TopLevel?> topLevelProvider) : IFilePickerService
{
    private static readonly FilePickerFileType AudioFileType = new("Audio files (WAV, MP3, FLAC)")
    {
        Patterns = new[] { "*.wav", "*.mp3", "*.flac" }
    };

    private static readonly FilePickerFileType ProjectFileType = new("uAudio project")
    {
        Patterns = new[] { "*.uaudioproj" }
    };

    private static readonly FilePickerFileType WavFileType = new("Wave PCM")
    {
        Patterns = new[] { "*.wav" }
    };

    public async Task<string?> PickAudioFileAsync()
    {
        var storage = GetStorage();
        if (storage is null)
            return null;

        var files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Select audio file",
            AllowMultiple = false,
            FileTypeFilter = new[] { AudioFileType, FilePickerFileTypes.All }
        });
        return files.Count > 0 ? files[0].TryGetLocalPath() : null;
    }

    public async Task<string?> PickProjectToOpenAsync()
    {
        var storage = GetStorage();
        if (storage is null)
            return null;

        var files = await storage.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open project",
            AllowMultiple = false,
            FileTypeFilter = new[] { ProjectFileType, FilePickerFileTypes.All }
        });
        return files.Count > 0 ? files[0].TryGetLocalPath() : null;
    }

    public async Task<string?> PickProjectToSaveAsync(string suggestedFileName)
    {
        var storage = GetStorage();
        if (storage is null)
            return null;

        var file = await storage.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save project",
            SuggestedFileName = suggestedFileName,
            DefaultExtension = "uaudioproj",
            FileTypeChoices = new[] { ProjectFileType }
        });
        return file?.TryGetLocalPath();
    }

    public async Task<string?> PickWavToSaveAsync(string suggestedFileName)
    {
        var storage = GetStorage();
        if (storage is null)
            return null;

        var file = await storage.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Export final mix",
            SuggestedFileName = suggestedFileName,
            DefaultExtension = "wav",
            FileTypeChoices = new[] { WavFileType }
        });
        return file?.TryGetLocalPath();
    }

    private IStorageProvider? GetStorage() => topLevelProvider()?.StorageProvider;
}
