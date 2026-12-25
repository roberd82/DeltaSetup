namespace DeltaSetup.Core;

public readonly record struct TransferProgress(long BytesReceived, long? TotalBytes);

public sealed class DownloadException(string fileName, Exception? inner)
    : Exception($"Failed to download {fileName} from both the main URL and the mirror.", inner) {
    public string FileName { get; } = fileName;
}

public sealed class IncompleteDownloadException() : IOException("The download ended early.");

public static class Downloader {
    private static readonly TimeSpan StallTimeout = TimeSpan.FromSeconds(30);
    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient() {
        // This timeout only covers connecting and receiving the response headers.
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("DeltaSetup");
        return client;
    }

    // Downloads into destinationDir (which must exist): main URL first, then the mirror.
    public static async Task<string> DownloadAsync(DownloadSource source, string destinationDir,
                                                   IProgress<TransferProgress>? progress,
                                                   CancellationToken ct) {
        var finalPath = Path.Combine(destinationDir, source.FileName);
        var partPath = finalPath + ".part";
        Exception? lastError = null;

        foreach (var url in new[] { source.Url, source.MirrorUrl }) {
            try {
                await DownloadOnceAsync(url, partPath, progress, ct);
                File.Move(partPath, finalPath, overwrite: true);
                return finalPath;
            } catch (Exception ex) when (!ct.IsCancellationRequested
                                         && ex is HttpRequestException or IOException or OperationCanceledException) {
                lastError = ex;   // try the next URL
            }
        }

        try {
            File.Delete(partPath);
        } catch (IOException) {
            // leftover partial file; the workspace cleanup removes it
        }

        throw new DownloadException(source.FileName, lastError);
    }

    private static async Task DownloadOnceAsync(string url, string partPath,
                                                IProgress<TransferProgress>? progress,
                                                CancellationToken ct) {
        using var response = await Http.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, ct);
        response.EnsureSuccessStatusCode();

        var total = response.Content.Headers.ContentLength;
        await using var input = await response.Content.ReadAsStreamAsync(ct);
        await using var output = new FileStream(partPath, FileMode.Create, FileAccess.Write,
                                                FileShare.None, 81920, true);

        var buffer = new byte[81920];
        long received = 0;
        using var stall = CancellationTokenSource.CreateLinkedTokenSource(ct);

        while (true) {
            // Give up if the connection goes quiet, but let the user's own cancel through untouched.
            stall.CancelAfter(StallTimeout);
            var read = await input.ReadAsync(buffer, stall.Token);

            if (read == 0) {
                break;
            }

            await output.WriteAsync(buffer.AsMemory(0, read), ct);
            received += read;
            progress?.Report(new TransferProgress(received, total));
        }

        if (total.HasValue && received != total.Value) {
            throw new IncompleteDownloadException();
        }
    }
}
