using Dotsider.Core.Analysis;
using Dotsider.Core.Analysis.Models;
using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace Dotsider.Tests;

/// <summary>
/// Tests that pointers an ELF linker stores only in relative relocations are read correctly, both
/// from the same program linked with each linker and from small hand-built images.
/// </summary>
[TestClass]
public sealed class ElfRelocationTests
{
    private const ulong BaseAddress = 0x400000;
    private const int HeaderOffset = 0x40;
    private const int RowOffset = HeaderOffset + 16;
    private const ulong Start = 0x400050;
    private const ulong End = 0x400070;

    private static SampleAssemblyFixture Samples => SampleAssemblyHost.Instance;

    /// <summary>
    /// Verifies a program linked with lld gives the same types and frozen strings as with the
    /// default linker. lld leaves the section addresses in the file as zero.
    /// </summary>
    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public void LldImage_HasSameTypesAndStringsAsDefaultLinker()
    {
        var path = RequireLldImage(Samples.NativeAotConsoleLld);
        var image = File.ReadAllBytes(path);
        var info = NativeAotDetector.Detect(image);
        Assert.IsNotNull(info);
        Assert.AreEqual(
            0UL,
            BinaryPrimitives.ReadUInt64LittleEndian(image.AsSpan(info.HeaderOffset + 16 + 8)),
            "lld stored the address in the file, so this image no longer tests relocations.");

        AssertSameContent(path);
    }

    /// <summary>
    /// Verifies a program whose relative relocations are packed (RELR) gives the same types and
    /// frozen strings as with the default linker.
    /// </summary>
    [TestMethod]
    [Timeout(60_000, CooperativeCancellation = true)]
    public void LldPackedImage_HasSameTypesAndStringsAsDefaultLinker()
    {
        var path = RequireLldImage(Samples.NativeAotConsoleLldPacked);
        Assert.IsTrue(
            ElfImageReader.TryGetSection(File.ReadAllBytes(path), ".relr.dyn", out _),
            "The image has no packed relocations, so it does not test them.");

        AssertSameContent(path);
    }

    /// <summary>
    /// Verifies section addresses are read from RELA entries for every machine .NET targets, that a
    /// later entry for the same location wins, and that entries of other types are ignored.
    /// </summary>
    /// <param name="machine">The ELF machine number.</param>
    /// <param name="type">The machine's relative relocation type.</param>
    /// <param name="is64Bit">Whether the image is 64-bit.</param>
    [TestMethod]
    [DataRow(62, 8u, true, DisplayName = "x64")]
    [DataRow(183, 1027u, true, DisplayName = "Arm64")]
    [DataRow(243, 3u, true, DisplayName = "RISC-V 64")]
    [DataRow(258, 3u, true, DisplayName = "LoongArch64")]
    [DataRow(40, 23u, false, DisplayName = "Arm32")]
    [DataRow(3, 8u, false, DisplayName = "x86")]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void ReadSections_RelaImage_ReadsRelocatedAddresses(int machine, uint type, bool is64Bit)
    {
        var start = BaseAddress + RowOffset + 8;
        var end = start + (is64Bit ? 8UL : 4UL);
        var (image, _, _, _) = SyntheticImageBuilders.AddRelocations(
            BuildHeader(is64Bit, 0, 0), (ushort)machine, BaseAddress,
            (start, type, 0x1234), (start, type, Start), (end, type, End), (end, type + 1, 0x5678));

        var section = ReadSection(image, is64Bit);
        Assert.AreEqual(Start, section.VirtualAddress);
        Assert.AreEqual((long)(End - Start), section.Size);
        Assert.AreEqual((int)(Start - BaseAddress), section.FileOffset);
    }

    /// <summary>
    /// Verifies addresses already in the file are kept when no RELA entry applies to them. REL and
    /// packed RELR relocations store the address there, so a damaged RELR table cannot affect it.
    /// </summary>
    /// <param name="is64Bit">Whether the image is 64-bit.</param>
    [TestMethod]
    [DataRow(true, DisplayName = "64-bit")]
    [DataRow(false, DisplayName = "32-bit")]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void ReadSections_AddressInFile_IsKept(bool is64Bit)
    {
        var word = is64Bit ? 8 : 4;
        var (image, _, dynamic, _) = SyntheticImageBuilders.AddRelocations(
            BuildHeader(is64Bit, Start, End), is64Bit ? (ushort)62 : (ushort)40, BaseAddress);
        var packed = Patch(image, is64Bit, dynamic, 36); // DT_RELR
        packed = Patch(packed, is64Bit, dynamic + word, ulong.MaxValue);
        packed = Patch(packed, is64Bit, dynamic + 2 * word, 35); // DT_RELRSZ
        packed = Patch(packed, is64Bit, dynamic + 3 * word, ulong.MaxValue);

        foreach (var candidate in new[] { image, packed })
        {
            var section = ReadSection(candidate, is64Bit);
            Assert.AreEqual(Start, section.VirtualAddress);
            Assert.AreEqual((long)(End - Start), section.Size);
        }
    }

    /// <summary>
    /// Verifies a damaged relocation table is ignored as a whole: the sections keep the values in
    /// the file, and nothing is read outside the image.
    /// </summary>
    /// <param name="is64Bit">Whether the image is 64-bit.</param>
    [TestMethod]
    [DataRow(true, DisplayName = "64-bit")]
    [DataRow(false, DisplayName = "32-bit")]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void ReadSections_DamagedRelocationTable_IsIgnored(bool is64Bit)
    {
        var word = is64Bit ? 8 : 4;
        var location = BaseAddress + RowOffset + 8;
        var type = is64Bit ? 8u : 23u;
        var (image, programHeaders, dynamic, table) = SyntheticImageBuilders.AddRelocations(
            BuildHeader(is64Bit, 0, 0), is64Bit ? (ushort)62 : (ushort)40, BaseAddress,
            (location, type, Start));
        Assert.AreEqual(Start, ReadSection(image, is64Bit).VirtualAddress);

        var tableAddress = dynamic + word;
        var tableSize = dynamic + 3 * word;
        var entrySize = dynamic + 5 * word;
        var dynamicHeader = programHeaders + (is64Bit ? 56 : 32);
        (string Damage, byte[] Image)[] cases =
        [
            ("address before the image", Patch(image, is64Bit, tableAddress, BaseAddress - 1)),
            ("address after the image", Patch(image, is64Bit, tableAddress, BaseAddress + (ulong)image.Length)),
            ("largest address", Patch(image, is64Bit, tableAddress, ulong.MaxValue)),
            ("table past the end", Patch(image, is64Bit, tableSize, (ulong)(6 * word))),
            ("partial entry", Patch(image, is64Bit, tableSize, (ulong)(3 * word - 1))),
            ("largest size", Patch(image, is64Bit, tableSize, ulong.MaxValue)),
            ("empty table", Patch(image, is64Bit, tableSize, 0)),
            ("zero entry size", Patch(image, is64Bit, entrySize, 0)),
            ("wrong entry size", Patch(image, is64Bit, entrySize, (ulong)(2 * word))),
            ("truncated table", image[..(table + word)]),
            ("dynamic table outside the file", Patch(image, is64Bit, dynamicHeader + word, ulong.MaxValue)),
            ("largest dynamic table size", Patch(image, is64Bit, dynamicHeader + 4 * word, ulong.MaxValue)),
            ("empty dynamic table", Patch(image, is64Bit, dynamicHeader + 4 * word, 0)),
            ("partial dynamic entry", Patch(image, is64Bit, dynamicHeader + 4 * word, (ulong)(2 * word - 1))),
            ("location outside the image", Patch(image, is64Bit, table, ulong.MaxValue)),
        ];
        foreach (var (damage, damaged) in cases)
        {
            // The truncated file must still have a valid load segment.
            var candidate = damaged.Length == image.Length
                ? damaged
                : Patch(damaged, is64Bit, programHeaders + 4 * word, (ulong)damaged.Length);
            Assert.AreEqual(0UL, ReadSection(candidate, is64Bit).VirtualAddress, damage);
        }

        // Without a DT_NULL the entries that fit are still used.
        var unterminated = Patch(image, is64Bit, dynamicHeader + 4 * word, (ulong)(6 * word));
        Assert.AreEqual(Start, ReadSection(unterminated, is64Bit).VirtualAddress);
    }

    private static void AssertSameContent(string lldPath)
    {
        using var expected = new AssemblyAnalyzer(Samples.NativeAotConsoleExe!);
        using var actual = new AssemblyAnalyzer(lldPath);

        Assert.IsNotEmpty(expected.RecoveredTypes);
        Assert.IsNotEmpty(expected.FrozenStrings);
        Assert.AreSequenceEqual(
            [.. expected.RecoveredTypes.Select(DescribeType)],
            actual.RecoveredTypes.Select(DescribeType));
        Assert.AreSequenceEqual(
            [.. expected.FrozenStrings.Select(entry => entry.Value)],
            actual.FrozenStrings.Select(entry => entry.Value));
    }

    private static string DescribeType(RecoveredType type) =>
        $"{type.AssemblyName}!{type.FullName}: {string.Join(", ", type.MethodNames)}";

    /// <summary>Builds an ELF image that holds a ReadyToRun header with one section.</summary>
    private static byte[] BuildHeader(bool is64Bit, ulong start, ulong end)
    {
        var word = is64Bit ? 8 : 4;
        var image = new byte[0x100];
        "\u007FELF"u8.CopyTo(image);
        image[4] = (byte)(is64Bit ? 2 : 1);
        image[5] = 1; // little-endian
        BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(RowOffset), 201);
        image = Patch(image, is64Bit, RowOffset + 8, start);
        return Patch(image, is64Bit, RowOffset + 8 + word, end);
    }

    private static byte[] Patch(byte[] source, bool is64Bit, int offset, ulong value)
    {
        var patched = source.ToArray();
        if (is64Bit) BinaryPrimitives.WriteUInt64LittleEndian(patched.AsSpan(offset), value);
        else BinaryPrimitives.WriteUInt32LittleEndian(patched.AsSpan(offset), (uint)value);
        return patched;
    }

    private static RtrSection ReadSection(byte[] image, bool is64Bit)
    {
        var space = NativeAddressSpace.Create(image);
        Assert.IsNotNull(space);
        var info = new NativeAotInfo(HeaderOffset, 16, 0, 0, 1, (byte)(is64Bit ? 24 : 16), null);
        return Assert.ContainsSingle(ReadyToRunReader.ReadSections(image, info, space));
    }

    /// <summary>
    /// Returns the image, skipping the test when a development machine has no lld. CI always has it,
    /// so there a missing image is a failure.
    /// </summary>
    private static string RequireLldImage((string? Path, string? Error)? image)
    {
        TestSkip.Unless(RuntimeInformation.IsOSPlatform(OSPlatform.Linux), "lld is used for Linux only");
        var error = image?.Error ?? "The sample was not published with lld";
        if (image?.Path is { } path) return path;
        if (Environment.GetEnvironmentVariable("CI") == "true") Assert.Fail(error);
        Assert.Inconclusive(error);
        return "";
    }
}
