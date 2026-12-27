using Dotsider.Core.Analysis;
using System.Buffers.Binary;

namespace Dotsider.Tests;

/// <summary>
/// Tests for <see cref="ElfSymtabReader"/> — the <c>.symtab</c> pass — verifying that named
/// functions and data surface with their exact <c>st_size</c> while undefined, unnamed, and
/// reserved-section entries are skipped.
/// </summary>
[TestClass]
public class ElfSymtabReaderTests
{
    private static byte[] Sym(uint nameOffset, byte type, ushort shndx, ulong value, ulong size)
    {
        var b = new byte[24];
        BinaryPrimitives.WriteUInt32LittleEndian(b, nameOffset);
        b[4] = type; // bind LOCAL << 4 | type
        BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(6), shndx);
        BinaryPrimitives.WriteUInt64LittleEndian(b.AsSpan(8), value);
        BinaryPrimitives.WriteUInt64LittleEndian(b.AsSpan(16), size);
        return b;
    }

    private static byte[] Concat(params byte[][] parts)
    {
        var all = new List<byte>();
        foreach (var p in parts) all.AddRange(p);
        return [.. all];
    }

    /// <summary>
    /// Verifies <c>STT_OBJECT</c> and <c>STT_FUNC</c> entries keep their exact sizes and map to
    /// their sections, while undefined, unnamed, and absolute entries are skipped.
    /// </summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void ReadSymbols_KeepsNamedFunctionsAndObjectsWithExactSizes()
    {
        var strtab = "\0_ZTV6Widget\0main\0"u8.ToArray();
        var symtab = Concat(
            Sym(0, 0, 0, 0, 0),                     // null entry
            Sym(1, 1, 2, 0x2010, 0x18),             // STT_OBJECT in .data -> kept
            Sym(13, 2, 1, 0x1000, 0x40),            // STT_FUNC in .text -> kept
            Sym(1, 1, 0, 0x3000, 8),                // undefined -> skipped
            Sym(0, 1, 2, 0x2040, 8),                // unnamed -> skipped
            Sym(1, 1, 0xFFF1, 0x2050, 8));          // SHN_ABS -> skipped

        var image = SyntheticImageBuilders.BuildElf(
            (".text", 0x1000, new byte[0x100], 1u, 0u),
            (".data", 0x2000, new byte[0x100], 1u, 0u),
            (".symtab", 0, symtab, 2u, 4u),
            (".strtab", 0, strtab, 3u, 0u));

        var symbols = ElfSymtabReader.ReadSymbols(image, ElfImageReader.ReadSections(image));

        Assert.HasCount(2, symbols);
        var s = symbols[0];
        Assert.AreEqual("_ZTV6Widget", s.Name);
        Assert.AreEqual(0x2010UL, s.VirtualAddress);
        Assert.AreEqual(0x18, s.Size); // exact st_size, not nearest-next
        Assert.AreEqual(".data", s.Section);
        Assert.IsTrue(s.IsData);
        Assert.IsNotNull(s.FileOffset);

        var function = symbols[1];
        Assert.AreEqual("main", function.Name);
        Assert.AreEqual(0x40, function.Size);
        Assert.AreEqual(".text", function.Section);
        Assert.IsFalse(function.IsData);
    }

    /// <summary>Verifies malformed tables yield nothing rather than throwing.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void ReadSymbols_Malformed_ReturnsEmpty()
    {
        // No symbol table at all.
        var plain = SyntheticImageBuilders.BuildElf((".text", 0x1000, new byte[8]));
        Assert.IsEmpty(ElfSymtabReader.ReadSymbols(plain, ElfImageReader.ReadSections(plain)));

        // Link points past the section table.
        var symtab = Concat(Sym(0, 0, 0, 0, 0), Sym(1, 1, 1, 0x1000, 8));
        var badLink = SyntheticImageBuilders.BuildElf(
            (".text", 0x1000, new byte[8], 1u, 0u),
            (".symtab", 0, symtab, 2u, 99u));
        Assert.IsEmpty(ElfSymtabReader.ReadSymbols(badLink, ElfImageReader.ReadSections(badLink)));
    }
}
