using CommunityToolkit.Mvvm.ComponentModel;
using uAudio.Audio;
using uAudio.Audio.Rendering;
using uAudio.Core;
using uAudio.Core.Models;

namespace uAudio.App.ViewModels;

public sealed partial class ClipViewModel(AudioClip model) : ObservableObject
{
    public AudioClip Model { get; } = model;

    public Guid Id => Model.Id;
    public string FilePath => Model.FilePath;
    public string FileName => string.IsNullOrWhiteSpace(Model.FilePath) ? "(no file)" : Path.GetFileName(Model.FilePath);
    public double EndTime => Model.EndTime;

    /// <summary>Decoded source, set when loading finishes. Null for missing/unloaded files.</summary>
    public AudioBuffer? Buffer { get; set; }

    /// <summary>Whole-file peaks; clip peaks are a slice of these.</summary>
    public float[] FilePeaks { get; private set; } = Array.Empty<float>();

    [ObservableProperty]
    private float[] _peaks = Array.Empty<float>();

    [ObservableProperty]
    private bool _isMissing;

    public double StartTime
    {
        get => Model.StartTime;
        set
        {
            if (Math.Abs(Model.StartTime - value) < double.Epsilon)
                return;
            Model.StartTime = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(EndTime));
        }
    }

    public double Duration => Model.Duration;
    public double OffsetInFile => Model.OffsetInFile;

    public void ApplyBuffer(AudioBuffer buffer)
    {
        Buffer = buffer;
        FilePeaks = PeakCalculator.Compute(buffer, AppConstants.WaveformPeakCount);
        RefreshPeaks();
    }

    /// <summary>Reuses another clip's decoded buffer and peaks (after cut/trim split this clip).</summary>
    public void InheritAudio(ClipViewModel source)
    {
        Buffer = source.Buffer;
        FilePeaks = source.FilePeaks;
        RefreshPeaks();
    }

    public void RefreshPeaks()
    {
        Peaks = Buffer is null || FilePeaks.Length == 0
            ? Array.Empty<float>()
            : PeakCalculator.SliceForClip(FilePeaks, Buffer, Model.OffsetInFile, Model.Duration, 512);
    }
}
