using SoundFlow.Abstracts.Devices;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Components;
using SoundFlow.Enums;
using uAudio.Audio.Decoding;
using uAudio.Audio.Rendering;
using uAudio.Core.Services;

namespace uAudio.Audio.Playback;

public sealed class PlaybackException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// SoundFlow (miniaudio) playback: one player fed by the timeline mixer.
/// The output device is created lazily on first Play — constructing it at startup
/// would fail on machines/sessions without an audio device even for pure editing.
/// </summary>
public sealed class PlaybackEngine : IDisposable
{
    private readonly MiniAudioEngine _engine = new();
    private readonly TimelineDataProvider _provider;
    private readonly object _sync = new();

    private AudioPlaybackDevice? _device;
    private SoundPlayer? _player;
    private bool _disposed;

    public PlaybackEngine()
    {
        _provider = new TimelineDataProvider(new MixerRenderer());
    }

    public event EventHandler? PlaybackEnded;

    public bool IsPlaying
    {
        get
        {
            lock (_sync)
                return _player?.State == PlaybackState.Playing;
        }
    }

    public double CurrentTimeSeconds => _provider.CurrentTimeSeconds;

    public void UpdateTimeline(TimelineSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _provider.SetSnapshot(snapshot);
    }

    public void Play()
    {
        lock (_sync)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            EnsurePlayerLocked();
            _player!.Play();
        }
    }

    public void Pause()
    {
        lock (_sync)
            _player?.Pause();
    }

    public void Stop()
    {
        lock (_sync)
        {
            _player?.Stop();
            _provider.SeekToSeconds(0d);
        }
    }

    public void Seek(double seconds)
    {
        lock (_sync)
        {
            _provider.SeekToSeconds(Math.Max(0d, seconds));
            // Keep SoundPlayer's internal position in sync when it exists.
            _player?.Seek((float)Math.Max(0d, seconds));
        }
    }

    private void EnsurePlayerLocked()
    {
        if (_player is not null)
            return;

        try
        {
            _device = _engine.InitializePlaybackDevice(null, SoundFlowAudioDecoder.OutputFormat);
            _player = new SoundPlayer(_engine, SoundFlowAudioDecoder.OutputFormat, _provider);
            _player.PlaybackEnded += OnPlayerPlaybackEnded;
            _device.MasterMixer.AddComponent(_player);
            _device.Start();
        }
        catch (Exception ex)
        {
            AppLogger.Error("Could not initialize the audio output device.", ex);
            throw new PlaybackException(
                "Не удалось открыть устройство воспроизведения. Проверьте, что аудиоустройство доступно.", ex);
        }
    }

    private void OnPlayerPlaybackEnded(object? sender, EventArgs e) => PlaybackEnded?.Invoke(this, EventArgs.Empty);

    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed)
                return;
            _disposed = true;

            if (_player is not null)
            {
                _player.PlaybackEnded -= OnPlayerPlaybackEnded;
                _device?.MasterMixer.RemoveComponent(_player);
                _player.Dispose();
            }

            _device?.Stop();
            _device?.Dispose();
            _provider.Dispose();
            _engine.Dispose();
        }
    }
}
