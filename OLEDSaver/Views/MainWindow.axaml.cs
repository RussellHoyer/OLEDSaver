using Avalonia;
using Avalonia.Controls;
using OLEDSaver.ViewModels;

namespace OLEDSaver.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();

        Opened += (_, _) =>
        {
            if (DataContext is not MainViewModel viewModel)
                return;

            if (Screens.Primary is { } screen)
                viewModel.SetDisplayInfo(screen.Bounds.Width / screen.Scaling, screen.Bounds.Height / screen.Scaling);

            viewModel.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName is nameof(MainViewModel.WindowLeft) or nameof(MainViewModel.WindowTop))
                    Position = new PixelPoint((int)viewModel.WindowLeft, (int)viewModel.WindowTop);
            };
        };

        SizeChanged += (_, _) =>
        {
            if (DataContext is MainViewModel viewModel)
                viewModel.UpdateDisplayInfoCommand.Execute(null);
        };

        PositionChanged += (_, args) =>
        {
            if (DataContext is MainViewModel viewModel)
            {
                viewModel.WindowLeft = args.Point.X;
                viewModel.WindowTop = args.Point.Y;
            }
        };
    }
}