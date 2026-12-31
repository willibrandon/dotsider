using System.Buffers.Binary;

namespace Dotsider.Tests;

/// <summary>
/// Builds minimal synthetic binary images in memory so the native-symbol readers can be
/// exercised on every platform, not only the CI leg whose real format matches. Each builder
/// produces the smallest well-formed structure that drives the code path under test.
/// </summary>
internal static class SyntheticImageBuilders
{
    private static readonly byte[] MsfMagic =
        [.. "Microsoft C/C++ MSF 7.00\r\n"u8, 0x1A, .. "DS"u8, 0, 0, 0];

    /// <summary>
    /// Builds a minimal 64-bit PE image (one section) with an optional exception directory, so the
    /// <c>.pdata</c> reader can be exercised for x64 and ARM64 on any platform. The section holds
    /// <paramref name="sectionData"/> at RVA 0x1000 mapped to a matching file offset; the exception
    /// directory points at <paramref name="exceptionRva"/> for <paramref name="exceptionSize"/> bytes.
    /// </summary>
    /// <param name="machine">The COFF machine (0x8664 for x64, 0xAA64 for ARM64).</param>
    /// <param name="sectionData">The bytes of the single section, placed at RVA 0x1000.</param>
    /// <param name="exceptionRva">The exception directory RVA (within the section), or 0 for none.</param>
    /// <param name="exceptionSize">The exception directory size in bytes.</param>
    /// <param name="imageBase">The image base.</param>
    public static byte[] BuildPe(
        ushort machine, byte[] sectionData, uint exceptionRva, uint exceptionSize, ulong imageBase = 0x140000000)
    {
        const int sectionRva = 0x1000;
        const int sectionFileOffset = 0x400;
        var peHeaderOffset = 0x80;

        var image = new byte[sectionFileOffset + Math.Max(0x200, sectionData.Length + 0x200)];
        image[0] = (byte)'M';
        image[1] = (byte)'Z';
        BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(0x3C), peHeaderOffset);

        var p = peHeaderOffset;
        BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(p), 0x0000_4550); // "PE\0\0"
        BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(p + 4), machine);
        BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(p + 6), 1); // NumberOfSections
        const int optionalSize = 240; // PE32+ optional header with 16 data directories
        BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(p + 20), optionalSize);

        var optional = p + 24;
        BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(optional), 0x20B); // PE32+
        BinaryPrimitives.WriteUInt64LittleEndian(image.AsSpan(optional + 24), imageBase);
        BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(optional + 108), 16); // NumberOfRvaAndSizes
        // Data directory index 3 = Exception.
        var directories = optional + 112;
        BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(directories + 3 * 8), exceptionRva);
        BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(directories + 3 * 8 + 4), exceptionSize);

        // One section covering the data, with VA 0x1000 mapped to file offset 0x400.
        var sectionTable = optional + optionalSize;
        System.Text.Encoding.ASCII.GetBytes(".text").CopyTo(image.AsSpan(sectionTable));
        BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(sectionTable + 8), (uint)Math.Max(sectionData.Length, 0x200)); // VirtualSize
        BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(sectionTable + 12), sectionRva);
        BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(sectionTable + 16), (uint)Math.Max(sectionData.Length, 0x200)); // SizeOfRawData
        BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(sectionTable + 20), sectionFileOffset);
        BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(sectionTable + 36), 0x6000_0020); // code | execute | read

        sectionData.CopyTo(image.AsSpan(sectionFileOffset));
        return image;
    }

    /// <summary>
    /// Adds program headers and a RELA table to an ELF image, so that the whole file loads at one
    /// address and the dynamic segment leads to the relocations. Follows the image's own class.
    /// </summary>
    /// <param name="elf">An ELF image without program headers.</param>
    /// <param name="machine">The ELF machine number.</param>
    /// <param name="baseAddress">The virtual address of file offset 0.</param>
    /// <param name="relocations">The location, type, and addend of each entry.</param>
    /// <returns>
    /// The image, and the file offsets of its program headers, dynamic table, and RELA table.
    /// </returns>
    public static (byte[] Image, int ProgramHeaders, int Dynamic, int Table) AddRelocations(
        byte[] elf, ushort machine, ulong baseAddress,
        params (ulong Location, uint Type, ulong Addend)[] relocations)
    {
        var is64Bit = elf[4] == 2;
        var word = is64Bit ? 8 : 4;
        var headerSize = is64Bit ? 56 : 32;
        var programHeaders = (elf.Length + 15) & ~15;
        var dynamic = programHeaders + 2 * headerSize;
        var table = dynamic + 8 * word;
        var image = new byte[table + relocations.Length * 3 * word];
        elf.CopyTo(image, 0);

        void Word(int offset, ulong value)
        {
            if (is64Bit) BinaryPrimitives.WriteUInt64LittleEndian(image.AsSpan(offset), value);
            else BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(offset), (uint)value);
        }

        BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(0x12), machine);
        Word(is64Bit ? 0x20 : 0x1C, (ulong)programHeaders);
        BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(is64Bit ? 0x36 : 0x2A), (ushort)headerSize);
        BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(is64Bit ? 0x38 : 0x2C), 2);

        void Segment(int header, uint type, int offset, int size)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(header), type);
            Word(header + word, (ulong)offset);
            Word(header + 2 * word, baseAddress + (ulong)offset);
            Word(header + 4 * word, (ulong)size);
            Word(header + 5 * word, (ulong)size);
        }

        Segment(programHeaders, 1, 0, image.Length); // PT_LOAD
        Segment(programHeaders + headerSize, 2, dynamic, 8 * word); // PT_DYNAMIC

        (ulong Tag, ulong Value)[] entries =
        [
            (7, baseAddress + (ulong)table), // DT_RELA
            (8, (ulong)(relocations.Length * 3 * word)), // DT_RELASZ
            (9, (ulong)(3 * word)), // DT_RELAENT
            (0, 0), // DT_NULL
        ];
        for (var i = 0; i < entries.Length; i++)
        {
            Word(dynamic + i * 2 * word, entries[i].Tag);
            Word(dynamic + i * 2 * word + word, entries[i].Value);
        }

        for (var i = 0; i < relocations.Length; i++)
        {
            var entry = table + i * 3 * word;
            Word(entry, relocations[i].Location);
            Word(entry + word, relocations[i].Type);
            Word(entry + 2 * word, relocations[i].Addend);
        }

        return (image, programHeaders, dynamic, table);
    }

    /// <summary>Packs an x64 RUNTIME_FUNCTION (begin, end, unwind-info RVAs).</summary>
    public static byte[] Amd64RuntimeFunction(uint beginRva, uint endRva, uint unwindInfoRva)
    {
        var b = new byte[12];
        BinaryPrimitives.WriteUInt32LittleEndian(b, beginRva);
        BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(4), endRva);
        BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(8), unwindInfoRva);
        return b;
    }

    private static byte[] BuildMsfDirectory(List<byte[]?> allStreams, List<int[]> streamBlockLists)
    {
        // Directory bytes: numStreams, sizes, then per-stream block lists.
        var dir = new List<byte>();
        void PutI32(List<byte> b, int v) { Span<byte> t = stackalloc byte[4]; BinaryPrimitives.WriteInt32LittleEndian(t, v); b.AddRange(t); }
        PutI32(dir, allStreams.Count);
        for (var i = 0; i < allStreams.Count; i++)
            PutI32(dir, allStreams[i] is null ? unchecked((int)0xFFFFFFFF) : allStreams[i]!.Length);
        for (var i = 0; i < allStreams.Count; i++)
            foreach (var block in streamBlockLists[i]) PutI32(dir, block);

        return [.. dir];
    }

    private static void WriteMsfStreams(byte[] image, List<byte[]?> allStreams,
        List<int[]> streamBlockLists, int blockSize)
    {
        // Stream data.
        for (var i = 0; i < allStreams.Count; i++)
        {
            var s = allStreams[i];
            if (s is null) continue;
            for (var j = 0; j < streamBlockLists[i].Length; j++)
            {
                var off = j * blockSize;
                var n = Math.Min(blockSize, s.Length - off);
                s.AsSpan(off, n).CopyTo(image.AsSpan(streamBlockLists[i][j] * blockSize));
            }
        }
    }

    /// <summary>
    /// Builds a minimal MSF 7.0 container with a multi-block stream directory and the given
    /// stream contents. Stream 0 is empty; the supplied streams follow as streams 1..n. A nil
    /// stream is represented by a null entry in <paramref name="streams"/>.
    /// </summary>
    /// <param name="blockSize">The MSF block size (must be a valid MSF block size).</param>
    /// <param name="streams">The content of streams 1..n; a null entry produces a nil stream.</param>
    /// <returns>The complete MSF file bytes.</returns>
    public static byte[] BuildMsf(int blockSize, params byte[]?[] streams)
    {
        var allStreams = new List<byte[]?> { Array.Empty<byte>() }; // stream 0 is always present and empty
        allStreams.AddRange(streams);

        int BlockCount(int size) => (size + blockSize - 1) / blockSize;

        // Lay out data blocks for each stream starting after a reserved header region:
        // block 0 = superblock, block 1 = FPM, blocks 2.. = stream data, then directory, then map.
        var nextBlock = 2;
        var streamBlockLists = new List<int[]>();
        foreach (var s in allStreams)
        {
            if (s is null) { streamBlockLists.Add([]); continue; }
            var count = BlockCount(s.Length);
            var list = new int[count];
            for (var i = 0; i < count; i++) list[i] = nextBlock++;
            streamBlockLists.Add(list);
        }

        var directoryBytes = BuildMsfDirectory(allStreams, streamBlockLists);
        var directoryBlockCount = BlockCount(directoryBytes.Length);
        var directoryFirstBlock = nextBlock;
        nextBlock += directoryBlockCount;
        var blockMapBlock = nextBlock++;

        var totalBlocks = nextBlock;
        var image = new byte[totalBlocks * blockSize];

        // Superblock.
        MsfMagic.CopyTo(image, 0);
        BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(32), blockSize);
        BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(36), 1); // free block map
        BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(40), totalBlocks);
        BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(44), directoryBytes.Length);
        BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(52), blockMapBlock);

        WriteMsfStreams(image, allStreams, streamBlockLists, blockSize);

        // Directory blocks.
        for (var i = 0; i < directoryBlockCount; i++)
        {
            var off = i * blockSize;
            var n = Math.Min(blockSize, directoryBytes.Length - off);
            directoryBytes.AsSpan(off, n).CopyTo(image.AsSpan((directoryFirstBlock + i) * blockSize));
        }

        // Block map: the list of directory block indices.
        for (var i = 0; i < directoryBlockCount; i++)
            BinaryPrimitives.WriteInt32LittleEndian(image.AsSpan(blockMapBlock * blockSize + i * 4), directoryFirstBlock + i);

        return image;
    }

    /// <summary>
    /// Builds a minimal 64-bit little-endian ELF image whose section header table carries the
    /// given named sections (plus the standard null section and a trailing <c>.shstrtab</c>),
    /// so section-driven readers — DWARF, symtab, build-id — run on every platform. Every
    /// section is <c>SHT_PROGBITS</c>; use the typed overload for symbol tables.
    /// </summary>
    /// <param name="sections">Each section's name, virtual address, and content bytes.</param>
    public static byte[] BuildElf(params (string Name, ulong Address, byte[] Content)[] sections) =>
        BuildElf([.. sections.Select(s => (s.Name, s.Address, s.Content, 1u, 0u))]);

    /// <summary>
    /// Builds a minimal 64-bit little-endian ELF image with explicit section types and links,
    /// so <c>.symtab</c> (type 2, link = its string table's index) can be modeled. Section
    /// indices follow build order: the null section is 0, the given sections are 1..n.
    /// </summary>
    /// <param name="sections">Each section's name, virtual address, content, <c>sh_type</c>, and <c>sh_link</c>.</param>
    public static byte[] BuildElf(params (string Name, ulong Address, byte[] Content, uint Type, uint Link)[] sections) =>
        BuildElf([.. sections.Select(s => (s.Name, s.Address, s.Content, s.Type, s.Link, 0UL))]);

    /// <summary>
    /// Builds a minimal 64-bit little-endian ELF image with explicit section types, links, and
    /// flags — <c>SHF_COMPRESSED</c> (0x800) marks content carrying an <c>Elf64_Chdr</c>.
    /// </summary>
    /// <param name="sections">Each section's name, address, content, <c>sh_type</c>, <c>sh_link</c>, and <c>sh_flags</c>.</param>
    public static byte[] BuildElf(
        params (string Name, ulong Address, byte[] Content, uint Type, uint Link, ulong Flags)[] sections) =>
        BuildElf([.. sections.Select(s =>
            (s.Name, s.Address, s.Content, s.Type, s.Link, 0u, s.Flags))]);

    /// <summary>
    /// Builds a minimal 64-bit little-endian ELF image with explicit section types, links,
    /// information values, and flags.
    /// </summary>
    /// <param name="sections">
    /// Each section's name, address, content, <c>sh_type</c>, <c>sh_link</c>,
    /// <c>sh_info</c>, and <c>sh_flags</c>.
    /// </param>
    public static byte[] BuildElf(
        params (string Name, ulong Address, byte[] Content, uint Type, uint Link, uint Info, ulong Flags)[] sections)
    {
        const int headerSize = 64;
        const int sectionHeaderSize = 64;

        // Section-name string table: NUL, then each name, then ".shstrtab".
        var names = new List<byte> { 0 };
        var nameOffsets = new uint[sections.Length + 1];
        for (var i = 0; i < sections.Length; i++)
        {
            nameOffsets[i] = (uint)names.Count;
            names.AddRange(System.Text.Encoding.UTF8.GetBytes(sections[i].Name));
            names.Add(0);
        }

        nameOffsets[^1] = (uint)names.Count;
        names.AddRange(".shstrtab"u8.ToArray());
        names.Add(0);
        var shStrTab = names.ToArray();

        // Layout: header | section contents | .shstrtab | section header table.
        var contentOffsets = new int[sections.Length];
        var offset = headerSize;
        for (var i = 0; i < sections.Length; i++)
        {
            contentOffsets[i] = offset;
            offset += sections[i].Content.Length;
        }

        var shStrTabOffset = offset;
        offset += shStrTab.Length;
        var tableOffset = offset;
        var sectionCount = sections.Length + 2; // null section + user sections + .shstrtab
        var image = new byte[tableOffset + sectionCount * sectionHeaderSize];

        image[0] = 0x7F;
        image[1] = (byte)'E';
        image[2] = (byte)'L';
        image[3] = (byte)'F';
        image[4] = 2; // ELFCLASS64
        image[5] = 1; // little-endian
        image[6] = 1; // EV_CURRENT
        BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(16), 2); // ET_EXEC
        BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(18), 0x3E); // EM_X86_64
        BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(20), 1);
        BinaryPrimitives.WriteUInt64LittleEndian(image.AsSpan(40), (ulong)tableOffset); // e_shoff
        BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(52), headerSize); // e_ehsize
        BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(58), sectionHeaderSize); // e_shentsize
        BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(60), (ushort)sectionCount);
        BinaryPrimitives.WriteUInt16LittleEndian(image.AsSpan(62), (ushort)(sectionCount - 1)); // e_shstrndx

        void WriteHeader(
            int index,
            uint nameOffset,
            uint type,
            ulong address,
            long fileOffset,
            long size,
            uint link,
            uint info,
            ulong flags)
        {
            var h = tableOffset + index * sectionHeaderSize;
            BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(h), nameOffset);
            BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(h + 4), type);
            BinaryPrimitives.WriteUInt64LittleEndian(image.AsSpan(h + 8), flags);
            BinaryPrimitives.WriteUInt64LittleEndian(image.AsSpan(h + 16), address);
            BinaryPrimitives.WriteUInt64LittleEndian(image.AsSpan(h + 24), (ulong)fileOffset);
            BinaryPrimitives.WriteUInt64LittleEndian(image.AsSpan(h + 32), (ulong)size);
            BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(h + 40), link);
            BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(h + 44), info);
        }

        for (var i = 0; i < sections.Length; i++)
        {
            sections[i].Content.CopyTo(image.AsSpan(contentOffsets[i]));
            WriteHeader(i + 1, nameOffsets[i], sections[i].Type, sections[i].Address,
                contentOffsets[i], sections[i].Content.Length, sections[i].Link,
                sections[i].Info, sections[i].Flags);
        }

        shStrTab.CopyTo(image.AsSpan(shStrTabOffset));
        WriteHeader(
            sectionCount - 1,
            nameOffsets[^1],
            3 /* SHT_STRTAB */,
            0,
            shStrTabOffset,
            shStrTab.Length,
            0,
            0,
            0);
        return image;
    }

    /// <summary>
    /// Wraps section content the way GNU toolchains compress debug sections: an
    /// <c>Elf64_Chdr</c> (zlib type) followed by the zlib-deflated payload. Pair with
    /// <c>SHF_COMPRESSED</c> (0x800) section flags.
    /// </summary>
    /// <param name="content">The uncompressed section content.</param>
    public static byte[] CompressDebugSection(byte[] content)
    {
        using var buffer = new MemoryStream();
        using (var zlib = new System.IO.Compression.ZLibStream(
            buffer, System.IO.Compression.CompressionLevel.Fastest, leaveOpen: true))
        {
            zlib.Write(content);
        }

        var section = new byte[24 + buffer.Length];
        BinaryPrimitives.WriteUInt32LittleEndian(section, 1); // ELFCOMPRESS_ZLIB
        BinaryPrimitives.WriteUInt64LittleEndian(section.AsSpan(8), (ulong)content.Length);
        BinaryPrimitives.WriteUInt64LittleEndian(section.AsSpan(16), 1); // ch_addralign
        buffer.ToArray().CopyTo(section.AsSpan(24));
        return section;
    }

    /// <summary>
    /// Builds a GNU build-id note (owner <c>GNU</c>, type 3) for a <c>.note.gnu.build-id</c>
    /// section, optionally preceded by an unrelated note the reader must walk past.
    /// </summary>
    /// <param name="id">The build id payload.</param>
    /// <param name="precedeWithForeignNote">Whether to prepend a non-GNU note entry.</param>
    public static byte[] GnuBuildIdNote(byte[] id, bool precedeWithForeignNote = false)
    {
        var note = new List<byte>();
        void U32(uint v) { Span<byte> t = stackalloc byte[4]; BinaryPrimitives.WriteUInt32LittleEndian(t, v); note.AddRange(t); }
        void Padded(byte[] data)
        {
            note.AddRange(data);
            for (var i = data.Length; (i & 3) != 0; i++) note.Add(0);
        }

        if (precedeWithForeignNote)
        {
            U32(4); U32(2); U32(1); // namesz, descsz, type
            Padded("XYZ\0"u8.ToArray());
            Padded([0xAA, 0xBB]);
        }

        U32(4); U32((uint)id.Length); U32(3);
        Padded("GNU\0"u8.ToArray());
        Padded(id);
        return [.. note];
    }

    /// <summary>
    /// Builds <c>.eh_frame</c> content with one CIE (augmentation <c>zR</c>, absolute-pointer
    /// encoding) and one FDE per function, terminated — the plain shape the boundary fallback
    /// walks. Encoding-specific shapes are hand-built in the eh_frame tests.
    /// </summary>
    /// <param name="functions">Each function's start address and byte size.</param>
    public static byte[] EhFrame(params (ulong Va, ulong Size)[] functions)
    {
        var section = new List<byte>();
        void U32(uint v) { for (var i = 0; i < 4; i++) section.Add((byte)(v >> (8 * i))); }
        void U64(ulong v) { for (var i = 0; i < 8; i++) section.Add((byte)(v >> (8 * i))); }

        // CIE: id 0, version 1, "zR", code align 1, data align 0x78 (SLEB -8), return reg 16,
        // aug length 1, FDE encoding 0x00 (absptr).
        byte[] cie = [0, 0, 0, 0, 1, (byte)'z', (byte)'R', 0, 1, 0x78, 16, 1, 0x00];
        U32((uint)cie.Length);
        section.AddRange(cie);

        foreach (var (va, size) in functions)
        {
            U32(20); // FDE length: cie_pointer + two 8-byte pointers
            // cie_pointer: distance from this FDE's id field back to the CIE at offset 0.
            U32((uint)section.Count);
            U64(va);
            U64(size);
        }

        U32(0); // terminator
        return [.. section];
    }

    /// <summary>
    /// Builds a minimal thin 64-bit little-endian Mach-O image: the given segments with their
    /// sections (ordinals follow declaration order across segments), an optional symbol table,
    /// an optional <c>LC_UUID</c>, and an optional <c>LC_FUNCTION_STARTS</c> payload. Symbol
    /// names are written verbatim — give them their on-disk leading underscore.
    /// </summary>
    /// <param name="segments">Each segment's name, base address, and sections (name, address, flags, content).</param>
    /// <param name="symbols">nlist entries: name, <c>n_type</c>, <c>n_sect</c> ordinal, and <c>n_value</c>.</param>
    /// <param name="uuid">The 16-byte <c>LC_UUID</c> payload, or null for none.</param>
    /// <param name="functionStarts">The raw <c>LC_FUNCTION_STARTS</c> ULEB payload, or null for none.</param>
    /// <param name="cpuType">The header <c>cputype</c> (ARM64 by default).</param>
    public static byte[] BuildMachO(
        (string Segment, ulong VmAddr, (string Name, ulong Address, uint Flags, byte[] Content)[] Sections)[] segments,
        (string Name, byte Type, byte Ordinal, ulong Value)[]? symbols = null,
        byte[]? uuid = null,
        byte[]? functionStarts = null,
        uint cpuType = 0x0100000C)
    {
        const int headerSize = 32;
        const int segmentHeaderSize = 72;
        const int sectionSize = 80;
        const int nlistSize = 16;

        var commandsSize = segments.Sum(s => segmentHeaderSize + sectionSize * s.Sections.Length)
            + (uuid is null ? 0 : 24)
            + (symbols is null ? 0 : 24)
            + (functionStarts is null ? 0 : 16);
        var ncmds = segments.Length + (uuid is null ? 0 : 1) + (symbols is null ? 0 : 1)
            + (functionStarts is null ? 0 : 1);

        // Content layout: section contents, string table, nlist array, function-starts payload.
        var offset = headerSize + commandsSize;
        var contentOffsets = segments.Select(s => s.Sections.Select(sec =>
        {
            var at = offset;
            offset += sec.Content.Length;
            return at;
        }).ToArray()).ToArray();

        var strings = new List<byte> { 0 };
        var symbolEntries = symbols ?? [];
        var nameOffsets = new uint[symbolEntries.Length];
        for (var i = 0; i < symbolEntries.Length; i++)
        {
            if (symbolEntries[i].Name.Length == 0)
            {
                nameOffsets[i] = 0;
                continue;
            }

            nameOffsets[i] = (uint)strings.Count;
            strings.AddRange(System.Text.Encoding.UTF8.GetBytes(symbolEntries[i].Name));
            strings.Add(0);
        }

        var stringOffset = offset;
        offset += strings.Count;
        var nlistOffset = offset;
        offset += (symbols?.Length ?? 0) * nlistSize;
        var startsOffset = offset;
        offset += functionStarts?.Length ?? 0;

        var image = new byte[offset];
        BinaryPrimitives.WriteUInt32LittleEndian(image, 0xFEEDFACF);
        BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(4), cpuType);
        BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(12), 2); // MH_EXECUTE
        BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(16), (uint)ncmds);
        BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(20), (uint)commandsSize);

        var command = headerSize;
        for (var si = 0; si < segments.Length; si++)
        {
            var (segment, vmAddr, sections) = segments[si];
            var cmdSize = segmentHeaderSize + sectionSize * sections.Length;
            BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(command), 0x19);
            BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(command + 4), (uint)cmdSize);
            System.Text.Encoding.ASCII.GetBytes(segment).CopyTo(image.AsSpan(command + 8));
            BinaryPrimitives.WriteUInt64LittleEndian(image.AsSpan(command + 24), vmAddr);
            BinaryPrimitives.WriteUInt64LittleEndian(image.AsSpan(command + 32), 0x4000); // vmsize
            BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(command + 64), (uint)sections.Length);

            for (var i = 0; i < sections.Length; i++)
            {
                var s = command + segmentHeaderSize + i * sectionSize;
                System.Text.Encoding.ASCII.GetBytes(sections[i].Name).CopyTo(image.AsSpan(s));
                System.Text.Encoding.ASCII.GetBytes(segment).CopyTo(image.AsSpan(s + 16));
                BinaryPrimitives.WriteUInt64LittleEndian(image.AsSpan(s + 32), sections[i].Address);
                BinaryPrimitives.WriteUInt64LittleEndian(image.AsSpan(s + 40), (ulong)sections[i].Content.Length);
                BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(s + 48), (uint)contentOffsets[si][i]);
                BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(s + 64), sections[i].Flags);
                sections[i].Content.CopyTo(image.AsSpan(contentOffsets[si][i]));
            }

            command += cmdSize;
        }

        if (uuid is not null)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(command), 0x1B);
            BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(command + 4), 24);
            uuid.CopyTo(image.AsSpan(command + 8));
            command += 24;
        }

        if (symbols is not null)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(command), 0x2);
            BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(command + 4), 24);
            BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(command + 8), (uint)nlistOffset);
            BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(command + 12), (uint)symbols.Length);
            BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(command + 16), (uint)stringOffset);
            BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(command + 20), (uint)strings.Count);
            command += 24;

            for (var i = 0; i < symbols.Length; i++)
            {
                var entry = nlistOffset + i * nlistSize;
                BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(entry), nameOffsets[i]);
                image[entry + 4] = symbols[i].Type;
                image[entry + 5] = symbols[i].Ordinal;
                BinaryPrimitives.WriteUInt64LittleEndian(image.AsSpan(entry + 8), symbols[i].Value);
            }

            strings.ToArray().CopyTo(image.AsSpan(stringOffset));
        }

        if (functionStarts is not null)
        {
            BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(command), 0x26);
            BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(command + 4), 16);
            BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(command + 8), (uint)startsOffset);
            BinaryPrimitives.WriteUInt32LittleEndian(image.AsSpan(command + 12), (uint)functionStarts.Length);
            functionStarts.CopyTo(image.AsSpan(startsOffset));
        }

        return image;
    }

    /// <summary>
    /// Wraps thin Mach-O slices in a fat/universal archive (32-bit big-endian header), reading
    /// each slice's <c>cputype</c> from its own header.
    /// </summary>
    /// <param name="slices">The thin images to wrap.</param>
    public static byte[] BuildFat(params byte[][] slices)
    {
        var headerSize = 8 + slices.Length * 20;
        var offsets = new int[slices.Length];
        var offset = (headerSize + 7) & ~7;
        for (var i = 0; i < slices.Length; i++)
        {
            offsets[i] = offset;
            offset += (slices[i].Length + 7) & ~7;
        }

        var image = new byte[offset];
        BinaryPrimitives.WriteUInt32BigEndian(image, 0xCAFEBABE);
        BinaryPrimitives.WriteUInt32BigEndian(image.AsSpan(4), (uint)slices.Length);
        for (var i = 0; i < slices.Length; i++)
        {
            var entry = 8 + i * 20;
            var cpuType = BinaryPrimitives.ReadUInt32LittleEndian(slices[i].AsSpan(4));
            BinaryPrimitives.WriteUInt32BigEndian(image.AsSpan(entry), cpuType);
            BinaryPrimitives.WriteUInt32BigEndian(image.AsSpan(entry + 8), (uint)offsets[i]);
            BinaryPrimitives.WriteUInt32BigEndian(image.AsSpan(entry + 12), (uint)slices[i].Length);
            slices[i].CopyTo(image.AsSpan(offsets[i]));
        }

        return image;
    }

    /// <summary>
    /// Builds <c>.gnu_debuglink</c> content: the sidecar file name, 4-aligned, then the CRC-32
    /// of the sidecar's bytes.
    /// </summary>
    /// <param name="fileName">The sidecar file name.</param>
    /// <param name="crc">The CRC-32 of the entire sidecar file.</param>
    public static byte[] GnuDebugLink(string fileName, uint crc)
    {
        var content = new List<byte>();
        content.AddRange(System.Text.Encoding.UTF8.GetBytes(fileName));
        content.Add(0);
        while ((content.Count & 3) != 0) content.Add(0);
        Span<byte> t = stackalloc byte[4];
        BinaryPrimitives.WriteUInt32LittleEndian(t, crc);
        content.AddRange(t);
        return [.. content];
    }
}
