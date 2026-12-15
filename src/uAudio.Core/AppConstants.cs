namespace uAudio.Core;

public static class AppConstants
{
    public const string AppName = "uAudio";
    public const int ProjectFormatVersion = 2;
    public const int LegacyProjectFormatVersion = 1;

    public const int OutputSampleRate = 44100;
    public const int OutputChannelCount = 2;

    public const double DefaultPixelsPerSecond = 100d;
    public const double MinPixelsPerSecond = 10d;
    public const double MaxPixelsPerSecond = 500d;
    public const double TimelinePaddingSeconds = 30d;
    public const double TrackHeaderWidth = 176d;
    public const double TrackHeight = 120d;
    public const double RulerHeight = 28d;

    public const double AutosaveIntervalSeconds = 30d;
    public const int PlayheadRefreshMilliseconds = 30;

    public const float DefaultVolume = 1.0f;
    public const float MinVolume = 0.0f;
    public const float MaxVolume = 1.0f;

    public const int MaxUndoLevels = 50;
    public const int WaveformPeakCount = 2048;

    public const double TimeComparisonEpsilonSeconds = 1d / OutputSampleRate;
}
