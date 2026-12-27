using Hex1b;
using Hex1b.Automation;
using Hex1b.Input;
using Hex1b.Widgets;
using System.Runtime.InteropServices;

namespace Dotsider.Tests;

/// <summary>
/// Tests for Dynamic Tab Guard.
/// </summary>
[TestClass]
public sealed class DynamicTabGuardTests : IDisposable
{
    private static SampleAssemblyFixture Samples => SampleAssemblyHost.Instance;

    private Hex1bAppWorkloadAdapter? _workload;
    private Hex1bTerminal? _terminal;
    private Hex1bApp? _hex1bApp;
    private DotsiderState? _state;

    private Hex1bApp CreateApp()
    {
        _workload = new Hex1bAppWorkloadAdapter();
        _terminal = Hex1bTerminal.CreateBuilder()
            .WithWorkload(_workload)
            .WithHeadless()
            .WithDimensions(80, 24)
            .Build();
        _hex1bApp = TestHex1bApp.Create(
            _ => Task.FromResult<Hex1bWidget>(new TextBlockWidget("test")),
            new Hex1bAppOptions { WorkloadAdapter = _workload });
        return _hex1bApp;
    }

    private (Hex1bTerminal terminal, Hex1bApp app) CreateDotsiderApp(
        string dllPath,
        string? dynamicAnalysisUnavailableReason = null)
    {
        _workload = new Hex1bAppWorkloadAdapter();
        _terminal = Hex1bTerminal.CreateBuilder()
            .WithWorkload(_workload)
            .WithHeadless()
            .WithDimensions(120, 30)
            .Build();
        DotsiderApp? dotsiderApp = null;
        _hex1bApp = TestHex1bApp.Create(
            ctx =>
            {
                _state ??= new DotsiderState(_hex1bApp!, dllPath);
                if (dynamicAnalysisUnavailableReason is not null)
                {
                    _state.DynamicAnalysisUnavailableReason =
                        dynamicAnalysisUnavailableReason;
                }

                dotsiderApp ??= new DotsiderApp(_state);
                return Task.FromResult<Hex1bWidget>(dotsiderApp.Build(ctx));
            },
            new Hex1bAppOptions
            {
                WorkloadAdapter = _workload,
                EnableInputCoalescing = false
            });
        return (_terminal, _hex1bApp);
    }

    /// <summary>
    /// Disposes test resources created during the run.
    /// </summary>
    public void Dispose()
    {
        GC.SuppressFinalize(this);
        _state?.Dispose();
        _hex1bApp?.Dispose();
        _terminal?.Dispose();
    }

    // --- Unit tests ---

    /// <summary>
    /// Verifies is net framework true for net fx console.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void IsNetFramework_TrueForNetFxConsole()
    {
        TestSkip.Unless(RuntimeInformation.IsOSPlatform(OSPlatform.Windows), "net48 sample is Windows-only");
        var app = CreateApp();
        using var state = new DotsiderState(app, Samples.NetFxConsoleExe!);
        Assert.IsTrue(state.IsNetFramework);
        Assert.Contains(".NETFramework", state.Analyzer.TargetFramework!);
    }

    /// <summary>
    /// CLR 2 root carries no <c>TargetFrameworkAttribute</c>, but the binder still detects
    /// .NET Framework via the mscorlib v2 reference. Both <c>IsNetFramework</c> (the Dynamic-tab
    /// gate) and <c>EffectiveTargetFrameworkDisplay</c> (the General-tab line) must reflect the
    /// inferred state — otherwise EventPipe tracing would be wrongly enabled and the General tab
    /// would show "(unknown)".
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void IsNetFramework_TrueForClr2RootWithoutTfa_AndDisplayShowsInferredLabel()
    {
        TestSkip.Unless(RuntimeInformation.IsOSPlatform(OSPlatform.Windows), "net35 sample is Windows-only");
        Assert.IsNotNull(Samples.NetFxBindingRedirectsClr2Exe);
        var app = CreateApp();
        using var state = new DotsiderState(app, Samples.NetFxBindingRedirectsClr2Exe!);

        Assert.IsTrue(state.IsNetFramework);
        Assert.IsNull(state.Analyzer.TargetFramework); // no TFA on the assembly
        var display = state.EffectiveTargetFrameworkDisplay;
        Assert.Contains("CLR v2.0", display);
        Assert.Contains("inferred", display, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Verifies is net framework false for core apps.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void IsNetFramework_FalseForCoreApps()
    {
        var app = CreateApp();
        string[] paths = [Samples.HelloWorldDll, Samples.RichLibraryDll, Samples.ComplexAppDll];
        foreach (var path in paths)
        {
            using var state = new DotsiderState(app, path);
            Assert.IsFalse(state.IsNetFramework, $"IsNetFramework should be false for {Path.GetFileName(path)}");
        }
    }

    /// <summary>
    /// Verifies is native aot true for native aot console.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void IsNativeAot_TrueForNativeAotConsole()
    {
        var app = CreateApp();
        using var state = new DotsiderState(app, Samples.NativeAotConsoleExe!);
        Assert.IsTrue(state.IsNativeAot);
    }

    // --- Input sequence tests ---

    /// <summary>
    /// Verifies the Dynamic argument editor commits literal tokens before launching.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Tab8_ArgumentEditor_ValidText_CommitsAndLaunches()
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(
            CancellationToken.None);
        var (terminal, app) = CreateDotsiderApp(Samples.HelloWorldDll);
        var runTask = app.RunAsync(cts.Token);

        await new Hex1bTerminalInputSequenceBuilder()
            .WaitUntil(s => s.InAlternateScreen, TimeSpan.FromSeconds(10))
            .Key(Hex1bKey.D8)
            .WaitUntil(s => s.ContainsText("EventPipe"), TimeSpan.FromSeconds(10))
            .Key(Hex1bKey.A)
            .WaitUntil(_ => _state!.DynamicEditingArgs, TimeSpan.FromSeconds(5))
            .Type("\"two words\" a&b")
            .Key(Hex1bKey.Enter)
            .WaitUntil(
                _ => !_state!.DynamicEditingArgs && _state.Tracer is not null,
                TimeSpan.FromSeconds(10))
            .Build()
            .ApplyAsync(terminal, cts.Token);

        Assert.AreEqual("\"two words\" a&b", _state!.DynamicArguments);
        Assert.HasCount(2, _state.DynamicArgumentList);
        Assert.AreEqual("two words", _state.DynamicArgumentList[0]);
        Assert.AreEqual("a&b", _state.DynamicArgumentList[1]);

        _state.Tracer?.Stop();
        cts.Cancel();
        await runTask;
    }

    /// <summary>
    /// Verifies malformed argument text remains editable and does not launch a process.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Tab8_ArgumentEditor_UnmatchedQuote_ShowsNoticeWithoutLaunching()
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(
            CancellationToken.None);
        var (terminal, app) = CreateDotsiderApp(Samples.HelloWorldDll);
        var runTask = app.RunAsync(cts.Token);

        await new Hex1bTerminalInputSequenceBuilder()
            .WaitUntil(s => s.InAlternateScreen, TimeSpan.FromSeconds(10))
            .Key(Hex1bKey.D8)
            .WaitUntil(s => s.ContainsText("EventPipe"), TimeSpan.FromSeconds(10))
            .Key(Hex1bKey.A)
            .WaitUntil(_ => _state!.DynamicEditingArgs, TimeSpan.FromSeconds(5))
            .Type("\"unterminated")
            .Key(Hex1bKey.Enter)
            .WaitUntil(
                _ => _state!.TransientNotice is not null,
                TimeSpan.FromSeconds(5))
            .Build()
            .ApplyAsync(terminal, cts.Token);

        Assert.IsTrue(_state!.DynamicEditingArgs);
        Assert.IsNull(_state.Tracer);
        Assert.Contains("unmatched quote", _state.TransientNotice!);

        cts.Cancel();
        await runTask;
    }

    /// <summary>
    /// Verifies Escape discards an argument draft and preserves committed arguments.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Tab8_ArgumentEditor_Escape_CancelsDraft()
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(
            CancellationToken.None);
        var (terminal, app) = CreateDotsiderApp(Samples.HelloWorldDll);
        var runTask = app.RunAsync(cts.Token);

        await new Hex1bTerminalInputSequenceBuilder()
            .WaitUntil(s => s.InAlternateScreen, TimeSpan.FromSeconds(10))
            .Key(Hex1bKey.D8)
            .WaitUntil(s => s.ContainsText("EventPipe"), TimeSpan.FromSeconds(10))
            .Key(Hex1bKey.A)
            .WaitUntil(_ => _state!.DynamicEditingArgs, TimeSpan.FromSeconds(5))
            .Type("discarded")
            .Key(Hex1bKey.Escape)
            .WaitUntil(_ => !_state!.DynamicEditingArgs, TimeSpan.FromSeconds(5))
            .Build()
            .ApplyAsync(terminal, cts.Token);

        Assert.AreEqual("", _state!.DynamicArguments);
        Assert.IsEmpty(_state.DynamicArgumentList);
        Assert.IsNull(_state.DynamicArgumentDraft);
        Assert.IsNull(_state.Tracer);

        cts.Cancel();
        await runTask;
    }

    /// <summary>
    /// Verifies tab8 net framework shows guard message.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Tab8_NetFramework_ShowsGuardMessage()
    {
        TestSkip.Unless(RuntimeInformation.IsOSPlatform(OSPlatform.Windows), "net48 sample is Windows-only");
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken.None);
        var (terminal, app) = CreateDotsiderApp(Samples.NetFxConsoleExe!);
        var runTask = app.RunAsync(cts.Token);
        await Task.Delay(100, cts.Token);

        await new Hex1bTerminalInputSequenceBuilder()
            .WaitUntil(s => s.InAlternateScreen, TimeSpan.FromSeconds(10))
            .Key(Hex1bKey.D8) // Navigate to Dynamic tab
            .WaitUntil(s => s.ContainsText(".NET Framework"), TimeSpan.FromSeconds(10))
            .Build()
            .ApplyAsync(terminal, cts.Token);

        // Also confirm the second guard line is visible.
        await new Hex1bTerminalInputSequenceBuilder()
            .WaitUntil(s => s.ContainsText("EventPipe tracing requires"), TimeSpan.FromSeconds(5))
            .Build()
            .ApplyAsync(terminal, cts.Token);

        // Verify tracer was NOT created
        Assert.IsNull(_state!.Tracer);

        cts.Cancel();
        await runTask;
    }

    /// <summary>
    /// Verifies missing trace-host requirements disable process launch.
    /// The Dynamic tab remains discoverable and shows the concrete remedy.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Tab8_TraceHostUnavailable_ShowsGuardWithoutLaunching()
    {
        const string unavailableReason =
            "Dynamic analysis requires the .NET 10 runtime or later.";
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(
            CancellationToken.None);
        var (terminal, app) = CreateDotsiderApp(
            Samples.HelloWorldDll,
            unavailableReason);
        var runTask = app.RunAsync(cts.Token);

        await new Hex1bTerminalInputSequenceBuilder()
            .WaitUntil(s => s.InAlternateScreen, TimeSpan.FromSeconds(10))
            .Key(Hex1bKey.D8)
            .WaitUntil(
                s => s.ContainsText("Dynamic analysis is unavailable"),
                TimeSpan.FromSeconds(10))
            .WaitUntil(
                s => s.ContainsText(".NET 10 runtime or later"),
                TimeSpan.FromSeconds(5))
            .Key(Hex1bKey.Enter)
            .Build()
            .ApplyAsync(terminal, cts.Token);

        Assert.IsNull(_state!.Tracer);
        Assert.AreEqual(
            unavailableReason,
            _state.DynamicAnalysisUnavailableReason);

        cts.Cancel();
        await runTask;
    }

    /// <summary>
    /// Verifies tab8 native aot shows idle view not guard.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Tab8_NativeAot_ShowsIdleViewNotGuard()
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken.None);
        var (terminal, app) = CreateDotsiderApp(Samples.NativeAotConsoleExe!);
        var runTask = app.RunAsync(cts.Token);
        await Task.Delay(100, cts.Token);

        await new Hex1bTerminalInputSequenceBuilder()
            .WaitUntil(s => s.InAlternateScreen, TimeSpan.FromSeconds(10))
            .WaitUntil(s => s.ContainsText("Native AOT Sidecars Detected"), TimeSpan.FromSeconds(10))
            .Key(Hex1bKey.Escape)
            .WaitUntil(s => !s.ContainsText("Native AOT Sidecars Detected"), TimeSpan.FromSeconds(10))
            .Key(Hex1bKey.D8) // Navigate to Dynamic tab
            .WaitUntil(s => s.ContainsText("EventPipe") || s.ContainsText("Launch"),
                TimeSpan.FromSeconds(10))
            .Build()
            .ApplyAsync(terminal, cts.Token);

        // Confirm the old guard text is NOT visible.
        await new Hex1bTerminalInputSequenceBuilder()
            .WaitUntil(s => !s.ContainsText("CoreCLR") && !s.ContainsText("cannot be traced"),
                TimeSpan.FromSeconds(5))
            .Build()
            .ApplyAsync(terminal, cts.Token);

        cts.Cancel();
        await runTask;
    }

    /// <summary>
    /// Verifies native aot navigate all tabs no crash.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task NativeAot_NavigateAllTabs_NoCrash()
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken.None);
        var (terminal, app) = CreateDotsiderApp(Samples.NativeAotConsoleExe!);
        var runTask = app.RunAsync(cts.Token);
        await Task.Delay(100, cts.Token);

        // Wait for initial render, then decline the pre-ILC offer so tab navigation isn't blocked.
        await new Hex1bTerminalInputSequenceBuilder()
            .WaitUntil(s => s.InAlternateScreen, TimeSpan.FromSeconds(10))
            .WaitUntil(s => s.ContainsText("Native AOT Sidecars Detected"), TimeSpan.FromSeconds(10))
            .Key(Hex1bKey.Escape)
            .WaitUntil(s => !s.ContainsText("Native AOT Sidecars Detected"), TimeSpan.FromSeconds(10))
            .Build()
            .ApplyAsync(terminal, cts.Token);

        // Navigate through every tab (1-8) — none should crash
        for (var key = Hex1bKey.D1; key <= Hex1bKey.D8; key++)
        {
            await new Hex1bTerminalInputSequenceBuilder()
                .Key(key)
                .Build()
                .ApplyAsync(terminal, cts.Token);

            await Task.Delay(100, cts.Token);
        }

        // Verify Strings tab specifically rendered without throwing (tab 4 = Strings).
        await new Hex1bTerminalInputSequenceBuilder()
            .Key(Hex1bKey.D4)
            .WaitUntil(_ => _state!.CurrentTab == TabId.Strings, TimeSpan.FromSeconds(10))
            .Build()
            .ApplyAsync(terminal, cts.Token);

        Assert.AreEqual(TabId.Strings, _state!.CurrentTab);

        cts.Cancel();
        await runTask;
    }
}
