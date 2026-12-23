namespace uAudio.App.Services;

/// <summary>File picking via Avalonia's IStorageProvider (replaces Microsoft.Win32 Open/SaveFileDialog).</summary>
public interface IFilePickerService
{
    Task<string?> PickAudioFileAsync();
    Task<string?> PickProjectToOpenAsync();
    Task<string?> PickProjectToSaveAsync(string suggestedFileName);
    Task<string?> PickWavToSaveAsync(string suggestedFileName);
}
