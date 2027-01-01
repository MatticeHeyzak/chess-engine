using ChessEngine.Game.Logging;
using ChessEngine.Game.Storage;
using ChessEngine.Server;
using ChessEngine.Server.Discovery;
using ChessEngine.Server.Host;
using Microsoft.Extensions.Logging;

var logFile = new RollingFileOptions(AppPaths.Default().Logs, "server.log");
using var loggers = LoggerFactory.Create(logging => logging
    .AddSimpleConsole()
    .AddProvider(new RollingFileLoggerProvider(logFile, TimeProvider.System)));

using var stop = new CancellationTokenSource();
Console.CancelKeyPress += (_, pressed) =>
{
    pressed.Cancel = true;
    stop.Cancel();
};

try
{
    var options = HostArguments.Parse(args);
    await using var server = await GameServer.StartAsync(options, loggers, TimeProvider.System, stop.Token);

    foreach (var address in LanAddresses.Find())
        Console.WriteLine($"LAN address: {address}:{server.LanPort}");

    Console.WriteLine($"Tunnel target: http://127.0.0.1:{server.TunnelPort}");
    Console.WriteLine($"Invite token (tunnel only): {server.InviteToken}");
    Console.WriteLine("Press Ctrl+C to stop.");

    await Task.Delay(Timeout.Infinite, stop.Token);
}
catch (OperationCanceledException) when (stop.IsCancellationRequested)
{
    Console.WriteLine("Server stopped.");
}
catch (Exception exception) when (exception is FormatException or OverflowException or HostingException)
{
    Console.Error.WriteLine(exception.Message);
    Console.Error.WriteLine(HostArguments.Usage);
    return 1;
}

return 0;
