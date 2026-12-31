using Dotsider.Core.Analysis;
using System.Buffers.Binary;
using System.Text;
using System.Text.Json;

namespace Dotsider.Tests;

/// <summary>
/// Tests for the Native AOT detector.
/// </summary>
[TestClass]
public class NativeAotDetectorTests
{
    private static SampleAssemblyFixture Samples => SampleAssemblyHost.Instance;

    /// <summary>
    /// Verifies detect on a Native AOT executable returns a validated header.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Detect_NativeAotExe_ReturnsValidatedHeader()
    {
        TestSkip.When(Samples.NativeAotConsoleExe is null,
            "NativeAOT sample was not built");

        var result = NativeAotDetector.Detect(File.ReadAllBytes(Samples.NativeAotConsoleExe!));

        Assert.IsNotNull(result);
        Assert.IsGreaterThan(0, result.HeaderOffset);
        Assert.IsInRange((ushort)1, (ushort)100, result.MajorVersion);
        Assert.IsInRange(1, 1000, result.SectionCount);
        Assert.IsInRange((byte)8, (byte)64, result.EntrySize);
    }

    /// <summary>
    /// Verifies detect on a Native AOT executable returns the version of the runtime it was built with.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Detect_NativeAotExe_FindsRuntimeVersion()
    {
        TestSkip.When(Samples.NativeAotConsoleExe is null,
            "NativeAOT sample was not built");

        var result = NativeAotDetector.Detect(File.ReadAllBytes(Samples.NativeAotConsoleExe!));

        Assert.IsNotNull(result);
        Assert.AreEqual(ReadRestoredRuntimeVersion("NativeAotConsole"), result.RuntimeVersion);
    }

    /// <summary>
    /// Verifies detect on a managed assembly returns null.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Detect_ManagedDll_ReturnsNull()
    {
        var result = NativeAotDetector.Detect(File.ReadAllBytes(Samples.RichLibraryDll));

        Assert.IsNull(result);
    }

    /// <summary>
    /// Verifies detect on a native apphost executable returns null.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Detect_ApphostExe_ReturnsNull()
    {
        var result = NativeAotDetector.Detect(File.ReadAllBytes(Samples.HelloWorldExe));

        Assert.IsNull(result);
    }

    /// <summary>
    /// Verifies a signature match with implausible header fields is rejected.
    /// The field values replicate a real code-immediate collision observed in
    /// ILC-generated machine code.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Detect_FakeRtrSignatureFailsValidation_ReturnsNull()
    {
        var bytes = new byte[512];
        bytes[0] = (byte)'M';
        bytes[1] = (byte)'Z';
        WriteHeader(bytes, offset: 64, majorVersion: 35649, minorVersion: 18937,
            sectionCount: 18650, entrySize: 139, entryType: 233, firstSectionId: 15041807);

        Assert.IsNull(NativeAotDetector.Detect(bytes));
    }

    /// <summary>
    /// Verifies a well-formed synthetic header is accepted.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Detect_SyntheticValidHeader_ReturnsInfo()
    {
        var bytes = new byte[4096];
        bytes[0] = (byte)'M';
        bytes[1] = (byte)'Z';
        WriteHeader(bytes, offset: 128, majorVersion: 16, minorVersion: 0,
            sectionCount: 33, entrySize: 24, entryType: 1, firstSectionId: 201);

        var result = NativeAotDetector.Detect(bytes);

        Assert.IsNotNull(result);
        Assert.AreEqual(128, result.HeaderOffset);
        Assert.AreEqual(16, result.MajorVersion);
        Assert.AreEqual(33, result.SectionCount);
        Assert.AreEqual(24, result.EntrySize);
        Assert.IsNull(result.RuntimeVersion);
    }

    /// <summary>
    /// Verifies a header whose section entries would run past the end of the
    /// file is rejected.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Detect_TruncatedHeader_ReturnsNull()
    {
        var bytes = new byte[160];
        bytes[0] = (byte)'M';
        bytes[1] = (byte)'Z';

        // 33 entries of 24 bytes need 792 bytes past the header; only 16 exist.
        WriteHeader(bytes, offset: 128, majorVersion: 16, minorVersion: 0,
            sectionCount: 33, entrySize: 24, entryType: 1, firstSectionId: 201);

        Assert.IsNull(NativeAotDetector.Detect(bytes));
    }

    /// <summary>
    /// Verifies bytes without a PE, ELF, or Mach-O magic are rejected even when
    /// they contain a well-formed header.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Detect_NoExecutableMagic_ReturnsNull()
    {
        var bytes = new byte[4096];
        WriteHeader(bytes, offset: 128, majorVersion: 16, minorVersion: 0,
            sectionCount: 33, entrySize: 24, entryType: 1, firstSectionId: 201);

        Assert.IsNull(NativeAotDetector.Detect(bytes));
    }

    /// <summary>
    /// Verifies the scan skips an invalid candidate and accepts a later valid
    /// header, mirroring real binaries where a code immediate precedes the
    /// genuine header.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Detect_FalsePositiveBeforeRealHeader_FindsRealHeader()
    {
        var bytes = new byte[8192];
        bytes[0] = (byte)'M';
        bytes[1] = (byte)'Z';
        WriteHeader(bytes, offset: 256, majorVersion: 35649, minorVersion: 18937,
            sectionCount: 18650, entrySize: 139, entryType: 233, firstSectionId: 15041807);
        WriteHeader(bytes, offset: 2048, majorVersion: 16, minorVersion: 0,
            sectionCount: 33, entrySize: 24, entryType: 1, firstSectionId: 201);

        var result = NativeAotDetector.Detect(bytes);

        Assert.IsNotNull(result);
        Assert.AreEqual(2048, result.HeaderOffset);
    }

    /// <summary>
    /// Verifies that corrupting the real header's version field in a copy of the
    /// real Native AOT binary makes detection fail — validation, not just the
    /// signature, is load-bearing.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Detect_NativeAotExe_CorruptedHeader_ReturnsNull()
    {
        TestSkip.When(Samples.NativeAotConsoleExe is null,
            "NativeAOT sample was not built");

        var bytes = File.ReadAllBytes(Samples.NativeAotConsoleExe!);
        var info = NativeAotDetector.Detect(bytes);
        Assert.IsNotNull(info);

        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(info.HeaderOffset + 4), 35649);

        Assert.IsNull(NativeAotDetector.Detect(bytes));
    }

    /// <summary>
    /// Verifies the real Native AOT binary truncated just past its header start
    /// is rejected because the section entries no longer fit.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Detect_NativeAotExe_TruncatedAtHeader_ReturnsNull()
    {
        TestSkip.When(Samples.NativeAotConsoleExe is null,
            "NativeAOT sample was not built");

        var bytes = File.ReadAllBytes(Samples.NativeAotConsoleExe!);
        var info = NativeAotDetector.Detect(bytes);
        Assert.IsNotNull(info);

        Assert.IsNull(NativeAotDetector.Detect(bytes.AsSpan(0, info.HeaderOffset + 20)));
    }

    /// <summary>
    /// Verifies a self-contained single-file bundle is not classified as Native AOT
    /// even though the ReadyToRun assemblies inside it contain RTR signatures.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Detect_SelfContainedBundle_ReturnsNull()
    {
        TestSkip.When(Samples.SelfContainedConsoleExe is null,
            "Self-contained sample was not built");

        var result = NativeAotDetector.Detect(File.ReadAllBytes(Samples.SelfContainedConsoleExe!));

        Assert.IsNull(result);
    }

    /// <summary>
    /// Verifies the version comes from the runtime's version function, and not from the OpenSSL
    /// file name that is nearer to the stack overflow message, as in a library built with Ankus.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Detect_LibsslNearStackOverflowMessage_ReturnsRuntimeVersion()
    {
        var bytes = BuildImage(0x3E, 64, "554889E5C7070B000000488D05EF0300005DC3", "10.0.13-dev");
        "libssl.so.1.0.0\0"u8.CopyTo(bytes.AsSpan(0xF00));
        "Process is terminating due to StackOverflowException\0"u8.CopyTo(bytes.AsSpan(0xFA0));

        var info = NativeAotDetector.Detect(bytes);

        Assert.IsNotNull(info);
        Assert.AreEqual("10.0.13-dev", info.RuntimeVersion);
    }

    /// <summary>
    /// Verifies the function is found in the form each compiler gives it. The bytes are from the
    /// runtime libraries of .NET 8 to 11, with the addresses a linker fills in.
    /// </summary>
    /// <param name="machine">The machine field of the image header.</param>
    /// <param name="format">64 or 32 for ELF, 0 for PE, and 1 for Mach-O.</param>
    /// <param name="code">The code of the function, at 0x400. The string is at 0x800.</param>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow(0x3E, 64, "554889E5C7070B000000488D05EF0300005DC3", DisplayName = "linux-x64")]
    [DataRow(0xB7, 64, "E80300AA690180520000009000002091090100B9C0035FD6", DisplayName = "linux-arm64")]
    [DataRow(0xB7, 64, "E80300AA000000900000209169018052090100B9C0035FD6", DisplayName = "linux-arm64, .NET 8")]
    [DataRow(0xB7, 64, "E80300AA690180521F2003D5A01F0010090100B9C0035FD6", DisplayName = "linux-arm64, relaxed to adr")]
    [DataRow(0x28, 32, "80B56F4602490B2202607944084680BDF2030000", DisplayName = "linux-arm")]
    [DataRow(0x28, 32, "02490B220260794408467047F6030000", DisplayName = "linux-arm, .NET 9")]
    [DataRow(0x8664, 0, "C7010B000000488D05F3030000C3", DisplayName = "win-x64")]
    [DataRow(0xAA64, 0, "68018052080000B90800009000012091C0035FD6", DisplayName = "win-arm64")]
    [DataRow(0x14C, 0, "C7010B000000B800084000C3", DisplayName = "win-x86")]
    [DataRow(0x1000007, 1, "554889E5C7070B000000488D05EF0300005DC3", DisplayName = "osx-x64")]
    [DataRow(0x100000C, 1, "68018052080000B90000009000002091C0035FD6", DisplayName = "osx-arm64")]
    public void Detect_VersionFunction_ReturnsVersion(int machine, int format, string code)
    {
        var bytes = BuildImage(machine, format, code, "10.0.13-dev");

        var info = NativeAotDetector.Detect(bytes);

        Assert.IsNotNull(info);
        Assert.AreEqual("10.0.13-dev", info.RuntimeVersion);
    }

    /// <summary>
    /// Verifies nothing is returned unless the string has the stored length and is a whole version.
    /// </summary>
    /// <param name="text">The string the function returns, with a stored length of 11.</param>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("10.0.13", DisplayName = "shorter than the length")]
    [DataRow("10.0.13-devel", DisplayName = "longer than the length")]
    [DataRow("lib.so.1.0.0", DisplayName = "longer, and not a version")]
    [DataRow("libx-10.0.1", DisplayName = "a version after other text")]
    [DataRow("hello world", DisplayName = "not a version")]
    public void Detect_ReturnedTextIsNotAVersion_ReturnsNoVersion(string text)
    {
        var info = NativeAotDetector.Detect(
            BuildImage(0x3E, 64, "554889E5C7070B000000488D05EF0300005DC3", text));

        Assert.IsNotNull(info);
        Assert.IsNull(info.RuntimeVersion);
    }

    /// <summary>
    /// Verifies nothing is returned when the string is outside the file, or when the code is not
    /// the whole function.
    /// </summary>
    /// <param name="machine">The machine field of the image header.</param>
    /// <param name="format">64 or 32 for ELF, 0 for PE.</param>
    /// <param name="code">The code at 0x400.</param>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow(0x3E, 64, "C7070B000000488D05FFFFFF7FC3", DisplayName = "x64, address outside the file")]
    [DataRow(0x3E, 64, "C7070B000000488D05F303000090C3", DisplayName = "x64, more code before the return")]
    [DataRow(0xB7, 64, "690180520000009000002091C0035FD6", DisplayName = "arm64, length is not stored")]
    [DataRow(0xB7, 64, "69018052090100B90000009000002091E10301CBC0035FD6", DisplayName = "arm64, more code before the return")]
    [DataRow(0x28, 32, "FF490B220260794408467047", DisplayName = "arm, literal outside the string")]
    [DataRow(0x14C, 0, "C7010B000000B8FFFFFF7FC3", DisplayName = "x86, address outside the file")]
    public void Detect_IncompleteVersionFunction_ReturnsNoVersion(int machine, int format, string code)
    {
        var info = NativeAotDetector.Detect(BuildImage(machine, format, code, "10.0.13-dev"));

        Assert.IsNotNull(info);
        Assert.IsNull(info.RuntimeVersion);
    }

    /// <summary>
    /// Verifies nothing is returned when two functions of that form return different versions.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Detect_TwoDifferentVersions_ReturnsNoVersion()
    {
        var bytes = BuildImage(0x3E, 64, "C7070B000000488D05F3030000C3", "10.0.13-dev");
        Convert.FromHexString("C70705000000488D05F3030000C3").CopyTo(bytes, 0x500);
        "1.0.0\0"u8.CopyTo(bytes.AsSpan(0x900));

        var info = NativeAotDetector.Detect(bytes);

        Assert.IsNotNull(info);
        Assert.IsNull(info.RuntimeVersion);
    }

    /// <summary>Reads the version of the compiler and runtime that restore chose for a sample.</summary>
    private static string ReadRestoredRuntimeVersion(string sample)
    {
        var assets = Path.Join(TestHelpers.GetRepoRoot(), "samples", sample, "obj", "project.assets.json");
        using var document = JsonDocument.Parse(File.ReadAllText(assets));
        const string Compiler = "Microsoft.DotNet.ILCompiler/";
        return document.RootElement.GetProperty("libraries").EnumerateObject()
            .Single(library => library.Name.StartsWith(Compiler, StringComparison.OrdinalIgnoreCase))
            .Name[Compiler.Length..];
    }

    /// <summary>
    /// Builds an image with one executable segment, a ReadyToRun header, a function and a string.
    /// </summary>
    private static byte[] BuildImage(int machine, int format, string code, string text)
    {
        const int Size = 0x1000;
        const uint ImageBase = 0x400000;
        var bytes = new byte[Size];
        var span = bytes.AsSpan();
        void Write16(int offset, int value) =>
            BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(offset), (ushort)value);
        void Write32(int offset, uint value) => BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(offset), value);

        switch (format)
        {
            case 0:
                "MZ"u8.CopyTo(span);
                Write32(0x3C, 0x40);
                "PE\0\0"u8.CopyTo(span[0x40..]);
                Write16(0x44, machine);
                Write16(0x46, 1); // sections
                Write16(0x54, 112); // optional header size
                Write16(0x58, machine == 0x14C ? 0x10B : 0x20B);
                Write32(machine == 0x14C ? 0x74 : 0x70, ImageBase);
                Write32(0xC8 + 16, Size); // the section maps the whole file at the image base
                Write32(0xC8 + 36, 0x60000020); // code, execute and read
                break;
            case 1:
                Write32(0, 0xFEEDFACF);
                Write32(4, (uint)machine);
                Write32(16, 1); // commands
                Write32(20, 72);
                Write32(32, 0x19); // LC_SEGMENT_64
                Write32(36, 72);
                Write32(32 + 24, ImageBase);
                Write32(32 + 32, Size);
                Write32(32 + 48, Size);
                Write32(32 + 60, 5); // read and execute
                break;
            default:
                var is64Bit = format == 64;
                "\u007FELF"u8.CopyTo(span);
                bytes[4] = (byte)(is64Bit ? 2 : 1);
                bytes[5] = 1; // little-endian
                Write16(0x12, machine);
                Write32(is64Bit ? 0x20 : 0x1C, 64); // program headers
                Write16(is64Bit ? 0x36 : 0x2A, is64Bit ? 56 : 32);
                Write16(is64Bit ? 0x38 : 0x2C, 1);
                Write32(64, 1); // PT_LOAD
                Write32(is64Bit ? 64 + 4 : 64 + 24, 5); // read and execute
                Write32(is64Bit ? 64 + 16 : 64 + 8, ImageBase);
                Write32(is64Bit ? 64 + 32 : 64 + 16, Size);
                Write32(is64Bit ? 64 + 40 : 64 + 20, Size);
                break;
        }

        WriteHeader(bytes, offset: 0x200, majorVersion: 16, minorVersion: 0,
            sectionCount: 1, entrySize: 24, entryType: 1, firstSectionId: 201);
        Convert.FromHexString(code).CopyTo(bytes, 0x400);
        Encoding.ASCII.GetBytes(text).CopyTo(bytes, 0x800);
        return bytes;
    }

    /// <summary>
    /// Writes a ReadyToRun-shaped header into a buffer at the given offset.
    /// </summary>
    private static void WriteHeader(byte[] bytes, int offset, ushort majorVersion,
        ushort minorVersion, ushort sectionCount, byte entrySize, byte entryType,
        int firstSectionId)
    {
        var span = bytes.AsSpan(offset);
        "RTR\0"u8.CopyTo(span);
        BinaryPrimitives.WriteUInt16LittleEndian(span[4..], majorVersion);
        BinaryPrimitives.WriteUInt16LittleEndian(span[6..], minorVersion);
        BinaryPrimitives.WriteUInt32LittleEndian(span[8..], 0);
        BinaryPrimitives.WriteUInt16LittleEndian(span[12..], sectionCount);
        span[14] = entrySize;
        span[15] = entryType;
        BinaryPrimitives.WriteInt32LittleEndian(span[16..], firstSectionId);
    }
}
