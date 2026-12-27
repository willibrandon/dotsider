using Dotsider.Core.Analysis;
using Dotsider.Core.Analysis.Models;

namespace Dotsider.Tests;

/// <summary>
/// Tests managed-to-native correlation against a real .NET 11 image whose async methods
/// were compiled as runtime async.
/// </summary>
[TestClass]
public class RuntimeAsyncCorrelationTests
{
    private const string BodyMarker = "<AsyncCallable>";

    private static SampleAssemblyFixture Samples => SampleAssemblyHost.Instance;

    /// <summary>Verifies unique, generic, virtual and overriding methods join their bodies exactly.</summary>
    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    [DataRow("AsyncShapes", "SumAsync")]
    [DataRow("AsyncShapes", "EchoAsync")]
    [DataRow("AsyncBase", "NameAsync")]
    [DataRow("AsyncDerived", "NameAsync")]
    public void RuntimeAsyncMethod_CorrelatedExact(string declaringType, string name)
    {
        using var analyzer = OpenSample();

        var method = Assert.ContainsSingle(Find(analyzer, declaringType, name));

        Assert.AreEqual(MethodCorrelationStatus.CorrelatedExact, method.Status);
        Assert.Contains(BodyMarker, method.NativeSymbols[0].Name);
        Assert.IsGreaterThan(0, method.NativeSize);
    }

    /// <summary>Verifies the body is listed before the wrapper that returns its Task.</summary>
    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public void MethodWithTaskWrapper_ListsBodyFirst()
    {
        using var analyzer = OpenSample();

        var method = Assert.ContainsSingle(Find(analyzer, "AsyncShapes", "SumAsync"));

        Assert.HasCount(2, method.NativeSymbols);
        Assert.Contains(BodyMarker, method.NativeSymbols[0].Name);
        Assert.DoesNotContain(BodyMarker, method.NativeSymbols[1].Name);
    }

    /// <summary>Verifies overloads share their bodies as ambiguous candidates.</summary>
    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public void Overloads_CorrelatedAmbiguous()
    {
        using var analyzer = OpenSample();

        var overloads = Find(analyzer, "AsyncShapes", "WriteAsync");

        Assert.HasCount(2, overloads);
        TestAssert.All(overloads, method =>
        {
            Assert.AreEqual(MethodCorrelationStatus.CorrelatedAmbiguous, method.Status);
            Assert.HasCount(2, method.NativeSymbols);
        });
    }

    /// <summary>Verifies a method ILC trimmed is still reported as absent.</summary>
    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public void NeverCalledMethod_NotInNativeImage()
    {
        using var analyzer = OpenSample();

        var method = Assert.ContainsSingle(Find(analyzer, "AsyncShapes", "NeverCalledAsync"));

        Assert.AreEqual(MethodCorrelationStatus.NotInNativeImage, method.Status);
    }

    private static AssemblyAnalyzer OpenSample()
    {
        TestSkip.When(Samples.NativeAotRuntimeAsyncExe is null, "Runtime async NativeAOT sample was not built");

        var analyzer = new AssemblyAnalyzer(Samples.NativeAotRuntimeAsyncExe!);
        analyzer.AttachPreIlcCompanions();
        return analyzer;
    }

    private static List<MethodCorrelation> Find(AssemblyAnalyzer analyzer, string declaringType, string name)
    {
        var index = analyzer.ManagedNativeIndex;
        Assert.IsNotNull(index);
        return [.. index.Methods.Where(m =>
            m.Method.DeclaringType == declaringType && m.Method.Name == name)];
    }
}
