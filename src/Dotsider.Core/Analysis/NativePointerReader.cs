using System.Buffers.Binary;

namespace Dotsider.Core.Analysis;

/// <summary>
/// Reads pointers from one range of a native image as they are after loading at the image's own
/// base address. On ELF that means applying relative relocations, because the file may hold zero
/// where the pointer belongs. Mach-O chained pointers are returned still encoded.
/// </summary>
internal readonly ref struct NativePointerReader
{
    private readonly ReadOnlySpan<byte> _range;
    private readonly ulong _rangeAddress;
    private readonly int _pointerSize;
    private readonly Dictionary<ulong, ulong>? _relocated;

    /// <summary>Prepares to read pointers from a range of the image.</summary>
    /// <param name="image">The raw image bytes.</param>
    /// <param name="space">
    /// The image's address map, or null when it has none. Pointers are then 64-bit and read as stored.
    /// </param>
    /// <param name="rangeOffset">The file offset where the range starts.</param>
    /// <param name="rangeLength">The length of the range in bytes.</param>
    internal NativePointerReader(
        ReadOnlySpan<byte> image, NativeAddressSpace? space, int rangeOffset, int rangeLength)
    {
        _range = image.Slice(rangeOffset, rangeLength);
        _pointerSize = space?.PointerSize ?? 8;
        if (space is not null
            && space.TryGetVirtualAddress(rangeOffset, out _rangeAddress, out var available))
        {
            _relocated = ElfRelativeRelocations.Read(
                image, space, _rangeAddress, Math.Min(rangeLength, available));
        }
    }

    /// <summary>Reads the pointer at an offset inside the range.</summary>
    /// <param name="offset">The offset of the pointer from the start of the range.</param>
    /// <returns>The relocated pointer, or the stored value when no relocation applies to it.</returns>
    internal ulong Read(int offset)
    {
        var stored = _pointerSize == 8
            ? BinaryPrimitives.ReadUInt64LittleEndian(_range[offset..])
            : BinaryPrimitives.ReadUInt32LittleEndian(_range[offset..]);
        return _relocated is not null
            && _relocated.TryGetValue(_rangeAddress + (ulong)offset, out var relocated)
                ? relocated
                : stored;
    }
}
