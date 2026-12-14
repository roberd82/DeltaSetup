using System.Net;
using System.Net.Sockets;

namespace DeltaSetup.Core.Tests;

public sealed class DownloaderTests : IDisposable {
    private readonly string _tmp = Path.Combine(Path.GetTempPath(), "deltasetup-" + Guid.NewGuid().ToString("N"));
    private readonly byte[] _payload = Enumerable.Range(0, 200_000).Select(i => (byte)(i % 251)).ToArray();
    private readonly HttpListener _listener = new();
    private readonly string _baseUrl;

    public DownloaderTests() {
        Directory.CreateDirectory(_tmp);

        var probe = new TcpListener(IPAddress.Loopback, 0);
        probe.Start();
        var port = ((IPEndPoint)probe.LocalEndpoint).Port;
        probe.Stop();

        _baseUrl = $"http://127.0.0.1:{port}";
        _listener.Prefixes.Add(_baseUrl + "/");
        _listener.Start();
        _ = Task.Run(ServeAsync);
    }

    public void Dispose() {
        _listener.Close();

        if (Directory.Exists(_tmp)) {
            Directory.Delete(_tmp, true);
        }
    }

    private async Task ServeAsync() {
        while (_listener.IsListening) {
            HttpListenerContext context;

            try {
                context = await _listener.GetContextAsync();
            } catch (Exception ex) when (ex is HttpListenerException or ObjectDisposedException or InvalidOperationException) {
                return;   // the listener was closed
            }

            if (context.Request.Url!.AbsolutePath == "/ok") {
                context.Response.StatusCode = 200;
                context.Response.ContentLength64 = _payload.Length;
                await context.Response.OutputStream.WriteAsync(_payload);
            } else {
                context.Response.StatusCode = 500;
            }

            context.Response.Close();
        }
    }

    [Fact]
    public async Task DownloadsFromMainUrl_AndReportsProgress() {
        var source = new DownloadSource("file.bin", _baseUrl + "/ok", _baseUrl + "/fail");
        var reports = new List<TransferProgress>();

        var path = await Downloader.DownloadAsync(source, _tmp,
            new SyncProgress<TransferProgress>(reports.Add), CancellationToken.None);

        Assert.Equal(_payload, await File.ReadAllBytesAsync(path));
        Assert.Equal(_payload.Length, reports[^1].BytesReceived);
        Assert.Equal(_payload.Length, reports[^1].TotalBytes);
    }

    [Fact]
    public async Task FallsBackToMirror_WhenMainFails() {
        var source = new DownloadSource("file.bin", _baseUrl + "/fail", _baseUrl + "/ok");

        var path = await Downloader.DownloadAsync(source, _tmp, null, CancellationToken.None);

        Assert.Equal(_payload, await File.ReadAllBytesAsync(path));
    }

    [Fact]
    public async Task BothFail_ThrowsAndLeavesNoFiles() {
        var source = new DownloadSource("file.bin", _baseUrl + "/fail", _baseUrl + "/fail");

        await Assert.ThrowsAsync<DownloadException>(
            () => Downloader.DownloadAsync(source, _tmp, null, CancellationToken.None));

        Assert.Empty(Directory.GetFiles(_tmp));
    }

    [Fact]
    public async Task Cancelled_ThrowsCancellation() {
        var source = new DownloadSource("file.bin", _baseUrl + "/ok", _baseUrl + "/ok");
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Downloader.DownloadAsync(source, _tmp, null, cts.Token));
    }
}
