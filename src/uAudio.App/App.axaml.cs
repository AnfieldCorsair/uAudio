using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using uAudio.App.Services;
using uAudio.App.ViewModels;
using uAudio.App.Views;
using uAudio.Audio.Decoding;
using uAudio.Audio.Export;
using uAudio.Audio.Playback;
using uAudio.Core.Services;

namespace uAudio.App;

public partial class App : Application
{
    public override void Initialize() => AvaloniaXamlLoader.Load(this);

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            // Composition root: services are plain objects, the view model knows no Avalonia window types.
            var decoder = new SoundFlowAudioDecoder();
            var viewModel = new MainWindowViewModel(
                projectFiles: new ProjectFileService(),
                recoveryFiles: new RecoveryFileService(),
                playback: new PlaybackEngine(),
                bufferCache: new AudioBufferCache(decoder),
                exporter: new AudioExportService(),
                decoder: decoder,
                dialogs: new DialogService(() => desktop.MainWindow),
                filePicker: new FilePickerService(() => desktop.MainWindow));

            desktop.MainWindow = new MainWindow(viewModel);
        }

        base.OnFrameworkInitializationCompleted();
    }
}
