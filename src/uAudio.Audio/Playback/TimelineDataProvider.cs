using SoundFlow.Enums;
using SoundFlow.Interfaces;
using SoundFlow.Metadata.Models;
using uAudio.Audio.Rendering;
using uAudio.Core;

namespace uAudio.Audio.Playback;

/// <summary>
/// Feeds SoundFlow's player from our mixer. The provider owns the playhead
/// (frame position); the snapshot can be swapped mid-playback without clicks
/// from provider rebuilds.
/// </summary>
internal sealed class TimelineDataProvider : ISoundDataProvider
{
    private readonly MixerRenderer _renderer;
    private readonly object _positionSync = new();
    private TimelineSnapshot _snapshot = TimelineSnapshot.Empty;
    private long _positionFrames;
    private bool _endOfStreamSignaled;

    public TimelineDataProvider(MixerRenderer renderer)
    {
        _renderer = renderer;
    }

    public void SetSnapshot(TimelineSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        Volatile.Write(ref _snapshot, snapshot);
    }

    public double CurrentTimeSeconds
    {
        get
        {
            lock (_positionSync)
                return (double)_positionFrames / AppConstants.OutputSampleRate;
        }
    }

    public void SeekToSeconds(double seconds)
    {
        lock (_positionSync)
        {
            _positionFrames = Math.Max(0L, (long)Math.Round(seconds * AppConstants.OutputSampleRate));
            _endOfStreamSignaled = false;
        }
    }

    // Samples (interleaved), per ISoundDataProvider contract.
    public int Position
    {
        get
        {
            lock (_positionSync)
                return (int)Math.Min(_positionFrames * AppConstants.OutputChannelCount, int.MaxValue);
        }
    }

    public int Length
    {
        get
        {
            var frames = Volatile.Read(ref _snapshot).DurationSeconds * AppConstants.OutputSampleRate;
            var samples = frames * AppConstants.OutputChannelCount;
            return samples >= int.MaxValue ? int.MaxValue : Math.Max(0, (int)samples);
        }
    }

    public bool CanSeek => true;
    public SampleFormat SampleFormat => SampleFormat.F32;
    public int SampleRate => AppConstants.OutputSampleRate;
    public bool IsDisposed { get; private set; }
    public SoundFormatInfo? FormatInfo => null;

    public event EventHandler<EventArgs>? EndOfStreamReached;
    public event EventHandler<PositionChangedEventArgs>? PositionChanged;

    public int ReadBytes(Span<float> buffer)
    {
        if (IsDisposed)
            return 0;

        var snapshot = Volatile.Read(ref _snapshot);
        var totalFrames = (long)Math.Ceiling(snapshot.DurationSeconds * AppConstants.OutputSampleRate);

        long startFrame;
        lock (_positionSync)
            startFrame = _positionFrames;

        if (totalFrames <= 0 || startFrame >= totalFrames)
        {
            buffer.Clear();
            SignalEndOfStreamOnce();
            return 0;
        }

        var framesToRender = Math.Min(buffer.Length / AppConstants.OutputChannelCount, totalFrames - startFrame);
        var slice = buffer[..(int)(framesToRender * AppConstants.OutputChannelCount)];
        _renderer.Render(snapshot, startFrame, slice);
        buffer[slice.Length..].Clear();

        lock (_positionSync)
            _positionFrames = startFrame + framesToRender;

        PositionChanged?.Invoke(this, new PositionChangedEventArgs(Position));

        // Always report a full buffer (tail is silence); the next call returns 0,
        // which is the EOS signal SoundPlayer trusts.
        return buffer.Length;
    }

    public void Seek(int sampleOffset)
    {
        var frames = Math.Max(0, sampleOffset) / AppConstants.OutputChannelCount;
        lock (_positionSync)
        {
            _positionFrames = frames;
            _endOfStreamSignaled = false;
        }
        PositionChanged?.Invoke(this, new PositionChangedEventArgs(Position));
    }

    private void SignalEndOfStreamOnce()
    {
        lock (_positionSync)
        {
            if (_endOfStreamSignaled)
                return;
            _endOfStreamSignaled = true;
        }
        EndOfStreamReached?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose() => IsDisposed = true;
}
