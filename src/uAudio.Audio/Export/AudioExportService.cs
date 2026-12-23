using uAudio.Audio.Rendering;
using uAudio.Core;

namespace uAudio.Audio.Export;

public sealed record AudioExportResult(double DurationSeconds, string OutputFilePath);

/// <summary>Offline mix render to 16-bit PCM WAV. Streaming in 1-second blocks: constant memory.</summary>
public sealed class AudioExportService
{
    private readonly MixerRenderer _renderer = new();

    public async Task<AudioExportResult> ExportWaveAsync(
        TimelineSnapshot snapshot,
        string outputFilePath,
        IProgress<double>? progress = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputFilePath);
        if (snapshot.DurationSeconds <= 0d)
            throw new InvalidOperationException("The project has no audio clips to export.");

        var fullOutputPath = Path.GetFullPath(outputFilePath);
        Directory.CreateDirectory(Path.GetDirectoryName(fullOutputPath)!);

        var totalFrames = (long)Math.Ceiling(snapshot.DurationSeconds * AppConstants.OutputSampleRate);
        var tempPath = fullOutputPath + ".tmp";

        await Task.Run(() =>
        {
            using var stream = new FileStream(tempPath, FileMode.Create, FileAccess.Write, FileShare.None);
            WavFileWriter.WriteHeader(stream, totalFrames, AppConstants.OutputSampleRate, AppConstants.OutputChannelCount);

            var blockFrames = AppConstants.OutputSampleRate; // 1 second
            var samples = new float[blockFrames * AppConstants.OutputChannelCount];
            var bytes = new byte[blockFrames * AppConstants.OutputChannelCount * 2];

            for (long frame = 0; frame < totalFrames; frame += blockFrames)
            {
                cancellationToken.ThrowIfCancellationRequested();
                var framesNow = (int)Math.Min(blockFrames, totalFrames - frame);
                var slice = samples.AsSpan(0, framesNow * AppConstants.OutputChannelCount);
                _renderer.Render(snapshot, frame, slice);

                for (var i = 0; i < slice.Length; i++)
                {
                    var clamped = Math.Clamp(slice[i], -1f, 1f);
                    var value = (short)Math.Round(clamped * short.MaxValue);
                    bytes[i * 2] = (byte)(value & 0xFF);
                    bytes[i * 2 + 1] = (byte)((value >> 8) & 0xFF);
                }

                stream.Write(bytes, 0, framesNow * AppConstants.OutputChannelCount * 2);
                progress?.Report((double)(frame + framesNow) / totalFrames);
            }

            stream.Flush();
        }, cancellationToken).ConfigureAwait(false);

        File.Move(tempPath, fullOutputPath, overwrite: true);
        return new AudioExportResult(snapshot.DurationSeconds, fullOutputPath);
    }
}

internal static class WavFileWriter
{
    public static void WriteHeader(Stream stream, long frameCount, int sampleRate, int channels)
    {
        var byteRate = sampleRate * channels * 2;
        var blockAlign = (short)(channels * 2);
        var dataSize = frameCount * blockAlign;

        using var writer = new BinaryWriter(stream, System.Text.Encoding.ASCII, leaveOpen: true);
        writer.Write("RIFF"u8);
        writer.Write((uint)(36 + dataSize));
        writer.Write("WAVE"u8);
        writer.Write("fmt "u8);
        writer.Write(16u);
        writer.Write((ushort)1); // PCM
        writer.Write((ushort)channels);
        writer.Write((uint)sampleRate);
        writer.Write((uint)byteRate);
        writer.Write(blockAlign);
        writer.Write((ushort)16);
        writer.Write("data"u8);
        writer.Write((uint)dataSize);
        writer.Flush();
    }
}
