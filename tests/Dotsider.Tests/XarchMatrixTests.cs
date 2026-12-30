namespace Dotsider.Tests;

/// <summary>Tests that the x86-64 disassembler decodes the AMX and ACE instructions to the names and operands in the vendor manuals.</summary>
[TestClass]
public class XarchMatrixTests
{
    /// <summary>Decodes the tile instructions.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("C4E2784907", "ldtilecfg", "[rdi]")]
    [DataRow("C4E2794907", "sttilecfg", "[rdi]")]
    [DataRow("C4E27849C0", "tilerelease", "")]
    [DataRow("C4E27B49C8", "tilezero", "tmm1")]
    [DataRow("C4E27B4B0C18", "tileloadd", "tmm1, [rax+rbx*1]")]
    [DataRow("C4E2794B0C18", "tileloaddt1", "tmm1, [rax+rbx*1]")]
    [DataRow("C4E27A4B0C18", "tilestored", "[rax+rbx*1], tmm1")]
    [DataRow("C4E27B4A0C18", "tileloaddrs", "tmm1, [rax+rbx*1]")]
    [DataRow("C4E26B5EC1", "tdpbssd", "tmm0, tmm1, tmm2")]
    [DataRow("C4E2695EC1", "tdpbusd", "tmm0, tmm1, tmm2")]
    [DataRow("C4E26A5CC1", "tdpbf16ps", "tmm0, tmm1, tmm2")]
    [DataRow("C4E26B5CC1", "tdpfp16ps", "tmm0, tmm1, tmm2")]
    [DataRow("C4E2796CCA", "tcmmimfp16ps", "tmm1, tmm2, tmm0")]
    public void Decode_Tile(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the moves between tile rows and vectors.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F27D484ACA", "tilemovrow", "zmm1, tmm2, eax")]
    [DataRow("62F37D4807CA05", "tilemovrow", "zmm1, tmm2, 0x5")]
    [DataRow("62F27E484ACA", "tcvtrowd2ps", "zmm1, tmm2, eax")]
    [DataRow("62F27F486DCA", "tcvtrowps2bf16h", "zmm1, tmm2, eax")]
    [DataRow("62F2FD484ACA", "tilemovrow", "tmm1, zmm2, eax")]
    [DataRow("62F3FD482FCA05", "tilemovcol", "tmm1, zmm2, 0x5")]
    public void Decode_TileRow(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the outer products and block-scale moves of ACE.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("C4E2FB49C0", "bsrinit", "")]
    [DataRow("62F26E485CCA", "top2bf16ps", "tmm1, zmm2, zmm2")]
    [DataRow("62F26C485ECA", "top4buud", "tmm1, zmm2, zmm2")]
    [DataRow("62F26F485ECA", "top4bssd", "tmm1, zmm2, zmm2")]
    [DataRow("62F36C488DCA05", "top4mxbf8ps", "tmm1, zmm2, zmm2, 0x5")]
    [DataRow("62F36F488FCA05", "top4mxbssps", "tmm1, zmm2, zmm2, 0x5")]
    [DataRow("62F36F488ECA05", "top8fmxnssps", "tmm1, zmm2, zmm2, 0x5")]
    [DataRow("62F26C4848CA", "top1ps", "tmm1, zmm2, zmm2")]
    [DataRow("62F6EC4895C3", "bsrmovf", "bsr0, zmm2, zmm3")]
    [DataRow("62F6FF4895C2", "bsrmovh", "bsr0, zmm2")]
    [DataRow("62F67E489500", "bsrmovl", "zmmword ptr [rax], bsr0")]
    public void Decode_OuterProduct(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the conversions to and from 4-, 6- and 8-bit formats, and the unpacking instructions.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F57E4839CA", "vcvtps2bf8", "xmm1, zmm2")]
    [DataRow("62F57C4836CA", "vcvthf82ps", "zmm1, xmm2")]
    [DataRow("62F5FC4836CA", "vcvtbf82ps", "zmm1, xmm2")]
    [DataRow("62F57C4837CA", "vcvtbf42hf8", "zmm1, ymm2")]
    [DataRow("62F57E483DCA", "vcvthf82bf4s", "ymm2, zmm1")]
    [DataRow("62F57E483CCA", "vcvthf82hf6s", "zmm2, zmm1")]
    [DataRow("62F57E4876CA", "vcvtph2bf4s", "xmm1, zmm2")]
    [DataRow("62F56F4877CB", "vcvt2ph2sns", "ymm1, zmm2, zmm3")]
    [DataRow("62F5FE4818CA", "vcvtbf162hf8", "ymm1, zmm2")]
    [DataRow("62F5FF481FCA", "vcvtbf82bf16", "zmm1, ymm2")]
    [DataRow("62F37C483DCA05", "vunpackb", "zmm1, zmm2, 0x5")]
    [DataRow("62F27E4841CA", "vpmovssdb", "xmm2, zmm1")]
    [DataRow("62F66D4860CB", "vpinterleavelb", "zmm1, zmm2, zmm3")]
    [DataRow("62F66D4869CB", "vpinterleavehw", "zmm1, zmm2, zmm3")]
    public void Decode_SmallFormats(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the bit-matrix products and bit reversal.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F66C4880CB", "vbmacor16x16x16", "zmm1, zmm2, zmm3")]
    [DataRow("62F6EC2880CB", "vbmacxor16x16x16", "ymm1, ymm2, ymm3")]
    [DataRow("62F67CC981CA", "vbitrev", "zmm1{k1}{z}, zmm2")]
    public void Decode_BitMatrix(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);
}
