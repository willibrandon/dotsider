using Dotsider.Infrastructure;
using Hex1b;
using Hex1b.Widgets;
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

        using var view = new SessionView(filePath);
        await using var terminal = DotsiderTerminal.Create(
            presentation,
            app => ctx => view.Build(app, ctx),
            enableInputCoalescing: false);

        await terminal.RunAsync(sessionCts.Token);
    }

    /// <summary>
    /// Owns the session's state, which can only be created once the terminal has built its app.
    /// </summary>
    /// <param name="filePath">The assembly to open.</param>
    private sealed class SessionView(string filePath) : IDisposable
    {
        private readonly ConcurrentQueue<Action<DotsiderState>> _pendingMutations = new();
        private DotsiderState? _state;
        private DotsiderApp? _dotsiderApp;

        /// <summary>Builds the root widget, reusing one app so focus survives each render.</summary>
        internal Hex1bWidget Build(Hex1bApp app, RootContext context)
        {
            _state ??= new DotsiderState(app, filePath, _pendingMutations);
            _dotsiderApp ??= new DotsiderApp(_state);
            return _dotsiderApp.Build(context);
        }

        /// <inheritdoc />
        public void Dispose() => _state?.Dispose();
    }
}
