using Avalonia.Media.Imaging;
using System.Diagnostics;

namespace ClipDL.Services;

public sealed class ThumbnailService
{
    private static readonly HttpClient Client = new() { Timeout = TimeSpan.FromSeconds(12) };

    public async Task<Bitmap?> TryLoadAsync(string? url, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps))
        {
            return null;
        }

        try
        {
            using var response = await Client.GetAsync(uri, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            response.EnsureSuccessStatusCode();
            if (response.Content.Headers.ContentLength is > 10_000_000)
            {
                return null;
            }

            await using var source = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var buffer = new MemoryStream();
            await source.CopyToAsync(buffer, cancellationToken);
            if (buffer.Length > 10_000_000)
            {
                return null;
            }
            buffer.Position = 0;
            return new Bitmap(buffer);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            Debug.WriteLine($"Thumbnail loading failed: {exception.Message}");
            return null;
        }
    }
}
