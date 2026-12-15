namespace uAudio.Core.Services;

/// <summary>
/// Formats the built-in miniaudio decoder (via SoundFlow) can actually decode.
/// The WPF version additionally claimed AAC/M4A/WMA through Windows Media Foundation;
/// those are intentionally dropped together with the Windows-only backend.
/// </summary>
public static class AudioFileTypes
{
    private static readonly HashSet<string> SupportedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".wav", ".mp3", ".flac"
    };

    public static IReadOnlyCollection<string> Extensions => SupportedExtensions;

    public static bool IsSupportedExtension(string? filePath)
    {
        var extension = Path.GetExtension(filePath ?? string.Empty);
        return !string.IsNullOrWhiteSpace(extension) && SupportedExtensions.Contains(extension);
    }
}
