namespace uAudio.Core.Models;

public sealed class RecoveryDocument
{
    public int FormatVersion { get; set; } = AppConstants.ProjectFormatVersion;
    public string AppName { get; set; } = AppConstants.AppName;
    public DateTime SavedUtc { get; set; } = DateTime.UtcNow;
    public string SourceProjectPath { get; set; } = string.Empty;
    public string SourceProjectName { get; set; } = string.Empty;
    public ProjectDocument Project { get; set; } = new();
}
