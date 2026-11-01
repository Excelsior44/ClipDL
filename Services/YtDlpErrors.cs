namespace ClipDL.Services;

internal static class YtDlpErrors
{
    // Callers normalize case and handle operation-specific errors after these shared rules.
    public static string? GetCommonMessage(string normalizedError)
    {
        if (normalizedError.Contains("playlist"))
            return "This link contains multiple media items. ClipDL currently supports single-media downloads only.";
        if (normalizedError.Contains("unsupported url")) return "This link is not supported by YT-DLP.";
        if (normalizedError.Contains("private")) return "This media is private and cannot be accessed without permission.";
        if (normalizedError.Contains("login") || normalizedError.Contains("sign in") || normalizedError.Contains("cookies") ||
            normalizedError.Contains("authentication") || normalizedError.Contains("age-restricted"))
            return "This media requires an account or login. ClipDL does not support authenticated downloads yet.";
        if (normalizedError.Contains("unavailable") || normalizedError.Contains("removed") || normalizedError.Contains("deleted"))
            return "This media is unavailable or has been removed.";
        return null;
    }
}
