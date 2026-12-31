using System.Buffers.Binary;

namespace Dotsider.Core.Analysis;

/// <summary>
/// Reads the relative relocations of an ELF image. A position-independent image stores the
/// addresses it needs at run time as relocations that the loader applies. A RELA entry carries
/// the address itself, and the linker may leave the location it applies to as zero, as lld does.
/// The other two forms, REL and the packed RELR, keep the address in the location, so those
/// locations already read correctly and need nothing from here.
/// </summary>
internal static class ElfRelativeRelocations
{
    private const int DynamicRela = 7;
    private const int DynamicRelaSize = 8;
    private const int DynamicRelaEntrySize = 9;

    /// <summary>
    /// Reads the addresses that RELA relative relocations store in one range of the image. The
    /// table is found through the dynamic segment, as the loader finds it, so stripped section
    /// headers do not matter.
    /// </summary>
    /// <param name="image">The raw image bytes.</param>
    /// <param name="space">The image's address map.</param>
    /// <param name="rangeAddress">The virtual address where the range starts.</param>
    /// <param name="rangeLength">The length of the range in bytes.</param>
    /// <returns>
    /// The stored addresses by the virtual address of their location, or null when the range has
    /// none or the relocation table is damaged.
    /// </returns>
    internal static Dictionary<ulong, ulong>? Read(
        ReadOnlySpan<byte> image, NativeAddressSpace space, ulong rangeAddress, int rangeLength)
    {
        if (RelativeType(space.ElfMachine) is not { } relativeType
            || !TryFindTable(image, space, out var table))
        {
            return null;
        }

        var is64Bit = space.PointerSize == 8;
        var entrySize = 3 * space.PointerSize;
        Dictionary<ulong, ulong>? addresses = null;
        for (; table.Length >= entrySize; table = table[entrySize..])
        {
            var (location, type, address) = is64Bit
                ? (BinaryPrimitives.ReadUInt64LittleEndian(table),
                    BinaryPrimitives.ReadUInt32LittleEndian(table[8..]),
                    BinaryPrimitives.ReadUInt64LittleEndian(table[16..]))
                : (BinaryPrimitives.ReadUInt32LittleEndian(table),
                    table[4],
                    BinaryPrimitives.ReadUInt32LittleEndian(table[8..]));
            if (type != relativeType
                || location < rangeAddress
                || location - rangeAddress >= (ulong)rangeLength)
            {
                continue;
            }

            // The loader applies entries in order, so a later one for the same location wins.
            (addresses ??= [])[location] = address;
        }

        return addresses;
    }

    /// <summary>Returns the machine's relative relocation type, or null for an unknown machine.</summary>
    private static uint? RelativeType(ushort machine) => machine switch
    {
        3 => 8,      // R_386_RELATIVE
        40 => 23,    // R_ARM_RELATIVE
        62 => 8,     // R_X86_64_RELATIVE
        183 => 1027, // R_AARCH64_RELATIVE
        243 => 3,    // R_RISCV_RELATIVE
        258 => 3,    // R_LARCH_RELATIVE
        _ => null,
    };

    /// <summary>
    /// Finds the RELA table from the dynamic segment. The table must have the standard entry size,
    /// hold whole entries, and lie inside one file-backed segment.
    /// </summary>
    private static bool TryFindTable(
        ReadOnlySpan<byte> image, NativeAddressSpace space, out ReadOnlySpan<byte> table)
    {
        table = default;
        if (space.ElfDynamicTable is not { } dynamic) return false;

        var pointerSize = space.PointerSize;
        ulong address = 0, size = 0, entrySize = 0;
        for (var entries = image.Slice(dynamic.Offset, dynamic.Length);
            entries.Length >= 2 * pointerSize;
            entries = entries[(2 * pointerSize)..])
        {
            var tag = ReadWord(entries, pointerSize);
            if (tag == 0) break; // DT_NULL

            var value = ReadWord(entries[pointerSize..], pointerSize);
            if (tag == DynamicRela) address = value;
            else if (tag == DynamicRelaSize) size = value;
            else if (tag == DynamicRelaEntrySize) entrySize = value;
        }

        var expectedEntrySize = (ulong)(3 * pointerSize);
        if (size == 0
            || entrySize != expectedEntrySize
            || size % expectedEntrySize != 0
            || !space.TryGetFileOffset(address, out var offset, out var available)
            || size > (ulong)available)
        {
            return false;
        }

        table = image.Slice(offset, (int)size);
        return true;
    }

    private static ulong ReadWord(ReadOnlySpan<byte> bytes, int pointerSize) =>
        pointerSize == 8
            ? BinaryPrimitives.ReadUInt64LittleEndian(bytes)
            : BinaryPrimitives.ReadUInt32LittleEndian(bytes);
}
