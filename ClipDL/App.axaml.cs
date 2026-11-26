using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using ClipDL.ViewModels;
using ClipDL.Views;
using ClipDL.Services;

namespace ClipDL;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            var settingsService = new SettingsService();
            var historyService = new HistoryService();
            var toolPaths = new ToolPaths();
            var operationCoordinator = new OperationCoordinator();
            var toolHealthService = new ToolHealthService(toolPaths);
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainViewModel(settingsService, historyService, toolPaths,
                    operationCoordinator, toolHealthService),
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
