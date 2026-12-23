using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using uAudio.Core;
using uAudio.Core.Models;

namespace uAudio.App.ViewModels;

public sealed partial class TrackViewModel : ObservableObject
{
    private readonly TrackModel _model;

    public TrackViewModel(TrackModel model, Func<TrackViewModel, Task> addClipHandler, Action<TrackViewModel> deleteHandler)
    {
        _model = model ?? throw new ArgumentNullException(nameof(model));
        Clips = new ObservableCollection<ClipViewModel>(model.Clips.Select(c => new ClipViewModel(c)));
        AddClipCommand = new AsyncRelayCommand(() => addClipHandler(this));
        DeleteTrackCommand = new RelayCommand(() => deleteHandler(this));
    }

    /// <summary>Raised on name/volume/mute changes (live playback update + dirty tracking, no undo snapshot).</summary>
    public event Action<TrackViewModel>? Changed;

    public ObservableCollection<ClipViewModel> Clips { get; }
    public IAsyncRelayCommand AddClipCommand { get; }
    public IRelayCommand DeleteTrackCommand { get; }

    public string Name
    {
        get => _model.Name;
        set
        {
            if (_model.Name == value)
                return;
            _model.Name = value;
            OnPropertyChanged();
            Changed?.Invoke(this);
        }
    }

    public double Volume
    {
        get => _model.Volume;
        set
        {
            var clamped = (float)Math.Clamp(value, AppConstants.MinVolume, AppConstants.MaxVolume);
            if (Math.Abs(_model.Volume - clamped) < 0.0001f)
                return;
            _model.Volume = clamped;
            OnPropertyChanged();
            OnPropertyChanged(nameof(VolumePercentText));
            Changed?.Invoke(this);
        }
    }

    public string VolumePercentText => $"{Volume * 100:0}%";

    public bool IsMuted
    {
        get => _model.IsMuted;
        set
        {
            if (_model.IsMuted == value)
                return;
            _model.IsMuted = value;
            OnPropertyChanged();
            Changed?.Invoke(this);
        }
    }

    /// <summary>Deep copy for undo snapshots / saving (clips are cloned too).</summary>
    public TrackModel ToModel()
    {
        var clone = _model.Clone();
        clone.Clips = Clips.Select(c => c.Model.Clone()).ToList();
        return clone;
    }

    /// <summary>Rebuilds the clip collection after range editing rewrote the model.</summary>
    public void SyncClipsFromModel()
    {
        var previousByPath = Clips
            .GroupBy(c => c.FilePath, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.OrdinalIgnoreCase);

        Clips.Clear();
        foreach (var clipModel in _model.Clips.OrderBy(c => c.StartTime))
        {
            var clip = new ClipViewModel(clipModel);
            if (previousByPath.TryGetValue(clipModel.FilePath, out var previous) && previous.Buffer is not null)
                clip.InheritAudio(previous);
            clip.IsMissing = previousByPath.TryGetValue(clipModel.FilePath, out var old) && old.IsMissing;
            Clips.Add(clip);
        }
    }

    internal TrackModel Model => _model;
}
