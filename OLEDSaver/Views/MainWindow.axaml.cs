using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using OLEDSaver.ViewModels;

namespace OLEDSaver.Views;

public partial class MainWindow : Window
{
    private MainViewModel? _viewModel;
    private bool _restorePending;

    public MainWindow()
    {
        InitializeComponent();

        Opened += (_, _) =>
        {
            if (DataContext is not MainViewModel viewModel)
                return;

            _viewModel = viewModel;
            viewModel.RestorePositionRequested += OnRestorePositionRequested;

            if (Screens.Primary is { } screen)
                viewModel.SetDisplayInfo(screen.Bounds.Width / screen.Scaling, screen.Bounds.Height / screen.Scaling);
        };

        Closed += (_, _) =>
        {
            if (_viewModel is null)
                return;

            _viewModel.RestorePositionRequested -= OnRestorePositionRequested;
            _viewModel = null;
        };

        SizeChanged += (_, _) =>
        {
            if (DataContext is MainViewModel viewModel)
                viewModel.UpdateDisplayInfoCommand.Execute(null);
        };

        PositionChanged += (_, args) =>
        {
            if (_restorePending || WindowState != WindowState.Normal ||
                DataContext is not MainViewModel viewModel || viewModel.BlackoutSwitch)
                return;

            viewModel.WindowLeft = args.Point.X;
            viewModel.WindowTop = args.Point.Y;
        };
    }

    private void OnRestorePositionRequested(double left, double top)
    {
        _restorePending = true;
        Dispatcher.UIThread.Post(() =>
        {
            Position = new PixelPoint((int)left, (int)top);
            _restorePending = false;
        }, DispatcherPriority.Background);
    }
}