using Dotsider.Core.Analysis.Models;

namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// The table-driven x86-64 instruction decoder: prefixes, then opcode, then the first
/// <see cref="XarchRow"/> that matches everything known about the encoding, then the operands that
/// row lists. An instruction's length is the distance the cursor moved, so it is exact for every row.
/// Bytes that no row describes decode as a one-byte <c>.byte</c>, and decoding resumes at the next byte.
/// </summary>
internal static class XarchDecoder
{
    private const int MaxInstructionLength = 15;

    // The conditions of CCMP and CTEST. They match Jcc except for "always" and "never".
    private static readonly string[] SourceConditions =
        ["o", "no", "b", "ae", "e", "ne", "be", "a", "s", "ns", "t", "f", "l", "ge", "le", "g"];

    /// <summary>Decodes one instruction beginning at <paramref name="start"/>.</summary>
    /// <param name="code">The code window.</param>
    /// <param name="start">The byte offset of the instruction within <paramref name="code"/>.</param>
    /// <param name="address">The virtual address of the instruction's first byte.</param>
    public static NativeInstruction Decode(ReadOnlySpan<byte> code, int start, ulong address) =>
        Decode(code, start, address, null, out _);

    /// <summary>
    /// Decodes one instruction as if the tables did not have <paramref name="excluded"/>. The tests use
    /// this to prove that no row can go missing unnoticed.
    /// </summary>
    /// <param name="code">The code window.</param>
    /// <param name="start">The byte offset of the instruction within <paramref name="code"/>.</param>
    /// <param name="address">The virtual address of the instruction's first byte.</param>
    /// <param name="excluded">The row to skip, or null to use every row.</param>
    /// <param name="row">The row that matched, or null when none did.</param>
    internal static NativeInstruction Decode(
        ReadOnlySpan<byte> code, int start, ulong address, XarchRow? excluded, out XarchRow? row)
    {
        row = null;
        var r = new NativeCodeReader(code) { Position = start };
        var p = new XarchPrefixes { VectorLength = 16 };
        if (!TryReadPrefixes(ref r, ref p)) return ByteFallback(code, start, address);

        var opcode = ReadOpcode(ref r, ref p);
        if (p.HasRex2 && !IsReachableWithRex2(p.Map, opcode)) return ByteFallback(code, start, address);

        int modRm;
        XarchMemoryReference memory = default;
        if (p.Map == XarchTables.Map3DNow)
        {
            // 3DNow! puts the opcode where the immediate goes, after the operands.
            modRm = r.ReadU8();
            if (modRm >> 6 != 3) memory = ReadMemory(ref r, modRm, p);
            opcode = r.ReadU8();
            row = FindRow(p, opcode, modRm, -1, excluded);
        }
        else
        {
            modRm = r.HasMore ? r.Peek() : -1;
            row = FindRow(p, opcode, modRm, r.Remaining > 1 ? r.PeekAt(1) : -1, excluded);
            if (row is { HasModRm: true })
            {
                r.ReadU8();
                if (modRm >> 6 != 3 && !row.Has(XarchRowFlags.IgnoresMod)) memory = ReadMemory(ref r, modRm, p);
            }
        }

        if (row is null) return ByteFallback(code, start, address);

        var decoding = new Decoding(row, p, modRm, opcode, memory, OperandSizeOf(row, p), address, start);
        var operands = ReadOperands(ref r, decoding, out var target);
        return r.Position - start > MaxInstructionLength
            ? ByteFallback(code, start, address)
            : Build(code, start, address, Name(row, p, modRm), operands, row, r.Position, target, p.AddressSize);
    }

    // ---- Prefixes ----

    private static bool TryReadPrefixes(ref NativeCodeReader r, ref XarchPrefixes p)
    {
        var rex = 0;
        while (true)
        {
            if (!r.HasMore) return false;
            var next = r.Peek();
            if (next is >= 0x40 and <= 0x4F)
            {
                rex = r.ReadU8();
                continue;
            }

            if (!TryReadLegacyPrefix(next, ref p)) break;
            r.ReadU8();
            rex = 0; // REX counts only when it comes right before the opcode.
        }

        var lead = r.Peek();
        var hasVectorPrefix = lead is 0xC4 or 0xC5 or 0x62
            || (lead == 0x8F && r.Remaining > 1 && (r.PeekAt(1) & 0x1F) >= XarchTables.Map8);
        if (hasVectorPrefix || lead == 0xD5)
        {
            // None of these may follow REX, and the vector prefixes replace 66, F3, F2 and LOCK.
            if (rex != 0) return false;
            if (hasVectorPrefix && (p.OperandSize || p.Lock || p.Repeat != 0)) return false;
            r.ReadU8();
            return lead switch
            {
                0xC5 => ReadVex2(ref r, ref p),
                0xC4 => ReadVex3(ref r, ref p, XarchEncoding.Vex),
                0x8F => ReadVex3(ref r, ref p, XarchEncoding.Xop),
                0x62 => ReadEvex(ref r, ref p),
                _ => ReadRex2(ref r, ref p),
            };
        }

        if (rex != 0)
        {
            p.HasRex = true;
            p.W = (rex & 8) != 0;
            p.RegHigh = (rex & 4) << 1;
            p.IndexHigh = (rex & 2) << 2;
            p.BaseHigh = p.VectorRmHigh = (rex & 1) << 3;
        }

        return true;
    }

    private static bool TryReadLegacyPrefix(byte value, ref XarchPrefixes p)
    {
        switch (value)
        {
            case 0x66: p.OperandSize = true; return true;
            case 0x67: p.AddressSize = true; return true;
            case 0xF0: p.Lock = true; return true;
            case 0xF2 or 0xF3: p.Repeat = value; return true;
            case 0x3E: p.Ds = true; return true;
            case 0x26 or 0x2E or 0x36: return true; // ignored in 64-bit mode
            case 0x64: p.Segment = "fs"; return true;
            case 0x65: p.Segment = "gs"; return true;
            default: return false;
        }
    }

    private static bool ReadRex2(ref NativeCodeReader r, ref XarchPrefixes p)
    {
        // M0 R4 X4 B4 W R3 X3 B3
        var payload = r.ReadU8();
        p.HasRex = p.HasRex2 = true;
        p.Map = payload >> 7;
        p.W = (payload & 8) != 0;
        p.RegHigh = ((payload & 4) << 1) | ((payload & 0x40) >> 2);
        p.IndexHigh = ((payload & 2) << 2) | ((payload & 0x20) >> 1);
        p.VectorRmHigh = (payload & 1) << 3; // B4 does not reach the vector registers.
        p.BaseHigh = p.VectorRmHigh | (payload & 0x10);
        return true;
    }

    private static bool ReadVex2(ref NativeCodeReader r, ref XarchPrefixes p)
    {
        // R~ vvvv~ L pp
        var payload = r.ReadU8();
        p.Encoding = XarchEncoding.Vex;
        p.Map = XarchTables.Map0F;
        p.RegHigh = (~payload & 0x80) >> 4;
        ReadVexFields(payload, ref p);
        return true;
    }

    private static bool ReadVex3(ref NativeCodeReader r, ref XarchPrefixes p, XarchEncoding encoding)
    {
        // R~ X~ B~ mmmmm, then W vvvv~ L pp
        var first = r.ReadU8();
        var second = r.ReadU8();
        p.Encoding = encoding;
        p.Map = first & 0x1F;
        p.RegHigh = (~first & 0x80) >> 4;
        p.IndexHigh = (~first & 0x40) >> 3;
        p.BaseHigh = p.VectorRmHigh = (~first & 0x20) >> 2;
        p.W = (second & 0x80) != 0;
        ReadVexFields(second, ref p);
        return p.Map < XarchTables.Map3DNow;
    }

    private static void ReadVexFields(byte payload, ref XarchPrefixes p)
    {
        // The byte GPR instructions of VEX do not exist, but memory bases need no REX either.
        p.HasRex = true;
        p.Vvvv = (~payload >> 3) & 15;
        p.VectorLength = (payload & 4) != 0 ? 32 : 16;
        ReadPp(payload & 3, ref p);
    }

    private static bool ReadEvex(ref NativeCodeReader r, ref XarchPrefixes p)
    {
        // R3~ X3~ B3~ R4~ B4 mmm, then W vvvv~ X4~ pp, then z L'L b V4~ aaa
        var first = r.ReadU8();
        var second = r.ReadU8();
        var third = r.ReadU8();
        p.Encoding = XarchEncoding.Evex;
        p.HasRex = true;
        p.Map = first & 7;
        p.HasIndex4 = (second & 4) == 0;
        p.RegHigh = ((~first & 0x80) >> 4) | (~first & 0x10);
        p.IndexHigh = ((~first & 0x40) >> 3) | (p.HasIndex4 ? 16 : 0);
        p.BaseHigh = ((~first & 0x20) >> 2) | ((first & 8) << 1);
        p.VectorRmHigh = ((~first & 0x20) >> 2) | ((~first & 0x40) >> 2);
        p.W = (second & 0x80) != 0;
        p.VvvvHigh = (~third & 8) << 1;
        p.Vvvv = ((~second >> 3) & 15) | p.VvvvHigh;
        p.LengthBits = (third >> 5) & 3;
        p.VectorLength = p.LengthBits switch { 0 => 16, 1 => 32, 2 => 64, _ => 0 };
        p.Zeroing = (third & 0x80) != 0;
        p.Broadcast = (third & 0x10) != 0;
        p.Mask = third & 7;
        ReadPp(second & 3, ref p);
        return p.Map != 0;
    }

    private static void ReadPp(int pp, ref XarchPrefixes p)
    {
        p.OperandSize = pp == 1;
        p.Repeat = pp switch { 2 => 0xF3, 3 => 0xF2, _ => 0 };
    }

    // Reads the opcode and, for the legacy encoding, the escape bytes that choose its map.
    private static int ReadOpcode(ref NativeCodeReader r, ref XarchPrefixes p)
    {
        var opcode = r.ReadU8();
        if (opcode != 0x0F || p.HasRex2 || p.Encoding != XarchEncoding.Legacy) return opcode;

        opcode = r.ReadU8();
        p.Map = opcode switch
        {
            0x38 => XarchTables.Map0F38,
            0x3A => XarchTables.Map0F3A,
            0x0F => XarchTables.Map3DNow,
            _ => XarchTables.Map0F,
        };
        return p.Map is XarchTables.Map0F38 or XarchTables.Map0F3A ? r.ReadU8() : opcode;
    }

    // REX2 selects the map itself and cannot reach these opcodes. JMPABS reuses A1.
    private static bool IsReachableWithRex2(int map, int opcode) => map == XarchTables.MapOneByte
        ? opcode >> 4 is not (0x4 or 0x7 or 0xE) && (opcode >> 4 != 0xA || opcode == 0xA1) && opcode != 0x0F
        : opcode >> 4 is not (0x3 or 0x8) && opcode is not (0x38 or 0x3A);

    // ---- Row selection ----

    private static XarchRow? FindRow(in XarchPrefixes p, int opcode, int modRm, int sib, XarchRow? excluded)
    {
        foreach (var row in XarchTables.Lookup(p.Encoding, p.Map, opcode))
        {
            if (row.HasModRm && modRm < 0) throw new ArgumentOutOfRangeException(nameof(modRm));
            if (!ReferenceEquals(row, excluded) && Matches(row, p, modRm, sib)) return row;
        }

        return null;
    }

    private static bool Matches(XarchRow row, in XarchPrefixes p, int modRm, int sib)
    {
        var prefixMatches = row.Prefix switch
        {
            XarchPrefix.None => !p.OperandSize && p.Repeat == 0,
            XarchPrefix.NoRepeat => p.Repeat == 0,
            XarchPrefix.OperandSize => p.OperandSize && p.Repeat == 0,
            XarchPrefix.F3 => p.Repeat == 0xF3,
            XarchPrefix.F2 => p.Repeat == 0xF2,
            _ => row.Map != XarchTables.Map4 || p.Repeat == 0,
        };
        if (!prefixMatches || (row.W is { } w && w != p.W)) return false;

        var isRegister = modRm >> 6 == 3 || row.Has(XarchRowFlags.IgnoresMod);
        if (row.HasModRm)
        {
            if (row.ModRm >= 0 && row.ModRm != modRm) return false;
            if (row.Reg >= 0 && row.Reg != ((modRm >> 3) & 7)) return false;
            if (row.RegisterForm is { } registerForm && registerForm != isRegister) return false;
            var isRipRelative = (modRm & 0xC7) == 5;
            if (row.Has(isRipRelative ? XarchRowFlags.NoRipRelative : XarchRowFlags.RipRelativeOnly)) return false;
            if (row.Has(XarchRowFlags.SibOnly) && (isRegister || (modRm & 7) != 4)) return false;
            if (!RegistersExist(row, p, modRm, isRegister) || RegistersConflict(row, p, modRm, sib, isRegister)) return false;
        }

        if (row.Has(XarchRowFlags.OperandSize16) && OperandSizeOf(row, p) != 2) return false;
        if (row.Has(XarchRowFlags.OperandSize64) && OperandSizeOf(row, p) != 8) return false;
        if (row.Has(XarchRowFlags.AddressSize32) && !p.AddressSize) return false;
        if (row.Has(XarchRowFlags.NoSizePrefix) && (p.OperandSize || p.AddressSize)) return false;
        if (row.Has(p.HasRex2 ? XarchRowFlags.NoRex2 : XarchRowFlags.Rex2Only)) return false;
        if (row.Has(XarchRowFlags.NoExtendedRegister) && p.BaseHigh != 0) return false;

        return p.Encoding switch
        {
            XarchEncoding.Legacy => true,
            XarchEncoding.Evex => MatchesEvex(row, p, isRegister),
            _ => (row.VectorLengths == 0 || (row.VectorLengths & p.VectorLength) != 0)
                && (row.UsesVvvv || p.Vvvv == 0),
        };
    }

    /// <summary>Whether the register numbers fit the files that are smaller than their encoding fields.</summary>
    private static bool RegistersExist(XarchRow row, in XarchPrefixes p, int modRm, bool isRegister)
    {
        foreach (var operand in row.Operands)
        {
            var valid = operand.Addressing switch
            {
                XarchAddressing.SegmentReg => ((modRm >> 3) & 7) < 6,
                XarchAddressing.BoundReg => ((modRm >> 3) & 7) + p.RegHigh < 4,
                XarchAddressing.BoundOrMemory => !isRegister || (modRm & 7) + p.BaseHigh < 4,
                XarchAddressing.MaskReg => p.RegHigh == 0,
                XarchAddressing.MaskVvvv or XarchAddressing.TileVvvv => p.Vvvv < 8,
                XarchAddressing.TileReg => p.RegHigh == 0,
                XarchAddressing.TileRm => (p.BaseHigh & 8) == 0,
                _ => true,
            };
            if (!valid) return false;
        }

        return true;
    }

    /// <summary>Whether the instruction is undefined because of which registers it names, or names twice.</summary>
    private static bool RegistersConflict(XarchRow row, in XarchPrefixes p, int modRm, int sib, bool isRegister)
    {
        const XarchRowFlags Restrictions =
            XarchRowFlags.DistinctDestination | XarchRowFlags.DistinctRegisters | XarchRowFlags.NoStackPointer;
        if (!row.Has(Restrictions)) return false;

        Span<int> numbers = stackalloc int[row.Operands.Length];
        for (var i = 0; i < numbers.Length; i++)
        {
            numbers[i] = row.Operands[i].Addressing switch
            {
                XarchAddressing.VectorReg or XarchAddressing.TileReg => ((modRm >> 3) & 7) + p.RegHigh,
                XarchAddressing.VectorVvvv or XarchAddressing.TileVvvv or XarchAddressing.GprVvvv => p.Vvvv,
                XarchAddressing.VectorOrMemory when isRegister => (modRm & 7) + p.VectorRmHigh,
                XarchAddressing.VectorIndexedMemory => ((((sib >> 3) & 7) + p.IndexHigh) & 15) + p.VvvvHigh,
                XarchAddressing.TileRm => modRm & 7,
                XarchAddressing.GprRm => (modRm & 7) + p.BaseHigh,
                _ => -1,
            };
        }

        if (row.Has(XarchRowFlags.NoStackPointer) && numbers.Contains(4)) return true;
        if (row.Has(XarchRowFlags.DistinctDestination)) return numbers[1..].Contains(numbers[0]);
        if (!row.Has(XarchRowFlags.DistinctRegisters)) return false;
        for (var i = 1; i < numbers.Length; i++)
        {
            if (numbers[..i].Contains(numbers[i])) return true;
        }

        return false;
    }

    private static bool MatchesEvex(XarchRow row, in XarchPrefixes p, bool isRegister)
    {
        if (row.HasModRm && isRegister && p.HasIndex4) return false;
        if (row.Has(XarchRowFlags.Promoted)) return MatchesPromoted(row, p);

        var controlsRounding = p.Broadcast && isRegister;
        if (p.Broadcast && !(isRegister
            ? row.Has(XarchRowFlags.Rounding | XarchRowFlags.SuppressExceptions | XarchRowFlags.IgnoresRounding)
            : row.BroadcastSize != 0))
        {
            return false;
        }

        var length = controlsRounding ? 64 : p.VectorLength;
        if (length == 0 || (row.VectorLengths != 0 && (row.VectorLengths & length) == 0)) return false;

        if (p.Mask != 0 ? !row.Has(XarchRowFlags.Mask) : p.Zeroing || row.Has(XarchRowFlags.MaskRequired)) return false;
        if (p.Zeroing && (!row.Has(XarchRowFlags.Zeroing) || (!isRegister && row.Operands[0].UsesRm))) return false;

        // V' extends the index of a vector-indexed reference, so only vvvv itself is unused there.
        return row.UsesVvvv
            || (Array.Exists(row.Operands, o => o.Addressing == XarchAddressing.VectorIndexedMemory) ? p.Vvvv & 15 : p.Vvvv) == 0;
    }

    private static bool MatchesPromoted(XarchRow row, in XarchPrefixes p)
    {
        if (p.Zeroing || p.LengthBits != 0) return false;
        if (row.Has(XarchRowFlags.SourceCondition)) return !p.Broadcast;
        if ((p.Mask & 3) != 0) return false;

        if (p.NoFlags
            ? !row.Has(XarchRowFlags.NoFlags | XarchRowFlags.NoFlagsRequired)
            : row.Has(XarchRowFlags.NoFlagsRequired))
        {
            return false;
        }

        if (p.Broadcast
            ? !row.Has(XarchRowFlags.NewDestination | XarchRowFlags.NewDestinationRequired | XarchRowFlags.ZeroUpper)
            : row.Has(XarchRowFlags.NewDestinationRequired))
        {
            return false;
        }

        return row.UsesVvvv || (p.Broadcast && row.Has(XarchRowFlags.NewDestination)) || p.Vvvv == 0;
    }

    /// <summary>
    /// Resolves the operand size in bytes. W takes precedence over 0x66, which takes precedence over
    /// the row's default. The order decides instruction length as well as register names: a near
    /// branch or an <c>Iz</c> immediate is 16-bit only when 0x66 applies, so the padded
    /// <c>66 66 48 E8 rel32</c> call to <c>__tls_get_addr</c> keeps its 32-bit displacement.
    /// </summary>
    private static int OperandSizeOf(XarchRow row, in XarchPrefixes p)
    {
        if (p.W || row.Has(XarchRowFlags.Force64)) return 8;
        if (p.OperandSize && row.Prefix != XarchPrefix.OperandSize) return 2;
        return row.Has(XarchRowFlags.Default64) ? 8 : 4;
    }

    // ---- Operands ----

    private static XarchMemoryReference ReadMemory(ref NativeCodeReader r, int modRm, in XarchPrefixes p)
    {
        var mod = modRm >> 6;
        var rm = modRm & 7;
        var baseRegister = rm + p.BaseHigh;
        var index = -1;
        var scale = 0;
        var hasSib = rm == 4;
        if (hasSib)
        {
            var sib = r.ReadU8();
            scale = 1 << (sib >> 6);
            index = ((sib >> 3) & 7) + p.IndexHigh;
            rm = sib & 7;
            baseRegister = rm + p.BaseHigh;
        }

        var ripRelative = false;
        long displacement = 0;
        if (mod == 0 && rm == 5)
        {
            ripRelative = !hasSib;
            baseRegister = -1;
            displacement = r.ReadI32();
        }
        else if (mod == 1)
        {
            displacement = r.ReadI8();
        }
        else if (mod == 2)
        {
            displacement = r.ReadI32();
        }

        return new XarchMemoryReference(baseRegister, index, scale, displacement, mod == 1, ripRelative, hasSib);
    }

    private static List<NativeOperand> ReadOperands(ref NativeCodeReader r, in Decoding d, out ulong? target)
    {
        var operands = new List<NativeOperand>(5);
        target = null;
        var is4 = 0;
        var row = d.Row;
        var p = d.Prefixes;

        if (p.Broadcast && row.Has(XarchRowFlags.NewDestination))
            operands.Add(Register(XarchRegisters.Gpr(p.Vvvv, RegisterSize(row.Operands[0].Size, d), true)));

        for (var i = 0; i < row.Operands.Length; i++)
        {
            var spec = row.Operands[i];
            switch (spec.Addressing)
            {
                case XarchAddressing.VectorImmediate:
                    is4 = r.ReadU8();
                    operands.Add(Register(XarchRegisters.Vector(is4 >> 4, RegisterSize(spec.Size, d))));
                    break;
                case XarchAddressing.ImmediateLowNibble:
                    operands.Add(Immediate((ulong)(is4 & 15)));
                    break;
                case XarchAddressing.Immediate:
                    operands.Add(Immediate(RegisterSize(spec.Size, d) switch
                    {
                        1 => r.ReadU8(),
                        2 => r.ReadU16(),
                        8 => r.ReadU64(),
                        _ => r.ReadU32(),
                    }));
                    break;
                case XarchAddressing.SignedImmediate:
                    operands.Add(ReadSignedImmediate(ref r, RegisterSize(spec.Size, d), d.OperandSize));
                    break;
                case XarchAddressing.Relative:
                    operands.Add(ReadRelative(ref r, RegisterSize(spec.Size, d), d, out target));
                    break;
                case XarchAddressing.Absolute:
                    target = r.ReadU64();
                    operands.Add(new NativeOperand(
                        NativeOperandKind.RelativeTarget, $"0x{target:x}", Immediate: unchecked((long)target)));
                    break;
                case XarchAddressing.MemoryOffset:
                    var offset = p.AddressSize ? r.ReadU32() : r.ReadU64();
                    operands.Add(XarchOperandFormatter.Memory(
                        RegisterSize(spec.Size, d), null, null, 0, unchecked((long)offset), false, p.Segment));
                    break;
                default:
                    var operand = spec.UsesRm && d.HasMemory
                        ? Memory(spec, d)
                        : Register(RegisterName(spec, d));
                    operands.Add(DecorateEvex(operand, i, d));
                    break;
            }
        }

        return operands;
    }

    private static NativeOperand Register(string name) => new(NativeOperandKind.Register, name, Register: name);

    private static NativeOperand Immediate(ulong value) =>
        new(NativeOperandKind.Immediate, $"0x{value:x}", Immediate: unchecked((long)value));

    /// <summary>
    /// Reads an immediate that the processor sign-extends, and shows it at the width it has after
    /// that (an 8-bit FF on a 64-bit operand is <c>0xffffffffffffffff</c>).
    /// </summary>
    private static NativeOperand ReadSignedImmediate(ref NativeCodeReader r, int size, int operandSize)
    {
        var signed = size switch { 1 => r.ReadI8(), 2 => r.ReadI16(), _ => r.ReadI32() };
        var shown = operandSize >= 8 ? (ulong)signed : (ulong)signed & ((1UL << (operandSize * 8)) - 1);
        return new NativeOperand(NativeOperandKind.Immediate, $"0x{shown:x}", Immediate: signed);
    }

    private static NativeOperand ReadRelative(ref NativeCodeReader r, int size, in Decoding d, out ulong? target)
    {
        var relative = size switch { 1 => r.ReadI8(), 2 => r.ReadI16(), _ => r.ReadI32() };
        var next = unchecked(d.Address + (ulong)(r.Position - d.Start));
        target = unchecked(next + (ulong)relative);
        // A 16-bit near branch keeps only the low 16 bits of the instruction pointer.
        if (size == 2 && d.Row.Mnemonic != "xbegin") target &= 0xFFFF;
        return new NativeOperand(NativeOperandKind.RelativeTarget, $"0x{target:x}", Immediate: relative);
    }

    private static string RegisterName(XarchOperandSpec spec, in Decoding d)
    {
        var p = d.Prefixes;
        var reg = ((d.ModRm >> 3) & 7) + p.RegHigh;
        var rm = (d.ModRm & 7) + p.BaseHigh;
        var size = RegisterSize(spec.Size, d);
        return spec.Addressing switch
        {
            XarchAddressing.GprOrMemory or XarchAddressing.GprRm => XarchRegisters.Gpr(rm, size, p.HasRex),
            XarchAddressing.GprReg => XarchRegisters.Gpr(reg, size, p.HasRex),
            XarchAddressing.GprVvvv => XarchRegisters.Gpr(p.Vvvv, size, true),
            XarchAddressing.GprOpcode => XarchRegisters.Gpr((d.Opcode & 7) + p.BaseHigh, size, p.HasRex),
            XarchAddressing.Accumulator => XarchRegisters.Gpr(0, size, true),
            XarchAddressing.VectorReg => XarchRegisters.Vector(p.Encoding == XarchEncoding.Evex ? reg : reg & 15, size),
            XarchAddressing.VectorOrMemory or XarchAddressing.VectorRm =>
                XarchRegisters.Vector((d.ModRm & 7) + p.VectorRmHigh, size),
            XarchAddressing.VectorVvvv => XarchRegisters.Vector(p.Vvvv, size),
            XarchAddressing.MmxReg => XarchRegisters.Mmx(reg),
            XarchAddressing.MmxOrMemory or XarchAddressing.MmxRm => XarchRegisters.Mmx(rm),
            XarchAddressing.MaskReg => XarchRegisters.Mask(reg),
            XarchAddressing.MaskOrMemory or XarchAddressing.MaskRm => XarchRegisters.Mask(rm),
            XarchAddressing.MaskVvvv => XarchRegisters.Mask(p.Vvvv),
            XarchAddressing.TileReg => XarchRegisters.Tile(reg),
            XarchAddressing.TileRm => XarchRegisters.Tile(rm),
            XarchAddressing.TileVvvv => XarchRegisters.Tile(p.Vvvv),
            XarchAddressing.BoundReg => XarchRegisters.Bound(reg),
            XarchAddressing.BoundOrMemory => XarchRegisters.Bound(rm),
            XarchAddressing.SegmentReg => XarchRegisters.Segment(reg),
            XarchAddressing.ControlReg => $"cr{reg}",
            XarchAddressing.DebugReg => $"dr{reg}",
            XarchAddressing.X87Rm => XarchRegisters.St(d.ModRm & 7),
            _ => spec.FixedName!,
        };
    }

    private static NativeOperand Memory(XarchOperandSpec spec, in Decoding d)
    {
        var row = d.Row;
        var p = d.Prefixes;
        var memory = d.Memory;
        var size = MemorySize(spec.MemorySize, d);
        var broadcastCount = 0;
        if (p.Broadcast && row.BroadcastSize != 0)
        {
            broadcastCount = size / row.BroadcastSize;
            size = row.BroadcastSize;
        }

        var displacement = memory.Displacement;
        if (memory.IsDisp8 && p.Encoding == XarchEncoding.Evex && !row.Has(XarchRowFlags.Promoted))
            displacement *= row.DisplacementScale != 0 && broadcastCount == 0 ? row.DisplacementScale : Math.Max(size, 1);

        // An address without registers is not relative to anything, so 67 cuts it to 32 bits.
        if (p.AddressSize && memory.Base < 0 && !memory.IsRipRelative && (!memory.HasSib || memory.Index == 4))
            displacement &= uint.MaxValue;

        var addressSize = p.AddressSize ? 4 : 8;
        var baseName = memory.IsRipRelative ? p.AddressSize ? "eip" : "rip"
            : memory.Base < 0 ? null
            : XarchRegisters.Gpr(memory.Base, addressSize, true);
        string? indexName = null;
        if (spec.Addressing == XarchAddressing.VectorIndexedMemory)
        {
            if (memory.HasSib)
            {
                // EVEX extends a vector index with V' rather than X4.
                indexName = XarchRegisters.Vector(
                    (memory.Index & 15) + p.VvvvHigh, Math.Max(16, MemorySize(spec.IndexSize, d)));
            }
        }
        else if (memory.HasSib && memory.Index != 4)
        {
            indexName = XarchRegisters.Gpr(memory.Index, addressSize, true);
        }

        return XarchOperandFormatter.Memory(
            size, baseName, indexName, indexName is null ? 0 : memory.Scale, displacement, memory.IsRipRelative,
            p.Segment, broadcastCount);
    }

    /// <summary>
    /// Adds what EVEX says about an operand: <c>{k1}</c> and <c>{z}</c> on the destination, and the
    /// rounding or exception override on the last register.
    /// </summary>
    private static NativeOperand DecorateEvex(NativeOperand operand, int position, in Decoding d)
    {
        var p = d.Prefixes;
        if (p.Encoding != XarchEncoding.Evex || d.Row.Has(XarchRowFlags.Promoted)) return operand;

        var text = operand.Text;
        if (position == 0 && p.Mask != 0)
            text += p.Zeroing ? $"{{{XarchRegisters.Mask(p.Mask)}}}{{z}}" : $"{{{XarchRegisters.Mask(p.Mask)}}}";
        if (p.Broadcast && !d.HasMemory && !d.Row.Has(XarchRowFlags.IgnoresRounding) && IsLastRegister(d.Row, position))
        {
            text += !d.Row.Has(XarchRowFlags.Rounding) ? "{sae}" : p.LengthBits switch
            {
                0 => "{rn-sae}",
                1 => "{rd-sae}",
                2 => "{ru-sae}",
                _ => "{rz-sae}",
            };
        }

        return ReferenceEquals(text, operand.Text) ? operand : operand with { Text = text };
    }

    private static bool IsLastRegister(XarchRow row, int position) =>
        position == Array.FindLastIndex(row.Operands, o => o.Addressing != XarchAddressing.Immediate);

    /// <summary>The size in bytes of a register or immediate. A partial vector still occupies an XMM register.</summary>
    private static int RegisterSize(XarchOperandSize size, in Decoding d) => size switch
    {
        XarchOperandSize.HalfVector or XarchOperandSize.QuarterVector or XarchOperandSize.EighthVector =>
            Math.Max(16, MemorySize(size, d)),
        _ => MemorySize(size, d),
    };

    private static int MemorySize(XarchOperandSize size, in Decoding d)
    {
        var p = d.Prefixes;
        var vectorLength = p.Broadcast && !d.HasMemory && !d.Row.Has(XarchRowFlags.Promoted)
            ? 64
            : p.VectorLength;
        return size switch
        {
            XarchOperandSize.Byte => 1,
            XarchOperandSize.Word => 2,
            XarchOperandSize.Dword => 4,
            XarchOperandSize.Qword => 8,
            XarchOperandSize.Tbyte => 10,
            XarchOperandSize.Xmm => 16,
            XarchOperandSize.Ymm => 32,
            XarchOperandSize.Zmm => 64,
            XarchOperandSize.Vector => vectorLength,
            XarchOperandSize.HalfVector => vectorLength / 2,
            XarchOperandSize.QuarterVector => vectorLength / 4,
            XarchOperandSize.EighthVector => vectorLength / 8,
            XarchOperandSize.OperandSize => d.OperandSize,
            XarchOperandSize.OperandSizeMax32 => Math.Min(4, d.OperandSize),
            XarchOperandSize.DwordOrQword => p.W ? 8 : 4,
            XarchOperandSize.AddressSize => p.AddressSize ? 4 : 8,
            XarchOperandSize.FarPointer => d.OperandSize + 2,
            _ => 0,
        };
    }

    // ---- Naming and construction ----

    private static string Name(XarchRow row, in XarchPrefixes p, int modRm)
    {
        var name = row.Mnemonic;
        if (row.Has(XarchRowFlags.ZeroUpper))
            name = name.Replace("{zu}", p.Broadcast ? "zu" : "", StringComparison.Ordinal);
        if (row.Has(XarchRowFlags.NoFlags) && p.NoFlags) name = "{nf} " + name;
        if (row.Has(XarchRowFlags.SourceCondition)) name = $"{name}{SourceConditions[p.SourceCondition]} {DefaultFlags(p.Vvvv)}";
        if (row.Has(XarchRowFlags.ImplicitMemory) && p.Segment is not null) name = $"{p.Segment} {name}";
        if (p.Encoding != XarchEncoding.Legacy) return name;

        var repeats = p.Repeat == 0xF3;
        if (row.Has(XarchRowFlags.Repeat) && p.Repeat != 0) name = (repeats ? "rep " : "repne ") + name;
        else if (row.Has(XarchRowFlags.RepeatWhileEqual) && p.Repeat != 0) name = (repeats ? "repe " : "repne ") + name;
        else if (repeats && name == "ret") name = "rep ret";
        else if (p.Repeat == 0xF2 && IsNearBranch(row)) name = "bnd " + name;

        if (p.Ds && name is "call" or "jmp" && row.Opcode == 0xFF) name = "notrack " + name;

        // The TSX hints apply to locked instructions, to xchg with memory (which always locks), and
        // xrelease also to a plain store.
        var isStore = name == "mov" && row.Opcode is 0x88 or 0x89 or 0xC6 or 0xC7;
        var hint = row.Flow != NativeFlowKind.Sequential || !row.HasModRm || modRm >> 6 == 3 || row.Prefix != XarchPrefix.Any ? "" : p.Repeat switch
        {
            0xF2 when p.Lock || name == "xchg" => "xacquire ",
            0xF3 when p.Lock || name == "xchg" || isStore => "xrelease ",
            _ => "",
        };
        return p.Lock ? $"{hint}lock {name}" : hint + name;
    }

    /// <summary>Whether F2 is the MPX prefix, which exists on near branches except jrcxz and loop.</summary>
    private static bool IsNearBranch(XarchRow row) => row.Map switch
    {
        XarchTables.MapOneByte => row.Opcode is (>= 0x70 and <= 0x7F) or 0xC2 or 0xC3 or 0xE8 or 0xE9 or 0xEB
            || (row.Opcode == 0xFF && row.Reg is 2 or 4),
        XarchTables.Map0F => row.Opcode is >= 0x80 and <= 0x8F,
        _ => false,
    };

    /// <summary>Formats the flags CCMP and CTEST set when their condition is false.</summary>
    private static string DefaultFlags(int vvvv)
    {
        // vvvv is stored inverted for registers, but these four bits are flags as encoded.
        var bits = ~vvvv & 15;
        var flags = new List<string>(4);
        if ((bits & 8) != 0) flags.Add("of");
        if ((bits & 4) != 0) flags.Add("sf");
        if ((bits & 2) != 0) flags.Add("zf");
        if ((bits & 1) != 0) flags.Add("cf");
        return $"{{dfv={string.Join(',', flags)}}}";
    }

    private static NativeInstruction Build(
        ReadOnlySpan<byte> code, int start, ulong address, string mnemonic, List<NativeOperand> operands,
        XarchRow row, int end, ulong? target, bool has32BitAddresses)
    {
        var flow = row.Flow;
        if (target is null)
        {
            if (flow == NativeFlowKind.Call) flow = NativeFlowKind.IndirectCall;
            else if (flow == NativeFlowKind.Jump) flow = NativeFlowKind.IndirectJump;
        }

        var targetKind = NativeTargetKind.None;
        if (target is not null)
        {
            targetKind = NativeTargetKind.Function;
        }
        else if (operands.Find(o => o.IsRipRelative) is { } data)
        {
            target = unchecked(address + (ulong)(end - start) + (ulong)data.MemoryDisplacement);
            if (has32BitAddresses) target &= uint.MaxValue;
            targetKind = NativeTargetKind.Data;
        }

        return new NativeInstruction(
            Address: address, Rva: null, FileOffset: null, Bytes: code[start..end].ToArray(), Length: end - start,
            Mnemonic: mnemonic, Operands: operands, OperandText: string.Join(", ", operands.Select(o => o.Text)),
            Category: row.Category, Flow: flow, TargetAddress: target, TargetKind: targetKind);
    }

    private static NativeInstruction ByteFallback(ReadOnlySpan<byte> code, int start, ulong address)
    {
        var b = code[start];
        return new NativeInstruction(
            Address: address, Rva: null, FileOffset: null, Bytes: [b], Length: 1,
            Mnemonic: ".byte",
            Operands: [new NativeOperand(NativeOperandKind.Immediate, $"0x{b:x2}", Immediate: b)],
            OperandText: $"0x{b:x2}",
            Category: NativeInstructionCategory.Unknown, Flow: NativeFlowKind.Sequential, IsFallback: true);
    }

    /// <summary>What the operand readers need to know about the instruction being decoded.</summary>
    private readonly ref struct Decoding(
        XarchRow row, XarchPrefixes prefixes, int modRm, int opcode, XarchMemoryReference memory,
        int operandSize, ulong address, int start)
    {
        public XarchRow Row { get; } = row;
        public XarchPrefixes Prefixes { get; } = prefixes;
        public int ModRm { get; } = modRm;
        public int Opcode { get; } = opcode;
        public XarchMemoryReference Memory { get; } = memory;
        public int OperandSize { get; } = operandSize;
        public ulong Address { get; } = address;
        public int Start { get; } = start;
        public bool HasMemory => Row.HasModRm && ModRm >> 6 != 3 && !Row.Has(XarchRowFlags.IgnoresMod);
    }
}
