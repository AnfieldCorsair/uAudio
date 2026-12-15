using System.Collections.Concurrent;
using uAudio.Core.Services;

namespace uAudio.Audio.Decoding;

/// <summary>
/// Decoded-buffer cache keyed by full path + file stamp, so replacing a file on
/// disk invalidates its buffer (the WPF waveform cache did this; the playback
/// contexts did not). Loads are shared: concurrent requests for one file decode once.
/// </summary>
public sealed class AudioBufferCache
{
    private readonly IAudioDecoder _decoder;
    private readonly ConcurrentDictionary<string, Lazy<Task<AudioBuffer>>> _entries = new(new PathComparer());

    public AudioBufferCache(IAudioDecoder decoder)
    {
        _decoder = decoder ?? throw new ArgumentNullException(nameof(decoder));
    }

    public Task<AudioBuffer> GetAsync(string filePath, CancellationToken cancellationToken = default)
    {
        var key = CreateKey(filePath);
        var lazy = _entries.GetOrAdd(key, static (k, decoder) => new Lazy<Task<AudioBuffer>>(
            () => decoder.DecodeAsync(FilePathFromKey(k))), _decoder);
        return AwaitWithEvictionOnFailure(key, lazy, cancellationToken);
    }

    public bool TryGetCached(string filePath, out AudioBuffer? buffer)
    {
        buffer = null;
        if (_entries.TryGetValue(CreateKey(filePath), out var lazy) && lazy.IsValueCreated && lazy.Value.IsCompletedSuccessfully)
        {
            buffer = lazy.Value.Result;
            return true;
        }
        return false;
    }

    public void Evict(string filePath) => _entries.TryRemove(CreateKey(filePath), out _);

    private async Task<AudioBuffer> AwaitWithEvictionOnFailure(string key, Lazy<Task<AudioBuffer>> lazy, CancellationToken cancellationToken)
    {
        try
        {
            return await lazy.Value.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            _entries.TryRemove(KeyValuePair.Create(key, lazy));
            throw;
        }
    }

    private static string CreateKey(string filePath)
    {
        var fullPath = Path.GetFullPath(filePath);
        var info = new FileInfo(fullPath);
        return info.Exists
            ? $"{fullPath}|{info.LastWriteTimeUtc.Ticks}|{info.Length}"
            : fullPath;
    }

    private static string FilePathFromKey(string key)
    {
        var separatorIndex = key.LastIndexOf('|');
        return separatorIndex > 0 ? key[..separatorIndex] : key;
    }

    private sealed class PathComparer : IEqualityComparer<string>
    {
        private static StringComparison Comparison => OperatingSystem.IsWindows() ? StringComparison.OrdinalIgnoreCase : StringComparison.Ordinal;
        public bool Equals(string? x, string? y) => string.Equals(x, y, Comparison);
        public int GetHashCode(string obj) => obj.GetHashCode(Comparison);
    }
}
