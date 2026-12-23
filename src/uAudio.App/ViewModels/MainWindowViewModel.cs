using System.Collections.ObjectModel;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using uAudio.App.Services;
using uAudio.Audio;
using uAudio.Audio.Decoding;
using uAudio.Audio.Export;
using uAudio.Audio.Playback;
using uAudio.Audio.Rendering;
using uAudio.Core;
using uAudio.Core.Models;
using uAudio.Core.Services;

namespace uAudio.App.ViewModels;

public sealed partial class MainWindowViewModel : ObservableObject, IDisposable
{
    private readonly ProjectFileService _projectFiles;
    private readonly RecoveryFileService _recoveryFiles;
    private readonly PlaybackEngine _playback;
    private readonly AudioBufferCache _bufferCache;
    private readonly AudioExportService _exporter;
    private readonly IAudioDecoder _decoder;
    private readonly IDialogService _dialogs;
    private readonly IFilePickerService _filePicker;
    private readonly UndoHistory _undo = new();

    private string? _currentProjectPath;
    private string _savedSignature;
    private int _trackCounter;
    private bool _disposed;

    public MainWindowViewModel(
        ProjectFileService projectFiles,
        RecoveryFileService recoveryFiles,
        PlaybackEngine playback,
        AudioBufferCache bufferCache,
        AudioExportService exporter,
        IAudioDecoder decoder,
        IDialogService dialogs,
        IFilePickerService filePicker)
    {
        _projectFiles = projectFiles;
        _recoveryFiles = recoveryFiles;
        _playback = playback;
        _bufferCache = bufferCache;
        _exporter = exporter;
        _decoder = decoder;
        _dialogs = dialogs;
        _filePicker = filePicker;

        _savedSignature = _projectFiles.CreateStateSignature(new ProjectDocument());
        _playback.PlaybackEnded += OnPlaybackEnded;
        _undo.Changed += (_, _) =>
        {
            OnPropertyChanged(nameof(CanUndo));
            OnPropertyChanged(nameof(CanRedo));
            UndoCommand.NotifyCanExecuteChanged();
            RedoCommand.NotifyCanExecuteChanged();
        };
    }

    /// <summary>The view redraws the timeline when this fires (peaks arrived, clips edited, zoom changed…).</summary>
    public event EventHandler? TimelineInvalidated;

    public ObservableCollection<TrackViewModel> Tracks { get; } = new();

    [ObservableProperty]
    private bool _editAllTracks;

    [ObservableProperty]
    private bool _isPlaying;

    [ObservableProperty]
    private bool _isBusy;

    [ObservableProperty]
    private bool _isDirty;

    [ObservableProperty]
    private string _statusText = "Ready";

    [ObservableProperty]
    private string _autosaveText = "Autosave idle";

    [ObservableProperty]
    private TrackViewModel? _selectionTrack;

    [ObservableProperty]
    private double _selectionStart;

    [ObservableProperty]
    private double _selectionEnd;

    [ObservableProperty]
    private bool _hasSelection;

    private double _pixelsPerSecond = AppConstants.DefaultPixelsPerSecond;

    public double PixelsPerSecond
    {
        get => _pixelsPerSecond;
        set
        {
            var clamped = Math.Clamp(value, AppConstants.MinPixelsPerSecond, AppConstants.MaxPixelsPerSecond);
            if (Math.Abs(_pixelsPerSecond - clamped) < double.Epsilon)
                return;
            _pixelsPerSecond = clamped;
            OnPropertyChanged();
            OnPropertyChanged(nameof(ZoomText));
            TimelineInvalidated?.Invoke(this, EventArgs.Empty);
            RefreshDirty();
        }
    }

    public string ZoomText => $"{PixelsPerSecond:0} px/s";

    private double _currentTimeSeconds;

    public double CurrentTimeSeconds
    {
        get => _currentTimeSeconds;
        private set
        {
            if (Math.Abs(_currentTimeSeconds - value) < 0.0005)
                return;
            _currentTimeSeconds = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CurrentTimeText));
        }
    }

    public string CurrentTimeText => TimeFormatService.FormatTimelineTime(CurrentTimeSeconds);

    public string ProjectDisplayName => string.IsNullOrWhiteSpace(_currentProjectPath)
        ? "Untitled project"
        : Path.GetFileName(_currentProjectPath);

    public bool CanUndo => _undo.CanUndo;
    public bool CanRedo => _undo.CanRedo;
    public bool CanEditSelection => HasSelection && SelectionTrack is not null;

    partial void OnEditAllTracksChanged(bool value)
    {
        TimelineInvalidated?.Invoke(this, EventArgs.Empty);
        RefreshDirty();
    }

    partial void OnHasSelectionChanged(bool value)
    {
        CutSelectionCommand.NotifyCanExecuteChanged();
        TrimSelectionCommand.NotifyCanExecuteChanged();
    }

    partial void OnSelectionTrackChanged(TrackViewModel? value)
    {
        CutSelectionCommand.NotifyCanExecuteChanged();
        TrimSelectionCommand.NotifyCanExecuteChanged();
    }

    // ---------- lifecycle ----------

    public async Task InitializeAsync()
    {
        var recovery = _recoveryFiles.TryLoad();
        if (recovery is null)
            return;

        var name = string.IsNullOrWhiteSpace(recovery.SourceProjectName) ? "Untitled" : recovery.SourceProjectName;
        var answer = await _dialogs.ConfirmAsync(
            "Restore Autosave",
            $"An autosaved recovery was found for \"{name}\".\n\nSaved: {recovery.SavedUtc.ToLocalTime():yyyy-MM-dd HH:mm:ss}\n\nDo you want to restore it?",
            DialogButtons.YesNo);

        if (answer != DialogResult.Yes)
        {
            _recoveryFiles.Clear();
            return;
        }

        ApplyDocument(recovery.Project, clearUndo: true, markAsSavedBaseline: false);
        _currentProjectPath = string.IsNullOrWhiteSpace(recovery.SourceProjectPath) ? null : recovery.SourceProjectPath;
        OnPropertyChanged(nameof(ProjectDisplayName));

        _savedSignature = string.Empty;
        if (!string.IsNullOrWhiteSpace(_currentProjectPath) && File.Exists(_currentProjectPath))
        {
            try
            {
                _savedSignature = _projectFiles.CreateStateSignature(_projectFiles.Load(_currentProjectPath).Project);
            }
            catch (Exception ex)
            {
                AppLogger.Warning("Could not load baseline project during recovery restore.", ex);
            }
        }

        RefreshDirty();
        AutosaveText = $"Recovered {recovery.SavedUtc.ToLocalTime():HH:mm:ss}";
        StatusText = "Recovery restored";
    }

    public async Task<bool> ConfirmCloseAsync()
    {
        if (!IsDirty)
            return true;

        var answer = await _dialogs.ConfirmAsync(
            "Unsaved Changes",
            $"Save changes to \"{ProjectDisplayName}\" before continuing?",
            DialogButtons.SaveDiscardCancel);

        return answer switch
        {
            DialogResult.Save => await SaveProjectInternalAsync(saveAs: false),
            DialogResult.Discard => true,
            _ => false
        };
    }

    public async Task OnAutosaveTickAsync()
    {
        if (!IsDirty || IsBusy)
            return;

        try
        {
            _recoveryFiles.Save(new RecoveryDocument
            {
                SourceProjectPath = _currentProjectPath ?? string.Empty,
                SourceProjectName = ProjectDisplayName,
                Project = BuildDocument()
            });
            AutosaveText = $"Autosaved {DateTime.Now:HH:mm:ss}";
        }
        catch (Exception ex)
        {
            AppLogger.Warning("Autosave failed.", ex);
            AutosaveText = "Autosave failed";
        }
    }

    // ---------- commands ----------

    [RelayCommand]
    private async Task NewProjectAsync()
    {
        if (!await ConfirmCloseAsync())
            return;

        _recoveryFiles.Clear();
        _currentProjectPath = null;
        OnPropertyChanged(nameof(ProjectDisplayName));
        ApplyDocument(new ProjectDocument(), clearUndo: true, markAsSavedBaseline: true);
        StatusText = "New project";
    }

    [RelayCommand]
    private async Task OpenProjectAsync()
    {
        if (!await ConfirmCloseAsync())
            return;

        var path = await _filePicker.PickProjectToOpenAsync();
        if (path is null)
            return;

        try
        {
            var result = _projectFiles.Load(path);
            _recoveryFiles.Clear();
            _currentProjectPath = Path.GetFullPath(path);
            OnPropertyChanged(nameof(ProjectDisplayName));
            ApplyDocument(result.Project, clearUndo: true, markAsSavedBaseline: true);
            StatusText = result.ImportedFromLegacyFormat
                ? "Project imported from format v1; it will be saved as v2"
                : $"Opened {Path.GetFileName(path)}";

            if (result.MissingFiles.Count > 0)
            {
                await _dialogs.ShowInfoAsync("Open Project",
                    "The project was opened, but some audio files are missing:\n\n" + PreviewList(result.MissingFiles));
            }
        }
        catch (Exception ex)
        {
            AppLogger.Error($"Failed to open project {path}", ex);
            await _dialogs.ShowErrorAsync("Open Project", $"Failed to open project.\n\n{ex.Message}");
        }
    }

    [RelayCommand]
    private async Task SaveProjectAsync() => await SaveProjectInternalAsync(saveAs: false);

    [RelayCommand]
    private async Task SaveProjectAsAsync() => await SaveProjectInternalAsync(saveAs: true);

    private async Task<bool> SaveProjectInternalAsync(bool saveAs)
    {
        var path = _currentProjectPath;
        if (saveAs || string.IsNullOrWhiteSpace(path))
        {
            path = await _filePicker.PickProjectToSaveAsync($"{ProjectDisplayName}.uaudioproj");
            if (path is null)
                return false;
        }

        try
        {
            var document = BuildDocument();
            _projectFiles.Save(path, document);
            _currentProjectPath = Path.GetFullPath(path);
            OnPropertyChanged(nameof(ProjectDisplayName));
            _savedSignature = _projectFiles.CreateStateSignature(document);
            IsDirty = false;
            _recoveryFiles.Clear();
            StatusText = $"Saved {Path.GetFileName(path)}";
            return true;
        }
        catch (Exception ex)
        {
            AppLogger.Error($"Failed to save project {path}", ex);
            await _dialogs.ShowErrorAsync("Save Project", $"Failed to save project.\n\n{ex.Message}");
            return false;
        }
    }

    [RelayCommand]
    private async Task ExportMixAsync()
    {
        if (!Tracks.SelectMany(t => t.Clips).Any())
        {
            await _dialogs.ShowInfoAsync("Export Mix", "There are no audio clips to export.");
            return;
        }

        var path = await _filePicker.PickWavToSaveAsync($"{Path.GetFileNameWithoutExtension(ProjectDisplayName)}_mix.wav");
        if (path is null)
            return;

        var snapshot = BuildSnapshot(out var missingFiles);
        IsBusy = true;
        try
        {
            var progress = new Progress<double>(p => StatusText = $"Exporting… {p:P0}");
            var result = await _exporter.ExportWaveAsync(snapshot, path, progress);
            StatusText = $"Exported {Path.GetFileName(path)}";

            var message = $"Final mix exported successfully.\n\nFile:\n{path}\n\nDuration: {result.DurationSeconds:F2}s";
            if (missingFiles.Count > 0)
                message += "\n\nSome clips were missing/unreadable and were rendered as silence:\n" + PreviewList(missingFiles);
            await _dialogs.ShowInfoAsync("Export Mix", message);
        }
        catch (Exception ex)
        {
            AppLogger.Error($"Failed to export mix to {path}", ex);
            await _dialogs.ShowErrorAsync("Export Mix", $"Failed to export mix.\n\n{ex.Message}");
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private void AddTrack()
    {
        PushUndoSnapshot();
        var track = CreateTrackViewModel(new TrackModel { Name = $"Track {++_trackCounter}" });
        Tracks.Add(track);
        AfterProjectMutation();
        StatusText = $"Added {track.Name}";
    }

    [RelayCommand]
    private void Play()
    {
        if (!Tracks.SelectMany(t => t.Clips).Any())
        {
            StatusText = "Add an audio clip first";
            return;
        }

        try
        {
            if (CurrentTimeSeconds >= BuildDocument().Duration)
                Seek(0);
            _playback.Play();
            IsPlaying = true;
        }
        catch (PlaybackException ex)
        {
            _ = _dialogs.ShowErrorAsync("Playback", ex.Message);
        }
    }

    [RelayCommand]
    private void Pause()
    {
        _playback.Pause();
        IsPlaying = false;
    }

    [RelayCommand]
    private void Stop()
    {
        _playback.Stop();
        IsPlaying = false;
        CurrentTimeSeconds = 0;
    }

    [RelayCommand]
    private void TogglePlayPause()
    {
        if (_playback.IsPlaying)
            Pause();
        else
            Play();
    }

    [RelayCommand(CanExecute = nameof(CanUndo))]
    private void Undo()
    {
        var previous = _undo.Undo(BuildDocument());
        if (previous is null)
            return;
        ApplyDocument(previous, clearUndo: false, markAsSavedBaseline: false);
        RefreshDirty();
    }

    [RelayCommand(CanExecute = nameof(CanRedo))]
    private void Redo()
    {
        var next = _undo.Redo(BuildDocument());
        if (next is null)
            return;
        ApplyDocument(next, clearUndo: false, markAsSavedBaseline: false);
        RefreshDirty();
    }

    [RelayCommand]
    private void ZoomIn() => PixelsPerSecond += 25;

    [RelayCommand]
    private void ZoomOut() => PixelsPerSecond -= 25;

    [RelayCommand]
    private void ResetZoom() => PixelsPerSecond = AppConstants.DefaultPixelsPerSecond;

    [RelayCommand(CanExecute = nameof(CanEditSelection))]
    private void CutSelection() => ExecuteSelection(trimOutside: false);

    [RelayCommand(CanExecute = nameof(CanEditSelection))]
    private void TrimSelection() => ExecuteSelection(trimOutside: true);

    [RelayCommand]
    private async Task ShowShortcutsAsync()
    {
        await _dialogs.ShowInfoAsync("uAudio shortcuts", string.Join(Environment.NewLine, new[]
        {
            "Ctrl+N — новый проект / new project",
            "Ctrl+O — открыть / open",
            "Ctrl+S — сохранить / save",
            "Ctrl+Shift+S — сохранить как / save as",
            "Ctrl+E — экспорт WAV / export WAV",
            "Ctrl+Z / Ctrl+Y — отмена / повтор",
            "Ctrl+T — добавить дорожку / add track",
            "Space — play/pause",
            "Esc — стоп / stop",
            "Ctrl+X — вырезать выделение / cut selection",
            "Ctrl+Shift+X — обрезать вне выделения / trim outside selection",
            "Ctrl++ / Ctrl+- / Ctrl+0 — зум / zoom",
            "F1 — горячие клавиши / shortcuts"
        }));
    }

    // ---------- track / clip operations (called by track VMs and the timeline control) ----------

    private async Task AddClipToTrackAsync(TrackViewModel track)
    {
        var path = await _filePicker.PickAudioFileAsync();
        if (path is null)
            return;

        if (!AudioFileTypes.IsSupportedExtension(path))
        {
            await _dialogs.ShowErrorAsync("Ошибка формата", "Поддерживаются только WAV, MP3 и FLAC.");
            return;
        }

        IsBusy = true;
        AudioBuffer buffer;
        try
        {
            buffer = await _bufferCache.GetAsync(path);
        }
        catch (Exception ex)
        {
            AppLogger.Warning($"Could not decode audio file {path}", ex);
            await _dialogs.ShowErrorAsync("Ошибка формата", $"Не удалось прочитать аудиофайл.\n\n{ex.Message}");
            return;
        }
        finally
        {
            IsBusy = false;
        }

        PushUndoSnapshot();
        var startTime = track.Clips.Count == 0 ? 0d : track.Clips.Max(c => c.EndTime) + 0.5d;
        var clipModel = new AudioClip
        {
            FilePath = Path.GetFullPath(path),
            StartTime = startTime,
            OffsetInFile = 0d,
            Duration = buffer.DurationSeconds
        };
        track.Model.Clips.Add(clipModel);

        var clip = new ClipViewModel(clipModel);
        clip.ApplyBuffer(buffer);
        track.Clips.Add(clip);

        AfterProjectMutation();
        StatusText = $"Added {clip.FileName} to {track.Name}";
    }

    private void DeleteTrack(TrackViewModel track)
    {
        PushUndoSnapshot();
        track.Changed -= OnTrackChanged;
        Tracks.Remove(track);
        if (SelectionTrack == track)
            ClearSelection();
        AfterProjectMutation();
    }

    public void OnClipDragStarted() => PushUndoSnapshot();

    public void OnClipMoved(TrackViewModel track, ClipViewModel clip)
    {
        var sorted = track.Clips.OrderBy(c => c.StartTime).ToList();
        track.Clips.Clear();
        foreach (var item in sorted)
            track.Clips.Add(item);
        AfterProjectMutation();
    }

    public void OnSelectionChanged(TrackViewModel track, double start, double end, bool isActive)
    {
        if (!isActive)
        {
            if (SelectionTrack == track)
                ClearSelection();
            return;
        }

        SelectionTrack = track;
        SelectionStart = Math.Min(start, end);
        SelectionEnd = Math.Max(start, end);
        HasSelection = SelectionEnd - SelectionStart > AppConstants.TimeComparisonEpsilonSeconds;
        TimelineInvalidated?.Invoke(this, EventArgs.Empty);
    }

    public void Seek(double seconds)
    {
        _playback.Seek(seconds);
        CurrentTimeSeconds = Math.Max(0d, seconds);
    }

    public void RefreshPlaybackPosition()
    {
        CurrentTimeSeconds = _playback.CurrentTimeSeconds;
        IsPlaying = _playback.IsPlaying;
    }

    // ---------- internals ----------

    private void ExecuteSelection(bool trimOutside)
    {
        if (SelectionTrack is null || !HasSelection)
            return;

        PushUndoSnapshot();
        var targets = EditAllTracks ? Tracks.ToList() : new List<TrackViewModel> { SelectionTrack };
        foreach (var track in targets)
        {
            if (trimOutside)
                ClipEditing.Trim(track.Model, SelectionStart, SelectionEnd);
            else
                ClipEditing.Cut(track.Model, SelectionStart, SelectionEnd);
            track.SyncClipsFromModel();
        }

        ClearSelection();
        AfterProjectMutation();
        StatusText = trimOutside ? "Trimmed outside selection" : "Cut selection";
    }

    private TrackViewModel CreateTrackViewModel(TrackModel model)
    {
        var track = new TrackViewModel(model, AddClipToTrackAsync, DeleteTrack);
        track.Changed += OnTrackChanged;
        return track;
    }

    private void OnTrackChanged(TrackViewModel track)
    {
        RebuildPlaybackTimeline();
        RefreshDirty();
    }

    private ProjectDocument BuildDocument() => new()
    {
        FormatVersion = AppConstants.ProjectFormatVersion,
        AppName = AppConstants.AppName,
        PixelsPerSecond = PixelsPerSecond,
        EditAllTracks = EditAllTracks,
        CurrentTime = CurrentTimeSeconds,
        Tracks = Tracks.Select(t => t.ToModel()).ToList()
    };

    private TimelineSnapshot BuildSnapshot(out IReadOnlyList<string> missingFiles)
    {
        var missing = new List<string>();
        var renderTracks = new List<TrackRenderData>();

        foreach (var track in Tracks)
        {
            var clips = new List<ClipRenderData>();
            foreach (var clip in track.Clips)
            {
                if (clip.Buffer is null)
                {
                    if (!missing.Contains(clip.FilePath, StringComparer.OrdinalIgnoreCase))
                        missing.Add(clip.FilePath);
                    continue;
                }
                clips.Add(new ClipRenderData(clip.Buffer, clip.StartTime, clip.OffsetInFile, clip.Duration));
            }
            renderTracks.Add(new TrackRenderData((float)track.Volume, track.IsMuted, clips));
        }

        missingFiles = missing;
        return new TimelineSnapshot(renderTracks, BuildDocument().Duration);
    }

    private void ApplyDocument(ProjectDocument document, bool clearUndo, bool markAsSavedBaseline)
    {
        _playback.Pause();
        IsPlaying = false;
        ClearSelection();

        foreach (var track in Tracks)
            track.Changed -= OnTrackChanged;
        Tracks.Clear();

        _pixelsPerSecond = Math.Clamp(document.PixelsPerSecond, AppConstants.MinPixelsPerSecond, AppConstants.MaxPixelsPerSecond);
        OnPropertyChanged(nameof(PixelsPerSecond));
        OnPropertyChanged(nameof(ZoomText));
        EditAllTracks = document.EditAllTracks;

        foreach (var trackModel in document.Tracks)
            Tracks.Add(CreateTrackViewModel(trackModel));

        RecalculateTrackCounter();
        if (clearUndo)
            _undo.Clear();

        _playback.Seek(Math.Max(0d, document.CurrentTime));
        CurrentTimeSeconds = Math.Max(0d, document.CurrentTime);

        if (markAsSavedBaseline)
        {
            _savedSignature = _projectFiles.CreateStateSignature(BuildDocument());
            IsDirty = false;
        }

        TimelineInvalidated?.Invoke(this, EventArgs.Empty);
        _ = LoadAllClipBuffersAsync();
    }

    private async Task LoadAllClipBuffersAsync()
    {
        var clips = Tracks.SelectMany(t => t.Clips).ToList();
        foreach (var clip in clips)
        {
            if (!File.Exists(clip.FilePath))
            {
                clip.IsMissing = true;
                continue;
            }

            try
            {
                var buffer = await _bufferCache.GetAsync(clip.FilePath);
                clip.ApplyBuffer(buffer);
                clip.IsMissing = false;
            }
            catch (Exception ex)
            {
                AppLogger.Warning($"Could not decode {clip.FilePath}", ex);
                clip.IsMissing = true;
                StatusText = $"Could not read {clip.FileName}";
            }
        }

        RebuildPlaybackTimeline();
        TimelineInvalidated?.Invoke(this, EventArgs.Empty);
    }

    private void PushUndoSnapshot() => _undo.Push(BuildDocument());

    private void AfterProjectMutation()
    {
        RebuildPlaybackTimeline();
        RefreshDirty();
        TimelineInvalidated?.Invoke(this, EventArgs.Empty);
    }

    private void RebuildPlaybackTimeline()
    {
        _playback.UpdateTimeline(BuildSnapshot(out _));
    }

    private void RefreshDirty()
    {
        IsDirty = !string.Equals(
            _projectFiles.CreateStateSignature(BuildDocument()),
            _savedSignature,
            StringComparison.Ordinal);
    }

    private void ClearSelection()
    {
        SelectionTrack = null;
        SelectionStart = 0;
        SelectionEnd = 0;
        HasSelection = false;
    }

    private void RecalculateTrackCounter()
    {
        _trackCounter = 0;
        foreach (var track in Tracks)
        {
            if (track.Name.StartsWith("Track ", StringComparison.Ordinal) &&
                int.TryParse(track.Name.AsSpan(6), out var number))
            {
                _trackCounter = Math.Max(_trackCounter, number);
            }
        }
    }

    private void OnPlaybackEnded(object? sender, EventArgs e)
    {
        Dispatcher.UIThread.Post(() =>
        {
            IsPlaying = false;
            RefreshPlaybackPosition();
        });
    }

    private static string PreviewList(IReadOnlyList<string> paths)
    {
        var preview = string.Join(Environment.NewLine, paths.Take(5));
        if (paths.Count > 5)
            preview += $"{Environment.NewLine}...";
        return preview;
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        _playback.PlaybackEnded -= OnPlaybackEnded;
        _playback.Dispose();
        if (_decoder is IDisposable disposable)
            disposable.Dispose();
    }
}
