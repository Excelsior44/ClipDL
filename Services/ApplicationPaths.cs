namespace ClipDL.Services;

public static class ApplicationPaths
{
#if CLIPDL_PACKAGED
    public static bool IsPackaged => true;
#else
    public static bool IsPackaged => false;
#endif

    public static string DataDirectory => IsPackaged
        ? EnsureDirectory(Path.Combine(LocalRoot, "Data"))
        : AppContext.BaseDirectory;

    public static string ToolsDirectory => IsPackaged
        ? Path.Combine(LocalRoot, "Components")
        : Path.Combine(AppContext.BaseDirectory, "Tools");

    public static string LicensesDirectory => Path.Combine(LocalRoot, "Licenses");

    public static string StorageDescription => IsPackaged
        ? "Settings and History are saved in %LOCALAPPDATA%\\ClipDL\\Data. Bundled media tools are stored in %LOCALAPPDATA%\\ClipDL\\Components. These files remain when you delete the downloaded EXE."
        : "Settings and History are saved beside the application. Media tools are in its Tools folder.";

    public static string LocalRoot
    {
        get
        {
            var local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(local) || !Path.IsPathFullyQualified(local))
                throw new IOException("Windows did not provide a usable Local AppData folder.");
            return Path.Combine(local, "ClipDL");
        }
    }

    private static string EnsureDirectory(string path)
    {
        Directory.CreateDirectory(path);
        return path;
    }
}
