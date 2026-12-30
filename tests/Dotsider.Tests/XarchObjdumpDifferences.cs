using System.Globalization;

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
        // REX.W wins over 66, so these are not the 16-bit forms.
        ("fldenvw", "fldenv"), ("fnstenvw", "fnstenv"), ("fnsavew", "fnsave"), ("frstorw", "frstor"),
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
        // MOVSXD r16, r/m16.
        "movsxd",
        // Far pointers are m16:64 with REX.W.
        "callf", "jmpf", "lfs", "lgs", "lss",
        // Scalar moves use XMM registers whatever the vector length says.
        "vmovss", "vmovsd",
        // The MMX operand stays MMX when 66 is present too.
        "movdq2q", "movq2dq",
    };

    private static bool AreSameInstruction(string theirs, string mine) =>
        SameInstruction.Contains((theirs, mine))
        // Older versions of objdump did not name the 16-bit near forms of conditional jumps.
        || mine[0] == 'j' && mine == theirs + "w";

    private static bool HaveSameOperands(string name, string theirs, string mine, ReadOnlySpan<byte> slot)
    {
        if (theirs == mine) return true;

        // The APX manual: REX2.R4 and REX2.B4 are ignored for XMM registers.
        if (slot[slot.IndexOfAnyExcept<byte>(0x66, 0xF2, 0xF3)] == 0xD5)
        {
            // objdump takes these for XMM moves altogether.
            if (name is "movdq2q" or "movq2dq") return true;
            // R4 does count for control and debug registers.
            if (name == "mov" && ControlRegister().IsMatch(mine)) return true;
            theirs = HighXmm().Replace(theirs, m => $"xmm{int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) - 16}");
        }

        // objdump spells out implied operands here, and cuts XBEGIN's target to 16 bits.
        if (name == "xlat") return ImpliedTable().IsMatch(theirs) && mine.Length == 0;
        if (name is "rmpread" or "rmpupdate") return mine.Length == 0;
        if (name == "xbegin" && slot[0] == 0x66) return true;
        // MPX addresses: objdump ignores 67, dotsider shows the 32-bit registers.
        if (name.StartsWith("bnd", StringComparison.Ordinal)) (theirs, mine) = (WithoutWidths(theirs), WithoutWidths(mine));
        if (FixedWidth.Contains(name) || name == "mov" && SegmentRegister().IsMatch(theirs))
            (theirs, mine) = (WithoutWidths(theirs), WithoutWidths(mine));
        return theirs == mine;
    }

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
        // VEX.B does not extend an opmask register.
        "kmovb",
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

    // Instructions that take no opmask. objdump prints one from the aaa field anyway.
    private static readonly HashSet<string> WithoutMask = new(StringComparer.Ordinal)
    {
        "tcvtrowd2ps", "tcvtrowps2bf16h", "tcvtrowps2bf16l", "tcvtrowps2phh", "tcvtrowps2phl", "tilemovrow",
        "vcomisbf16", "vcomisd", "vcomiss", "vcomxsd", "vcomxsh", "vcomxss", "vmovd", "vmovntdq", "vmovntpd",
        "vmovntps", "vmovw", "vsm4key4", "vsm4rnds4", "vucomisd", "vucomiss", "vucomxsd", "vucomxsh", "vucomxss",
        "wrmsrns",
        "vbmacor16x16x16", "vbmacxor16x16x16",
    };

    /// <summary>
    /// Returns whether the manuals make an encoding undefined although objdump prints it.
    /// </summary>
    /// <param name="name">The mnemonic.</param>
    /// <param name="operands">The operands in dotsider's form.</param>
    /// <param name="text">objdump's own text.</param>
    /// <param name="isEvex">Whether the encoding starts with an EVEX prefix.</param>
    private static bool IsAcceptedByObjdumpOnly(string name, string operands, string text, bool isEvex)
    {
        if (Withdrawn.Contains(name)) return true;
        // Prefixes with nothing after them.
        if (operands.Length == 0 && name is "data16" or "rex2" or "repz" or "repnz") return true;
        if (text.Contains("BCST", StringComparison.Ordinal))
        {
            if (WithoutBroadcast.Contains(name)) return true;
            // objdump ignores EVEX.W on the packed arithmetic instructions, and shows it as the element size.
            if (name.EndsWith("pd", StringComparison.Ordinal) && operands.Contains("dwordptr", StringComparison.Ordinal)
                || name.EndsWith("ps", StringComparison.Ordinal) && operands.Contains("qwordptr", StringComparison.Ordinal))
            {
                return true;
            }
        }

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
            // Documented only with VEX.
            "vsm3msg1" or "vsm3msg2" => isEvex,
            _ => false
        };
    }
}
