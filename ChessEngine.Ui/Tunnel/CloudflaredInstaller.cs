using System.Security.Cryptography;
using ChessEngine.Game.Storage;
using Microsoft.Extensions.Logging;

namespace ChessEngine.Ui.Tunnel;

/// <summary>Downloads the pinned cloudflared release and refuses any file that differs from it.</summary>
public sealed class CloudflaredInstaller(HttpClient http, AppPaths paths, ILogger<CloudflaredInstaller> logger)
{
    private const string Version = "2026.12.2";
    private const string Sha256 = "6957105acaf646bd45a85f651057bde93738a7124dc41d6324f8abfe530a7264";
    private const string DownloadUrl =
        $"https://github.com/cloudflare/cloudflared/releases/download/{Version}/cloudflared-windows-amd64.exe";
    private const int BufferBytes = 81_920;
    private static readonly TimeSpan StallLimit = TimeSpan.FromSeconds(30);

    private string ExecutablePath => Path.Combine(paths.Tools, $"cloudflared-{Version}.exe");

    public async Task<string> EnsureInstalledAsync(
        IProgress<TunnelProgress> progress, CancellationToken cancellationToken)
    {
        try
        {
            if (!await IsGenuineAsync(ExecutablePath, cancellationToken))
                await DownloadAsync(progress, cancellationToken);

            return ExecutablePath;
        }
        catch (Exception exception) when (exception is HttpRequestException
                                          || IsStall(exception, cancellationToken))
        {
            throw Failure("Could not download the helper. Check your internet connection.", exception);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            throw Failure("The helper could not be saved. Your antivirus may be blocking it.", exception);
        }
    }

    private TunnelException Failure(string message, Exception exception)
    {
        logger.LogWarning(exception, "Installing cloudflared failed");
        return new TunnelException(message, exception);
    }

    private async Task DownloadAsync(IProgress<TunnelProgress> progress, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(paths.Tools);
        var partialPath = ExecutablePath + ".part";

        using var response = await http.GetAsync(
            DownloadUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        await SaveAsync(response.Content, partialPath, progress, cancellationToken);

        if (!await IsGenuineAsync(partialPath, cancellationToken))
        {
            File.Delete(partialPath);
            throw new TunnelException("The download did not match the expected file, so it was discarded.");
        }

        File.Move(partialPath, ExecutablePath, overwrite: true);
    }

    private static async Task SaveAsync(
        HttpContent content, string path, IProgress<TunnelProgress> progress, CancellationToken cancellationToken)
    {
        using var stall = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        stall.CancelAfter(StallLimit);
        await using var source = await content.ReadAsStreamAsync(stall.Token);
        await using var target = File.Create(path);
        var buffer = new byte[BufferBytes];
        long total = 0;

        int count;
        while ((count = await source.ReadAsync(buffer, stall.Token)) > 0)
        {
            stall.CancelAfter(StallLimit);
            await target.WriteAsync(buffer.AsMemory(0, count), stall.Token);
            total += count;
            Report(progress, total, content.Headers.ContentLength);
        }
    }

    private static void Report(IProgress<TunnelProgress> progress, long done, long? expected)
    {
        var percent = expected > 0 ? (int)(done * 100 / expected.Value) : 0;
        progress.Report(new TunnelProgress(TunnelStep.Downloading, percent));
    }

    private static async Task<bool> IsGenuineAsync(string path, CancellationToken cancellationToken)
    {
        if (!File.Exists(path))
            return false;

        await using var stream = File.OpenRead(path);
        var hash = await SHA256.HashDataAsync(stream, cancellationToken);
        return Convert.ToHexStringLower(hash) == Sha256;
    }

    private static bool IsStall(Exception exception, CancellationToken cancellationToken)
        => exception is OperationCanceledException && !cancellationToken.IsCancellationRequested;
}
