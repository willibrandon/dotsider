using Hex1b;
using Hex1b.Diagnostics;
using Hex1b.Widgets;

namespace Dotsider.Infrastructure;

/// <summary>
/// Builds the terminals that host Dotsider's interactive applications.
/// </summary>
/// <remarks>
/// Hex1b applications are created by the terminal builder. The terminal creates the
/// <see cref="Hex1bApp"/> when <see cref="Hex1bTerminal.RunAsync"/> starts and disposes it
/// before that call returns, so callers dispose only their own state and the terminal.
/// </remarks>
public static class DotsiderTerminal
{
    /// <summary>
    /// Creates the local console presentation with Dotsider's escape-key handling.
    /// </summary>
    /// <param name="escapeTimeoutMs">How long to wait for bytes that continue an escape sequence.</param>
    /// <returns>The presentation to pass to <see cref="Create"/>.</returns>
    public static EscapeTimeoutPresentationAdapter CreateConsolePresentation(int escapeTimeoutMs) =>
        new(
            new ConsolePresentationAdapter(enableMouse: true),
            TimeSpan.FromMilliseconds(escapeTimeoutMs));

    /// <summary>
    /// Creates a terminal that hosts a Dotsider application.
    /// </summary>
    /// <param name="presentation">The presentation that connects the terminal to the user.</param>
    /// <param name="configureApp">
    /// Receives the application on its first render and returns the function that builds each frame.
    /// </param>
    /// <param name="diagnosticsName">
    /// The name that identifies the session to Hex1b diagnostics, or <see langword="null"/> to
    /// leave diagnostics off.
    /// </param>
    /// <param name="enableInputCoalescing">Whether rapid input events can share a frame.</param>
    /// <returns>A terminal that runs the application when started and owns the presentation.</returns>
    public static Hex1bTerminal Create(
        EscapeTimeoutPresentationAdapter presentation,
        Func<Hex1bApp, Func<RootContext, Hex1bWidget>> configureApp,
        string? diagnosticsName = null,
        bool enableInputCoalescing = true)
    {
        ArgumentNullException.ThrowIfNull(presentation);
        ArgumentNullException.ThrowIfNull(configureApp);

        var builder = Hex1bTerminal.CreateSlimBuilder()
            .WithPresentation(presentation)
            .WithHex1bApp(
                options =>
                {
                    options.Theme = DotsiderTheme.Create();
                    options.EnableMouse = true;
                    options.EnableInputCoalescing = enableInputCoalescing;
                },
                configureApp);
        if (diagnosticsName is not null)
            builder.AddPresentationFilter(new McpDiagnosticsPresentationFilter(diagnosticsName));

        var terminal = builder.Build();
        presentation.Terminal = terminal;
        return terminal;
    }
}
