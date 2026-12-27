using Dotsider.Core.Analysis;
using Dotsider.Core.Analysis.Models;
using Dotsider.Views;
using Hex1b;
using Hex1b.Automation;
using Hex1b.Documents;
using Hex1b.Input;
using Hex1b.Widgets;
using System.Reflection.Metadata;
using System.Reflection.Metadata.Ecma335;

namespace Dotsider.Tests;

/// <summary>
/// Tests for Il Go To Definition.
/// </summary>
[TestClass]
public sealed class IlGoToDefinitionTests : IDisposable
{
    private static SampleAssemblyFixture Samples => SampleAssemblyHost.Instance;

    private Hex1bAppWorkloadAdapter? _workload;
    private Hex1bTerminal? _terminal;
    private Hex1bApp? _hex1bApp;
    private DotsiderState? _state;
    private readonly AppFocusProbe _focus = new();

    private (Hex1bTerminal Terminal, Hex1bApp App) CreateDotsiderApp()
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
                _state ??= new DotsiderState(_hex1bApp!, Samples.RichLibraryDll)
                {
                    CurrentTab = TabId.IlInspector
                };
                dotsiderApp ??= new DotsiderApp(_state);
                _focus.Observe(_hex1bApp!);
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
    /// Navigates to IlNavigationFixture::CallLocalMethod and selects it,
    /// then focuses the IL editor and moves the cursor down to the call instruction line.
    /// Returns the cursor position on the call line for later verification.
    /// </summary>
    private async Task<int> NavigateToCallLocalMethodAndFocusCallLine(
        Hex1bTerminalAutomator auto, CancellationToken ct)
    {
        await auto.WaitUntilAlternateScreenAsync();
        await auto.WaitUntilTextAsync("Select a method");

        // Navigate tree: 7 downs to IlNavigationFixture, expand, down to CallLocalMethod, select.
        // GenericParamFixture`2 sorts before IlNavigationFixture under the RichLibrary namespace.
        for (var i = 0; i < 7; i++) await auto.DownAsync(ct);
        await auto.EnterAsync(ct); // expand IlNavigationFixture
        await auto.WaitUntilTextAsync("CallLocalMethod");
        await auto.DownAsync(ct); // move to CallLocalMethod
        await auto.EnterAsync(ct); // select it

        // Verify CallLocalMethod IL is on screen
        await auto.WaitUntilTextAsync("// Method: RichLibrary.IlNavigationFixture::CallLocalMethod");
        await auto.WaitUntilTextAsync("call RichLibrary.IlNavigationFixture::LocalTarget");

        // Focus the editor, then place the cursor on the call line by searching
        // the rendered document. Portable PDB comments can add lines before the
        // instruction, so fixed arrow counts are intentionally avoided here.
        await FocusIlEditorAsync(auto, ct);

        const string callText = "call RichLibrary.IlNavigationFixture::LocalTarget";
        var text = _state!.IlEditorState!.Document.GetText();
        var callOffset = text.IndexOf(callText, StringComparison.Ordinal);
        Assert.IsGreaterThanOrEqualTo(0, callOffset, $"Expected rendered IL to contain '{callText}'.");

        await SetIlCursorAsync(auto, callOffset, "cursor moved to local call instruction");

        return _state!.IlEditorState?.Cursor.Position.Value ?? -1;
    }

    private async Task SetIlCursorAsync(
        Hex1bTerminalAutomator auto,
        int offset,
        string description)
    {
        _state!.IlEditorState!.SetCursorPosition(new DocumentOffset(offset));
        _state.App.Invalidate();
        await auto.WaitUntilAsync(
            _ => _state.IlEditorState?.Cursor.Position.Value == offset,
            description: description);
    }

    private async Task FocusIlEditorAsync(Hex1bTerminalAutomator auto, CancellationToken ct)
    {
        await auto.KeyAsync(Hex1bKey.L, ct);
        await auto.WaitUntilAsync(
            _ => _focus.Poll(_state!.App).FocusedNode is Hex1b.EditorNode { State: var editorState }
                && ReferenceEquals(editorState, _state.IlEditorState),
            description: "IL editor focused");
    }

    private async Task SetIlCursorOnInstructionAsync(
        Hex1bTerminalAutomator auto,
        IlInstruction instruction)
    {
        var marker = $"IL_{instruction.Offset:X4}:";
        var text = _state!.IlEditorState!.Document.GetText();
        var offset = text.IndexOf(marker, StringComparison.Ordinal);
        Assert.IsGreaterThanOrEqualTo(0, offset, $"Expected rendered IL to contain '{marker}'.");

        await SetIlCursorAsync(auto, offset, $"cursor moved to {marker}");
        var instAtCursor = IlNavigationHelper.GetInstructionAtCursor(
            _state.IlEditorState!, _state.IlInstructions!, _state.IlHeaderLineCount);
        Assert.IsNotNull(instAtCursor);
        Assert.AreEqual(instruction.Offset, instAtCursor!.Offset);
    }

    /// <inheritdoc/>
    public void Dispose()
    {
        _state?.Dispose();
        _terminal?.Dispose();
        ImplementationAssemblyResolver.ClearCache();
        DotNetRuntimeLocator.ClearCache();
    }

    // --- Resolver unit tests ---

    /// <summary>
    /// Verifies resolve method def returns local method.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Resolve_MethodDef_ReturnsLocalMethod()
    {
        using var analyzer = new AssemblyAnalyzer(Samples.RichLibraryDll);
        var dis = new IlDisassembler(analyzer);
        var method = analyzer.MethodDefs.First(m =>
            m.Name == "CallLocalMethod" && m.DeclaringType.Contains("IlNavigationFixture"));
        var callInst = dis.Disassemble(method).First(i => i.OpCode == "call" && i.MetadataToken is not null);
        var target = IlNavigationResolver.Resolve(analyzer, callInst.MetadataToken!.Value);
        var localMethod = Assert.IsExactInstanceOfType<IlNavigationTarget.LocalMethod>(target);
        Assert.AreEqual("LocalTarget", localMethod.Method.Name);
    }

    /// <summary>
    /// Verifies resolve field def returns local field.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Resolve_FieldDef_ReturnsLocalField()
    {
        using var analyzer = new AssemblyAnalyzer(Samples.RichLibraryDll);
        var dis = new IlDisassembler(analyzer);
        var method = analyzer.MethodDefs.First(m =>
            m.Name == "ReadInstanceField" && m.DeclaringType.Contains("IlNavigationFixture"));
        var fieldInst = dis.Disassemble(method).First(i => i.OpCode == "ldfld" && i.MetadataToken is not null);
        Assert.AreEqual("_counter", Assert.IsExactInstanceOfType<IlNavigationTarget.LocalField>(
            IlNavigationResolver.Resolve(analyzer, fieldInst.MetadataToken!.Value)).Field.Name);
    }

    /// <summary>
    /// Verifies disassemble with text header and instruction counts match.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void DisassembleWithText_HeaderAndInstructionCountsMatch()
    {
        using var analyzer = new AssemblyAnalyzer(Samples.RichLibraryDll);
        var dis = new IlDisassembler(analyzer);
        var method = analyzer.MethodDefs.First(m =>
            m.Name == "CallLocalMethod" && m.DeclaringType.Contains("IlNavigationFixture"));
        var result = dis.DisassembleWithText(method);
        Assert.IsNotNull(result);
        var sequenceCommentCount = TestAssert.HasValue(result).Instructions.Count(i => i.SequenceStartLine is not null);
        Assert.HasCount(TestAssert.HasValue(result).HeaderLineCount + TestAssert.HasValue(result).Instructions.Count + sequenceCommentCount, TestAssert.HasValue(result).Text.Split('\n'));
    }

    // --- Full end-to-end UI tests ---

    /// <summary>
    /// Verifies go to def enter screen shows target method il.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task GoToDef_Enter_ScreenShowsTargetMethodIL()
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken.None);
        var (terminal, app) = CreateDotsiderApp();
        var runTask = app.RunAsync(cts.Token);
        var auto = new Hex1bTerminalAutomator(terminal, defaultTimeout: TimeSpan.FromSeconds(10));

        await NavigateToCallLocalMethodAndFocusCallLine(auto, cts.Token);

        // Press Enter to go to definition
        await auto.EnterAsync(cts.Token);

        // SCREEN CONTENT: must show LocalTarget's IL header
        await auto.WaitUntilTextAsync("// Method: RichLibrary.IlNavigationFixture::LocalTarget");

        // SCREEN CONTENT: must NOT show CallLocalMethod's header anymore
        await auto.WaitUntilNoTextAsync("// Method: RichLibrary.IlNavigationFixture::CallLocalMethod");

        // STATE: IlBackStack should have one entry
        Assert.ContainsSingle(_state!.IlBackStack);

        // HINTS BAR: should show Esc: Back
        await auto.WaitUntilTextAsync("Esc: Back");

        cts.Cancel();
        await runTask;
    }

    /// <summary>
    /// Verifies esc back screen restores original method il.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task EscBack_ScreenRestoresOriginalMethodIL()
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken.None);
        var (terminal, app) = CreateDotsiderApp();
        var runTask = app.RunAsync(cts.Token);
        var auto = new Hex1bTerminalAutomator(terminal, defaultTimeout: TimeSpan.FromSeconds(10));

        await NavigateToCallLocalMethodAndFocusCallLine(auto, cts.Token);

        // Go to definition
        await auto.EnterAsync(cts.Token);
        await auto.WaitUntilTextAsync("// Method: RichLibrary.IlNavigationFixture::LocalTarget");

        // Press Escape to go back
        await auto.EscapeAsync(cts.Token);

        // SCREEN CONTENT: must show CallLocalMethod's IL header (bytecode restored)
        await auto.WaitUntilTextAsync("// Method: RichLibrary.IlNavigationFixture::CallLocalMethod");

        // SCREEN CONTENT: must show the call instruction (IL bytecode is visible)
        await auto.WaitUntilTextAsync("call RichLibrary.IlNavigationFixture::LocalTarget");

        // SCREEN CONTENT: must NOT show LocalTarget's header anymore
        await auto.WaitUntilNoTextAsync("// Method: RichLibrary.IlNavigationFixture::LocalTarget");

        // STATE: IlBackStack should be empty
        Assert.IsEmpty(_state!.IlBackStack);

        // STATE: selected method should be CallLocalMethod
        Assert.IsNotNull(_state.IlSelectedMethod);
        Assert.AreEqual("CallLocalMethod", _state.IlSelectedMethod.Name);

        cts.Cancel();
        await runTask;
    }

    /// <summary>
    /// Verifies esc back cursor position restored exactly.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task EscBack_CursorPositionRestoredExactly()
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken.None);
        var (terminal, app) = CreateDotsiderApp();
        var runTask = app.RunAsync(cts.Token);
        var auto = new Hex1bTerminalAutomator(terminal, defaultTimeout: TimeSpan.FromSeconds(10));

        var cursorBeforeNav = await NavigateToCallLocalMethodAndFocusCallLine(auto, cts.Token);
        Assert.IsGreaterThan(0, cursorBeforeNav, "Cursor should be past the header lines");

        // Go to definition
        await auto.EnterAsync(cts.Token);
        await auto.WaitUntilTextAsync("// Method: RichLibrary.IlNavigationFixture::LocalTarget");

        // Press Escape to go back
        await auto.EscapeAsync(cts.Token);
        await auto.WaitUntilTextAsync("// Method: RichLibrary.IlNavigationFixture::CallLocalMethod");

        // CURSOR: must be in the instruction area (past header lines), proving
        // the cursor was restored to the IL bytecode region, not reset to line 1.
        var cursorAfterBack = _state!.IlEditorState?.Cursor.Position.Value ?? -1;
        Assert.IsGreaterThan(0, cursorAfterBack, "Cursor should be restored past header lines");

        var text = _state.IlEditorState!.Document.GetText();
        int LineOf(int offset)
        {
            var line = 1;
            for (var i = 0; i < offset && i < text.Length; i++)
                if (text[i] == '\n') line++;
            return line;
        }

        var cursorLine = LineOf(cursorAfterBack);
        Assert.IsGreaterThan(_state.IlHeaderLineCount, cursorLine, $"Cursor should be in the instruction area (line {cursorLine}) " +
            $"but header has {_state.IlHeaderLineCount} lines");

        cts.Cancel();
        await runTask;
    }

    /// <summary>
    /// Verifies esc back scroll works after restore.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task EscBack_ScrollWorksAfterRestore()
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken.None);
        var (terminal, app) = CreateDotsiderApp();
        var runTask = app.RunAsync(cts.Token);
        var auto = new Hex1bTerminalAutomator(terminal, defaultTimeout: TimeSpan.FromSeconds(10));

        await NavigateToCallLocalMethodAndFocusCallLine(auto, cts.Token);

        // Go to definition
        await auto.EnterAsync(cts.Token);
        await auto.WaitUntilTextAsync("// Method: RichLibrary.IlNavigationFixture::LocalTarget");

        // Press Escape to go back
        await auto.EscapeAsync(cts.Token);
        await auto.WaitUntilTextAsync("// Method: RichLibrary.IlNavigationFixture::CallLocalMethod");

        // RestoreFromIlBackEntry queues focus on the EditorNode. The actual focus shift
        // applies on a later frame; without an explicit wait, Down/Up below can race
        // a frame where focus is still on the tree and the cursor never moves.
        await auto.WaitUntilAsync(
            _ => _focus.Poll(_state!.App).FocusedNode is Hex1b.EditorNode { State: var editorState }
                && ReferenceEquals(editorState, _state.IlEditorState),
            description: "editor focused after Esc back");
        var cursorBeforeScroll = _state!.IlEditorState?.Cursor.Position.Value ?? -1;

        // SCROLL: press Down arrow to scroll — this must work (not be frozen)
        await auto.DownAsync(cts.Token);
        await auto.WaitUntilAsync(
            _ => (_state.IlEditorState?.Cursor.Position.Value ?? -1) != cursorBeforeScroll,
            description: "Down moved editor cursor");
        var cursorAfterScroll = _state.IlEditorState?.Cursor.Position.Value ?? -1;

        // Press Up arrow back
        await auto.UpAsync(cts.Token);
        await auto.WaitUntilAsync(
            _ => (_state.IlEditorState?.Cursor.Position.Value ?? -1) != cursorAfterScroll,
            description: "Up moved editor cursor");

        var cursorAfterUp = _state.IlEditorState?.Cursor.Position.Value ?? -1;
        Assert.AreNotEqual(cursorAfterScroll, cursorAfterUp);

        // SCREEN: IL bytecode must still be visible after scrolling
        await auto.WaitUntilTextAsync("call RichLibrary.IlNavigationFixture::LocalTarget");

        cts.Cancel();
        await runTask;
    }

    /// <summary>
    /// Verifies esc back tree state restored.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task EscBack_TreeStateRestored()
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken.None);
        var (terminal, app) = CreateDotsiderApp();
        var runTask = app.RunAsync(cts.Token);
        var auto = new Hex1bTerminalAutomator(terminal, defaultTimeout: TimeSpan.FromSeconds(10));

        await NavigateToCallLocalMethodAndFocusCallLine(auto, cts.Token);

        // Save tree state before navigation
        var treeBefore = new Dictionary<string, bool>(_state!.IlTreeExpansionState);
        var focusedKeyBefore = _state.IlFocusedTreeKey;

        // Go to definition
        await auto.EnterAsync(cts.Token);
        await auto.WaitUntilTextAsync("// Method: RichLibrary.IlNavigationFixture::LocalTarget");

        // Press Escape to go back
        await auto.EscapeAsync(cts.Token);
        await auto.WaitUntilTextAsync("// Method: RichLibrary.IlNavigationFixture::CallLocalMethod");

        // TREE STATE: expansion state must match what was saved
        foreach (var (key, value) in treeBefore)
        {
            Assert.IsTrue(_state.IlTreeExpansionState.TryGetValue(key, out var restored),
                $"Tree key '{key}' missing after restore");
            Assert.AreEqual(value, restored);
        }

        // TREE STATE: focused key must be restored
        Assert.AreEqual(focusedKeyBefore, _state.IlFocusedTreeKey);

        cts.Cancel();
        await runTask;
    }
    /// <summary>
    /// Verifies diagnostic escape handler fires state changes.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task Diagnostic_EscapeHandlerFires_StateChanges()
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken.None);
        var (terminal, app) = CreateDotsiderApp();
        var runTask = app.RunAsync(cts.Token);
        var auto = new Hex1bTerminalAutomator(terminal, defaultTimeout: TimeSpan.FromSeconds(10));

        await NavigateToCallLocalMethodAndFocusCallLine(auto, cts.Token);

        // Go to definition
        await auto.EnterAsync(cts.Token);
        await auto.WaitUntilTextAsync("// Method: RichLibrary.IlNavigationFixture::LocalTarget");

        // Verify back stack has entry
        Assert.ContainsSingle(_state!.IlBackStack);
        Assert.AreEqual("LocalTarget", TestAssert.NotNull(_state.IlSelectedMethod).Name);

        // Press Escape
        await auto.EscapeAsync(cts.Token);
        await Task.Delay(500, cts.Token);

        // Check if the handler fired by examining state
        // If the back stack is empty, the handler popped it
        var backStackEmpty = _state.IlBackStack.Count == 0;
        var methodName = _state.IlSelectedMethod?.Name;

        // Diagnostic output
        Assert.IsTrue(backStackEmpty, $"IlBackStack should be empty after Esc but has {_state.IlBackStack.Count} entries. " +
            $"Method is '{methodName}'. This means the Escape handler did NOT fire.");
        Assert.AreEqual("CallLocalMethod", methodName);

        cts.Cancel();
        await runTask;
    }

    /// <summary>
    /// Verifies cross assembly back stack survives reset view state.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void CrossAssembly_BackStackSurvivesResetViewState()
    {
        var app = TestHex1bApp.Create(
            _ => Task.FromResult<Hex1bWidget>(new TextBlockWidget("test")),
            new Hex1bAppOptions { WorkloadAdapter = new Hex1bAppWorkloadAdapter() });
        using var state = new DotsiderState(app, Samples.RichLibraryDll);
        state.CurrentTab = TabId.IlInspector;

        // Select CallExternal and set up editor state
        var method = state.Analyzer.MethodDefs.First(m =>
            m.Name == "CallExternal" && m.DeclaringType.Contains("IlNavigationFixture"));
        state.IlSelectedMethod = method;
        var result = state.IlDisassembler!.DisassembleWithText(method);
        Assert.IsNotNull(result);
        var doc = new Hex1b.Documents.Hex1bDocument(TestAssert.HasValue(result).Text);
        state.IlEditorState = new EditorState(doc) { IsReadOnly = true };
        state.IlEditorMethod = method;
        state.IlEditorAnalyzer = state.Analyzer;

        // Find the call instruction token
        var callInst = TestAssert.HasValue(result).Instructions.FirstOrDefault(i =>
            i.OpCode == "call" && i.MetadataToken is not null && i.Operand.Contains("WriteLine"));
        Assert.IsNotNull(callInst);

        // Navigate to external method
        var navigated = state.NavigateToIlDefinition(callInst.MetadataToken!.Value);

        // Back stack must survive PushAssemblyDirect → ResetViewState
        Assert.IsGreaterThan(0, state.IlBackStack.Count, $"IlBackStack must survive cross-assembly navigation but has {state.IlBackStack.Count} entries");

        // Restore from back entry
        if (navigated)
        {
            var entry = state.IlBackStack.Pop();
            state.RestoreFromIlBackEntry(entry);
            Assert.IsNotNull(state.IlSelectedMethod);
            Assert.AreEqual("CallExternal", state.IlSelectedMethod.Name);
            Assert.Contains("RichLibrary", state.Analyzer.FileName);
        }
    }

    /// <summary>
    /// Verifies local field go to def clears selected method.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void LocalField_GoToDef_ClearsSelectedMethod()
    {
        var app = TestHex1bApp.Create(
            _ => Task.FromResult<Hex1bWidget>(new TextBlockWidget("test")),
            new Hex1bAppOptions { WorkloadAdapter = new Hex1bAppWorkloadAdapter() });
        using var state = new DotsiderState(app, Samples.RichLibraryDll);
        state.CurrentTab = TabId.IlInspector;

        var method = state.Analyzer.MethodDefs.First(m =>
            m.Name == "ReadInstanceField" && m.DeclaringType.Contains("IlNavigationFixture"));
        state.IlSelectedMethod = method;
        var result = state.IlDisassembler!.DisassembleWithText(method);
        Assert.IsNotNull(result);
        state.IlEditorState = new EditorState(
            new Hex1b.Documents.Hex1bDocument(TestAssert.HasValue(result).Text))
        { IsReadOnly = true };
        state.IlEditorMethod = method;
        state.IlEditorAnalyzer = state.Analyzer;

        // ldfld _counter → LocalField target
        var fieldInst = TestAssert.HasValue(result).Instructions.First(i =>
            i.OpCode == "ldfld" && i.MetadataToken is not null);
        state.NavigateToIlDefinition(fieldInst.MetadataToken!.Value);

        // Field navigation should clear IlSelectedMethod (no method to show)
        // and focus the declaring type in the tree
        Assert.IsNull(state.IlSelectedMethod);
        Assert.IsNotNull(state.IlFocusedTreeKey);
        Assert.Contains("type:", (string)state.IlFocusedTreeKey);

        // Back should restore
        var entry = state.IlBackStack.Pop();
        state.RestoreFromIlBackEntry(entry);
        Assert.IsNotNull(state.IlSelectedMethod);
        Assert.AreEqual("ReadInstanceField", state.IlSelectedMethod.Name);
    }

    /// <summary>
    /// Verifies normal push assembly clears il back stack.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void NormalPushAssembly_ClearsIlBackStack()
    {
        var app = TestHex1bApp.Create(
            _ => Task.FromResult<Hex1bWidget>(new TextBlockWidget("test")),
            new Hex1bAppOptions { WorkloadAdapter = new Hex1bAppWorkloadAdapter() });
        using var state = new DotsiderState(app, Samples.RichLibraryDll);
        state.CurrentTab = TabId.IlInspector;

        // Set up a local go-to-def so IlBackStack has an entry
        var method = state.Analyzer.MethodDefs.First(m =>
            m.Name == "CallLocalMethod" && m.DeclaringType.Contains("IlNavigationFixture"));
        state.IlSelectedMethod = method;
        var result = state.IlDisassembler!.DisassembleWithText(method);
        Assert.IsNotNull(result);
        state.IlEditorState = new EditorState(
            new Hex1b.Documents.Hex1bDocument(TestAssert.HasValue(result).Text))
        { IsReadOnly = true };
        state.IlEditorMethod = method;
        state.IlEditorAnalyzer = state.Analyzer;

        var callInst = TestAssert.HasValue(result).Instructions.First(i =>
            i.OpCode == "call" && i.MetadataToken is not null);
        state.NavigateToIlDefinition(callInst.MetadataToken!.Value);
        Assert.ContainsSingle(state.IlBackStack);

        // Normal assembly push (dependency navigation) must clear the back stack
        // because entries reference the old analyzer's state
        state.PushAssembly(Samples.HelloWorldDll);
        Assert.IsEmpty(state.IlBackStack);
    }

    // --- Issue #159: Esc on IL Inspector loses Size Map back target after gd into external ---

    /// <summary>
    /// Verifies the cross-view back target survives a cross-assembly method gd
    /// round-trip (Size Map → IL Inspector → external method → Esc back).
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void EscBack_FromCrossAssemblyMethodGd_RestoresSizeMapCrossViewBackTarget()
    {
        var app = TestHex1bApp.Create(
            _ => Task.FromResult<Hex1bWidget>(new TextBlockWidget("test")),
            new Hex1bAppOptions { WorkloadAdapter = new Hex1bAppWorkloadAdapter() });
        using var state = new DotsiderState(app, Samples.RichLibraryDll);

        var method = state.Analyzer.MethodDefs.First(m =>
            m.Name == "CallExternal" && m.DeclaringType.Contains("IlNavigationFixture"));
        state.CurrentTab = TabId.SizeMap;
        state.NavigateToIlMethod(method);

        Assert.AreEqual(TabId.IlInspector, state.CurrentTab);
        Assert.AreEqual((TabId.SizeMap, 0), state.CrossViewBackTarget);

        var result = state.IlDisassembler!.DisassembleWithText(method);
        Assert.IsNotNull(result);
        state.IlEditorState = new EditorState(
            new Hex1b.Documents.Hex1bDocument(TestAssert.HasValue(result).Text))
        { IsReadOnly = true };
        state.IlEditorMethod = method;
        state.IlEditorAnalyzer = state.Analyzer;

        var callInst = TestAssert.HasValue(result).Instructions.First(i =>
            i.OpCode == "call" && i.MetadataToken is not null && i.Operand.Contains("WriteLine"));
        var navigated = state.NavigateToIlDefinition(callInst.MetadataToken!.Value);

        Assert.IsTrue(navigated);
        Assert.ContainsSingle(state.IlBackStack);
        Assert.IsGreaterThan(0, state.NavigationStack.Count);
        Assert.IsNull(state.CrossViewBackTarget);

        var entry = state.IlBackStack.Pop();
        state.RestoreFromIlBackEntry(entry);

        Assert.AreEqual(TabId.IlInspector, state.CurrentTab);
        Assert.IsEmpty(state.NavigationStack);
        Assert.IsEmpty(state.IlBackStack);
        Assert.AreEqual((TabId.SizeMap, 0), state.CrossViewBackTarget);

        state.NavigateBack();
        Assert.AreEqual(TabId.SizeMap, state.CurrentTab);
        Assert.IsNull(state.CrossViewBackTarget);
    }

    /// <summary>
    /// Verifies the cross-view back target survives a cross-assembly field gd round-trip.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void EscBack_FromCrossAssemblyFieldGd_RestoresSizeMapCrossViewBackTarget()
    {
        var app = TestHex1bApp.Create(
            _ => Task.FromResult<Hex1bWidget>(new TextBlockWidget("test")),
            new Hex1bAppOptions { WorkloadAdapter = new Hex1bAppWorkloadAdapter() });
        using var state = new DotsiderState(app, Samples.RichLibraryDll);

        // GetStringEmpty has body `ldsfld string.Empty` — external FieldRef
        var method = state.Analyzer.MethodDefs.First(m =>
            m.Name == "GetStringEmpty" && m.DeclaringType.Contains("IlNavigationFixture"));
        state.CurrentTab = TabId.SizeMap;
        state.NavigateToIlMethod(method);

        Assert.AreEqual(TabId.IlInspector, state.CurrentTab);
        Assert.AreEqual((TabId.SizeMap, 0), state.CrossViewBackTarget);

        var result = state.IlDisassembler!.DisassembleWithText(method);
        Assert.IsNotNull(result);
        state.IlEditorState = new EditorState(
            new Hex1b.Documents.Hex1bDocument(TestAssert.HasValue(result).Text))
        { IsReadOnly = true };
        state.IlEditorMethod = method;
        state.IlEditorAnalyzer = state.Analyzer;

        var ldsInst = TestAssert.HasValue(result).Instructions.First(i =>
            i.OpCode == "ldsfld" && i.MetadataToken is not null);
        var navigated = state.NavigateToIlDefinition(ldsInst.MetadataToken!.Value);

        Assert.IsTrue(navigated);
        Assert.ContainsSingle(state.IlBackStack);
        Assert.IsGreaterThan(0, state.NavigationStack.Count);
        Assert.IsNull(state.CrossViewBackTarget);

        var entry = state.IlBackStack.Pop();
        state.RestoreFromIlBackEntry(entry);

        Assert.AreEqual(TabId.IlInspector, state.CurrentTab);
        Assert.IsEmpty(state.NavigationStack);
        Assert.IsEmpty(state.IlBackStack);
        Assert.AreEqual((TabId.SizeMap, 0), state.CrossViewBackTarget);

        state.NavigateBack();
        Assert.AreEqual(TabId.SizeMap, state.CurrentTab);
        Assert.IsNull(state.CrossViewBackTarget);
    }

    /// <summary>
    /// Verifies the cross-view back target survives a cross-assembly type gd round-trip.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void EscBack_FromCrossAssemblyTypeGd_RestoresSizeMapCrossViewBackTarget()
    {
        var app = TestHex1bApp.Create(
            _ => Task.FromResult<Hex1bWidget>(new TextBlockWidget("test")),
            new Hex1bAppOptions { WorkloadAdapter = new Hex1bAppWorkloadAdapter() });
        using var state = new DotsiderState(app, Samples.RichLibraryDll);

        // CastToExternalStream has body `castclass System.IO.Stream` — external TypeRef
        var method = state.Analyzer.MethodDefs.First(m =>
            m.Name == "CastToExternalStream" && m.DeclaringType.Contains("IlNavigationFixture"));
        state.CurrentTab = TabId.SizeMap;
        state.NavigateToIlMethod(method);

        Assert.AreEqual(TabId.IlInspector, state.CurrentTab);
        Assert.AreEqual((TabId.SizeMap, 0), state.CrossViewBackTarget);

        var result = state.IlDisassembler!.DisassembleWithText(method);
        Assert.IsNotNull(result);
        state.IlEditorState = new EditorState(
            new Hex1b.Documents.Hex1bDocument(TestAssert.HasValue(result).Text))
        { IsReadOnly = true };
        state.IlEditorMethod = method;
        state.IlEditorAnalyzer = state.Analyzer;

        var castInst = TestAssert.HasValue(result).Instructions.First(i =>
            i.OpCode == "castclass" && i.MetadataToken is not null);
        var navigated = state.NavigateToIlDefinition(castInst.MetadataToken!.Value);

        Assert.IsTrue(navigated);
        Assert.ContainsSingle(state.IlBackStack);
        Assert.IsGreaterThan(0, state.NavigationStack.Count);
        Assert.IsNull(state.CrossViewBackTarget);

        var entry = state.IlBackStack.Pop();
        state.RestoreFromIlBackEntry(entry);

        Assert.AreEqual(TabId.IlInspector, state.CurrentTab);
        Assert.IsEmpty(state.NavigationStack);
        Assert.IsEmpty(state.IlBackStack);
        Assert.AreEqual((TabId.SizeMap, 0), state.CrossViewBackTarget);

        state.NavigateBack();
        Assert.AreEqual(TabId.SizeMap, state.CurrentTab);
        Assert.IsNull(state.CrossViewBackTarget);
    }

    /// <summary>
    /// Regression guard: local-method gd from Size Map preserves the cross-view
    /// back target without going through the snapshot/restore round-trip,
    /// because the local path never calls PushAssemblyDirect → ResetViewState.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void EscBack_FromLocalGd_PreservesSizeMapCrossViewBackTarget()
    {
        var app = TestHex1bApp.Create(
            _ => Task.FromResult<Hex1bWidget>(new TextBlockWidget("test")),
            new Hex1bAppOptions { WorkloadAdapter = new Hex1bAppWorkloadAdapter() });
        using var state = new DotsiderState(app, Samples.RichLibraryDll);

        var method = state.Analyzer.MethodDefs.First(m =>
            m.Name == "CallLocalMethod" && m.DeclaringType.Contains("IlNavigationFixture"));
        state.CurrentTab = TabId.SizeMap;
        state.NavigateToIlMethod(method);

        Assert.AreEqual(TabId.IlInspector, state.CurrentTab);
        Assert.AreEqual((TabId.SizeMap, 0), state.CrossViewBackTarget);

        var result = state.IlDisassembler!.DisassembleWithText(method);
        Assert.IsNotNull(result);
        state.IlEditorState = new EditorState(
            new Hex1b.Documents.Hex1bDocument(TestAssert.HasValue(result).Text))
        { IsReadOnly = true };
        state.IlEditorMethod = method;
        state.IlEditorAnalyzer = state.Analyzer;

        var callInst = TestAssert.HasValue(result).Instructions.First(i =>
            i.OpCode == "call" && i.MetadataToken is not null && i.Operand.Contains("LocalTarget"));
        var navigated = state.NavigateToIlDefinition(callInst.MetadataToken!.Value);

        Assert.IsTrue(navigated);
        Assert.ContainsSingle(state.IlBackStack);
        Assert.IsEmpty(state.NavigationStack);
        Assert.AreEqual((TabId.SizeMap, 0), state.CrossViewBackTarget);

        state.RestoreFromIlBackEntry(state.IlBackStack.Pop());
        Assert.AreEqual((TabId.SizeMap, 0), state.CrossViewBackTarget);

        state.NavigateBack();
        Assert.AreEqual(TabId.SizeMap, state.CurrentTab);
    }

    /// <summary>
    /// End-to-end: from Size Map, drill into IL, gd into Console.WriteLine,
    /// and confirm two REAL Esc presses return to Size Map. Pre-fix the second
    /// Esc binding de-registers and the user is stuck on IL Inspector.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task EscBack_FromSizeMapToExternalCall_TwoRealEscapesReturnToSizeMap()
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken.None);
        var (terminal, app) = CreateDotsiderApp();
        var runTask = app.RunAsync(cts.Token);
        var auto = new Hex1bTerminalAutomator(terminal, defaultTimeout: TimeSpan.FromSeconds(10));

        await auto.WaitUntilAlternateScreenAsync();
        await auto.WaitUntilTextAsync("Select a method");

        // Programmatic Size Map → IL drill-down (mirrors SizeTreemapView.cs:157).
        // The bug is independent of how CrossViewBackTarget got set; we drive
        // the gd round-trip with real keys.
        var callExternal = _state!.Analyzer.MethodDefs.First(m =>
            m.Name == "CallExternal" && m.DeclaringType.Contains("IlNavigationFixture"));
        _state.CurrentTab = TabId.SizeMap;
        _state.NavigateToIlMethod(callExternal);
        Assert.AreEqual((TabId.SizeMap, 0), _state.CrossViewBackTarget);

        await auto.WaitUntilTextAsync("// Method: RichLibrary.IlNavigationFixture::CallExternal");
        await auto.WaitUntilTextAsync("call System.Console::WriteLine");

        // Focus editor with 'l' and wait until focus shift settles (cursor on
        // first IL instruction). Per hex1b testing guide, poll on state rather
        // than Task.Delay — Linux/macOS CI rendered slower than Windows and
        // raced the down loop below.
        await FocusIlEditorAsync(auto, cts.Token);
        await auto.WaitUntilAsync(_ =>
        {
            if (_state!.IlEditorState is null || _state.IlInstructions is null
                || _state.IlInstructions.Count == 0) return false;
            var inst = IlNavigationHelper.GetInstructionAtCursor(
                _state.IlEditorState, _state.IlInstructions, _state.IlHeaderLineCount);
            return inst is not null && inst.Offset == _state.IlInstructions[0].Offset;
        });

        // Step cursor down to the WriteLine call, polling for cursor advance
        // after each Down so a slow render doesn't drop a keypress.
        var instructions = _state!.IlInstructions!.ToList();
        var callIndex = instructions.FindIndex(i =>
            i.OpCode == "call" && i.MetadataToken is not null && i.Operand.Contains("WriteLine"));
        Assert.IsGreaterThanOrEqualTo(0, callIndex, "WriteLine call instruction must exist in CallExternal body");
        await SetIlCursorOnInstructionAsync(auto, instructions[callIndex]);

        var instAtCursor = IlNavigationHelper.GetInstructionAtCursor(
            _state.IlEditorState!, _state.IlInstructions!, _state.IlHeaderLineCount);
        Assert.IsNotNull(instAtCursor);
        Assert.AreEqual("call", instAtCursor!.OpCode);
        Assert.Contains("WriteLine", instAtCursor.Operand);

        // Real gd via Enter — crosses into System.Console.dll.
        await auto.EnterAsync(cts.Token);

        // The IlDisassembler emits "// Method: System.Console::WriteLine" only
        // in the destination's IL header — unique landing marker.
        await auto.WaitUntilTextAsync("// Method: System.Console::WriteLine");
        Assert.IsGreaterThan(0, _state.NavigationStack.Count);
        Assert.ContainsSingle(_state.IlBackStack);
        Assert.IsNull(_state.CrossViewBackTarget);

        // First REAL Esc — pops IL back entry, returns to CallExternal IL.
        await auto.EscapeAsync(cts.Token);
        await auto.WaitUntilTextAsync("// Method: RichLibrary.IlNavigationFixture::CallExternal");

        // Hints bar must still show "Esc: Back" — proves the unified Esc
        // binding is registered for the second press. Pre-fix all three back
        // signals are zero/null and the binding de-registers.
        await auto.WaitUntilTextAsync("Esc: Back");
        Assert.AreEqual((TabId.SizeMap, 0), _state.CrossViewBackTarget);
        Assert.AreEqual(TabId.IlInspector, _state.CurrentTab);
        Assert.IsEmpty(_state.IlBackStack);
        Assert.IsEmpty(_state.NavigationStack);

        // Second REAL Esc — drives cross-view return to Size Map.
        await auto.EscapeAsync(cts.Token);
        await auto.WaitUntilTextAsync("Total:");
        Assert.AreEqual(TabId.SizeMap, _state.CurrentTab);
        Assert.IsNull(_state.CrossViewBackTarget);

        cts.Cancel();
        await runTask;
    }

    // --- Issue #159 (reopened): Esc loses Size Map drill state after cross-assembly gd ---

    /// <summary>
    /// Walks the real Size Map tree to find the path that drills down to a method.
    /// </summary>
    private static (SizeNode Root, SizeNode Namespace, SizeNode Type, int MethodChildIndex)
        FindSizeMapPath(SizeNode root, MethodDefInfo method)
    {
        var ns = method.DeclaringType.Contains('.')
            ? method.DeclaringType[..method.DeclaringType.LastIndexOf('.')]
            : "(global)";
        var nsNode = root.Children.First(c => c.FullPath == ns);
        var typeNode = nsNode.Children.First(c => c.FullPath == method.DeclaringType);
        var methodIdx = typeNode.Children.ToList().FindIndex(c =>
            c.FullPath == $"{method.DeclaringType}::{method.Name}@0x{method.Token:X8}");
        Assert.IsGreaterThanOrEqualTo(0, methodIdx, $"Method {method.DeclaringType}::{method.Name} not found in size tree");
        return (root, nsNode, typeNode, methodIdx);
    }

    /// <summary>
    /// Verifies the full Size Map drill state (cached tree, current level, breadcrumb,
    /// selection, search) is restored after a cross-assembly gd round-trip. Parameterized
    /// across the three external dispatch paths: method, field, type.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("CallExternal", "call", "WriteLine")]
    [DataRow("GetStringEmpty", "ldsfld", "")]
    [DataRow("CastToExternalStream", "castclass", "")]
    public void EscBack_FromCrossAssemblyGd_RestoresFullSizeMapDrillState(
        string methodName, string opCode, string operandSubstring)
    {
        var app = TestHex1bApp.Create(
            _ => Task.FromResult<Hex1bWidget>(new TextBlockWidget("test")),
            new Hex1bAppOptions { WorkloadAdapter = new Hex1bAppWorkloadAdapter() });
        using var state = new DotsiderState(app, Samples.RichLibraryDll);

        state.CachedSizeTree = SizeAnalyzer.BuildSizeTree(state.Analyzer);
        var origTree = state.CachedSizeTree;

        var method = state.Analyzer.MethodDefs.First(m =>
            m.Name == methodName && m.DeclaringType.Contains("IlNavigationFixture"));
        var (root, ns, type, methodIdx) = FindSizeMapPath(origTree, method);

        state.TreemapBreadcrumb.Push(root);
        state.TreemapCurrentLevel = ns;
        state.TreemapBreadcrumb.Push(ns);
        state.TreemapCurrentLevel = type;
        state.TreemapSelectedIndex = methodIdx;
        state.TreemapMatchIndex = -1;

        var smSearch = state.Search[TabId.SizeMap];
        smSearch.ActivateOrCycle();
        smSearch.UpdateQuery("Call");
        smSearch.SetMatchCount(2);
        smSearch.Confirm();

        state.CurrentTab = TabId.SizeMap;
        state.NavigateToIlMethod(method);

        Assert.AreSame(type, state.TreemapCurrentLevel);
        Assert.HasCount(2, state.TreemapBreadcrumb);
        Assert.AreEqual((TabId.SizeMap, 0), state.CrossViewBackTarget);

        var dis = state.IlDisassembler!.DisassembleWithText(method);
        Assert.IsNotNull(dis);
        state.IlEditorState = new EditorState(
            new Hex1b.Documents.Hex1bDocument(TestAssert.HasValue(dis).Text))
        { IsReadOnly = true };
        state.IlEditorMethod = method;
        state.IlEditorAnalyzer = state.Analyzer;

        var inst = TestAssert.HasValue(dis).Instructions.First(i =>
            i.OpCode == opCode && i.MetadataToken is not null
            && (operandSubstring.Length == 0 || i.Operand.Contains(operandSubstring)));
        Assert.IsTrue(state.NavigateToIlDefinition(inst.MetadataToken!.Value));

        // Mid-flight: ResetViewState wiped everything.
        Assert.IsNull(state.TreemapCurrentLevel);
        Assert.IsEmpty(state.TreemapBreadcrumb);
        Assert.IsNull(state.CachedSizeTree);
        Assert.IsFalse(state.Search[TabId.SizeMap].IsActive);

        // First Esc — pop the cross-assembly entry and restore.
        state.RestoreFromIlBackEntry(state.IlBackStack.Pop());

        Assert.AreEqual((TabId.SizeMap, 0), state.CrossViewBackTarget);
        Assert.AreSame(origTree, state.CachedSizeTree);
        Assert.AreSame(type, state.TreemapCurrentLevel);
        var stack = state.TreemapBreadcrumb.ToArray();
        Assert.HasCount(2, stack);
        Assert.AreSame(ns, stack[0]);
        Assert.AreSame(root, stack[1]);
        Assert.AreEqual(methodIdx, state.TreemapSelectedIndex);
        Assert.AreSame(
            type.Children[methodIdx],
            state.TreemapCurrentLevel!.Children[state.TreemapSelectedIndex]);

        var s = state.Search[TabId.SizeMap];
        Assert.IsTrue(s.IsActive);
        Assert.IsTrue(s.IsConfirmed);
        Assert.AreEqual("Call", s.Query);
        Assert.AreEqual(2, s.MatchCount);

        // Second Esc — back to Size Map at the drilled level.
        state.NavigateBack();
        Assert.AreEqual(TabId.SizeMap, state.CurrentTab);
        Assert.AreSame(type, state.TreemapCurrentLevel);
    }

    /// <summary>
    /// Regression guard: when the user never drilled (TreemapCurrentLevel == null,
    /// breadcrumb empty), the snapshot/restore round-trip must not invent a breadcrumb.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void EscBack_NoDrill_NullCurrentLevelStaysNull()
    {
        var app = TestHex1bApp.Create(
            _ => Task.FromResult<Hex1bWidget>(new TextBlockWidget("test")),
            new Hex1bAppOptions { WorkloadAdapter = new Hex1bAppWorkloadAdapter() });
        using var state = new DotsiderState(app, Samples.RichLibraryDll);

        // No drill: TreemapCurrentLevel left null, breadcrumb empty, no cached tree.
        Assert.IsNull(state.TreemapCurrentLevel);
        Assert.IsEmpty(state.TreemapBreadcrumb);
        Assert.IsNull(state.CachedSizeTree);

        var method = state.Analyzer.MethodDefs.First(m =>
            m.Name == "CallExternal" && m.DeclaringType.Contains("IlNavigationFixture"));
        state.CurrentTab = TabId.SizeMap;
        state.NavigateToIlMethod(method);

        var dis = state.IlDisassembler!.DisassembleWithText(method);
        state.IlEditorState = new EditorState(
            new Hex1b.Documents.Hex1bDocument(TestAssert.HasValue(dis).Text))
        { IsReadOnly = true };
        state.IlEditorMethod = method;
        state.IlEditorAnalyzer = state.Analyzer;
        var callInst = TestAssert.HasValue(dis).Instructions.First(i =>
            i.OpCode == "call" && i.MetadataToken is not null && i.Operand.Contains("WriteLine"));
        Assert.IsTrue(state.NavigateToIlDefinition(callInst.MetadataToken!.Value));

        state.RestoreFromIlBackEntry(state.IlBackStack.Pop());

        Assert.IsNull(state.TreemapCurrentLevel);
        Assert.IsEmpty(state.TreemapBreadcrumb);
        Assert.AreEqual(-1, state.TreemapSelectedIndex);
        Assert.IsFalse(state.Search[TabId.SizeMap].IsActive);
    }

    /// <summary>
    /// Verifies that the "drilled then popped back to root" state (TreemapCurrentLevel
    /// equal to the cached root, breadcrumb empty) survives the cross-assembly round-trip.
    /// Pre-fix this fails because ResetViewState zeros TreemapCurrentLevel and nothing puts
    /// the root reference back.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void EscBack_DrilledToRoot_RestoresRootIdentity()
    {
        var app = TestHex1bApp.Create(
            _ => Task.FromResult<Hex1bWidget>(new TextBlockWidget("test")),
            new Hex1bAppOptions { WorkloadAdapter = new Hex1bAppWorkloadAdapter() });
        using var state = new DotsiderState(app, Samples.RichLibraryDll);

        state.CachedSizeTree = SizeAnalyzer.BuildSizeTree(state.Analyzer);
        var origTree = state.CachedSizeTree;
        state.TreemapCurrentLevel = origTree; // user drilled then popped back to root
        Assert.IsEmpty(state.TreemapBreadcrumb);

        var method = state.Analyzer.MethodDefs.First(m =>
            m.Name == "CallExternal" && m.DeclaringType.Contains("IlNavigationFixture"));
        state.CurrentTab = TabId.SizeMap;
        state.NavigateToIlMethod(method);

        var dis = state.IlDisassembler!.DisassembleWithText(method);
        state.IlEditorState = new EditorState(
            new Hex1b.Documents.Hex1bDocument(TestAssert.HasValue(dis).Text))
        { IsReadOnly = true };
        state.IlEditorMethod = method;
        state.IlEditorAnalyzer = state.Analyzer;
        var callInst = TestAssert.HasValue(dis).Instructions.First(i =>
            i.OpCode == "call" && i.MetadataToken is not null && i.Operand.Contains("WriteLine"));
        Assert.IsTrue(state.NavigateToIlDefinition(callInst.MetadataToken!.Value));

        state.RestoreFromIlBackEntry(state.IlBackStack.Pop());

        Assert.AreSame(origTree, state.CachedSizeTree);
        Assert.AreSame(origTree, state.TreemapCurrentLevel);
        Assert.IsEmpty(state.TreemapBreadcrumb);
    }

    /// <summary>
    /// Regression guard: local-method gd does not go through PushAssemblyDirect, so
    /// the treemap state survives without snapshot/restore. After a local gd round-trip
    /// the original drill state must still be present (object identity preserved).
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void EscBack_FromLocalGd_PreservesBreadcrumb()
    {
        var app = TestHex1bApp.Create(
            _ => Task.FromResult<Hex1bWidget>(new TextBlockWidget("test")),
            new Hex1bAppOptions { WorkloadAdapter = new Hex1bAppWorkloadAdapter() });
        using var state = new DotsiderState(app, Samples.RichLibraryDll);

        state.CachedSizeTree = SizeAnalyzer.BuildSizeTree(state.Analyzer);
        var origTree = state.CachedSizeTree;

        var method = state.Analyzer.MethodDefs.First(m =>
            m.Name == "CallLocalMethod" && m.DeclaringType.Contains("IlNavigationFixture"));
        var (root, ns, type, methodIdx) = FindSizeMapPath(origTree, method);

        state.TreemapBreadcrumb.Push(root);
        state.TreemapCurrentLevel = ns;
        state.TreemapBreadcrumb.Push(ns);
        state.TreemapCurrentLevel = type;
        state.TreemapSelectedIndex = methodIdx;

        state.CurrentTab = TabId.SizeMap;
        state.NavigateToIlMethod(method);

        var dis = state.IlDisassembler!.DisassembleWithText(method);
        state.IlEditorState = new EditorState(
            new Hex1b.Documents.Hex1bDocument(TestAssert.HasValue(dis).Text))
        { IsReadOnly = true };
        state.IlEditorMethod = method;
        state.IlEditorAnalyzer = state.Analyzer;
        var callInst = TestAssert.HasValue(dis).Instructions.First(i =>
            i.OpCode == "call" && i.MetadataToken is not null && i.Operand.Contains("LocalTarget"));
        Assert.IsTrue(state.NavigateToIlDefinition(callInst.MetadataToken!.Value));

        // Local path: ResetViewState was NEVER called — drill state intact.
        Assert.AreSame(origTree, state.CachedSizeTree);
        Assert.AreSame(type, state.TreemapCurrentLevel);
        Assert.HasCount(2, state.TreemapBreadcrumb);

        state.RestoreFromIlBackEntry(state.IlBackStack.Pop());

        Assert.AreSame(origTree, state.CachedSizeTree);
        Assert.AreSame(type, state.TreemapCurrentLevel);
        Assert.HasCount(2, state.TreemapBreadcrumb);
        Assert.AreEqual(methodIdx, state.TreemapSelectedIndex);
    }

    /// <summary>
    /// End-to-end: from a deeply drilled Size Map (root → namespace → type), drill
    /// into a method, gd into a cross-assembly call, and confirm two real Esc presses
    /// land back on Size Map at the original drilled type level — proven by waiting
    /// for the rendered breadcrumb to include the type name.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task EscBack_FromSizeMapDeepDrill_TwoRealEscapesShowBreadcrumb()
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken.None);
        var (terminal, app) = CreateDotsiderApp();
        var runTask = app.RunAsync(cts.Token);
        var auto = new Hex1bTerminalAutomator(terminal, defaultTimeout: TimeSpan.FromSeconds(10));

        await auto.WaitUntilAlternateScreenAsync();
        await auto.WaitUntilTextAsync("Select a method");

        // Build a real deep drill state for CallExternal.
        _state!.CachedSizeTree = SizeAnalyzer.BuildSizeTree(_state.Analyzer);
        var origTree = _state.CachedSizeTree;
        var callExternal = _state.Analyzer.MethodDefs.First(m =>
            m.Name == "CallExternal" && m.DeclaringType.Contains("IlNavigationFixture"));
        var (root, ns, type, methodIdx) = FindSizeMapPath(origTree, callExternal);

        _state.TreemapBreadcrumb.Push(root);
        _state.TreemapCurrentLevel = ns;
        _state.TreemapBreadcrumb.Push(ns);
        _state.TreemapCurrentLevel = type;
        _state.TreemapSelectedIndex = methodIdx;

        // CRITICAL: NavigateToIlMethod reads CurrentTab to set CrossViewBackTarget,
        // so we must be on Size Map at call time — otherwise the back target lands
        // on the wrong tab and the test wouldn't prove the reopened bug.
        _state.CurrentTab = TabId.SizeMap;
        _state.NavigateToIlMethod(callExternal);
        Assert.AreEqual((TabId.SizeMap, 0), _state.CrossViewBackTarget);

        await auto.WaitUntilTextAsync("// Method: RichLibrary.IlNavigationFixture::CallExternal");

        // Focus editor and walk to the WriteLine call (PR #160's polling pattern).
        await FocusIlEditorAsync(auto, cts.Token);
        await auto.WaitUntilAsync(_ =>
        {
            if (_state!.IlEditorState is null || _state.IlInstructions is null
                || _state.IlInstructions.Count == 0) return false;
            var i0 = IlNavigationHelper.GetInstructionAtCursor(
                _state.IlEditorState, _state.IlInstructions, _state.IlHeaderLineCount);
            return i0 is not null && i0.Offset == _state.IlInstructions[0].Offset;
        });

        var instructions = _state!.IlInstructions!.ToList();
        var callIndex = instructions.FindIndex(i =>
            i.OpCode == "call" && i.MetadataToken is not null && i.Operand.Contains("WriteLine"));
        Assert.IsGreaterThanOrEqualTo(0, callIndex);
        await SetIlCursorOnInstructionAsync(auto, instructions[callIndex]);

        // Real gd via Enter — cross-assembly into System.Console.dll.
        await auto.EnterAsync(cts.Token);
        await auto.WaitUntilTextAsync("// Method: System.Console::WriteLine");

        // First REAL Esc — pop IL back entry, return to CallExternal IL.
        await auto.EscapeAsync(cts.Token);
        await auto.WaitUntilTextAsync("// Method: RichLibrary.IlNavigationFixture::CallExternal");
        await auto.WaitUntilTextAsync("Esc: Back");

        // Second REAL Esc — back to Size Map.
        await auto.EscapeAsync(cts.Token);
        await auto.WaitUntilTextAsync("Total:");

        // The breadcrumb is built from SizeNode.Name (not FullPath) joined by " > ",
        // wrapped in single spaces by the row at SizeTreemapView.cs:81.
        var expectedCrumb = $" {origTree.Name} > {ns.Name} > {type.Name} ";
        await auto.WaitUntilTextAsync(expectedCrumb);

        Assert.AreEqual(TabId.SizeMap, _state.CurrentTab);
        Assert.AreSame(type, _state.TreemapCurrentLevel);
        Assert.AreSame(origTree, _state.CachedSizeTree);

        cts.Cancel();
        await runTask;
    }

    // --- Issue #162: Esc on IL Inspector loses Size Map back target after x to Hex Dump ---

    /// <summary>
    /// Verifies that two NavigateBack calls unwind the Size Map → IL → Hex chain
    /// to the original Size Map drill — chained cross-view jumps must each store
    /// their own back frame instead of overwriting one another.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void EscBack_FromSizeMapIlHexChain_TwoEscsReturnToSizeMap()
    {
        var app = TestHex1bApp.Create(
            _ => Task.FromResult<Hex1bWidget>(new TextBlockWidget("test")),
            new Hex1bAppOptions { WorkloadAdapter = new Hex1bAppWorkloadAdapter() });
        using var state = new DotsiderState(app, Samples.RichLibraryDll);

        state.CachedSizeTree = SizeAnalyzer.BuildSizeTree(state.Analyzer);
        var origTree = state.CachedSizeTree;
        var method = state.Analyzer.MethodDefs.First(m =>
            m.Name == "CallExternal" && m.DeclaringType.Contains("IlNavigationFixture"));
        var (root, ns, type, methodIdx) = FindSizeMapPath(origTree, method);

        state.TreemapBreadcrumb.Push(root);
        state.TreemapCurrentLevel = ns;
        state.TreemapBreadcrumb.Push(ns);
        state.TreemapCurrentLevel = type;
        state.TreemapSelectedIndex = methodIdx;

        state.CurrentTab = TabId.SizeMap;
        state.NavigateToIlMethod(method);
        Assert.AreEqual((TabId.SizeMap, 0), state.CrossViewBackTarget);

        state.NavigateToHexOffset(method.Rva);
        Assert.AreEqual(TabId.HexDump, state.CurrentTab);
        Assert.AreEqual((TabId.IlInspector, 0), state.CrossViewBackTarget);

        // First Esc — Hex → IL Inspector. Pre-fix the back target is null after
        // this because the Hex push clobbered the SizeMap frame.
        state.NavigateBack();
        Assert.AreEqual(TabId.IlInspector, state.CurrentTab);
        Assert.AreEqual((TabId.SizeMap, 0), state.CrossViewBackTarget);

        // Second Esc — IL → Size Map.
        state.NavigateBack();
        Assert.AreEqual(TabId.SizeMap, state.CurrentTab);
        Assert.IsNull(state.CrossViewBackTarget);

        // Breadcrumb survives end-to-end (NavigateToHexOffset never calls ResetViewState).
        Assert.AreSame(origTree, state.CachedSizeTree);
        Assert.AreSame(type, state.TreemapCurrentLevel);
        Assert.HasCount(2, state.TreemapBreadcrumb);
    }

    /// <summary>
    /// Verifies that the PE → IL → Hex chain unwinds to the originating PE
    /// Metadata sub-tab, proving both Tab and SubTab are stored per frame.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void EscBack_FromPeIlHexChain_RestoresPeWithExactSubTab()
    {
        var app = TestHex1bApp.Create(
            _ => Task.FromResult<Hex1bWidget>(new TextBlockWidget("test")),
            new Hex1bAppOptions { WorkloadAdapter = new Hex1bAppWorkloadAdapter() });
        using var state = new DotsiderState(app, Samples.RichLibraryDll);

        state.CurrentTab = TabId.PeMetadata;
        state.PeSubTab = PeSubTabId.MethodDef;

        var method = state.Analyzer.MethodDefs.First(m => m.Rva > 0);
        state.NavigateToIlMethod(method);
        Assert.AreEqual((TabId.PeMetadata, PeSubTabId.MethodDef), state.CrossViewBackTarget);

        state.NavigateToHexOffset(method.Rva);
        // The Hex frame captures (CurrentTab, PeSubTab) — PeSubTab is unchanged
        // since the user was on IL Inspector, but the SubTab value is unused
        // when NavigateBack returns to a non-PE tab. Only assert the Tab here.
        Assert.AreEqual(TabId.IlInspector, state.CrossViewBackTarget!.Value.Tab);

        state.NavigateBack();
        Assert.AreEqual(TabId.IlInspector, state.CurrentTab);
        Assert.AreEqual((TabId.PeMetadata, PeSubTabId.MethodDef), state.CrossViewBackTarget);

        state.NavigateBack();
        Assert.AreEqual(TabId.PeMetadata, state.CurrentTab);
        Assert.AreEqual(PeSubTabId.MethodDef, state.PeSubTab);
        Assert.IsNull(state.CrossViewBackTarget);
    }

    /// <summary>
    /// End-to-end: from a deep Size Map drill, IL Inspector → real x key →
    /// Hex Dump → real Esc → real Esc must land back on Size Map at the
    /// originating breadcrumb (proves the chain works through real input).
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public async Task EscBack_FromSizeMapIlHexChain_RealKeysReturnToSizeMap()
    {
        using var cts = CancellationTokenSource.CreateLinkedTokenSource(CancellationToken.None);
        var (terminal, app) = CreateDotsiderApp();
        var runTask = app.RunAsync(cts.Token);
        var auto = new Hex1bTerminalAutomator(terminal, defaultTimeout: TimeSpan.FromSeconds(10));

        await auto.WaitUntilAlternateScreenAsync();
        await auto.WaitUntilTextAsync("Select a method");

        _state!.CachedSizeTree = SizeAnalyzer.BuildSizeTree(_state.Analyzer);
        var origTree = _state.CachedSizeTree;
        var callExternal = _state.Analyzer.MethodDefs.First(m =>
            m.Name == "CallExternal" && m.DeclaringType.Contains("IlNavigationFixture"));
        var (root, ns, type, methodIdx) = FindSizeMapPath(origTree, callExternal);

        _state.TreemapBreadcrumb.Push(root);
        _state.TreemapCurrentLevel = ns;
        _state.TreemapBreadcrumb.Push(ns);
        _state.TreemapCurrentLevel = type;
        _state.TreemapSelectedIndex = methodIdx;

        _state.CurrentTab = TabId.SizeMap;
        _state.NavigateToIlMethod(callExternal);
        Assert.AreEqual((TabId.SizeMap, 0), _state.CrossViewBackTarget);

        await auto.WaitUntilTextAsync("// Method: RichLibrary.IlNavigationFixture::CallExternal");

        // Real x key → NavigateToHexOffset (DllInspectorBindings.cs:221).
        await auto.KeyAsync(Hex1bKey.X, cts.Token);
        await auto.WaitUntilAsync(_ => _state!.CurrentTab == TabId.HexDump);
        Assert.AreEqual((TabId.IlInspector, 0), _state.CrossViewBackTarget);

        // First REAL Esc — Hex → IL Inspector.
        await auto.EscapeAsync(cts.Token);
        await auto.WaitUntilTextAsync("// Method: RichLibrary.IlNavigationFixture::CallExternal");
        await auto.WaitUntilTextAsync("Esc: Back");

        // Second REAL Esc — IL → Size Map.
        await auto.EscapeAsync(cts.Token);
        await auto.WaitUntilTextAsync("Total:");

        var expectedCrumb = $" {origTree.Name} > {ns.Name} > {type.Name} ";
        await auto.WaitUntilTextAsync(expectedCrumb);

        Assert.AreEqual(TabId.SizeMap, _state.CurrentTab);
        Assert.AreSame(type, _state.TreemapCurrentLevel);
        Assert.IsNull(_state.CrossViewBackTarget);

        cts.Cancel();
        await runTask;
    }

    /// <summary>
    /// ResetViewState (triggered by PushAssembly's dependency drill) clears the
    /// entire cross-view back stack, not just the top frame.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void ResetViewState_ClearsEntireBackStack()
    {
        var app = TestHex1bApp.Create(
            _ => Task.FromResult<Hex1bWidget>(new TextBlockWidget("test")),
            new Hex1bAppOptions { WorkloadAdapter = new Hex1bAppWorkloadAdapter() });
        using var state = new DotsiderState(app, Samples.RichLibraryDll);

        var method = state.Analyzer.MethodDefs.First(m => m.Rva > 0);
        state.CurrentTab = TabId.SizeMap;
        state.NavigateToIlMethod(method);
        state.NavigateToHexOffset(method.Rva);
        Assert.HasCount(2, state.CrossViewBackStack);

        // PushAssembly → ResetViewState clears everything
        state.PushAssembly(Samples.HelloWorldDll);

        Assert.IsEmpty(state.CrossViewBackStack);
        Assert.IsNull(state.CrossViewBackTarget);
    }

    /// <summary>
    /// Cross-assembly gd snapshots and restores the full multi-frame back stack,
    /// not just the top tuple. Seeds a 2-deep stack before the gd push so a
    /// single-tuple snapshot implementation would fail the count assertion.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void CrossAssemblyGd_SnapshotsAndRestoresMultiFrameStack()
    {
        var app = TestHex1bApp.Create(
            _ => Task.FromResult<Hex1bWidget>(new TextBlockWidget("test")),
            new Hex1bAppOptions { WorkloadAdapter = new Hex1bAppWorkloadAdapter() });
        using var state = new DotsiderState(app, Samples.RichLibraryDll);

        // Seed a multi-frame stack — bottom: PE/TypeDef, top: SizeMap.
        state.CrossViewBackStack.Push((TabId.PeMetadata, PeSubTabId.TypeDef));
        state.CrossViewBackStack.Push((TabId.SizeMap, 0));
        state.CurrentTab = TabId.IlInspector;

        var method = state.Analyzer.MethodDefs.First(m =>
            m.Name == "CallExternal" && m.DeclaringType.Contains("IlNavigationFixture"));
        state.IlSelectedMethod = method;
        var dis = state.IlDisassembler!.DisassembleWithText(method);
        Assert.IsNotNull(dis);
        state.IlEditorState = new EditorState(
            new Hex1b.Documents.Hex1bDocument(TestAssert.HasValue(dis).Text))
        { IsReadOnly = true };
        state.IlEditorMethod = method;
        state.IlEditorAnalyzer = state.Analyzer;

        var callInst = TestAssert.HasValue(dis).Instructions.First(i =>
            i.OpCode == "call" && i.MetadataToken is not null && i.Operand.Contains("WriteLine"));
        Assert.IsTrue(state.NavigateToIlDefinition(callInst.MetadataToken!.Value));

        // Cross-assembly push cleared the stack mid-flight.
        Assert.IsEmpty(state.CrossViewBackStack);

        state.RestoreFromIlBackEntry(state.IlBackStack.Pop());

        // Whole stack is restored in correct top-first order.
        var arr = state.CrossViewBackStack.ToArray();
        Assert.HasCount(2, arr);
        Assert.AreEqual((TabId.SizeMap, 0), arr[0]);
        Assert.AreEqual((TabId.PeMetadata, PeSubTabId.TypeDef), arr[1]);
    }

    /// <summary>
    /// NavigateToHexOffset bails out early on an invalid RVA without mutating
    /// the back stack — the early return precedes the push.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void NavigateToHexOffset_InvalidRva_DoesNotMutateBackStack()
    {
        var app = TestHex1bApp.Create(
            _ => Task.FromResult<Hex1bWidget>(new TextBlockWidget("test")),
            new Hex1bAppOptions { WorkloadAdapter = new Hex1bAppWorkloadAdapter() });
        using var state = new DotsiderState(app, Samples.RichLibraryDll);

        state.CrossViewBackStack.Push((TabId.SizeMap, 0));
        Assert.ContainsSingle(state.CrossViewBackStack);

        // RvaToFileOffset returns -1 for an out-of-range RVA — early return fires.
        state.NavigateToHexOffset(int.MaxValue);

        Assert.ContainsSingle(state.CrossViewBackStack);
        Assert.AreEqual((TabId.SizeMap, 0), state.CrossViewBackTarget);
    }

    /// <summary>
    /// Verifies external method filters by declaring type.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void ExternalMethod_FiltersByDeclaringType()
    {
        using var analyzer = new AssemblyAnalyzer(Samples.RichLibraryDll);
        var dis = new IlDisassembler(analyzer);

        // Find a method that calls an external method with a common name
        // Console.WriteLine is in System.Console — verify it resolves to the right type
        var method = analyzer.MethodDefs.First(m =>
            m.Name == "CallExternal" && m.DeclaringType.Contains("IlNavigationFixture"));
        var instructions = dis.Disassemble(method);
        var callInst = instructions.First(i =>
            i.OpCode == "call" && i.MetadataToken is not null && i.Operand.Contains("WriteLine"));

        var target = IlNavigationResolver.Resolve(analyzer, callInst.MetadataToken!.Value);
        var extMethod = Assert.IsExactInstanceOfType<IlNavigationTarget.ExternalMethod>(target);

        // The resolver must capture the declaring type, not just the method name
        Assert.Contains("Console", extMethod.DeclaringType);
    }

    /// <summary>
    /// Verifies net fx external method navigates to mscorlib method.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void NetFx_ExternalMethod_NavigatesToMscorlibMethod()
    {
        if (Samples.NetFxConsoleExe is null) return; // Windows-only sample

        var app = TestHex1bApp.Create(
            _ => Task.FromResult<Hex1bWidget>(new TextBlockWidget("test")),
            new Hex1bAppOptions { WorkloadAdapter = new Hex1bAppWorkloadAdapter() });
        using var state = new DotsiderState(app, Samples.NetFxConsoleExe);
        state.CurrentTab = TabId.IlInspector;

        // NetFxConsole.Program::Main calls Console.WriteLine which references mscorlib in net48
        var method = state.Analyzer.MethodDefs.First(m =>
            m.Name == "Main" && m.DeclaringType.Contains("Program"));
        state.IlSelectedMethod = method;
        var result = state.IlDisassembler!.DisassembleWithText(method);
        Assert.IsNotNull(result);
        state.IlEditorState = new EditorState(
            new Hex1b.Documents.Hex1bDocument(TestAssert.HasValue(result).Text))
        { IsReadOnly = true };
        state.IlEditorMethod = method;
        state.IlEditorAnalyzer = state.Analyzer;

        // Find the call instruction targeting mscorlib
        var callInst = TestAssert.HasValue(result).Instructions.First(i =>
            i.OpCode == "call" && i.MetadataToken is not null);

        // Resolver must identify this as an external method in mscorlib
        var target = IlNavigationResolver.Resolve(state.Analyzer, callInst.MetadataToken!.Value);
        var extMethod = Assert.IsExactInstanceOfType<IlNavigationTarget.ExternalMethod>(target);
        Assert.AreEqual("mscorlib", extMethod.AssemblyName);

        // Navigation to mscorlib methods must succeed — the resolver should find
        // System.Console.dll via namespace probing, not land on Internal.Console in CoreLib
        var navigated = state.NavigateToIlDefinition(callInst.MetadataToken!.Value);
        Assert.IsTrue(navigated, $"Navigation failed with notice: {state.TransientNotice}");
        Assert.IsNull(state.TransientNotice);
        Assert.IsNotNull(state.IlSelectedMethod);
        Assert.AreEqual("System.Console", state.IlSelectedMethod.DeclaringType);
    }

    /// <summary>
    /// Verifies mscorlib resolver type forwarders find correct assembly.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("System.Console", "System.Console")]
    [DataRow("System.Object", "System.Private.CoreLib")]
    [DataRow("System.Collections.Queue", "System.Collections.NonGeneric")]
    [DataRow("Microsoft.Win32.RegistryKey", "Microsoft.Win32.Registry")]
    [DataRow("System.Environment/SpecialFolder", "System.Private.CoreLib")]
    public void MscorlibResolver_TypeForwarders_FindCorrectAssembly(
        string declaringType, string expectedAssembly)
    {
        ImplementationAssemblyResolver.ClearCache();
        var resolved = ImplementationAssemblyResolver.Resolve(
            Samples.RichLibraryDll, "mscorlib", declaringType);
        Assert.IsNotNull(resolved);
        var fromFile = Assert.IsExactInstanceOfType<ResolvedAssembly.FromFile>(resolved);
        Assert.Contains(expectedAssembly, Path.GetFileNameWithoutExtension(fromFile.Path));
    }

    /// <summary>
    /// Verifies mscorlib resolver nested type forwarder follows parent chain.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void MscorlibResolver_NestedTypeForwarder_FollowsParentChain()
    {
        // System.Environment forwards to System.Private.CoreLib on modern .NET.
        // Verify the nested type resolves to the same assembly as the parent,
        // proving the Implementation chain is followed rather than falling back.
        ImplementationAssemblyResolver.ClearCache();
        var parent = ImplementationAssemblyResolver.Resolve(
            Samples.RichLibraryDll, "mscorlib", "System.Environment");
        ImplementationAssemblyResolver.ClearCache();
        var nested = ImplementationAssemblyResolver.Resolve(
            Samples.RichLibraryDll, "mscorlib", "System.Environment/SpecialFolder");
        Assert.IsNotNull(parent);
        Assert.IsNotNull(nested);
        Assert.AreEqual(parent, nested);
    }

    /// <summary>
    /// Verifies external method navigates to correct declaring type.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void ExternalMethod_NavigatesToCorrectDeclaringType()
    {
        var app = TestHex1bApp.Create(
            _ => Task.FromResult<Hex1bWidget>(new TextBlockWidget("test")),
            new Hex1bAppOptions { WorkloadAdapter = new Hex1bAppWorkloadAdapter() });
        using var state = new DotsiderState(app, Samples.RichLibraryDll);
        state.CurrentTab = TabId.IlInspector;

        var method = state.Analyzer.MethodDefs.First(m =>
            m.Name == "CallExternal" && m.DeclaringType.Contains("IlNavigationFixture"));
        state.IlSelectedMethod = method;
        var result = state.IlDisassembler!.DisassembleWithText(method);
        Assert.IsNotNull(result);
        state.IlEditorState = new EditorState(
            new Hex1b.Documents.Hex1bDocument(TestAssert.HasValue(result).Text))
        { IsReadOnly = true };
        state.IlEditorMethod = method;
        state.IlEditorAnalyzer = state.Analyzer;

        var callInst = TestAssert.HasValue(result).Instructions.First(i =>
            i.OpCode == "call" && i.MetadataToken is not null && i.Operand.Contains("WriteLine"));
        var navigated = state.NavigateToIlDefinition(callInst.MetadataToken!.Value);

        if (navigated)
        {
            // Must have navigated to the correct assembly
            Assert.IsGreaterThan(0, state.NavigationStack.Count, "Should have pushed assembly");

            // The selected method's declaring type must contain "Console"
            // (not some other type that also has a WriteLine-like method)
            Assert.IsNotNull(state.IlSelectedMethod);
            Assert.Contains("Console", state.IlSelectedMethod.DeclaringType);
        }
    }

    /// <summary>
    /// Verifies external field navigation sets il selected field.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void ExternalField_NavigationSetsIlSelectedField()
    {
        var app = TestHex1bApp.Create(
            _ => Task.FromResult<Hex1bWidget>(new TextBlockWidget("test")),
            new Hex1bAppOptions { WorkloadAdapter = new Hex1bAppWorkloadAdapter() });
        using var state = new DotsiderState(app, Samples.RichLibraryDll);
        state.CurrentTab = TabId.IlInspector;

        // GetStringEmpty calls string.Empty which is ldsfld → ExternalField
        var method = state.Analyzer.MethodDefs.First(m =>
            m.Name == "GetStringEmpty" && m.DeclaringType.Contains("IlNavigationFixture"));

        state.IlSelectedMethod = method;
        var result = state.IlDisassembler!.DisassembleWithText(method);
        Assert.IsNotNull(result);
        state.IlEditorState = new EditorState(
            new Hex1b.Documents.Hex1bDocument(TestAssert.HasValue(result).Text))
        { IsReadOnly = true };
        state.IlEditorMethod = method;
        state.IlEditorAnalyzer = state.Analyzer;

        // Find ldsfld string.Empty
        var fieldInst = TestAssert.HasValue(result).Instructions.First(i =>
            i.OpCode == "ldsfld" && i.MetadataToken is not null && i.Operand.Contains("Empty"));

        var target = IlNavigationResolver.Resolve(state.Analyzer, fieldInst.MetadataToken!.Value);
        Assert.IsExactInstanceOfType<IlNavigationTarget.ExternalField>(target);

        var navigated = state.NavigateToIlDefinition(fieldInst.MetadataToken!.Value);
        Assert.IsTrue(navigated, "External field navigation must succeed");

        // External field navigation must set IlSelectedField for the right pane
        Assert.IsNotNull(state.IlSelectedField);
        Assert.Contains("Empty", state.IlSelectedField.Name);

        // Must have pushed assembly
        Assert.IsGreaterThan(0, state.NavigationStack.Count);

        // Esc back must restore
        var entry = state.IlBackStack.Pop();
        state.RestoreFromIlBackEntry(entry);
        Assert.IsNotNull(state.IlSelectedMethod);
        Assert.AreEqual("GetStringEmpty", state.IlSelectedMethod.Name);
        Assert.IsNull(state.IlSelectedField);
    }

    /// <summary>
    /// Resolves a MethodSpec token (call to Enumerable.Where&lt;User&gt; from
    /// UserService.FindByRole) and expects the underlying ExternalMethod target —
    /// not a GenericInstantiation fallback.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Resolve_MethodSpec_ReturnsUnderlyingExternalMethod()
    {
        using var analyzer = new AssemblyAnalyzer(Samples.RichLibraryDll);
        var dis = new IlDisassembler(analyzer);
        var method = analyzer.MethodDefs.First(m =>
            m.Name == "FindByRole" && m.DeclaringType.Contains("UserService"));
        var callInst = dis.Disassemble(method).First(i =>
            i.OpCode == "call" && i.MetadataToken is not null
            && MetadataTokens.EntityHandle(i.MetadataToken.Value).Kind
                == HandleKind.MethodSpecification);

        var target = IlNavigationResolver.Resolve(analyzer, callInst.MetadataToken!.Value);

        var ext = Assert.IsExactInstanceOfType<IlNavigationTarget.ExternalMethod>(target);
        Assert.AreEqual("Where", ext.MemberName);
        Assert.AreEqual("System.Linq.Enumerable", ext.DeclaringType);
        // Signature should encode the method generic parameter as !!0, proving
        // we resolved the open-generic definition rather than coincidental match.
        Assert.Contains("!!0", ext.Signature);
    }

    /// <summary>
    /// Navigates from a MethodSpec call site to the open-generic definition in System.Linq.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void NavigateToIlDefinition_MethodSpec_LandsOnOpenGenericDefinition()
    {
        var app = TestHex1bApp.Create(
            _ => Task.FromResult<Hex1bWidget>(new TextBlockWidget("test")),
            new Hex1bAppOptions { WorkloadAdapter = new Hex1bAppWorkloadAdapter() });
        using var state = new DotsiderState(app, Samples.RichLibraryDll);
        state.CurrentTab = TabId.IlInspector;

        var method = state.Analyzer.MethodDefs.First(m =>
            m.Name == "FindByRole" && m.DeclaringType.Contains("UserService"));
        state.IlSelectedMethod = method;
        var result = state.IlDisassembler!.DisassembleWithText(method);
        Assert.IsNotNull(result);
        state.IlEditorState = new EditorState(
            new Hex1b.Documents.Hex1bDocument(TestAssert.HasValue(result).Text))
        { IsReadOnly = true };
        state.IlEditorMethod = method;
        state.IlEditorAnalyzer = state.Analyzer;

        var callInst = TestAssert.HasValue(result).Instructions.First(i =>
            i.OpCode == "call" && i.MetadataToken is not null
            && MetadataTokens.EntityHandle(i.MetadataToken.Value).Kind
                == HandleKind.MethodSpecification);

        var navigated = state.NavigateToIlDefinition(callInst.MetadataToken!.Value);

        Assert.IsTrue(navigated, "MethodSpec navigation must succeed for Enumerable.Where");
        Assert.IsGreaterThan(0, state.NavigationStack.Count, "Should have pushed System.Linq");
        Assert.IsNotNull(state.IlSelectedMethod);
        Assert.AreEqual("Where", state.IlSelectedMethod.Name);
        Assert.AreEqual("System.Linq.Enumerable", state.IlSelectedMethod.DeclaringType);
        Assert.Contains("!!0", state.IlSelectedMethod.Signature);
        Assert.AreEqual(TabId.IlInspector, state.CurrentTab);
    }

    /// <summary>
    /// Resolves a MemberRef with a TypeSpec parent (generic type instantiation).
    /// UserService.Update calls ConcurrentDictionary&lt;int, User&gt;.set_Item —
    /// the parent is a TypeSpec, not a TypeRef. The resolver must still identify it as
    /// an ExternalMethod, not return Unsupported.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Resolve_MemberRefWithTypeSpecParent_ReturnsExternalMethod()
    {
        using var analyzer = new AssemblyAnalyzer(Samples.RichLibraryDll);
        var dis = new IlDisassembler(analyzer);

        var method = analyzer.MethodDefs.First(m =>
            m.Name == "Update" && m.DeclaringType.Contains("UserService"));
        var callInst = dis.Disassemble(method).First(i =>
            i.OpCode == "callvirt" && i.MetadataToken is not null
            && i.Operand.Contains("set_Item"));

        var target = IlNavigationResolver.Resolve(analyzer, callInst.MetadataToken!.Value);

        var ext = Assert.IsExactInstanceOfType<IlNavigationTarget.ExternalMethod>(target);
        Assert.AreEqual("set_Item", ext.MemberName);
        Assert.Contains("ConcurrentDictionary", ext.DeclaringType);
    }

    /// <summary>
    /// A malformed MethodSpec token must surface as GenericInstantiation with a
    /// non-empty Reason, and the DotsiderState arm must report it via TransientNotice.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Resolve_InvalidMethodSpecToken_ReturnsGenericInstantiationWithReason()
    {
        using var analyzer = new AssemblyAnalyzer(Samples.RichLibraryDll);
        // HandleKind.MethodSpecification = 0x2B. Row 0xFFFFFF is well past any real row,
        // so reader.GetMethodSpecification will throw BadImageFormatException.
        var invalidToken = unchecked(0x2BFFFFFF);

        var target = IlNavigationResolver.Resolve(analyzer, invalidToken);

        var gi = Assert.IsExactInstanceOfType<IlNavigationTarget.GenericInstantiation>(target);
        Assert.AreEqual(invalidToken, gi.Token);
        Assert.IsFalse(string.IsNullOrEmpty(gi.Reason));

        var app = TestHex1bApp.Create(
            _ => Task.FromResult<Hex1bWidget>(new TextBlockWidget("test")),
            new Hex1bAppOptions { WorkloadAdapter = new Hex1bAppWorkloadAdapter() });
        using var state = new DotsiderState(app, Samples.RichLibraryDll);
        var navigated = state.NavigateToIlDefinition(invalidToken);
        Assert.IsFalse(navigated);
        Assert.IsNotNull(state.TransientNotice);
        Assert.Contains("generic instantiation", state.TransientNotice, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Navigates to the ctor of a generic type forwarded through a partial-facade
    /// BCL assembly. HelloWorld's MoveNext calls newobj List&lt;byte[]&gt;::.ctor —
    /// the TypeRef scope is System.Collections (a partial facade), which forwards
    /// List`1 to System.Private.CoreLib. The resolver must land there, not inside
    /// the facade.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void ExternalMethod_ForwardedFromPartialFacade_Ctor_LandsInCoreLib()
        => AssertForwardedListMemberLandsInCoreLib("newobj", ".ctor");

    /// <summary>
    /// Same partial-facade chase, but for the callvirt on List&lt;byte[]&gt;::Add.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void ExternalMethod_ForwardedFromPartialFacade_Add_LandsInCoreLib()
        => AssertForwardedListMemberLandsInCoreLib("callvirt", "Add");

    /// <summary>
    /// Same partial-facade chase, but for the callvirt on List&lt;byte[]&gt;::Clear.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void ExternalMethod_ForwardedFromPartialFacade_Clear_LandsInCoreLib()
        => AssertForwardedListMemberLandsInCoreLib("callvirt", "Clear");

    private static void AssertForwardedListMemberLandsInCoreLib(string opCode, string memberName)
    {
        var app = TestHex1bApp.Create(
            _ => Task.FromResult<Hex1bWidget>(new TextBlockWidget("test")),
            new Hex1bAppOptions { WorkloadAdapter = new Hex1bAppWorkloadAdapter() });
        using var state = new DotsiderState(app, Samples.HelloWorldDll);
        state.CurrentTab = TabId.IlInspector;

        var moveNext = state.Analyzer.MethodDefs.First(m =>
            m.Name == "MoveNext" && m.DeclaringType.Contains("<Main>$"));
        state.IlSelectedMethod = moveNext;
        var result = state.IlDisassembler!.DisassembleWithText(moveNext);
        Assert.IsNotNull(result);
        state.IlEditorState = new EditorState(
            new Hex1b.Documents.Hex1bDocument(TestAssert.HasValue(result).Text))
        { IsReadOnly = true };
        state.IlEditorMethod = moveNext;
        state.IlEditorAnalyzer = state.Analyzer;

        var (inst, _) = TestAssert.HasValue(result).Instructions
            .Where(i => i.OpCode == opCode && i.MetadataToken is not null)
            .Select(i => (inst: i, nav: IlNavigationResolver.Resolve(
                state.Analyzer, i.MetadataToken!.Value)))
            .First(x => x.nav is IlNavigationTarget.ExternalMethod em
                && em.MemberName == memberName
                && em.DeclaringType == "System.Collections.Generic.List`1");

        var navigated = state.NavigateToIlDefinition(inst.MetadataToken!.Value);

        Assert.IsTrue(navigated, $"Navigation must succeed for List`1::{memberName}");
        Assert.IsNull(state.TransientNotice);
        Assert.IsGreaterThan(0, state.NavigationStack.Count, "Should have pushed assembly");
        Assert.IsNotNull(state.IlSelectedMethod);
        Assert.AreEqual(memberName, state.IlSelectedMethod.Name);
        Assert.AreEqual("System.Collections.Generic.List`1", state.IlSelectedMethod.DeclaringType);
        Assert.AreEqual("System.Private.CoreLib.dll",
            Path.GetFileName(state.Analyzer.FilePath));
    }

    /// <summary>
    /// Navigates to a type locally owned in the partial facade. LinkedList`1 is one
    /// of System.Collections.dll's real TypeDefs, not a forwarder — the resolver
    /// must stay in the facade rather than over-chasing into CoreLib.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void ExternalMethod_LocallyOwnedInPartialFacade_StaysInFacade()
    {
        var app = TestHex1bApp.Create(
            _ => Task.FromResult<Hex1bWidget>(new TextBlockWidget("test")),
            new Hex1bAppOptions { WorkloadAdapter = new Hex1bAppWorkloadAdapter() });
        using var state = new DotsiderState(app, Samples.RichLibraryDll);
        state.CurrentTab = TabId.IlInspector;

        var method = state.Analyzer.MethodDefs.First(m =>
            m.Name == "CreateLinkedList" && m.DeclaringType.Contains("IlNavigationFixture"));
        state.IlSelectedMethod = method;
        var result = state.IlDisassembler!.DisassembleWithText(method);
        Assert.IsNotNull(result);
        state.IlEditorState = new EditorState(
            new Hex1b.Documents.Hex1bDocument(TestAssert.HasValue(result).Text))
        { IsReadOnly = true };
        state.IlEditorMethod = method;
        state.IlEditorAnalyzer = state.Analyzer;

        var (inst, _) = TestAssert.HasValue(result).Instructions
            .Where(i => i.OpCode == "newobj" && i.MetadataToken is not null)
            .Select(i => (inst: i, nav: IlNavigationResolver.Resolve(
                state.Analyzer, i.MetadataToken!.Value)))
            .First(x => x.nav is IlNavigationTarget.ExternalMethod em
                && em.MemberName == ".ctor"
                && em.DeclaringType == "System.Collections.Generic.LinkedList`1");

        var navigated = state.NavigateToIlDefinition(inst.MetadataToken!.Value);

        Assert.IsTrue(navigated, "Navigation must succeed for LinkedList`1::.ctor");
        Assert.IsNull(state.TransientNotice);
        Assert.IsNotNull(state.IlSelectedMethod);
        Assert.AreEqual("System.Collections.Generic.LinkedList`1", state.IlSelectedMethod.DeclaringType);
        Assert.AreEqual("System.Collections.dll",
            Path.GetFileName(state.Analyzer.FilePath));
    }

    /// <summary>
    /// A TypeSpec whose signature is a bare ELEMENT_TYPE_VAR names a generic
    /// parameter of the enclosing type. The resolver needs the current method
    /// context to know which owner "!N" refers to; with that context it routes
    /// to the enclosing type definition (where the GenericParam row lives).
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Resolve_TypeSpecGenericTypeParam_WithContext_ReturnsEnclosingType()
    {
        using var analyzer = new AssemblyAnalyzer(Samples.RichLibraryDll);
        var dis = new IlDisassembler(analyzer);
        var method = analyzer.MethodDefs.First(m =>
            m.Name == "DefaultValue" && m.DeclaringType.Contains("GenericParamFixture"));
        var initobj = dis.Disassemble(method).First(i =>
            i.OpCode == "initobj" && i.MetadataToken is not null);

        var target = IlNavigationResolver.Resolve(analyzer, initobj.MetadataToken!.Value, method);

        var local = Assert.IsExactInstanceOfType<IlNavigationTarget.LocalType>(target);
        Assert.AreEqual("RichLibrary.GenericParamFixture`2", local.Type.FullName);
    }

    /// <summary>
    /// A TypeSpec whose signature is a bare ELEMENT_TYPE_MVAR names a method-
    /// level generic parameter. The only definition site is the current method's
    /// signature, so the resolver reports it via Unsupported (a transient notice)
    /// rather than a self-navigation that the UI would silently swallow.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Resolve_TypeSpecGenericMethodParam_WithContext_ReportsDefinedBySignature()
    {
        using var analyzer = new AssemblyAnalyzer(Samples.RichLibraryDll);
        var dis = new IlDisassembler(analyzer);
        var method = analyzer.MethodDefs.First(m =>
            m.Name == "DefaultMethodParam" && m.DeclaringType.Contains("GenericParamFixture"));
        var initobj = dis.Disassemble(method).First(i =>
            i.OpCode == "initobj" && i.MetadataToken is not null);

        var target = IlNavigationResolver.Resolve(analyzer, initobj.MetadataToken!.Value, method);

        var unsupported = Assert.IsExactInstanceOfType<IlNavigationTarget.Unsupported>(target);
        Assert.Contains("!!0", unsupported.Reason);
        Assert.Contains("DefaultMethodParam", unsupported.Reason);
    }

    /// <summary>
    /// Custom modifiers do not hide a TypeSpec VAR/MVAR root from generic-parameter navigation.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Resolve_CustomModifiedGenericParameterTypeSpecs_PreserveNavigationSemantics()
    {
        using var analyzer = new AssemblyAnalyzer(
            SyntheticMetadataBuilder.BuildCustomModifiedGenericParameterNavigationAssembly(),
            "GenericParameterNavigation.dll");
        var contextMethod = Assert.ContainsSingle(analyzer.MethodDefs);
        var reader = analyzer.GetMetadataReader()!;

        var typeParameter = IlNavigationResolver.Resolve(
            analyzer,
            MetadataTokens.GetToken(MetadataTokens.TypeSpecificationHandle(1)),
            contextMethod);
        var localType = Assert.IsExactInstanceOfType<IlNavigationTarget.LocalType>(typeParameter);
        Assert.AreEqual("Synthetic.GenericOwner`1", localType.Type.FullName);

        var methodParameter = IlNavigationResolver.Resolve(
            analyzer,
            MetadataTokens.GetToken(MetadataTokens.TypeSpecificationHandle(2)),
            contextMethod);
        var unsupported = Assert.IsExactInstanceOfType<IlNavigationTarget.Unsupported>(methodParameter);
        Assert.Contains("!!0", unsupported.Reason);

        var memberReference = Assert.ContainsSingle(
            reader.MemberReferences.Where(handle =>
                reader.GetMemberReference(handle).Parent ==
                    MetadataTokens.TypeSpecificationHandle(1)));
        var memberTarget = IlNavigationResolver.Resolve(
            analyzer,
            MetadataTokens.GetToken(memberReference),
            contextMethod);
        var localMethod = Assert.IsExactInstanceOfType<IlNavigationTarget.LocalMethod>(memberTarget);
        Assert.AreEqual(contextMethod.Token, localMethod.Method.Token);
    }

    /// <summary>
    /// End-to-end: pressing go-to-definition on initobj !!0 inside the method
    /// raises a transient notice and does not change the selected method. The
    /// UI gets a clear "there's nothing to navigate to" signal instead of a
    /// silent no-op.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void NavigateToIlDefinition_TypeSpecGenericMethodParam_RaisesNotice()
    {
        var app = TestHex1bApp.Create(
            _ => Task.FromResult<Hex1bWidget>(new TextBlockWidget("test")),
            new Hex1bAppOptions { WorkloadAdapter = new Hex1bAppWorkloadAdapter() });
        using var state = new DotsiderState(app, Samples.RichLibraryDll);
        state.CurrentTab = TabId.IlInspector;

        var method = state.Analyzer.MethodDefs.First(m =>
            m.Name == "DefaultMethodParam" && m.DeclaringType.Contains("GenericParamFixture"));
        state.IlSelectedMethod = method;
        var result = state.IlDisassembler!.DisassembleWithText(method);
        Assert.IsNotNull(result);
        state.IlEditorState = new EditorState(
            new Hex1b.Documents.Hex1bDocument(TestAssert.HasValue(result).Text))
        { IsReadOnly = true };
        state.IlEditorMethod = method;
        state.IlEditorAnalyzer = state.Analyzer;

        var initobj = TestAssert.HasValue(result).Instructions.First(i =>
            i.OpCode == "initobj" && i.MetadataToken is not null);

        var navigated = state.NavigateToIlDefinition(initobj.MetadataToken!.Value);

        Assert.IsFalse(navigated);
        Assert.IsNotNull(state.TransientNotice);
        Assert.Contains("!!0", state.TransientNotice);
        Assert.AreSame(method, state.IlSelectedMethod);
    }

    /// <summary>
    /// Without a method context, a bare generic-parameter TypeSpec is not
    /// resolvable. The resolver should surface a message that explains what's
    /// missing rather than the opaque "Cannot resolve TypeSpec: !1".
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Resolve_TypeSpecGenericTypeParam_WithoutContext_ReportsMissingContext()
    {
        using var analyzer = new AssemblyAnalyzer(Samples.RichLibraryDll);
        var dis = new IlDisassembler(analyzer);
        var method = analyzer.MethodDefs.First(m =>
            m.Name == "DefaultValue" && m.DeclaringType.Contains("GenericParamFixture"));
        var initobj = dis.Disassemble(method).First(i =>
            i.OpCode == "initobj" && i.MetadataToken is not null);

        var target = IlNavigationResolver.Resolve(analyzer, initobj.MetadataToken!.Value);

        var unsupported = Assert.IsExactInstanceOfType<IlNavigationTarget.Unsupported>(target);
        Assert.Contains("!1", unsupported.Reason);
        Assert.Contains("context", unsupported.Reason, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// End-to-end: pressing go-to-definition on initobj !1 in a generic method
    /// lands on the enclosing type, clears the selected method, and raises no
    /// transient notice.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void NavigateToIlDefinition_TypeSpecGenericTypeParam_LandsOnEnclosingType()
    {
        var app = TestHex1bApp.Create(
            _ => Task.FromResult<Hex1bWidget>(new TextBlockWidget("test")),
            new Hex1bAppOptions { WorkloadAdapter = new Hex1bAppWorkloadAdapter() });
        using var state = new DotsiderState(app, Samples.RichLibraryDll);
        state.CurrentTab = TabId.IlInspector;

        var method = state.Analyzer.MethodDefs.First(m =>
            m.Name == "DefaultValue" && m.DeclaringType.Contains("GenericParamFixture"));
        state.IlSelectedMethod = method;
        var result = state.IlDisassembler!.DisassembleWithText(method);
        Assert.IsNotNull(result);
        state.IlEditorState = new EditorState(
            new Hex1b.Documents.Hex1bDocument(TestAssert.HasValue(result).Text))
        { IsReadOnly = true };
        state.IlEditorMethod = method;
        state.IlEditorAnalyzer = state.Analyzer;

        var initobj = TestAssert.HasValue(result).Instructions.First(i =>
            i.OpCode == "initobj" && i.MetadataToken is not null);

        var navigated = state.NavigateToIlDefinition(initobj.MetadataToken!.Value);

        Assert.IsTrue(navigated, "Navigation to generic type parameter's owner must succeed");
        Assert.IsNull(state.TransientNotice);
        Assert.AreEqual(
            "type:RichLibrary.GenericParamFixture`2",
            state.IlFocusedTreeKey as string);
        // Method/editor selection must be cleared so the right pane stops showing
        // DefaultValue's IL. Without that the navigation only half-applies.
        Assert.IsNull(state.IlSelectedMethod);
        Assert.IsNull(state.IlEditorMethod);
        Assert.IsNull(state.IlEditorState);
        Assert.IsNull(state.IlEditorAnalyzer);
    }
}
