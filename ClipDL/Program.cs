using Avalonia;
using System;
using System.Runtime.InteropServices;
using ClipDL.Services;

namespace ClipDL;

sealed class Program
{
    // Initialization code. Don't use any Avalonia, third-party APIs or any
    // SynchronizationContext-reliant code before AppMain is called: things aren't initialized
    // yet and stuff might break.
    [STAThread]
    public static void Main(string[] args)
    {
        try
        {
            BundledTools.EnsureAvailable();
            LicenseFiles.EnsureAvailable();
            // Prepare persistent storage before initializing the user interface.
            _ = ApplicationPaths.DataDirectory;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            if (OperatingSystem.IsWindows())
                MessageBox(nint.Zero,
                    "ClipDL could not prepare its local files. Check that your Local AppData folder is writable and has enough free space.\n\n" + exception.Message,
                    "ClipDL", 0x10);
            Environment.ExitCode = 1;
            return;
        }
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);
    }

    [DllImport("user32.dll", CharSet = CharSet.Unicode, EntryPoint = "MessageBoxW")]
    private static extern int MessageBox(nint window, string text, string caption, uint type);

    // Avalonia configuration, don't remove; also used by visual designer.
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
#if DEBUG
            .WithDeveloperTools()
#endif
            .WithInterFont()
            .LogToTrace();
}
