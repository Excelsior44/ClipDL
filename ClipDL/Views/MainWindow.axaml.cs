using Avalonia.Controls;
using Avalonia.Interactivity;

namespace ClipDL.Views;

public partial class MainWindow : Window
{
    private bool _shutdownStarted;
    private bool _shutdownComplete;

    public MainWindow()
    {
        InitializeComponent();
        Closing += MainWindow_OnClosing;
    }

    private async void MainWindow_OnClosing(object? sender, WindowClosingEventArgs eventArgs)
    {
        if (_shutdownComplete) return;

        eventArgs.Cancel = true;
        if (_shutdownStarted) return;
        _shutdownStarted = true;

        try
        {
            if (DataContext is ClipDL.ViewModels.MainViewModel viewModel)
            {
                await viewModel.ShutdownAsync();
            }
        }
        finally
        {
            _shutdownComplete = true;
            Close();
        }
    }

    private void MinimizeButton_OnClick(object? sender, RoutedEventArgs eventArgs) =>
        WindowState = WindowState.Minimized;

    private void CloseButton_OnClick(object? sender, RoutedEventArgs eventArgs) => Close();

}
