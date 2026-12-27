using Dotsider.Core.Analysis;

namespace Dotsider.Tests;

/// <summary>
/// Tests for <see cref="MethodSignatureDisplay"/> — joining a method name to its decoded signature.
/// </summary>
[TestClass]
public class MethodSignatureDisplayTests
{
    /// <summary>
    /// Verifies the parameters follow the name and the return type follows the parameters,
    /// including signatures whose return or parameter types contain parentheses.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("void()", "Run() : void")]
    [DataRow("System.Threading.Tasks.Task`1<int>(int)", "Run(int) : System.Threading.Tasks.Task`1<int>")]
    [DataRow("method void(int)(string)", "Run(string) : method void(int)")]
    [DataRow("void(method int(int), string)", "Run(method int(int), string) : void")]
    [DataRow("(int)", "Run(int)")]
    [DataRow("<malformed>", "Run : <malformed>")]
    [DataRow("", "Run")]
    [DataRow(null, "Run")]
    public void Format_PlacesReturnTypeLast(string? signature, string expected) =>
        Assert.AreEqual(expected, MethodSignatureDisplay.Format("Run", signature));
}
