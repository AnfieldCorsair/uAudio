using Avalonia.Controls;
using uAudio.App.Views;

namespace uAudio.App.Services;

public sealed class DialogService(Func<Window?> ownerProvider) : IDialogService
{
    public Task ShowInfoAsync(string title, string message) => ShowAsync(title, message, DialogButtons.Ok);

    public Task ShowErrorAsync(string title, string message) => ShowAsync(title, message, DialogButtons.Ok);

    public Task<DialogResult> ConfirmAsync(string title, string message, DialogButtons buttons) =>
        ShowAsync(title, message, buttons);

    private async Task<DialogResult> ShowAsync(string title, string message, DialogButtons buttons)
    {
        var owner = ownerProvider();
        var dialog = new MessageDialog(title, message, buttons);
        if (owner is null)
            return DialogResult.Cancel;
        return await dialog.ShowDialog<DialogResult>(owner);
    }
}
