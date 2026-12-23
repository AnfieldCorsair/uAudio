namespace uAudio.Core.Services;

public static class TimeFormatService
{
    public static string FormatTimelineTime(double seconds)
    {
        if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0d)
            seconds = 0d;

        var time = TimeSpan.FromSeconds(seconds);
        return time.TotalHours >= 1d
            ? $"{(int)time.TotalHours:00}:{time.Minutes:00}:{time.Seconds:00}.{time.Milliseconds:000}"
            : $"{time.Minutes:00}:{time.Seconds:00}.{time.Milliseconds:000}";
    }

    public static string FormatRulerLabel(double seconds)
    {
        if (double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds < 0d)
            seconds = 0d;

        if (seconds >= 60d)
        {
            var minutes = (int)(seconds / 60d);
            var remainder = seconds - (minutes * 60d);
            return $"{minutes}:{remainder:00.#}";
        }

        return $"{seconds:0.#}s";
    }
}
