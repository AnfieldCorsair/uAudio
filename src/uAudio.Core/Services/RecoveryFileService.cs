using System.Text.Json;
using uAudio.Core.Models;

namespace uAudio.Core.Services;

/// <summary>Autosave/recovery storage. Instance-based (testable directory), atomic writes.</summary>
public sealed class RecoveryFileService
{
    private readonly string _recoveryFilePath;

    public RecoveryFileService(string? recoveryDirectory = null)
    {
        var directory = recoveryDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            AppConstants.AppName, "Recovery");
        _recoveryFilePath = Path.Combine(directory, "last-recovery.uaudiorecovery");
    }

    public string RecoveryFilePath => _recoveryFilePath;
    public bool Exists => File.Exists(_recoveryFilePath);

    public void Save(RecoveryDocument recovery)
    {
        ArgumentNullException.ThrowIfNull(recovery);
        Directory.CreateDirectory(Path.GetDirectoryName(_recoveryFilePath)!);

        var persisted = new RecoveryDocument
        {
            FormatVersion = AppConstants.ProjectFormatVersion,
            AppName = string.IsNullOrWhiteSpace(recovery.AppName) ? AppConstants.AppName : recovery.AppName,
            SavedUtc = DateTime.UtcNow,
            SourceProjectPath = recovery.SourceProjectPath ?? string.Empty,
            SourceProjectName = recovery.SourceProjectName ?? string.Empty,
            Project = recovery.Project ?? new ProjectDocument()
        };

        var tempPath = _recoveryFilePath + ".tmp";
        File.WriteAllText(tempPath, JsonSerializer.Serialize(persisted, ProjectFileService.SerializerOptions));
        File.Move(tempPath, _recoveryFilePath, overwrite: true);
    }

    public RecoveryDocument? TryLoad()
    {
        try
        {
            return Exists ? Load() : null;
        }
        catch (Exception ex)
        {
            AppLogger.Warning("Recovery load failed. The recovery file will be cleared.", ex);
            Clear();
            return null;
        }
    }

    public RecoveryDocument Load()
    {
        if (!Exists)
            throw new FileNotFoundException("Recovery file not found.", _recoveryFilePath);

        return JsonSerializer.Deserialize<RecoveryDocument>(File.ReadAllText(_recoveryFilePath), ProjectFileService.SerializerOptions)
            ?? throw new InvalidOperationException("Recovery file is empty or invalid.");
    }

    public void Clear()
    {
        try
        {
            if (Exists)
                File.Delete(_recoveryFilePath);
        }
        catch (Exception ex)
        {
            AppLogger.Warning("Could not clear recovery file.", ex);
        }
    }
}
