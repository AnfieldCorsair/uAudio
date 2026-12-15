using SoundFlow.Backends.MiniAudio;
using SoundFlow.Enums;
using SoundFlow.Providers;
using SoundFlow.Structs;
using uAudio.Core;
using uAudio.Core.Services;

namespace uAudio.Audio.Decoding;

/// <summary>
/// Decodes WAV/MP3/FLAC through SoundFlow's miniaudio backend, resampled and
/// channel-mapped to the editor's output format. Replaces the WPF version's
/// NAudio AudioFileReader (Media Foundation, Windows-only codecs).
/// The whole file is decoded into memory: it makes clip offsets, waveform peaks,
/// mixing and offline export exact and cheap at edit time. Long-form audio
/// (hours) is the known trade-off, see README limitations.
/// </summary>
public sealed class SoundFlowAudioDecoder : IAudioDecoder, IDisposable
{
    internal static readonly AudioFormat OutputFormat = new()
    {
        Format = SampleFormat.F32,
        Channels = AppConstants.OutputChannelCount,
        Layout = ChannelLayout.Stereo,
        SampleRate = AppConstants.OutputSampleRate
    };

    private readonly MiniAudioEngine _engine = new();
    private bool _disposed;

    public async Task<AudioBuffer> DecodeAsync(string filePath, CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        ObjectDisposedException.ThrowIf(_disposed, this);

        var fullPath = Path.GetFullPath(filePath);
        if (!File.Exists(fullPath))
            throw new FileNotFoundException("Audio file not found.", fullPath);
        if (!AudioFileTypes.IsSupportedExtension(fullPath))
            throw new NotSupportedException($"Unsupported audio extension: {Path.GetExtension(fullPath)}. Use WAV, MP3 or FLAC.");

        return await Task.Run(() => DecodeCore(fullPath, cancellationToken), cancellationToken).ConfigureAwait(false);
    }

    private AudioBuffer DecodeCore(string fullPath, CancellationToken cancellationToken)
    {
        using var stream = new FileStream(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        using var provider = new StreamDataProvider(_engine, OutputFormat, stream);

        var samples = new List<float>(provider.Length > 0 ? Math.Min(provider.Length, 1 << 26) : 1 << 20);
        var chunk = new float[16384];
        int read;
        while ((read = provider.ReadBytes(chunk)) > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            samples.AddRange(chunk.AsSpan(0, read).ToArray());
        }

        if (samples.Count == 0)
            throw new InvalidOperationException($"Audio file has no readable samples: {fullPath}");

        return new AudioBuffer(samples.ToArray(), AppConstants.OutputSampleRate, AppConstants.OutputChannelCount);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _engine.Dispose();
    }
}
