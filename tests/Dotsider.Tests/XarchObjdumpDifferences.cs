using System.Globalization;
using System.Text.RegularExpressions;

namespace Dotsider.Tests;

/// <summary>
/// The places where dotsider and objdump differ on purpose. Each entry says why; anything that is
/// not listed here fails the comparison.
/// </summary>
internal static partial class XarchObjdumpComparison
{
    // objdump's name on the left, the manuals' name on the right.
    private static readonly Dictionary<string, string> Spellings = new(StringComparer.Ordinal)
    {
        // Intel writes the 32-bit forms without a suffix.
        ["sysexitd"] = "sysexit",
        ["sysretd"] = "sysret",
        ["xbeginw"] = "xbegin",
        // CMPccXADD is documented only under these condition names.
        ["cmpaexadd"] = "cmpnbxadd",
        ["cmpaxadd"] = "cmpnbexadd",
        ["cmpexadd"] = "cmpzxadd",
        ["cmpnexadd"] = "cmpnzxadd",
        ["cmpgexadd"] = "cmpnlxadd",
        ["cmpgxadd"] = "cmpnlexadd",
        // objdump adds a q when W is set, although only the implied lengths change.
        ["pcmpestriq"] = "pcmpestri",
        ["pcmpestrmq"] = "pcmpestrm",
        ["vpcmpestriq"] = "vpcmpestri",
        ["vpcmpestrmq"] = "vpcmpestrm",
        // VIA's names have no hyphen.
        ["xcrypt-ecb"] = "xcryptecb",
        ["xcrypt-cbc"] = "xcryptcbc",
        ["xcrypt-ctr"] = "xcryptctr",
        ["xcrypt-cfb"] = "xcryptcfb",
        ["xcrypt-ofb"] = "xcryptofb",
        ["xstore-rng"] = "xstore",
        // The specification names the instruction without the element size.
        ["vbitrevb"] = "vbitrev",
    };

    // Pairs that are right only together: objdump's name, then dotsider's for the same bytes.
    private static readonly HashSet<(string Objdump, string Dotsider)> SameInstruction =
    [
        // 66 90 is the two-byte nop, and exchanging a register with itself is one too.
        ("xchg", "nop"),
        // F2 wins over 66.
        ("addsubpd", "addsubps"),
        // AMD's opcode map makes 0F 0D /3 another form of prefetchw.
        ("prefetch", "prefetchw"),
        // Prefixes do not turn the instruction-cache hints into nops.
        ("nop", "prefetchit0"), ("nop", "prefetchit1"),
        // Newer meanings of opcodes that older processors, and objdump, treat as nops.
        ("nop", "chkldtag"), ("nop", "chkldtagr"), ("nop", "chksttag"), ("nop", "chksttagr"),
        ("nop", "rddoitm"), ("nop", "wrdoitm"), ("nop", "setdoitm"),
        ("xsha256", "pauseopt"),
    ];

    // Instructions whose register or memory widths the manuals fix, while objdump goes by the
    // operand-size prefixes. Their registers and addresses still have to agree.
    private static readonly HashSet<string> FixedWidth = new(StringComparer.Ordinal)
    {
        // The source is a 16-bit selector, or r32/m16 for LSL.
        "lldt", "ltr", "lkgs", "verr", "verw", "lsl",
        // The register is r32 unless W is set, or always r32.
        "rdfsbase", "rdgsbase", "wrfsbase", "wrgsbase", "tpause", "umwait", "ud0", "ud1",
        // The upper half of the destination is zero either way.
        "movmskps", "movmskpd", "pmovmskb", "vmovmskps", "vmovmskpd", "vpmovmskb",
        // Far pointers are m16:64 with REX.W.
        "callf", "jmpf", "lfs", "lgs", "lss",
        // Scalar moves use XMM registers whatever the vector length says.
        "vmovss", "vmovsd",
    };

    /// <summary>
    /// Whether objdump cannot tell this instruction from another one: it prints (bad), or the name
    /// that the opcode had before. Only the cases taken from the manuals can notice it is missing.
    /// </summary>
    /// <param name="mnemonic">dotsider's name for the instruction.</param>
    public static bool IsUnknownToObjdump(string mnemonic) =>
        UnknownToObjdump.Contains(mnemonic)
        || SameInstruction.Any(pair => pair.Dotsider == mnemonic)
        || IsWordJump(mnemonic);

    private static bool AreSameInstruction(string theirs, string mine, ReadOnlySpan<byte> slot) =>
        SameInstruction.Contains((theirs, mine))
        || IsWordJump(mine) && mine == theirs + "w"
        // REX.W wins over 66, so these are not the 16-bit forms.
        || mine is "fldenv" or "fnstenv" or "fnsave" or "frstor" && theirs == mine + "w" && HasRexW(slot);

    // Older versions of objdump did not name the 16-bit near forms of conditional jumps.
    private static bool IsWordJump(string mnemonic) => mnemonic is ['j', .., 'w'] and not "jmpw";

    private static bool HasRexW(ReadOnlySpan<byte> slot)
    {
        var start = slot.IndexOfAnyExcept(LegacyPrefixes);
        return slot[start] is >= 0x48 and <= 0x4F || slot[start] == 0xD5 && (slot[start + 1] & 8) != 0;
    }

    private static bool HaveSameOperands(string name, string theirs, string mine, ReadOnlySpan<byte> slot)
    {
        // MOVSXD r16, r/m16. objdump shows a 32-bit source.
        if (name == "movsxd" && WordDestination().IsMatch(theirs))
            theirs = DwordSource().Replace(theirs, m => m.Value switch { "dwordptr" => "wordptr", [.. var number, 'd'] => number + "w", _ => m.Value[1..] });
        if (theirs == mine) return true;

        // The APX manual: REX2.R4 and REX2.B4 are ignored for XMM registers.
        if (slot[slot.IndexOfAnyExcept<byte>(0x66, 0xF2, 0xF3)] == 0xD5)
        {
            // R4 does count for control and debug registers.
            if (name == "mov" && ControlRegister().IsMatch(mine)) return true;
            theirs = HighXmm().Replace(theirs, m => $"xmm{int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) - 16}");
        }

        // The MMX operand stays MMX when 66 is present, and no prefix extends it past mm7.
        if (name == "movdq2q") theirs = XmmDestination().Replace(theirs, MmxOf);
        if (name == "movq2dq") theirs = XmmSource().Replace(theirs, MmxOf);

        // objdump spells out implied operands here, and cuts XBEGIN's target to 16 bits.
        if (name == "xlat") return ImpliedTable().IsMatch(theirs) && mine.Length == 0;
        if (name is "rmpread" or "rmpupdate") return mine.Length == 0;
        if (name == "xbegin" && slot[..slot.IndexOfAnyExcept(LegacyPrefixes)].Contains((byte)0x66))
            return Convert.ToInt64(theirs, 16) == (Convert.ToInt64(mine, 16) & 0xFFFF);
        // MPX addresses: objdump ignores 67, dotsider shows the 32-bit registers.
        if (name.StartsWith("bnd", StringComparison.Ordinal))
            (theirs, mine) = (WithoutWidths(theirs), WithoutWidths(mine.Replace("[eip", "[rip")));
        if (FixedWidth.Contains(name) || name == "mov" && SegmentRegister().IsMatch(theirs))
            (theirs, mine) = (WithoutWidths(theirs), WithoutWidths(mine));
        return theirs == mine;
    }

    private static string MmxOf(Match register) =>
        $"mm{int.Parse(register.Groups[1].Value, CultureInfo.InvariantCulture) & 7}";

    private static string WithoutWidths(string operands)
    {
        operands = PointerSize().Replace(operands, "");
        operands = VectorRegister().Replace(operands, "mm");
        return GeneralRegister().Replace(operands, m => m.Value.TrimStart('r', 'e').TrimEnd('d', 'w'));
    }

    // Instructions dotsider decodes where objdump prints (bad).
    private static readonly HashSet<string> UnknownToObjdump = new(StringComparer.Ordinal)
    {
        // F2 has no meaning on BSF and BSR, so it is ignored.
        "bsf", "bsr",
        // Aliases of the x87 register forms, listed in the AMD manual's opcode map.
        "fcom", "fcomp", "fstp", "fxch",
        // ModRM.rm does not matter for fences, and a register form of 0F 0D is a nop.
        "mfence", "sfence", "nop",
        // An operand-size prefix is ignored.
        "movrs", "rdpru", "vmmcall", "wbinvd",
        // Valid without the repeat prefix that objdump requires.
        "montmul",
        // Newer than objdump, or never added to it.
        "pfrcpv", "pfrsqrtv", "rmpread", "rmpupdate", "rmpquery", "udb", "vpmldsabflydq", "montmul2", "xmodexp", "pauseopt",
        "bext", "bins", "invtag", "lodtagins",
        // ACE and AVX10.3.
        "tilemovrow", "bsrinit", "bsrmovf", "bsrmovh", "bsrmovl", "tilemovcol", "top1pd", "top1ps", "top2bf16ps", "top2phps",
        "top4bssd", "top4bsud", "top4busd", "top4buud", "top4mxbf8ps", "top4mxbhf8ps", "top4mxbssps",
        "top4mxbsups", "top4mxbusps", "top4mxbuups", "top4mxhbf8ps", "top4mxhf8ps", "top8fmxbf4ps",
        "top8fmxnssps", "top8fmxnsups", "top8fmxnusps", "top8fmxnuups", "vbitrev", "vbmacor16x16x16",
        "vbmacxor16x16x16", "vpmovssdb", "vunpackb", "vpinterleavehb", "vpinterleavehw", "vpinterleavelb",
        "vpinterleavelw", "vcvt2bf162bf4s", "vcvt2bf162bf8", "vcvt2bf162bf8s", "vcvt2bf162hf8", "vcvt2bf162hf8s",
        "vcvt2bf162sns", "vcvt2bf162uf8", "vcvt2bf162uf8s", "vcvt2bf162uns", "vcvt2ph2bf4s", "vcvt2ph2sns",
        "vcvt2ph2uns", "vcvtbf162bf4s", "vcvtbf162bf8", "vcvtbf162bf8s", "vcvtbf162hf8", "vcvtbf162hf8s",
        "vcvtbf162sns", "vcvtbf162uf8", "vcvtbf162uf8s", "vcvtbf162uns", "vcvtbf42hf8", "vcvtbf62hf8",
        "vcvtbf82bf16", "vcvtbf82bf4s", "vcvtbf82bf6s", "vcvtbf82ps", "vcvtbiasbf162bf4s", "vcvtbiasbf162bf8",
        "vcvtbiasbf162bf8s", "vcvtbiasbf162hf8", "vcvtbiasbf162hf8s", "vcvtbiasph2bf4s", "vcvtbiasps2bf8",
        "vcvtbiasps2bf8s", "vcvtbiasps2hf8", "vcvtbiasps2hf8s", "vcvthf62hf8", "vcvthf82bf16", "vcvthf82bf4s",
        "vcvthf82hf6s", "vcvthf82ps", "vcvtph2bf4s", "vcvtph2sns", "vcvtph2uns", "vcvtps2bf8", "vcvtps2bf8s",
        "vcvtps2hf8", "vcvtps2hf8s", "vcvtrops2hf8", "vcvtrops2hf8s",
    };

    // Instructions Intel documented and then withdrew. Their opcodes are undefined again.
    private static readonly HashSet<string> Withdrawn = new(StringComparer.Ordinal)
    {
        "t2rpntlvwz0", "t2rpntlvwz0rs", "t2rpntlvwz0rst1", "t2rpntlvwz0t1", "t2rpntlvwz1", "t2rpntlvwz1rs",
        "t2rpntlvwz1rst1", "t2rpntlvwz1t1", "tconjtcmmimfp16ps", "tconjtfp16", "ttcmmimfp16ps", "ttcmmrlfp16ps",
        "ttdpbf16ps", "ttdpfp16ps", "ttmmultf32ps", "ttransposed",
    };

    // The manuals define broadcasts only for elements of 32 and 64 bits, and for half precision.
    private static readonly HashSet<string> WithoutBroadcast = new(StringComparer.Ordinal)
    {
        "vaesdec", "vaesdeclast", "vaesenc", "vaesenclast", "vdbpsadbw", "vgf2p8mulb", "vmovapd", "vmovaps",
        "vmovdqu16", "vmovdqu8", "vmpsadbw", "vpabsb", "vpabsw", "vpacksswb", "vpackuswb", "vpaddb", "vpaddsb",
        "vpaddsw", "vpaddusb", "vpaddusw", "vpaddw", "vpalignr", "vpavgb", "vpavgw", "vpblendmb", "vpblendmw",
        "vpclmulqdq", "vpcmpb", "vpcmpub", "vpcmpuw", "vpcmpw", "vpermb", "vpermi2b", "vpermi2w", "vpermt2b",
        "vpermt2w", "vpermw", "vpmaddubsw", "vpmaddwd", "vpmaxsb", "vpmaxsw", "vpmaxub", "vpmaxuw", "vpminsb",
        "vpminsw", "vpminub", "vpminuw", "vpmulhrsw", "vpmulhuw", "vpmulhw", "vpmullw", "vpopcntb", "vpopcntw",
        "vpsadbw", "vpshldvw", "vpshldw", "vpshrdvw", "vpshrdw", "vpshufb", "vpshufbitqmb", "vpshufhw",
        "vpshuflw", "vpslldq", "vpsllvw", "vpsllw", "vpsravw", "vpsraw", "vpsrldq", "vpsrlvw", "vpsrlw", "vpsubb",
        "vpsubsb", "vpsubsw", "vpsubusb", "vpsubusw", "vpsubw", "vptestmb", "vptestmw", "vptestnmb", "vptestnmw",
        "vpunpckhbw", "vpunpckhwd", "vpunpcklbw", "vpunpcklwd", "vsm4key4", "vsm4rnds4",
        "vbitrev", "vbmacor16x16x16", "vbmacxor16x16x16",
    };

    // Marked NP in the SDM ("the use of 66/F2/F3 prefixes is not allowed"), which objdump accepts anyway.
    // Neither manual gives an opcode for ENCLV; Intel's XED treats it like ENCLS and ENCLU.
    private static readonly HashSet<string> WithoutPrefix = new(StringComparer.Ordinal)
    {
        "enclu", "enclv", "fxrstor", "fxrstor64", "fxsave", "fxsave64", "getsec", "ldmxcsr", "pconfig", "sfence",
        "stac", "stmxcsr", "vmfunc", "vmptrst", "xend", "xgetbv", "xrstors", "xrstors64", "xsavec", "xsavec64",
        "xsaves", "xsaves64", "xsetbv", "xtest",
    };

    // Promoted by APX without a new destination: "EVEX.ND must be set to zero".
    private static readonly HashSet<string> WithoutNewDestination = new(StringComparer.Ordinal)
    {
        "aadd", "aand", "aor", "axor", "crc32", "div", "enqcmd", "enqcmds", "idiv", "imul", "invept", "invpcid",
        "invvpid", "lzcnt", "movbe", "movdir64b", "movdiri", "movrs", "mul", "popcnt", "tzcnt", "urdmsr", "uwrmsr",
        "wrssd", "wrssq", "wrussd", "wrussq",
    };

    // Instructions that take no opmask. objdump prints one from the aaa field anyway.
    private static readonly HashSet<string> WithoutMask = new(StringComparer.Ordinal)
    {
        "tcvtrowd2ps", "tcvtrowps2bf16h", "tcvtrowps2bf16l", "tcvtrowps2phh", "tcvtrowps2phl", "tilemovrow",
        "vcomisbf16", "vcomisd", "vcomiss", "vcomxsd", "vcomxsh", "vcomxss", "vmovd", "vmovntdq", "vmovntpd",
        "vmovntps", "vmovw", "vsm4key4", "vsm4rnds4", "vucomisd", "vucomiss", "vucomxsd", "vucomxsh", "vucomxss",
        "uwrmsr", "wrmsrns",
        "vbmacor16x16x16", "vbmacxor16x16x16",
    };

    /// <summary>
    /// Returns whether the manuals make an encoding undefined although objdump prints it.
    /// </summary>
    /// <param name="name">The mnemonic.</param>
    /// <param name="operands">The operands in dotsider's form.</param>
    /// <param name="text">objdump's own text.</param>
    /// <param name="slot">The encoding and what follows it.</param>
    private static bool IsAcceptedByObjdumpOnly(string name, string operands, string text, ReadOnlySpan<byte> slot)
    {
        if (Withdrawn.Contains(name)) return true;
        // Prefixes with nothing after them.
        if (operands.Length == 0 && name is "data16" or "rex2" or "repz" or "repnz") return true;
        if (text.Contains("BCST", StringComparison.Ordinal))
        {
            if (WithoutBroadcast.Contains(name)) return true;
        }

        if (HasUndefinedField(name, slot)) return true;

        if (operands.Contains("{k", StringComparison.Ordinal)
            && (WithoutMask.Contains(name) || name.StartsWith("cmov", StringComparison.Ordinal) || name.StartsWith("cfcmov", StringComparison.Ordinal)))
        {
            return true;
        }

        // The Knights Landing and Knights Mill instructions exist only with 512-bit vectors.
        if (name is "vexp2ps" or "vexp2pd" or "vrcp28ps" or "vrcp28pd" or "vrsqrt28ps" or "vrsqrt28pd"
            or "v4fmaddps" or "v4fnmaddps" or "vp4dpwssd" or "vp4dpwssds")
        {
            return !operands.Contains("zmm", StringComparison.Ordinal);
        }

        return name switch
        {
            // CS can be read but not loaded.
            "mov" => operands.StartsWith("cs,", StringComparison.Ordinal),
            // Registers only.
            "push2" or "push2p" or "pop2" or "pop2p" => operands.Contains('['),
            // No exceptions to suppress.
            "vcomisbf16" or "vp2intersectd" or "vp2intersectq" => operands.Contains("sae", StringComparison.Ordinal),
            _ => false
        };
    }

    // Returns whether a prefix or opcode field has a value that the manuals do not give the
    // instruction. objdump does not look at these fields.
    private static bool HasUndefinedField(string name, ReadOnlySpan<byte> slot)
    {
        var start = slot.IndexOfAnyExcept(LegacyPrefixes);
        var code = slot[start..];
        switch (code[0])
        {
            case 0xC4 or 0x8F when (code[1] & 0x1F) != 0:
            {
                var map = code[1] & 0x1F;
                var pp = code[2] & 3;
                var is256 = (code[2] & 4) != 0;
                return name switch
                {
                    // VEX.0F with no 66, F3 or F2, which the SDM defines as pp = 0.
                    "vldmxcsr" or "vstmxcsr" or "vzeroall" or "vzeroupper" => pp != 0,
                    // VEX.128 only.
                    _ when name.StartsWith("cmp", StringComparison.Ordinal) && name.EndsWith("xadd", StringComparison.Ordinal) => is256,
                    // XOP.L is 0.
                    "bextr" => is256,
                    // 0F38 49 !(11):000:bbb.
                    "ldtilecfg" or "sttilecfg" => RegOf(code[4]) != 0,
                    // Map 5 in the ISE reference.
                    "tdpbf8ps" or "tdpbhf8ps" or "tdphbf8ps" or "tdphf8ps" => map == 7,
                    _ => false
                };
            }

            case 0x62:
            {
                var isMap4 = (code[1] & 7) == 4;
                var pp = code[2] & 3;
                var w = code[2] >> 7;
                var hasNewDestination = (code[3] & 0x10) != 0;
                if (isMap4)
                {
                    if (hasNewDestination && WithoutNewDestination.Contains(name)) return true;
                    // NP, and the byte forms have no 66 form either.
                    if (name is "push2" or "push2p") return pp != 0;
                    if (name.StartsWith("ccmp", StringComparison.Ordinal)) return pp != 0 && (code[4] & 1) == 0;
                    // EVEX.LLZ.NP.MAP4.W0 8A.
                    return name == "movrs" && code[4] == 0x8A && w != 0;
                }

                // W0 for single precision and W1 for double.
                if (PackedFloat().Match(name) is { Success: true } packed) return w != (packed.Groups[1].Value == "d" ? 1 : 0);
                return name switch
                {
                    // Documented only with 66.
                    "vpshldw" or "vpshrdw" or "vrsqrt14pd" or "vrsqrt14ps" => pp != 1,
                    "vmovd" => code[4] == 0xD6 && pp != 1,
                    // EVEX.66.0F38.W0 8F.
                    "vpshufbitqmb" => w != 0,
                    // EVEX.0F38.W0 49 !(11):000:bbb.
                    "ldtilecfg" or "sttilecfg" => RegOf(code[5]) != 0,
                    // Documented only with VEX.
                    "vsm3msg1" or "vsm3msg2" => true,
                    _ => false
                };
            }
        }

        // The APX manual: REX2 before any opcode in row 3 of the 0F map is undefined.
        if (code[0] == 0xD5 && (code[1] & 0x80) != 0 && code[2] >> 4 == 3) return true;
        if (WithoutPrefix.Contains(name)) return slot[..start].ContainsAny<byte>(0x66, 0xF2, 0xF3);
        var modRm = code[code[0] == 0xD5 ? 3 : code.IndexOf((byte)0x0F) + 2];
        return name switch
        {
            // 66 0F 78 /0 in the AMD manual.
            "extrq" => RegOf(modRm) != 0,
            // Zhaoxin gives the whole ModRM byte: C0, E8 and F0.
            "sm2" or "sm3" or "sm4" => (modRm & 7) != 0,
            _ => false
        };
    }

    private static int RegOf(byte modRm) => modRm >> 3 & 7;

    private static ReadOnlySpan<byte> LegacyPrefixes => [0x64, 0x65, 0x66, 0x67, 0xF2, 0xF3];

    [GeneratedRegex(@"^(?:[^er]|r\d+w)")]
    private static partial Regex WordDestination();
    [GeneratedRegex(@"(?<=,)(?:dwordptr|e\w\w$|r\d+d$)")]
    private static partial Regex DwordSource();
    [GeneratedRegex(@"^xmm(\d+)")]
    private static partial Regex XmmDestination();
    [GeneratedRegex(@"xmm(\d+)$")]
    private static partial Regex XmmSource();
    [GeneratedRegex("^v(?:add|andn?|div|max|min|mov[ahlu]|movnt|mul|or|shuf|sqrt|sub|unpck[hl]|xor)p([sd])$")]
    private static partial Regex PackedFloat();
}
