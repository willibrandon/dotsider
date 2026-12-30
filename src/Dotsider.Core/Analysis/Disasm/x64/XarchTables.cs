using Dotsider.Core.Analysis.Models;
using System.Globalization;

namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// The x86-64 instruction tables. Rows are written close to the way the Intel and AMD manuals list
/// them, and are parsed once on first use.
/// <para>
/// Each row is <c>opcode mnemonic operands encodings flags</c>, for example
/// <c>40 (v)pmulld V,H,W 66 VEX.66 EVEX.66.W0{kz,b32}</c>:
/// </para>
/// <list type="bullet">
/// <item><description>
/// <b>Opcode:</b> a byte, optionally followed by <c>+r</c> (register in the low bits), <c>+cc</c>
/// (condition in the low bits, named by <c>{cc}</c> or <c>{zc}</c>), <c>/n</c> (ModRM.reg),
/// <c>=nn</c> (whole ModRM byte), <c>:r</c> (register form) or <c>:m</c> (memory form).
/// </description></item>
/// <item><description>
/// <b>Mnemonic:</b> <c>(v)</c> is dropped for legacy encodings and kept for the others.
/// </description></item>
/// <item><description>
/// <b>Operands:</b> an <see cref="XarchAddressing"/> code and an <see cref="XarchOperandSize"/>
/// letter, or <c>-</c> for none. <c>Rd/Mb</c> gives the register and memory forms different sizes.
/// Legacy encodings have no vvvv field, so they drop <c>H</c> operands.
/// </description></item>
/// <item><description>
/// <b>Encodings:</b> <c>NP</c>, <c>NFx</c>, <c>66</c>, <c>F3</c> or <c>F2</c> for legacy, or
/// <c>VEX</c>, <c>EVEX</c> or <c>XOP</c> followed by a prefix; then a vector length and W. A part
/// that is left out does not matter. A row without an encoding is legacy and accepts any prefix.
/// </description></item>
/// <item><description>
/// <b>Flags:</b> the names given on <see cref="XarchRowFlags"/>, <c>bN</c> for an N-bit broadcast,
/// and <c>nN</c> for an N-byte displacement scale. Flags in braces apply to one encoding.
/// </description></item>
/// </list>
/// The first matching row wins. Lines starting with <c>;</c> are comments.
/// </summary>
internal static partial class XarchTables
{
    /// <summary>The one-byte opcode map.</summary>
    public const int MapOneByte = 0;
    /// <summary>The 0F opcode map.</summary>
    public const int Map0F = 1;
    /// <summary>The 0F 38 opcode map.</summary>
    public const int Map0F38 = 2;
    /// <summary>The 0F 3A opcode map.</summary>
    public const int Map0F3A = 3;
    /// <summary>EVEX map 4, which holds general-purpose instructions promoted by APX.</summary>
    public const int Map4 = 4;
    /// <summary>EVEX map 5, used by the half-precision and BF16 instructions.</summary>
    public const int Map5 = 5;
    /// <summary>EVEX map 6, used by the half-precision and BF16 instructions.</summary>
    public const int Map6 = 6;
    /// <summary>VEX and EVEX map 7.</summary>
    public const int Map7 = 7;
    /// <summary>XOP map 8.</summary>
    public const int Map8 = 8;
    /// <summary>XOP map 9.</summary>
    public const int Map9 = 9;
    /// <summary>XOP map 10.</summary>
    public const int Map10 = 10;
    /// <summary>AMD's 3DNow! instructions, 0F 0F with the opcode after the operands.</summary>
    public const int Map3DNow = 15;

    private const int MapSlots = 16;
    private const int EncodingCount = 4;

    private static readonly string[] Conditions =
        ["o", "no", "b", "ae", "e", "ne", "be", "a", "s", "ns", "p", "np", "l", "ge", "le", "g"];

    // CMPccXADD is documented only with the "not below" and "zero" spellings.
    private static readonly string[] ZeroConditions =
        ["o", "no", "b", "nb", "z", "nz", "be", "nbe", "s", "ns", "p", "np", "l", "nl", "le", "nle"];

    private static readonly List<XarchRow> AllRows = [];
    private static readonly XarchRow[]?[] Index;

    static XarchTables()
    {
        AddGeneralPurpose();
        AddSystem();
        AddX87();
        AddMmx();
        AddSse();
        AddAvx();
        AddFma();
        AddBmi();
        AddCrypto();
        AddOpmask();
        AddAvx512();
        AddAvx10();
        AddFp16();
        AddAmx();
        AddAce();
        AddAmd();
        AddApx();

        var slots = new List<XarchRow>?[EncodingCount * MapSlots * 256];
        foreach (var row in AllRows)
            (slots[Slot(row.Encoding, row.Map, row.Opcode)] ??= []).Add(row);
        Index = Array.ConvertAll(slots, rows => rows?.ToArray());
    }

    /// <summary>Every row, in table order.</summary>
    internal static IReadOnlyList<XarchRow> Rows => AllRows;

    /// <summary>Returns the rows for an opcode, in the order they should be tried.</summary>
    /// <param name="encoding">The encoding space.</param>
    /// <param name="map">The opcode map.</param>
    /// <param name="opcode">The opcode byte.</param>
    public static ReadOnlySpan<XarchRow> Lookup(XarchEncoding encoding, int map, int opcode) =>
        Index[Slot(encoding, map, opcode)];

    private static int Slot(XarchEncoding encoding, int map, int opcode) =>
        ((((int)encoding * MapSlots) + map) * 256) + opcode;

    private static void Add(int map, NativeInstructionCategory category, string rows)
    {
        foreach (var line in rows.AsSpan().EnumerateLines())
        {
            var text = line.Trim();
            if (text.IsEmpty || text[0] == ';') continue;
            AddRow(map, category, text.ToString().Split(' ', StringSplitOptions.RemoveEmptyEntries));
        }
    }

    private static void AddRow(int map, NativeInstructionCategory category, string[] parts)
    {
        var opcodeText = parts[0];
        var opcode = int.Parse(opcodeText.AsSpan(0, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        var selector = opcodeText[2..];

        if (selector.StartsWith("+cc", StringComparison.Ordinal))
        {
            for (var i = 0; i < 16; i++)
            {
                var mnemonic = parts[1].Replace("{cc}", Conditions[i]).Replace("{zc}", ZeroConditions[i]);
                AddEncodings(map, category, opcode + i, selector[3..], mnemonic, parts);
            }

            return;
        }

        if (selector == "+r")
        {
            for (var i = 0; i < 8; i++)
                AddEncodings(map, category, opcode + i, "", parts[1], parts);
            return;
        }

        AddEncodings(map, category, opcode, selector, parts[1], parts);
    }

    private static void AddEncodings(
        int map, NativeInstructionCategory category, int opcode, string selector, string mnemonic, string[] parts)
    {
        var operands = parts[2] == "-" ? [] : Array.ConvertAll(parts[2].Split(','), ParseOperand);
        var firstFlag = 3;
        while (firstFlag < parts.Length && IsEncoding(parts[firstFlag])) firstFlag++;
        var flags = parts[firstFlag..];

        if (firstFlag == 3)
            AllRows.Add(BuildRow(map, category, opcode, selector, mnemonic, operands, "", flags));
        for (var i = 3; i < firstFlag; i++)
            AllRows.Add(BuildRow(map, category, opcode, selector, mnemonic, operands, parts[i], flags));
    }

    private static bool IsEncoding(string part) => char.IsUpper(part[0]) || part.StartsWith("66", StringComparison.Ordinal);

    private static XarchRow BuildRow(
        int map, NativeInstructionCategory category, int opcode, string selector, string mnemonic,
        XarchOperandSpec[] operands, string encodingText, string[] rowFlags)
    {
        var encoding = XarchEncoding.Legacy;
        var prefix = XarchPrefix.Any;
        bool? w = null;
        var lengths = 0;
        var flags = XarchRowFlags.None;
        var broadcast = 0;
        var scale = 0;

        var brace = encodingText.IndexOf('{');
        var encodingFlags = brace < 0 ? [] : encodingText[(brace + 1)..^1].Split(',');
        foreach (var part in (brace < 0 ? encodingText : encodingText[..brace]).Split('.', StringSplitOptions.RemoveEmptyEntries))
        {
            switch (part)
            {
                case "VEX": encoding = XarchEncoding.Vex; break;
                case "EVEX": encoding = XarchEncoding.Evex; break;
                case "XOP": encoding = XarchEncoding.Xop; break;
                case "NP": prefix = XarchPrefix.None; break;
                case "NFx": prefix = XarchPrefix.NoRepeat; break;
                case "66": prefix = XarchPrefix.OperandSize; break;
                case "F3": prefix = XarchPrefix.F3; break;
                case "F2": prefix = XarchPrefix.F2; break;
                case "W0": w = false; break;
                case "W1": w = true; break;
                case "128": lengths |= 16; break;
                case "256": lengths |= 32; break;
                case "512": lengths |= 64; break;
                default: throw new FormatException($"Unknown encoding part '{part}' on {mnemonic}.");
            }
        }

        foreach (var flag in encodingFlags.Concat(rowFlags))
        {
            if (flag.Length > 1 && char.IsAsciiDigit(flag[1]) && flag[0] is 'b' or 'n')
            {
                var value = int.Parse(flag.AsSpan(1), CultureInfo.InvariantCulture);
                if (flag[0] == 'b') broadcast = value / 8;
                else scale = value;
                continue;
            }

            flags |= ParseFlag(flag, mnemonic);
        }

        if (map == Map4) flags |= XarchRowFlags.Promoted;
        if (Array.Exists(operands, o => o.Addressing == XarchAddressing.VectorIndexedMemory)) flags |= XarchRowFlags.SibOnly;
        if (encoding == XarchEncoding.Legacy)
            operands = Array.FindAll(operands, o => o.Addressing != XarchAddressing.VectorVvvv);
        mnemonic = mnemonic.StartsWith("(v)", StringComparison.Ordinal)
            ? encoding == XarchEncoding.Legacy ? mnemonic[3..] : "v" + mnemonic[3..]
            : mnemonic;

        var reg = -1;
        var modRm = -1;
        bool? registerForm = null;
        if (selector.Length > 0)
        {
            switch (selector[0])
            {
                case '/': reg = selector[1] - '0'; selector = selector[2..]; break;
                case '=': modRm = int.Parse(selector.AsSpan(1, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture); selector = ""; break;
            }

            registerForm = selector switch { ":r" => true, ":m" => false, "" => null, _ => throw new FormatException(selector) };
        }

        if (Array.Exists(operands, o => o.RequiresRegister)) registerForm = true;
        if (Array.Exists(operands, o => o.RequiresMemory)) registerForm = false;

        return new XarchRow
        {
            Mnemonic = mnemonic,
            Encoding = encoding,
            Map = map,
            Opcode = opcode,
            Operands = operands,
            Prefix = prefix,
            W = w,
            VectorLengths = lengths,
            Reg = reg,
            ModRm = modRm,
            RegisterForm = registerForm,
            Flags = flags,
            BroadcastSize = broadcast,
            DisplacementScale = scale,
            Category = category == NativeInstructionCategory.Vector && IsScalarFloat(mnemonic, operands)
                ? NativeInstructionCategory.Float
                : category,
            Flow = FlowOf(mnemonic),
            HasModRm = reg >= 0 || modRm >= 0 || registerForm is not null || Array.Exists(operands, o => o.UsesModRm),
            UsesVvvv = Array.Exists(operands, o => o.UsesVvvv),
        };
    }

    private static XarchRowFlags ParseFlag(string flag, string mnemonic) => flag switch
    {
        "d64" => XarchRowFlags.Default64,
        "f64" => XarchRowFlags.Force64,
        "o16" => XarchRowFlags.OperandSize16,
        "o64" => XarchRowFlags.OperandSize64,
        "a32" => XarchRowFlags.AddressSize32,
        "rep" => XarchRowFlags.Repeat,
        "repe" => XarchRowFlags.RepeatWhileEqual,
        "nob" => XarchRowFlags.NoExtendedRegister,
        "reg" => XarchRowFlags.IgnoresMod,
        "rip" => XarchRowFlags.RipRelativeOnly,
        "norip" => XarchRowFlags.NoRipRelative,
        "sib" => XarchRowFlags.SibOnly,
        "k" => XarchRowFlags.Mask,
        "kz" => XarchRowFlags.Mask | XarchRowFlags.Zeroing,
        "k!" => XarchRowFlags.Mask | XarchRowFlags.MaskRequired,
        "er" => XarchRowFlags.Rounding,
        "sae" => XarchRowFlags.SuppressExceptions,
        "noer" => XarchRowFlags.IgnoresRounding,
        "norex2" => XarchRowFlags.NoRex2,
        "rex2" => XarchRowFlags.Rex2Only,
        "ds" => XarchRowFlags.ImplicitMemory,
        "nosize" => XarchRowFlags.NoSizePrefix,
        "diff" => XarchRowFlags.DistinctDestination,
        "diff!" => XarchRowFlags.DistinctRegisters,
        "norsp" => XarchRowFlags.NoStackPointer,
        "gpr" => XarchRowFlags.Promoted,
        "nd" => XarchRowFlags.NewDestination,
        "nd!" => XarchRowFlags.NewDestinationRequired,
        "nf" => XarchRowFlags.NoFlags,
        "nf!" => XarchRowFlags.NoFlagsRequired,
        "zu" => XarchRowFlags.ZeroUpper,
        "scc" => XarchRowFlags.SourceCondition,
        _ => throw new FormatException($"Unknown flag '{flag}' on {mnemonic}."),
    };

    private static XarchOperandSpec ParseOperand(string text)
    {
        var slash = text.IndexOf('/');
        if (slash > 0)
        {
            var register = ParseOperand(text[..slash]);
            var addressing = register.Addressing switch
            {
                XarchAddressing.GprRm => XarchAddressing.GprOrMemory,
                XarchAddressing.VectorRm => XarchAddressing.VectorOrMemory,
                _ => throw new FormatException(text),
            };
            return register with { Addressing = addressing, MemorySize = ParseOperand(text[(slash + 1)..]).Size };
        }

        switch (text)
        {
            case "rAX": return new(XarchAddressing.Accumulator, XarchOperandSize.OperandSize, XarchOperandSize.None);
            case "eAX": return new(XarchAddressing.Accumulator, XarchOperandSize.OperandSizeMax32, XarchOperandSize.None);
            case "STi": return new(XarchAddressing.X87Rm, XarchOperandSize.Tbyte, XarchOperandSize.None);
            case "I4": return new(XarchAddressing.ImmediateLowNibble, XarchOperandSize.Byte, XarchOperandSize.None);
        }

        if (text[0] is '1' || char.IsAsciiLetterLower(text[0]))
            return new(XarchAddressing.Fixed, XarchOperandSize.None, XarchOperandSize.None, text);

        var (code, codeLength) = text[0] switch
        {
            'E' => (XarchAddressing.GprOrMemory, 1),
            'R' => (XarchAddressing.GprRm, 1),
            'G' => (XarchAddressing.GprReg, 1),
            'B' when text.StartsWith("BG", StringComparison.Ordinal) => (XarchAddressing.BoundReg, 2),
            'B' when text.StartsWith("BE", StringComparison.Ordinal) => (XarchAddressing.BoundOrMemory, 2),
            'B' => (XarchAddressing.GprVvvv, 1),
            'Z' => (XarchAddressing.GprOpcode, 1),
            'M' => (XarchAddressing.Memory, 1),
            'X' => (XarchAddressing.VectorIndexedMemory, 1),
            'O' => (XarchAddressing.MemoryOffset, 1),
            'V' => (XarchAddressing.VectorReg, 1),
            'W' => (XarchAddressing.VectorOrMemory, 1),
            'U' => (XarchAddressing.VectorRm, 1),
            'H' => (XarchAddressing.VectorVvvv, 1),
            'L' => (XarchAddressing.VectorImmediate, 1),
            'P' => (XarchAddressing.MmxReg, 1),
            'Q' => (XarchAddressing.MmxOrMemory, 1),
            'N' => (XarchAddressing.MmxRm, 1),
            'S' => (XarchAddressing.SegmentReg, 1),
            'C' => (XarchAddressing.ControlReg, 1),
            'D' => (XarchAddressing.DebugReg, 1),
            'K' => (text[1] switch
            {
                'G' => XarchAddressing.MaskReg,
                'E' => XarchAddressing.MaskOrMemory,
                'R' => XarchAddressing.MaskRm,
                'H' => XarchAddressing.MaskVvvv,
                _ => throw new FormatException(text),
            }, 2),
            'T' => (text[1] switch
            {
                'G' => XarchAddressing.TileReg,
                'R' => XarchAddressing.TileRm,
                'H' => XarchAddressing.TileVvvv,
                _ => throw new FormatException(text),
            }, 2),
            'I' when text.StartsWith("Is", StringComparison.Ordinal) => (XarchAddressing.SignedImmediate, 2),
            'I' => (XarchAddressing.Immediate, 1),
            'J' when text.StartsWith("JA", StringComparison.Ordinal) => (XarchAddressing.Absolute, 2),
            'J' => (XarchAddressing.Relative, 1),
            _ => throw new FormatException($"Unknown operand '{text}'."),
        };

        var isVector = code is XarchAddressing.VectorReg or XarchAddressing.VectorOrMemory
            or XarchAddressing.VectorRm or XarchAddressing.VectorVvvv or XarchAddressing.VectorImmediate;
        var size = text.Length > codeLength ? ParseSize(text[codeLength])
            : isVector ? XarchOperandSize.Vector
            : code == XarchAddressing.MmxOrMemory ? XarchOperandSize.Qword
            : XarchOperandSize.None;
        var index = code == XarchAddressing.VectorIndexedMemory ? ParseSize(text[2]) : XarchOperandSize.None;
        return new(code, size, size, null, index);
    }

    private static XarchOperandSize ParseSize(char size) => size switch
    {
        'b' => XarchOperandSize.Byte,
        'w' => XarchOperandSize.Word,
        'd' => XarchOperandSize.Dword,
        'q' => XarchOperandSize.Qword,
        't' => XarchOperandSize.Tbyte,
        'o' => XarchOperandSize.Xmm,
        'u' => XarchOperandSize.Ymm,
        'g' => XarchOperandSize.Zmm,
        'x' => XarchOperandSize.Vector,
        'h' => XarchOperandSize.HalfVector,
        'c' => XarchOperandSize.QuarterVector,
        'e' => XarchOperandSize.EighthVector,
        'v' => XarchOperandSize.OperandSize,
        'z' => XarchOperandSize.OperandSizeMax32,
        'y' => XarchOperandSize.DwordOrQword,
        'a' => XarchOperandSize.AddressSize,
        'p' => XarchOperandSize.FarPointer,
        _ => throw new FormatException($"Unknown operand size '{size}'."),
    };

    private static NativeFlowKind FlowOf(string mnemonic)
    {
        if (mnemonic is "call" or "callw" or "callf") return NativeFlowKind.Call;
        if (mnemonic is "jmp" or "jmpw" or "jmpf" or "jmpabs") return NativeFlowKind.Jump;
        if (mnemonic[0] == 'j' || mnemonic is "loop" or "loope" or "loopne" or "xbegin") return NativeFlowKind.ConditionalBranch;
        return mnemonic is "ret" or "retw" or "retf" or "retfw" or "retfq" or "iret" or "iretw" or "iretq"
            or "sysret" or "sysretq" or "sysexit" or "sysexitq" or "eretu" or "erets" or "uiret"
            ? NativeFlowKind.Return
            : NativeFlowKind.Sequential;
    }

    /// <summary>Whether a vector instruction works on one floating-point value rather than a packed vector.</summary>
    private static bool IsScalarFloat(string mnemonic, XarchOperandSpec[] operands)
    {
        if (!Array.Exists(operands, o => o.IsVector)) return false;
        var name = mnemonic[0] == 'v' ? mnemonic.AsSpan(1) : mnemonic;
        if (name is "movd" or "movq" or "movw") return true;
        if (name[0] == 'p') return false;
        return name.EndsWith("ss") || name.EndsWith("sd") || name.EndsWith("sh")
            || name.Contains("ss2", StringComparison.Ordinal) || name.Contains("sd2", StringComparison.Ordinal)
            || name.Contains("sh2", StringComparison.Ordinal) || name.StartsWith("cvtsi2") || name.StartsWith("cvtusi2");
    }
}
