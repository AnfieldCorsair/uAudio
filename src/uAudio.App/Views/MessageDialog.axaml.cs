using Avalonia.Controls;
using Avalonia.Interactivity;
using uAudio.App.Services;

namespace uAudio.App.Views;

public partial class MessageDialog : Window
{
    private readonly DialogResult _primaryResult;
    private readonly DialogResult _secondaryResult;

    public MessageDialog()
        : this(string.Empty, string.Empty, DialogButtons.Ok)
    {
    }

    public MessageDialog(string title, string message, DialogButtons buttons)
    {
        InitializeComponent();
        Title = title;
        MessageText.Text = message;

        switch (buttons)
        {
            case DialogButtons.YesNo:
                PrimaryButton.Content = "Yes";
                SecondaryButton.Content = "No";
                CancelButton.IsVisible = false;
                _primaryResult = DialogResult.Yes;
                _secondaryResult = DialogResult.No;
                break;
            case DialogButtons.SaveDiscardCancel:
                PrimaryButton.Content = "Save";
                SecondaryButton.Content = "Discard";
                CancelButton.Content = "Cancel";
                _primaryResult = DialogResult.Save;
                _secondaryResult = DialogResult.Discard;
                break;
            default:
                PrimaryButton.Content = "OK";
                SecondaryButton.IsVisible = false;
                CancelButton.IsVisible = false;
                _primaryResult = DialogResult.Ok;
                _secondaryResult = DialogResult.None;
                break;
        }
    }

    private void PrimaryButton_Click(object? sender, RoutedEventArgs e) => Close(_primaryResult);
    private void SecondaryButton_Click(object? sender, RoutedEventArgs e) => Close(_secondaryResult);
    private void CancelButton_Click(object? sender, RoutedEventArgs e) => Close(DialogResult.Cancel);
}
