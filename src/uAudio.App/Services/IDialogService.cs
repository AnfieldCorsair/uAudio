namespace uAudio.App.Services;

public enum DialogButtons
{
    Ok,
    YesNo,
    SaveDiscardCancel
}

public enum DialogResult
{
    None,
    Ok,
    Yes,
    No,
    Save,
    Discard,
    Cancel
}

/// <summary>All user dialogs go through here (Avalonia has no MessageBox); view models stay testable.</summary>
public interface IDialogService
{
    Task ShowInfoAsync(string title, string message);
    Task ShowErrorAsync(string title, string message);
    Task<DialogResult> ConfirmAsync(string title, string message, DialogButtons buttons);
}
