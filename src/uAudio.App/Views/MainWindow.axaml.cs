using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using uAudio.App.ViewModels;
using uAudio.Core;

namespace uAudio.App.Views;

public partial class MainWindow : Window
{
    private readonly MainWindowViewModel? _viewModel;
    private readonly DispatcherTimer _playheadTimer;
    private readonly DispatcherTimer _autosaveTimer;
    private bool _closeConfirmed;
    private bool _initialized;

    // For the XAML runtime loader / designer only; the app uses the view-model constructor.
    public MainWindow()
        : this(null)
    {
    }

    public MainWindow(MainWindowViewModel? viewModel)
    {
        _viewModel = viewModel;
        InitializeComponent();
        DataContext = viewModel;

        if (_viewModel is not null)
        {
            var vm = _viewModel;
            Timeline.SeekRequested += time => vm.Seek(time);
            Timeline.ClipDragStarted += () => vm.OnClipDragStarted();
            Timeline.ClipMoved += (track, clip) => vm.OnClipMoved(track, clip);
            Timeline.SelectionChanged += (track, start, end, active) => vm.OnSelectionChanged(track, start, end, active);
            Timeline.CutRequested += () => vm.CutSelectionCommand.Execute(null);
            Timeline.TrimRequested += () => vm.TrimSelectionCommand.Execute(null);
            vm.TimelineInvalidated += (_, _) => Timeline.Refresh();
        }

        _playheadTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(AppConstants.PlayheadRefreshMilliseconds) };
        _playheadTimer.Tick += (_, _) => _viewModel?.RefreshPlaybackPosition();

        _autosaveTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(AppConstants.AutosaveIntervalSeconds) };
        _autosaveTimer.Tick += async (_, _) =>
        {
            if (_viewModel is not null)
                await _viewModel.OnAutosaveTickAsync();
        };
    }

    protected override async void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        if (_initialized)
            return;
        _initialized = true;
        if (_viewModel is null)
            return;

        _playheadTimer.Start();
        _autosaveTimer.Start();
        await _viewModel.InitializeAsync();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        // Space/Esc are handled here (not in KeyBindings) so Space still types into text boxes.
        var focusIsTextInput = FocusManager?.GetFocusedElement() is TextBox;
        if (e.Key == Key.Space && !focusIsTextInput && _viewModel is not null)
        {
            _viewModel.TogglePlayPauseCommand.Execute(null);
            e.Handled = true;
            return;
        }

        if (e.Key == Key.Escape && _viewModel is not null)
        {
            _viewModel.StopCommand.Execute(null);
            e.Handled = true;
            return;
        }

        base.OnKeyDown(e);
    }

    protected override async void OnClosing(WindowClosingEventArgs e)
    {
        if (_closeConfirmed)
        {
            base.OnClosing(e);
            return;
        }

        if (_viewModel is null)
        {
            base.OnClosing(e);
            return;
        }

        e.Cancel = true;
        if (await _viewModel.ConfirmCloseAsync())
        {
            _closeConfirmed = true;
            _playheadTimer.Stop();
            _autosaveTimer.Stop();
            _viewModel.Dispose();
            Close();
        }
    }
}
