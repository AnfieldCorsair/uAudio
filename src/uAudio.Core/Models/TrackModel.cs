namespace uAudio.Core.Models;

public sealed class TrackModel
{
    public string Name { get; set; } = "Track";
    public float Volume { get; set; } = AppConstants.DefaultVolume;
    public bool IsMuted { get; set; }
    public List<AudioClip> Clips { get; set; } = new();

    public TrackModel Clone() => new()
    {
        Name = Name,
        Volume = Volume,
        IsMuted = IsMuted,
        Clips = Clips.Select(c => c.Clone()).ToList()
    };
}
