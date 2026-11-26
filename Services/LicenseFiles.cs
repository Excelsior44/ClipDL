namespace ClipDL.Services;

internal static class LicenseFiles
{
    public static void EnsureAvailable()
    {
        Directory.CreateDirectory(ApplicationPaths.LicensesDirectory);
        var assembly = typeof(LicenseFiles).Assembly;
        foreach (var resource in assembly.GetManifestResourceNames())
        {
            var fileName = resource == "ClipDL.Licenses.ClipDL.txt" ? "ClipDL-LICENSE.txt"
                : resource.StartsWith("ClipDL.ThirdParty.", StringComparison.Ordinal)
                    ? resource["ClipDL.ThirdParty.".Length..] : null;
            if (fileName is null) continue;
            var path = Path.Combine(ApplicationPaths.LicensesDirectory, fileName);
            // Keep local edits and notices installed with a newer tool.
            if (File.Exists(path)) continue;
            using var stream = assembly.GetManifestResourceStream(resource)!;
            using var reader = new StreamReader(stream);
            Write(fileName, reader.ReadToEnd());
        }
    }

    public static void Write(string fileName, string text)
    {
        var path = Path.Combine(ApplicationPaths.LicensesDirectory, fileName);
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllText(temporary, text);
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary)) File.Delete(temporary);
        }
    }
}
