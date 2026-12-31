namespace Dotsider.Tests;

/// <summary>
/// Builds the encodings that <see cref="XarchObjdumpComparison"/> feeds to both disassemblers.
/// </summary>
internal sealed class XarchObjdumpSweep
{
    // Whatever follows the operands: a small immediate, then nops up to the end of the slot.
    private const byte Tail = 0x05;

    private readonly MemoryStream _code = new();

    /// <summary>The one-byte, 0F, 0F 38 and 0F 3A maps, 3DNow!, and REX2.</summary>
    public static byte[] Legacy()
    {
        var sweep = new XarchObjdumpSweep();
        byte[][] prefixes = [[], [0x66], [0xF3], [0xF2], [0x66, 0xF3], [0x66, 0xF2]];
        byte[][] rexes = [[], [0x48]];
        byte[][] escapes = [[], [0x0F], [0x0F, 0x38], [0x0F, 0x3A]];
        for (var map = 0; map < 4; map++)
        {
            for (var opcode = 0; opcode < 256; opcode++)
            {
                if (map == 0 && IsPrefixOrEscape(opcode) || map == 1 && opcode is 0x0F or 0x38 or 0x3A) continue;
                foreach (var prefix in prefixes)
                {
                    foreach (var rex in rexes)
                    {
                        foreach (var modRm in ModRms(map, opcode))
                            sweep.Add([.. prefix, .. rex, .. escapes[map], (byte)opcode], modRm);
                    }
                }
            }
        }

        // 67 selects the instruction at E3, and changes only addresses elsewhere.
        for (var opcode = 0; opcode < 256; opcode++)
        {
            if (IsPrefixOrEscape(opcode)) continue;
            foreach (var modRm in ModRms(0, opcode)) sweep.Add([0x67, (byte)opcode], modRm);
        }

        // FWAIT joins an x87 instruction that follows it, so it gets a slot of its own.
        sweep.AddRaw([0x9B]);
        for (var suffix = 0; suffix < 256; suffix++)
        {
            sweep.AddRaw([0x0F, 0x0F, 0x40, 0x10, (byte)suffix]);
            sweep.AddRaw([0x0F, 0x0F, 0xC1, (byte)suffix]);
        }

        // REX2 has a bit for the 0F map in place of the escape byte.
        byte[] payloads = [0x00, 0x08, 0x55, 0x80, 0x88, 0xD5];
        foreach (var payload in payloads)
        {
            for (var opcode = 0; opcode < 256; opcode++)
            {
                if (payload < 0x80 && IsPrefixOrEscape(opcode)) continue;
                foreach (var prefix in prefixes)
                {
                    foreach (var modRm in ModRms(payload >> 7, opcode))
                        sweep.Add([.. prefix, 0xD5, payload, (byte)opcode], modRm);
                }
            }
        }

        return sweep._code.ToArray();
    }

    /// <summary>The VEX and XOP maps.</summary>
    public static byte[] VexAndXop()
    {
        var sweep = new XarchObjdumpSweep();
        (byte Lead, int Map)[] maps =
            [(0xC4, 1), (0xC4, 2), (0xC4, 3), (0xC4, 5), (0xC4, 7), (0x8F, 8), (0x8F, 9), (0x8F, 10)];
        foreach (var (lead, map) in maps)
        {
            for (var opcode = 0; opcode < 256; opcode++)
            {
                // ModRM C0 matters only to the tile instructions at 0F 38 49.
                int[] rms = map == 2 && opcode == 0x49 ? [0x40, 0x44, 0xC2, 0xC0] : [0x40, 0x44, 0xC2];
                for (var bits = 0; bits < 32; bits++)
                {
                    // bits: W, two for the prefix, L, and whether vvvv names a register.
                    var prefix = bits >> 1 & 3;
                    if (lead == 0x8F && prefix != 0) continue;
                    var vvvv = (bits & 16) != 0 ? 5 : 0;
                    var payload = (bits & 1) << 7 | (~vvvv & 15) << 3 | (bits & 8) >> 1 | prefix;
                    foreach (var reg in IsVectorGroup(map, opcode) ? Enumerable.Range(0, 8) : [1])
                    {
                        foreach (var rm in rms)
                        {
                            sweep.Add([lead, (byte)(0xE0 | map), (byte)payload, (byte)opcode], (byte)(reg << 3 | rm));
                        }
                    }
                }
            }
        }

        return sweep._code.ToArray();
    }

    /// <summary>The EVEX maps, including the ones APX and AVX512-FP16 use.</summary>
    /// <param name="maps">The maps to include.</param>
    public static byte[] Evex(params int[] maps)
    {
        // vvvv, z, b, aaa, and ModRM.
        (int V, int Z, int B, int Mask, int Rm)[] forms =
        [
            (0, 0, 0, 0, 0x42), (5, 0, 0, 0, 0x42), (0, 0, 0, 1, 0x44), (5, 0, 0, 1, 0x42), (0, 0, 1, 0, 0x42),
            (5, 0, 1, 1, 0x42), (0, 0, 0, 0, 0xC2), (5, 0, 0, 0, 0xC2), (5, 1, 0, 1, 0xC2), (0, 1, 0, 1, 0xC2),
            (5, 0, 1, 0, 0xC2), (0, 0, 1, 0, 0xC2), (0, 0, 0, 4, 0xC2), (5, 0, 1, 4, 0xC2), (0, 0, 0, 0, 0x44)
        ];
        var sweep = new XarchObjdumpSweep();
        foreach (var map in maps)
        {
            for (var opcode = 0; opcode < 256; opcode++)
            {
                for (var bits = 0; bits < 32; bits++)
                {
                    // bits: W, two for the prefix, and two for the vector length.
                    var length = bits >> 3;
                    foreach (var (v, z, b, mask, rm) in forms)
                    {
                        if (length == 3 && (b == 0 || rm < 0xC0)) continue;
                        var payload = (bits & 1) << 7 | (~v & 15) << 3 | 4 | (bits >> 1 & 3);
                        var last = z << 7 | length << 5 | b << 4 | 8 | mask;
                        foreach (var reg in IsVectorGroup(map, opcode) ? Enumerable.Range(0, 8) : [1])
                        {
                            sweep.Add(
                                [0x62, (byte)(0xF0 | map), (byte)payload, (byte)last, (byte)opcode],
                                (byte)(reg << 3 | rm));
                        }
                    }
                }
            }
        }

        return sweep._code.ToArray();
    }

    /// <summary>
    /// Encodings from <paramref name="source"/> with the extended-register bits, the addressing and
    /// the redundant prefixes changed at random. The seed is fixed, so every run checks the same ones.
    /// </summary>
    /// <param name="source">The slots to start from.</param>
    /// <param name="count">How many encodings to produce.</param>
    public static byte[] Randomized(byte[] source, int count)
    {
        var random = new Random(309);
        var sweep = new XarchObjdumpSweep();
        Span<byte> address = stackalloc byte[5];
        for (var i = 0; i < count; i++)
        {
            var slot = source.AsSpan(random.Next(source.Length / XarchObjdumpComparison.SlotSize) * XarchObjdumpComparison.SlotSize, 8).ToArray();
            var at = 0;
            while (slot[at] is 0x66 or 0x67 or 0xF2 or 0xF3) at++;
            List<byte> code = [.. slot[..at]];
            if (random.Next(8) == 0) code.Insert(0, 0x67);
            if (random.Next(8) == 0) code.Insert(0, random.Next(2) == 0 ? (byte)0x64 : (byte)0x65);
            int modRm;
            switch (slot[at])
            {
                case 0x62:
                    code.AddRange([0x62, (byte)(slot[at + 1] ^ (random.Next(32) << 3 & 0xF8)), (byte)(slot[at + 2] ^ random.Next(16) << 3), slot[at + 3], slot[at + 4]]);
                    modRm = slot[at + 5];
                    break;
                case 0xC4 or 0x8F when slot[at + 1] >= 0xE0:
                    code.AddRange([slot[at], (byte)(slot[at + 1] ^ random.Next(8) << 5), (byte)(slot[at + 2] ^ random.Next(16) << 3), slot[at + 3]]);
                    modRm = slot[at + 4];
                    break;
                default:
                    var rex = random.Next(16);
                    if (slot[at] is 0x48) at++;
                    // objdump sets a REX prefix before FWAIT apart, as an instruction of its own.
                    if (slot[at] is 0xD5 or 0x9B) continue;
                    code.Add((byte)(0x40 | rex));
                    if (slot[at] == 0x0F)
                    {
                        code.Add(slot[at++]);
                        if (slot[at] is 0x38 or 0x3A) code.Add(slot[at++]);
                    }

                    code.Add(slot[at]);
                    modRm = slot[at + 1];
                    break;
            }

            // Keep ModRM.reg, which may be part of the opcode, and choose the rest again.
            modRm = modRm & 0x38 | random.Next(4) << 6 | random.Next(8);
            random.NextBytes(address);
            code.Add((byte)modRm);
            if (modRm < 0xC0)
            {
                if ((modRm & 7) == 4) code.Add(address[0]);
                var wide = modRm >> 6 == 2 || (modRm & 0xC7) == 5 || (modRm & 0xC7) == 4 && (address[0] & 7) == 5;
                if (wide) code.AddRange(address[1..]);
                else if (modRm >> 6 == 1) code.Add(address[1]);
            }

            sweep.AddRaw([.. code]);
        }

        return sweep._code.ToArray();
    }

    private static bool IsPrefixOrEscape(int opcode) =>
        opcode is 0x0F or 0x26 or 0x2E or 0x36 or 0x3E or 0x62 or >= 0x64 and <= 0x67 or 0xC4 or 0xC5 or 0xD5
            or 0xF0 or 0xF2 or 0xF3 or >= 0x40 and <= 0x4F or 0x9B;

    // Opcodes whose ModRM byte selects among many instructions get all its register forms.
    private static IEnumerable<byte> ModRms(int map, int opcode)
    {
        var all = map == 0 ? opcode is >= 0xD8 and <= 0xDF or 0xC6 or 0xC7 or 0x90
            : map == 1 && opcode is 0x01 or 0x18 or 0x1A or 0x1B or 0x1C or 0x1E or 0xA6 or 0xA7 or 0xAE or 0xC7
            || map == 3 && opcode == 0xF0;
        for (var reg = 0; reg < 8; reg++)
        {
            if (map == 0 && opcode == 0x8F && reg != 0) yield break;
            yield return (byte)(reg << 3 | 0x40);
            yield return (byte)(reg << 3 | 0x05);
            if (!all) yield return (byte)(reg << 3 | 0xC1);
            for (var rm = 0; all && rm < 8; rm++) yield return (byte)(0xC0 | reg << 3 | rm);
        }
    }

    // Opcodes that use ModRM.reg to select the instruction.
    private static bool IsVectorGroup(int map, int opcode) => (map, opcode) is
        (1, 0x71 or 0x72 or 0x73 or 0xAE) or (2, 0xC6 or 0xC7 or 0xF3 or 0x49) or (7, 0xF6 or 0xF8)
        or (4, 0x80 or 0x81 or 0x83 or 0x8F or 0xC0 or 0xC1 or >= 0xD0 and <= 0xD3 or 0xF6 or 0xF7 or 0xFE or 0xFF)
        or (9, 1 or 2 or 0x12) or (10, 0x12);

    private void Add(ReadOnlySpan<byte> opcode, byte modRm)
    {
        Span<byte> code = stackalloc byte[XarchObjdumpComparison.SlotSize];
        opcode.CopyTo(code);
        var at = opcode.Length;
        code[at++] = modRm;
        if (modRm < 0xC0 && (modRm & 7) == 4) code[at++] = 0x1C;
        if (modRm >> 6 == 1) code[at++] = 0x10;
        else if ((modRm & 0xC7) == 5) { code[at] = 0x10; at += 4; }
        AddRaw(code[..at]);
    }

    private void AddRaw(ReadOnlySpan<byte> encoding)
    {
        Span<byte> slot = stackalloc byte[XarchObjdumpComparison.SlotSize];
        slot.Fill(0x90);
        encoding.CopyTo(slot);
        slot[encoding.Length] = Tail;
        _code.Write(slot);
    }
}
