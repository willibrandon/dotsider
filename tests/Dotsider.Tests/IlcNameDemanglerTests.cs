using Dotsider.Core.Analysis;
using Dotsider.Core.Analysis.Models;

namespace Dotsider.Tests;

/// <summary>
/// Tests for <see cref="IlcNameDemangler"/> — the join from ILC-mangled native symbol names back
/// to managed names, and the classification of compiler-generated symbols. Cases are pinned to
/// real symbol spellings observed in the NativeAotConsole fixture PDB.
/// </summary>
[TestClass]
public class IlcNameDemanglerTests
{
    private static IlcNameDemangler Build(params RecoveredType[] types) => new(types);

    /// <summary>
    /// Verifies the top-level-statement entry point joins exactly: type <c>Program</c> in
    /// assembly <c>NativeAotConsole</c>, method <c>&lt;Main&gt;$</c> → symbol
    /// <c>NativeAotConsole_Program___Main__</c>.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Demangle_EntryPoint_JoinsExactly()
    {
        var d = Build(new RecoveredType("Program", ["<Main>$"], "NativeAotConsole"));

        var result = d.Demangle("NativeAotConsole_Program___Main__");

        Assert.AreEqual("Program.<Main>$", result.ManagedName);
        Assert.AreEqual(NativeSymbolKind.Function, result.Kind);
        Assert.IsTrue(result.IsExactMatch);
    }

    /// <summary>
    /// Verifies a framework method with the <c>S.P.</c> assembly abbreviation and a generic
    /// instantiation scope joins after the scope is stripped:
    /// <c>S_P_CoreLib_System_ReadOnlySpan_1&lt;Char&gt;__ToString</c>.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Demangle_GenericInstanceMethod_JoinsAfterScopeStrip()
    {
        var d = Build(new RecoveredType("System.ReadOnlySpan`1", ["ToString"], "System.Private.CoreLib"));

        var result = d.Demangle("S_P_CoreLib_System_ReadOnlySpan_1<Char>__ToString");

        Assert.AreEqual("System.ReadOnlySpan`1.ToString", result.ManagedName);
        Assert.IsTrue(result.IsExactMatch);
    }

    /// <summary>
    /// Verifies a Windows vtable symbol classifies as a MethodTable and names its type.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Demangle_WindowsVtable_ClassifiesAsMethodTable()
    {
        var d = Build(new RecoveredType("System.Collections.Generic.StringEqualityComparer", [], "System.Private.CoreLib"));

        var result = d.Demangle("??_7S_P_CoreLib_System_Collections_Generic_StringEqualityComparer@@6B@");

        Assert.AreEqual(NativeSymbolKind.MethodTable, result.Kind);
        Assert.AreEqual("System.Collections.Generic.StringEqualityComparer (MethodTable)", result.ManagedName);
        Assert.IsTrue(result.IsExactMatch);
    }

    /// <summary>
    /// Verifies a Unix vtable symbol strips its Itanium decimal length prefix and classifies as
    /// a MethodTable.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Demangle_UnixVtable_StripsLengthPrefix()
    {
        var d = Build(new RecoveredType("System.Object", [".ctor"], "System.Private.CoreLib"));

        var result = d.Demangle("_ZTV20S_P_CoreLib_System_Object");

        Assert.AreEqual(NativeSymbolKind.MethodTable, result.Kind);
        Assert.AreEqual("System.Object (MethodTable)", result.ManagedName);
    }

    /// <summary>
    /// Verifies the node-level data and stub prefixes classify without needing a metadata join.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("?__GCSTATICS@S_P_CoreLib_System_Text_EncoderReplacementFallback@@", NativeSymbolKind.Statics)]
    [DataRow("__NONGCSTATICS_SomeType", NativeSymbolKind.Statics)]
    [DataRow("__TypeThreadStaticIndex_SomeType", NativeSymbolKind.Statics)]
    [DataRow("__GenericDict_S_P_CoreLib_System_Array__Resize", NativeSymbolKind.GenericDictionary)]
    [DataRow("__writableDataString", NativeSymbolKind.Data)]
    [DataRow("__readonlydata_SomeMethod", NativeSymbolKind.Data)]
    [DataRow("_MyModule__Str_48656C6C6F", NativeSymbolKind.FrozenObject)]
    [DataRow("__unbox_SomeType", NativeSymbolKind.Stub)]
    [DataRow("<Boxed>App_Point__<unbox>App_Point__ToString", NativeSymbolKind.Stub)]
    [DataRow("Internal_CompilerGenerated__Module___<Resume>App_Worker__<AsyncCallable>App_Worker__RunAsync", NativeSymbolKind.Stub)]
    [DataRow("Internal_CompilerGenerated__Module___<DynamicInvoke>None<Bool>", NativeSymbolKind.Stub)]
    public void Demangle_NodePrefixes_Classify(string symbol, NativeSymbolKind expected)
    {
        var result = Build().Demangle(symbol);

        Assert.AreEqual(expected, result.Kind);
    }

    /// <summary>
    /// Verifies a nested type (compiler <c>&lt;&gt;c</c> display class) is underscore-joined, not
    /// angle-bracketed: <c>&lt;&gt;c</c> sanitizes to <c>__c</c> and joins as a nested type.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Demangle_NestedDisplayClass_UnderscoreJoined()
    {
        var d = Build(new RecoveredType("System.Foo+<>c", ["<Bar>b__0_0"], "System.Private.CoreLib"));

        var result = d.Demangle("S_P_CoreLib_System_Foo___c___Bar_b__0_0");

        Assert.AreEqual("System.Foo+<>c.<Bar>b__0_0", result.ManagedName);
        Assert.IsTrue(result.IsExactMatch);
    }

    /// <summary>
    /// Verifies a known type whose method is absent from sparse metadata claims no managed
    /// name — heuristics never populate <c>ManagedName</c>; the raw name stays the display.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Demangle_KnownTypeUnknownMethod_ClaimsNoManagedName()
    {
        var d = Build(new RecoveredType("System.String", [], "System.Private.CoreLib"));

        var result = d.Demangle("S_P_CoreLib_System_String__SomeMissingMethod");

        Assert.IsNull(result.ManagedName);
        Assert.IsFalse(result.IsExactMatch);
    }

    /// <summary>
    /// Verifies overloads sharing a method name never yield an exact match for the unsuffixed
    /// symbol: the shared name is kept as the display, but no signature can say which overload
    /// the symbol is.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Demangle_DuplicateMethodName_SharedNameNeverExact()
    {
        var d = Build(new RecoveredType("System.Foo", ["Bar", "Bar"], "System.Private.CoreLib"));

        var result = d.Demangle("S_P_CoreLib_System_Foo__Bar");

        Assert.AreEqual("System.Foo.Bar", result.ManagedName);
        Assert.IsFalse(result.IsExactMatch);
    }

    /// <summary>
    /// Verifies an overload disambiguation suffix (<c>_0</c>) that metadata cannot distinguish
    /// resolves to the base method name, marked non-exact.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Demangle_OverloadSuffix_ResolvesNonExact()
    {
        var d = Build(new RecoveredType("System.Foo", ["Bar"], "System.Private.CoreLib"));

        var result = d.Demangle("S_P_CoreLib_System_Foo__Bar_0");

        Assert.AreEqual("System.Foo.Bar", result.ManagedName);
        Assert.IsFalse(result.IsExactMatch);
    }

    /// <summary>
    /// Verifies a name colliding after sanitization is not claimed as an exact match: two
    /// distinct methods that sanitize to the same key mark the key ambiguous.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Demangle_SanitizationCollision_NotExact()
    {
        // "op.Add" and "op+Add" both sanitize to "op_Add".
        var d = Build(new RecoveredType("T", ["op.Add", "op+Add"], "App"));

        var result = d.Demangle("App_T__op_Add");

        // Ambiguous key → no confident managed name via the exact path.
        Assert.IsFalse(result.IsExactMatch);
    }

    /// <summary>
    /// Verifies runtime async symbols join to their method, using spellings from a .NET 11
    /// Native AOT build: plain, generic type, nested generic type, generic method, lambda,
    /// local function, and explicit interface implementation.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("Net11.Probe.Probe", "SumCoreAsync",
        "Probe_Net11_Probe_Probe__<AsyncCallable>Probe_Net11_Probe_Probe__SumCoreAsync")]
    [DataRow("Net11.Probe.Gen`1", "EchoAsync",
        "Probe_Net11_Probe_Gen_1<System___Canon>__<AsyncCallable>Probe_Net11_Probe_Gen_1__EchoAsync")]
    [DataRow("Net11.Probe.Gen`1+Inner", "InnerAsync",
        "Probe_Net11_Probe_Gen_1_Inner<System___Canon>__<AsyncCallable>Probe_Net11_Probe_Gen_1_Inner__InnerAsync")]
    [DataRow("Net11.Probe.Probe", "GenAsync",
        "Probe_Net11_Probe_Probe__<AsyncCallable>Probe_Net11_Probe_Probe__GenAsync<Int32>")]
    [DataRow("Net11.Probe.Probe+<>c", "<G>b__11_0",
        "Probe_Net11_Probe_Probe___c__<AsyncCallable>Probe_Net11_Probe_Probe___c___G_b__11_0")]
    [DataRow("Net11.Probe.Probe", "<H>g__Local|12_0",
        "Probe_Net11_Probe_Probe__<AsyncCallable>Probe_Net11_Probe_Probe___H_g__Local_12_0")]
    [DataRow("Net11.Probe.Explicit", "Net11.Probe.IWork.RunAsync",
        "Probe_Net11_Probe_Explicit__<AsyncCallable>Probe_Net11_Probe_Explicit__Net11_Probe_IWork_RunAsync")]
    public void Demangle_AsyncCallable_JoinsMethodExactly(string type, string method, string symbol)
    {
        var result = Build(new RecoveredType(type, [method], "Probe")).Demangle(symbol);

        Assert.AreEqual($"{type}.{method}", result.ManagedName);
        Assert.AreEqual(NativeSymbolKind.Function, result.Kind);
        Assert.IsTrue(result.IsExactMatch);
        Assert.AreEqual(IlcNameDemangler.MethodEntry.AsyncCallable, result.Entry);
    }

    /// <summary>Verifies a runtime async overload keeps its suffix semantics: named, never exact.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Demangle_AsyncCallableOverloadSuffix_ResolvesNonExact()
    {
        var d = Build(new RecoveredType("Net11.Probe.Probe", ["OverAsync"], "Probe"));

        var result = d.Demangle("Probe_Net11_Probe_Probe__<AsyncCallable>Probe_Net11_Probe_Probe__OverAsync_0");

        Assert.AreEqual("Net11.Probe.Probe.OverAsync", result.ManagedName);
        Assert.IsFalse(result.IsExactMatch);
    }

    /// <summary>Verifies the result-discarding thunk joins to the method it awaits.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Demangle_ReturnDroppingAsync_JoinsMethod()
    {
        var d = Build(new RecoveredType("App.Worker", ["RunAsync"], "App"));

        var result = d.Demangle("App_App_Worker__<ReturnDroppingAsync>App_App_Worker__RunAsync");

        Assert.AreEqual("App.Worker.RunAsync", result.ManagedName);
        Assert.AreEqual(IlcNameDemangler.MethodEntry.ReturnDroppingAsync, result.Entry);
    }

    /// <summary>
    /// Verifies symbols that only mention an async entry point (a resumption stub, an unboxing
    /// stub, exception data) are not mistaken for the method's code.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("Internal_CompilerGenerated__Module___<Resume>Probe_SWork__<AsyncCallable>Probe_SWork__RunAsync")]
    [DataRow("<Boxed>Probe_SWork__<unbox>Probe_SWork__<AsyncCallable>Probe_SWork__RunAsync")]
    [DataRow("__ehinfo_Probe_SWork__<AsyncCallable>Probe_SWork__RunAsync")]
    [DataRow("_lsda0Probe_SWork__<AsyncCallable>Probe_SWork__RunAsync")]
    public void Demangle_SymbolMentioningAsyncEntry_ClaimsNoManagedName(string symbol)
    {
        var result = Build(new RecoveredType("SWork", ["RunAsync"], "Probe")).Demangle(symbol);

        Assert.IsNull(result.ManagedName);
        Assert.IsFalse(result.IsExactMatch);
    }

    /// <summary>
    /// Verifies an unrecognized symbol yields no managed name but is not misclassified.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Demangle_Unknown_YieldsNoManagedName()
    {
        var result = Build().Demangle("Totally_Unknown_Symbol__Xyz");

        Assert.IsNull(result.ManagedName);
        Assert.IsFalse(result.IsExactMatch);
    }

    /// <summary>
    /// Verifies the sanitizer matches ILC's rules: letters/underscore pass, a leading digit is
    /// prefixed, and every other character (including a multibyte codepoint) becomes one <c>_</c>.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Sanitize_MatchesIlcRules()
    {
        Assert.AreEqual("Foo_Bar", IlcNameDemangler.Sanitize("Foo.Bar"));
        Assert.AreEqual("_1Type", IlcNameDemangler.Sanitize("1Type"));
        Assert.AreEqual("List_1", IlcNameDemangler.Sanitize("List`1"));
        Assert.AreEqual("_Main__", IlcNameDemangler.Sanitize("<Main>$"));
        Assert.AreEqual("a_b", IlcNameDemangler.Sanitize("aéb")); // é → one underscore
        Assert.AreEqual("x_y", IlcNameDemangler.Sanitize("x\U0001F600y")); // emoji (surrogate pair) → one underscore
    }
}
