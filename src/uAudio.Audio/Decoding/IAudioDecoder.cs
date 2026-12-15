namespace uAudio.Audio.Decoding;

public interface IAudioDecoder
{
    /// <summary>Decodes a whole file to the shared output format (44.1 kHz stereo float).</summary>
    Task<AudioBuffer> DecodeAsync(string filePath, CancellationToken cancellationToken = default);
}
