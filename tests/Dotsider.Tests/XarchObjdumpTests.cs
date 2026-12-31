using Dotsider.Core.Analysis.Disasm.x64;
using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace Dotsider.Tests;

/// <summary>
/// Compares dotsider's x86-64 disassembler with GNU objdump over the whole opcode space. An
/// instruction that objdump decodes and dotsider does not, or that the two name or measure
/// differently, fails the test unless <c>XarchObjdumpDifferences.cs</c> lists the reason.
/// <para>
/// CI runs this on Linux with a fixed objdump, named by <c>DOTSIDER_OBJDUMP</c>. Elsewhere the tests
/// use the installed objdump, and are inconclusive when there is none that is new enough.
/// </para>
/// <para>They keep several processors busy, so they do not run beside the terminal tests, which have time limits.</para>
/// </summary>
[TestClass]
[DoNotParallelize]
public partial class XarchObjdumpTests
{
    // The first version that knows the current form of APX and AVX10.2.
    private static readonly Version OldestObjdump = new(2, 44);

    /// <summary>The test context, for cancellation.</summary>
    public TestContext TestContext { get; set; } = null!;

    /// <summary>Compares the one-byte, 0F, 0F 38 and 0F 3A maps, 3DNow! and REX2.</summary>
    [TestMethod]
    [Timeout(180_000, CooperativeCancellation = true)]
    public Task Decode_LegacyMaps_MatchObjdump() => CompareAsync(XarchObjdumpSweep.Legacy);

    /// <summary>Compares the VEX and XOP maps.</summary>
    [TestMethod]
    [Timeout(180_000, CooperativeCancellation = true)]
    public Task Decode_VexAndXopMaps_MatchObjdump() => CompareAsync(XarchObjdumpSweep.VexAndXop);

    /// <summary>Compares EVEX maps 1 to 3, which hold AVX-512 and AVX10.</summary>
    [TestMethod]
    [Timeout(180_000, CooperativeCancellation = true)]
    public Task Decode_EvexVectorMaps_MatchObjdump() => CompareAsync(() => XarchObjdumpSweep.Evex(1, 2, 3));

    /// <summary>Compares EVEX maps 4 to 7, which hold APX, half precision and BF16.</summary>
    [TestMethod]
    [Timeout(180_000, CooperativeCancellation = true)]
    public Task Decode_EvexApxAndHalfPrecisionMaps_MatchObjdump() => CompareAsync(() => XarchObjdumpSweep.Evex(4, 5, 6, 7));

    /// <summary>Compares random registers, addresses and redundant prefixes on instructions from every map.</summary>
    [TestMethod]
    [Timeout(180_000, CooperativeCancellation = true)]
    public Task Decode_RandomRegistersAndAddresses_MatchObjdump() => CompareAsync(
        () => XarchObjdumpSweep.Randomized(
            [
                .. XarchObjdumpSweep.Legacy(), .. XarchObjdumpSweep.VexAndXop(),
                .. XarchObjdumpSweep.Evex(1, 2, 3, 4, 5, 6, 7)
            ],
            60_000));

    /// <summary>
    /// Takes every table row away in turn and checks that a test notices. The comparison with objdump
    /// must notice every row for an instruction that objdump knows. For the others, a case taken from
    /// the manuals must.
    /// </summary>
    [TestMethod]
    [Timeout(180_000, CooperativeCancellation = true)]
    public async Task Decode_WithoutAnyOneTableRow_IsNoticed()
    {
        RequireObjdump();
        Func<byte[]>[] sweeps =
        [
            XarchObjdumpSweep.Legacy, XarchObjdumpSweep.VexAndXop,
            () => XarchObjdumpSweep.Evex(1, 2, 3), () => XarchObjdumpSweep.Evex(4, 5, 6, 7)
        ];
        var compared = await Task.WhenAll(sweeps.Select(sweep => Task.Run(
            () => XarchObjdumpComparison.FindRequiredRowsAsync(sweep(), TestContext.CancellationToken))));
        var documented = FindRowsRequiredByManualCases();

        var missed = XarchTables.Rows
            .Where(row => !compared.Any(rows => rows.Contains(row)))
            .Where(row => !documented.Contains(row) || !XarchObjdumpComparison.IsUnknownToObjdump(row.Mnemonic))
            .Select(row => $"{row.Encoding} map {row.Map} {row.Opcode:X2} {row.Mnemonic} prefix {row.Prefix} W {row.W} reg {row.Reg}")
            .ToList();
        if (missed.Count > 0)
            Assert.Fail($"No test notices when one of these {missed.Count} rows is missing:\n{string.Join('\n', missed)}");
    }

    /// <summary>Checks that CI gives these tests an objdump, so that they cannot be skipped there.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void CiWorkflow_SetsObjdump()
    {
        var root = TestHelpers.GetRepoRoot();
        var workflow = File.ReadAllText(Path.Join(root, ".github", "workflows", "ci.yml"));
        Assert.Contains("DOTSIDER_OBJDUMP=", workflow);
    }

    private async Task CompareAsync(Func<byte[]> sweep)
    {
        RequireObjdump();
        var differences = await XarchObjdumpComparison.CompareAsync(sweep(), TestContext.CancellationToken);
        if (differences.Count > 0)
            Assert.Fail($"{differences.Count} differences from objdump:\n{string.Join('\n', differences.Take(50))}");
    }

    // The cases in the other test classes give the bytes, the mnemonic and the operands.
    private static HashSet<XarchRow> FindRowsRequiredByManualCases()
    {
        var required = new HashSet<XarchRow>(ReferenceEqualityComparer.Instance);
        var cases = typeof(XarchObjdumpTests).Assembly.GetTypes()
            .Where(type => type.Name.StartsWith("Xarch", StringComparison.Ordinal))
            .SelectMany(type => type.GetMethods())
            .Where(method => method.GetParameters().Select(p => p.Name).SequenceEqual(["code", "mnemonic", "operands"]))
            .SelectMany(method => method.GetCustomAttributes<DataRowAttribute>());
        foreach (var data in cases.Select(attribute => attribute.Data))
        {
            byte[] code = [.. Convert.FromHexString((string)data[0]!), .. Enumerable.Repeat((byte)0x90, 16)];
            XarchDecoder.Decode(code, 0, XarchAssert.Address, null, out var row);
            Assert.IsNotNull(row, $"{data[0]} is not decoded.");
            var without = XarchDecoder.Decode(code, 0, XarchAssert.Address, row, out _);
            if (without.Mnemonic != (string)data[1]! || without.OperandText != (string)data[2]!) required.Add(row);
        }

        return required;
    }

    private static void RequireObjdump()
    {
        var isRequired = Environment.GetEnvironmentVariable("DOTSIDER_OBJDUMP") is { Length: > 0 };
        if (!isRequired && !(OperatingSystem.IsLinux() && RuntimeInformation.ProcessArchitecture == Architecture.X64))
            Assert.Inconclusive("Needs GNU objdump for x86-64.");

        try
        {
            using var process = Process.Start(new ProcessStartInfo(XarchObjdumpComparison.Executable, "--version")
            {
                RedirectStandardOutput = true,
                UseShellExecute = false
            })!;
            var output = process.StandardOutput.ReadToEnd();
            process.WaitForExit();
            var match = ObjdumpVersion().Match(output);
            var version = match.Success
                ? new Version(
                    int.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture),
                    int.Parse(match.Groups[2].Value, CultureInfo.InvariantCulture))
                : new Version();
            if (version >= OldestObjdump) return;
            Assert.IsFalse(isRequired, $"DOTSIDER_OBJDUMP must be {OldestObjdump} or later, not {version}.");
            Assert.Inconclusive($"Needs objdump {OldestObjdump} or later, not {version}.");
        }
        catch (System.ComponentModel.Win32Exception error) when (!isRequired)
        {
            Assert.Inconclusive($"objdump is not installed: {error.Message}");
        }
    }

    [GeneratedRegex(@"^GNU objdump .*?\b(\d+)\.(\d+)")]
    private static partial Regex ObjdumpVersion();
}
