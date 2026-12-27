using Dotsider.Infrastructure;
using Hex1b;
using System.Collections.Concurrent;
using System.Text;
using System.Threading.Channels;

namespace Dotsider.Tests;

/// <summary>
/// Tests the terminal construction and shutdown shared by every Dotsider TUI entry point.
/// </summary>
/// <param name="testContext">The context that supplies the cancellation token.</param>
[TestClass]
public class DotsiderTerminalTests(TestContext testContext)
{
    private const string EnterAlternateScreen = "\x1b[?1049h";
    private const string ExitAlternateScreen = "\x1b[?1049l";
    private const string EnableMouse = "\x1b[?1003h";
    private const string DisableMouse = "\x1b[?1003l";
    private const string ExitRawMode = "<exit-raw>";

    private readonly TestContext _testContext = testContext;

    /// <summary>
    /// Verifies a stopped app restores the screen and mouse before the terminal leaves raw mode.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task RunAsync_AppStops_RestoresTerminalBeforeReturning()
    {
        var ct = _testContext.CancellationToken;
        var presentation = new RecordingPresentationAdapter();
        Hex1bApp? app = null;
        await using var terminal = DotsiderTerminal.Create(
            new EscapeTimeoutPresentationAdapter(presentation),
            created =>
            {
                app = created;
                return ctx => ctx.Text("terminal-ready");
            });

        var run = terminal.RunAsync(ct);
        await TestHelpers.WaitUntilAsync(
            () => presentation.Output.Contains("terminal-ready", StringComparison.Ordinal), TimeSpan.FromSeconds(10));
        Assert.IsNotNull(app);
        app.RequestStop();
        await run.WaitAsync(TimeSpan.FromSeconds(10), ct);

        var output = presentation.Output;
        Assert.Contains(EnterAlternateScreen, output);
        Assert.Contains(EnableMouse, output);
        var rawModeExit = output.IndexOf(ExitRawMode, StringComparison.Ordinal);
        Assert.IsGreaterThanOrEqualTo(0, rawModeExit);
        Assert.Contains(ExitAlternateScreen, output[..rawModeExit]);
        Assert.Contains(DisableMouse, output[..rawModeExit]);
    }

    /// <summary>
    /// Verifies cancellation ends the run normally, which the website relies on when a session closes.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task RunAsync_Canceled_ReturnsWithoutThrowing()
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(_testContext.CancellationToken);
        var presentation = new RecordingPresentationAdapter();
        await using var terminal = DotsiderTerminal.Create(
            new EscapeTimeoutPresentationAdapter(presentation),
            _ => ctx => ctx.Text("terminal-ready"),
            enableInputCoalescing: false);

        var run = terminal.RunAsync(cancellation.Token);
        await TestHelpers.WaitUntilAsync(
            () => presentation.Output.Contains("terminal-ready", StringComparison.Ordinal), TimeSpan.FromSeconds(10));
        await cancellation.CancelAsync();

        Assert.AreEqual(0, await run.WaitAsync(TimeSpan.FromSeconds(10), _testContext.CancellationToken));
    }

    /// <summary>
    /// Verifies a lone Escape byte passes through the timeout adapter and reaches the app.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task RunAsync_LoneEscape_ReachesApp()
    {
        var ct = _testContext.CancellationToken;
        var presentation = new RecordingPresentationAdapter();
        await using var terminal = DotsiderTerminal.Create(
            new EscapeTimeoutPresentationAdapter(presentation, TimeSpan.FromMilliseconds(20)),
            app => ctx => ctx.Button("terminal-ready").InputBindings(bindings =>
                bindings.Key(Hex1b.Input.Hex1bKey.Escape).Action(_ => app.RequestStop(), "Stop")));

        var run = terminal.RunAsync(ct);
        await TestHelpers.WaitUntilAsync(
            () => presentation.Output.Contains("terminal-ready", StringComparison.Ordinal), TimeSpan.FromSeconds(10));
        presentation.EnqueueInput([0x1b]);

        await run.WaitAsync(TimeSpan.FromSeconds(10), ct);
    }

    private sealed class RecordingPresentationAdapter : IHex1bTerminalPresentationAdapter
    {
        private readonly Channel<ReadOnlyMemory<byte>> _input = Channel.CreateUnbounded<ReadOnlyMemory<byte>>();
        private readonly ConcurrentQueue<string> _output = new();

        internal string Output => string.Concat(_output);

        public int Width => 80;
        public int Height => 24;
        public TerminalCapabilities Capabilities => new()
        {
            SupportsMouse = true,
            Supports256Colors = true,
            SupportsTrueColor = true,
            SupportsAlternateScreen = true
        };

        public event Action<int, int>? Resized { add { } remove { } }

        public event Action? Disconnected { add { } remove { } }

        internal void EnqueueInput(byte[] data) => _input.Writer.TryWrite(data);

        public async ValueTask<ReadOnlyMemory<byte>> ReadInputAsync(CancellationToken ct = default) =>
            await _input.Reader.ReadAsync(ct);

        public ValueTask WriteOutputAsync(ReadOnlyMemory<byte> data, CancellationToken ct = default)
        {
            _output.Enqueue(Encoding.UTF8.GetString(data.Span));
            return ValueTask.CompletedTask;
        }

        public ValueTask FlushAsync(CancellationToken ct = default) => ValueTask.CompletedTask;

        public ValueTask EnterRawModeAsync(CancellationToken ct = default) => ValueTask.CompletedTask;

        public ValueTask ExitRawModeAsync(CancellationToken ct = default)
        {
            _output.Enqueue(ExitRawMode);
            return ValueTask.CompletedTask;
        }

        public (int Row, int Column) GetCursorPosition() => (0, 0);

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
