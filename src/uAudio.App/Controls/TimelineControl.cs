using System.Collections.Specialized;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using uAudio.App.ViewModels;
using uAudio.Core;
using uAudio.Core.Services;

namespace uAudio.App.Controls;

/// <summary>
/// Ruler + lanes rendered as one custom control (the WPF version rebuilt a Canvas
/// visual tree per clip and read peaks synchronously on the UI thread; here drawing
/// is direct and peaks arrive async via ClipViewModel).
/// Left track headers live in a separate column in MainWindow; this control starts at t=0.
/// </summary>
public sealed class TimelineControl : Control
{
    private const double DragThresholdPixels = 2d;

    public static readonly StyledProperty<IReadOnlyList<TrackViewModel>?> TracksProperty =
        AvaloniaProperty.Register<TimelineControl, IReadOnlyList<TrackViewModel>?>(nameof(Tracks));

    public static readonly StyledProperty<double> PixelsPerSecondProperty =
        AvaloniaProperty.Register<TimelineControl, double>(nameof(PixelsPerSecond), AppConstants.DefaultPixelsPerSecond);

    public static readonly StyledProperty<double> CurrentTimeProperty =
        AvaloniaProperty.Register<TimelineControl, double>(nameof(CurrentTime));

    public static readonly StyledProperty<double> SelectionStartProperty =
        AvaloniaProperty.Register<TimelineControl, double>(nameof(SelectionStart));

    public static readonly StyledProperty<double> SelectionEndProperty =
        AvaloniaProperty.Register<TimelineControl, double>(nameof(SelectionEnd));

    public static readonly StyledProperty<bool> HasSelectionProperty =
        AvaloniaProperty.Register<TimelineControl, bool>(nameof(HasSelection));

    public static readonly StyledProperty<TrackViewModel?> SelectedTrackProperty =
        AvaloniaProperty.Register<TimelineControl, TrackViewModel?>(nameof(SelectedTrack));

    public static readonly StyledProperty<bool> EditAllTracksProperty =
        AvaloniaProperty.Register<TimelineControl, bool>(nameof(EditAllTracks));

    private INotifyCollectionChanged? _observedTracks;

    // drag state
    private ClipViewModel? _dragClip;
    private TrackViewModel? _dragTrack;
    private double _dragStartX;
    private double _dragOriginalStartTime;
    private bool _dragMoved;
    private bool _dragUndoRaised;

    // selection state
    private TrackViewModel? _selectionTrackLocal;
    private double _selectionAnchorTime;
    private bool _isSelecting;

    // seek state
    private bool _isSeeking;

    public IReadOnlyList<TrackViewModel>? Tracks
    {
        get => GetValue(TracksProperty);
        set => SetValue(TracksProperty, value);
    }

    public double PixelsPerSecond
    {
        get => GetValue(PixelsPerSecondProperty);
        set => SetValue(PixelsPerSecondProperty, value);
    }

    public double CurrentTime
    {
        get => GetValue(CurrentTimeProperty);
        set => SetValue(CurrentTimeProperty, value);
    }

    public double SelectionStart
    {
        get => GetValue(SelectionStartProperty);
        set => SetValue(SelectionStartProperty, value);
    }

    public double SelectionEnd
    {
        get => GetValue(SelectionEndProperty);
        set => SetValue(SelectionEndProperty, value);
    }

    public bool HasSelection
    {
        get => GetValue(HasSelectionProperty);
        set => SetValue(HasSelectionProperty, value);
    }

    public TrackViewModel? SelectedTrack
    {
        get => GetValue(SelectedTrackProperty);
        set => SetValue(SelectedTrackProperty, value);
    }

    public bool EditAllTracks
    {
        get => GetValue(EditAllTracksProperty);
        set => SetValue(EditAllTracksProperty, value);
    }

    public event Action<double>? SeekRequested;
    public event Action? ClipDragStarted;
    public event Action<TrackViewModel, ClipViewModel>? ClipMoved;
    public event Action<TrackViewModel, double, double, bool>? SelectionChanged;
    public event Action? CutRequested;
    public event Action? TrimRequested;

    public void Refresh()
    {
        InvalidateMeasure();
        InvalidateVisual();
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);

        if (change.Property == TracksProperty)
        {
            if (_observedTracks is not null)
                _observedTracks.CollectionChanged -= OnTracksCollectionChanged;
            _observedTracks = Tracks as INotifyCollectionChanged;
            if (_observedTracks is not null)
                _observedTracks.CollectionChanged += OnTracksCollectionChanged;
            Refresh();
        }
        else if (change.Property == PixelsPerSecondProperty)
        {
            Refresh();
        }
        else if (change.Property is not null)
        {
            InvalidateVisual();
        }
    }

    private void OnTracksCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) => Refresh();

    private double ContentDurationSeconds =>
        (Tracks?.SelectMany(t => t.Clips).Select(c => c.EndTime).DefaultIfEmpty(0d).Max() ?? 0d)
        + AppConstants.TimelinePaddingSeconds;

    protected override Size MeasureOverride(Size availableSize)
    {
        var trackCount = Tracks?.Count ?? 0;
        return new Size(
            Math.Max(ContentDurationSeconds * PixelsPerSecond, 400d),
            AppConstants.RulerHeight + trackCount * AppConstants.TrackHeight);
    }

    public override void Render(DrawingContext context)
    {
        var bounds = new Rect(Bounds.Size);
        context.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x1E, 0x1E, 0x1E)), null, bounds);

        DrawRuler(context);
        if (Tracks is null)
        {
            DrawPlayhead(context);
            return;
        }

        for (var trackIndex = 0; trackIndex < Tracks.Count; trackIndex++)
        {
            var track = Tracks[trackIndex];
            var rowY = AppConstants.RulerHeight + trackIndex * AppConstants.TrackHeight;

            context.DrawRectangle(
                new SolidColorBrush(trackIndex % 2 == 0 ? Color.FromRgb(0x1A, 0x1A, 0x2E) : Color.FromRgb(0x17, 0x17, 0x27)),
                null,
                new Rect(0, rowY, bounds.Width, AppConstants.TrackHeight));
            context.DrawLine(new Pen(new SolidColorBrush(Color.FromRgb(0x55, 0x55, 0x55)), 1),
                new Point(0, rowY + AppConstants.TrackHeight - 0.5), new Point(bounds.Width, rowY + AppConstants.TrackHeight - 0.5));

            DrawSelectionForRow(context, track, rowY);

            foreach (var clip in track.Clips)
                DrawClip(context, clip, rowY);
        }

        DrawPlayhead(context);
    }

    private void DrawRuler(DrawingContext context)
    {
        var width = Bounds.Width;
        context.DrawRectangle(new SolidColorBrush(Color.FromRgb(0x25, 0x25, 0x28)), null,
            new Rect(0, 0, width, AppConstants.RulerHeight));

        var pps = Math.Max(PixelsPerSecond, 1d);
        var stepSeconds = pps switch
        {
            >= 300d => 0.25d,
            >= 180d => 0.5d,
            >= 80d => 1d,
            >= 30d => 5d,
            _ => 10d
        };

        var labelBrush = new SolidColorBrush(Color.FromRgb(180, 180, 180));
        var majorPen = new Pen(new SolidColorBrush(Colors.White), 1);
        var minorPen = new Pen(new SolidColorBrush(Color.FromRgb(100, 100, 100)), 0.5);
        var totalSeconds = width / pps;
        var index = 0;

        for (double t = 0; t <= totalSeconds + 0.0001; t += stepSeconds, index++)
        {
            var x = t * pps;
            var major = stepSeconds >= 5d || index % 5 == 0;
            context.DrawLine(major ? majorPen : minorPen, new Point(x, major ? 14 : 20), new Point(x, AppConstants.RulerHeight));
            if (major || stepSeconds <= 1d)
            {
                var text = new FormattedText(
                    TimeFormatService.FormatRulerLabel(t),
                    CultureInfo.CurrentCulture,
                    FlowDirection.LeftToRight,
                    new Typeface("Consolas"),
                    9,
                    labelBrush);
                context.DrawText(text, new Point(x + 3, 2));
            }
        }
    }

    private void DrawClip(DrawingContext context, ClipViewModel clip, double rowY)
    {
        var x = clip.StartTime * PixelsPerSecond;
        var width = Math.Max(2d, clip.Duration * PixelsPerSecond);
        var rect = new Rect(x, rowY + 6, width, AppConstants.TrackHeight - 12);

        var fill = clip.IsMissing ? Color.FromRgb(120, 50, 50) : Color.FromRgb(40, 80, 120);
        var border = clip.IsMissing ? Color.FromRgb(220, 100, 100) : Color.FromRgb(80, 140, 200);
        context.DrawRectangle(new SolidColorBrush(fill), new Pen(new SolidColorBrush(border), 1), rect, 3, 3);

        // Waveform: one vertical line per 2 px, sampled from precomputed peaks.
        var peaks = clip.Peaks;
        if (peaks.Length > 0)
        {
            var pen = new Pen(new SolidColorBrush(Color.FromArgb(210, 120, 200, 255)), 1);
            var centerY = rect.Y + rect.Height / 2d;
            for (var px = 0d; px < width - 1; px += 2d)
            {
                var peakIndex = (int)(px / width * peaks.Length);
                var peak = peaks[Math.Clamp(peakIndex, 0, peaks.Length - 1)];
                var half = Math.Max(0.5d, peak * (rect.Height / 2d - 4d));
                context.DrawLine(pen, new Point(rect.X + px, centerY - half), new Point(rect.X + px, centerY + half));
            }
        }

        var label = clip.IsMissing ? $"[Missing] {clip.FileName}" : clip.FileName;
        var text = new FormattedText(label, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            Typeface.Default, 10, new SolidColorBrush(Color.FromArgb(230, 255, 255, 255)));
        context.DrawText(text, new Point(rect.X + 4, rect.Y + 2));
    }

    private void DrawSelectionForRow(DrawingContext context, TrackViewModel track, double rowY)
    {
        if (!HasSelection)
            return;
        if (!EditAllTracks && !ReferenceEquals(SelectedTrack, track))
            return;

        var x = SelectionStart * PixelsPerSecond;
        var width = Math.Max(0d, (SelectionEnd - SelectionStart) * PixelsPerSecond);
        context.DrawRectangle(
            new SolidColorBrush(Color.FromArgb(60, 50, 120, 255)),
            new Pen(new SolidColorBrush(Color.FromArgb(180, 80, 150, 255)), 1),
            new Rect(x, rowY, width, AppConstants.TrackHeight));
    }

    private void DrawPlayhead(DrawingContext context)
    {
        var x = CurrentTime * PixelsPerSecond;
        context.DrawLine(new Pen(new SolidColorBrush(Colors.Red), 2),
            new Point(x, 0), new Point(x, Bounds.Height));
    }

    // ---------- pointer interaction ----------

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        var point = e.GetPosition(this);
        var properties = e.GetCurrentPoint(this).Properties;

        if (point.Y <= AppConstants.RulerHeight)
        {
            _isSeeking = true;
            SeekRequested?.Invoke(Math.Max(0d, point.X / PixelsPerSecond));
            e.Pointer.Capture(this);
            e.Handled = true;
            return;
        }

        var track = TrackAtY(point.Y);
        if (track is null)
            return;

        if (properties.IsRightButtonPressed)
        {
            _isSelecting = true;
            _selectionTrackLocal = track;
            _selectionAnchorTime = Math.Max(0d, point.X / PixelsPerSecond);
            SelectionChanged?.Invoke(track, _selectionAnchorTime, _selectionAnchorTime, true);
            e.Pointer.Capture(this);
            e.Handled = true;
            return;
        }

        if (properties.IsLeftButtonPressed)
        {
            var clip = ClipAtPoint(track, point);
            if (clip is not null)
            {
                _dragClip = clip;
                _dragTrack = track;
                _dragStartX = point.X;
                _dragOriginalStartTime = clip.StartTime;
                _dragMoved = false;
                _dragUndoRaised = false;
                e.Pointer.Capture(this);
                e.Handled = true;
            }
            else
            {
                SeekRequested?.Invoke(Math.Max(0d, point.X / PixelsPerSecond));
            }
        }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var point = e.GetPosition(this);

        if (_isSeeking)
        {
            SeekRequested?.Invoke(Math.Max(0d, point.X / PixelsPerSecond));
            return;
        }

        if (_isSelecting && _selectionTrackLocal is not null)
        {
            var currentTime = Math.Max(0d, point.X / PixelsPerSecond);
            SelectionChanged?.Invoke(
                _selectionTrackLocal,
                Math.Min(_selectionAnchorTime, currentTime),
                Math.Max(_selectionAnchorTime, currentTime),
                true);
            return;
        }

        if (_dragClip is not null)
        {
            var deltaX = point.X - _dragStartX;
            if (!_dragUndoRaised && Math.Abs(deltaX) >= DragThresholdPixels)
            {
                ClipDragStarted?.Invoke();
                _dragUndoRaised = true;
            }

            _dragClip.StartTime = Math.Max(0d, _dragOriginalStartTime + deltaX / PixelsPerSecond);
            _dragMoved = true;
            InvalidateVisual();
        }
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);

        if (_isSeeking)
        {
            _isSeeking = false;
            e.Pointer.Capture(null);
            return;
        }

        if (_isSelecting)
        {
            _isSelecting = false;
            e.Pointer.Capture(null);
            if (HasSelection && _selectionTrackLocal is not null)
                ShowSelectionMenu();
            else if (_selectionTrackLocal is not null)
                SelectionChanged?.Invoke(_selectionTrackLocal, 0, 0, false);
            _selectionTrackLocal = null;
            e.Handled = true;
            return;
        }

        if (_dragClip is not null && _dragTrack is not null)
        {
            var clip = _dragClip;
            var track = _dragTrack;
            var moved = _dragMoved;
            _dragClip = null;
            _dragTrack = null;
            _dragMoved = false;
            e.Pointer.Capture(null);
            if (moved)
                ClipMoved?.Invoke(track, clip);
            e.Handled = true;
        }
    }

    private void ShowSelectionMenu()
    {
        var menu = new ContextMenu();
        var cut = new MenuItem { Header = "Cut Inside\tCtrl+X" };
        cut.Click += (_, _) => CutRequested?.Invoke();
        var trim = new MenuItem { Header = "Trim Outside\tCtrl+Shift+X" };
        trim.Click += (_, _) => TrimRequested?.Invoke();
        menu.Items.Add(cut);
        menu.Items.Add(trim);
        menu.Open(this);
    }

    private TrackViewModel? TrackAtY(double y)
    {
        if (Tracks is null)
            return null;
        var index = (int)((y - AppConstants.RulerHeight) / AppConstants.TrackHeight);
        return index >= 0 && index < Tracks.Count ? Tracks[index] : null;
    }

    private ClipViewModel? ClipAtPoint(TrackViewModel track, Point point)
    {
        var time = point.X / PixelsPerSecond;
        return track.Clips.FirstOrDefault(c => time >= c.StartTime && time <= c.EndTime);
    }
}
