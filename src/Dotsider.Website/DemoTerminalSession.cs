using Dotsider.Infrastructure;
using Hex1b;
using System.Collections.Concurrent;
using System.Net.WebSockets;

namespace Dotsider.Website;

/// <summary>
/// Runs dotsider for one browser client over its WebSocket.
/// </summary>
internal static class DemoTerminalSession
{
    /// <summary>
    /// Runs the terminal until the app stops, the client closes its WebSocket, or
    /// <paramref name="ct"/> is canceled.
    /// </summary>
    /// <param name="webSocket">The accepted client connection.</param>
    /// <param name="assemblyPath">The assembly to open.</param>
    /// <param name="ct">Ends the session on timeout, disconnection, or shutdown.</param>
    internal static async Task RunAsync(WebSocket webSocket, string assemblyPath, CancellationToken ct)
    {
        var filePath = Path.GetFullPath(assemblyPath);
        using var sessionCts = CancellationTokenSource.CreateLinkedTokenSource(ct);

        await using var wsAdapter = new WebSocketPresentationAdapter(webSocket, 120, 36, enableMouse: true);
        await using var presentation = new EscapeTimeoutPresentationAdapter(wsAdapter);

        // A close handshake leaves the connection itself up until the server answers, so the
        // request is not aborted. Ending the session here sends that answer and frees its slot.
        presentation.InputEnded += sessionCts.Cancel;

        var pendingMutations = new ConcurrentQueue<Action<DotsiderState>>();
        DotsiderState? state = null;
        DotsiderApp? dotsiderApp = null;

        try
        {
            await using var terminal = DotsiderTerminal.Create(
                presentation,
                hex1bApp => ctx =>
                {
                    state ??= new DotsiderState(hex1bApp, filePath, pendingMutations);
                    dotsiderApp ??= new DotsiderApp(state);
                    return dotsiderApp.Build(ctx);
                },
                enableInputCoalescing: false);

            await terminal.RunAsync(sessionCts.Token);
        }
        finally
        {
            state?.Dispose();
        }
    }
}
