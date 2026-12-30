namespace Dotsider.Tests;

/// <summary>Tests that the x86-64 disassembler decodes the half-precision, BF16 and AVX10 instructions to the names and operands in the vendor manuals.</summary>
[TestClass]
public class XarchHalfPrecisionTests
{
    /// <summary>Decodes the half-precision instructions in maps 5 and 6.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F56C4858CB", "vaddph", "zmm1, zmm2, zmm3")]
    [DataRow("62F56E0858CB", "vaddsh", "xmm1, xmm2, xmm3")]
    [DataRow("62F56C58584801", "vaddph", "zmm1, zmm2, word ptr [rax+0x2]{1to32}")]
    [DataRow("62F56C7859CB", "vmulph", "zmm1, zmm2, zmm3{rz-sae}")]
    [DataRow("62F57C4851CA", "vsqrtph", "zmm1, zmm2")]
    [DataRow("62F57E081008", "vmovsh", "xmm1, word ptr [rax]")]
    [DataRow("62F57D087EC8", "vmovw", "eax, xmm1")]
    [DataRow("62F57D086EC8", "vmovw", "xmm1, eax")]
    [DataRow("62F66D4898CB", "vfmadd132ph", "zmm1, zmm2, zmm3")]
    [DataRow("62F66D08A9CB", "vfmadd213sh", "xmm1, xmm2, xmm3")]
    [DataRow("62F66E4856CB", "vfmaddcph", "zmm1, zmm2, zmm3")]
    [DataRow("62F66F4856CB", "vfcmaddcph", "zmm1, zmm2, zmm3")]
    [DataRow("62F66E0857CB", "vfmaddcsh", "xmm1, xmm2, xmm3")]
    [DataRow("62F36C48C2CB02", "vcmpph", "k1, zmm2, zmm3, 0x2")]
    [DataRow("62F36E08C2CB02", "vcmpsh", "k1, xmm2, xmm3, 0x2")]
    [DataRow("62F37C4866CA05", "vfpclassph", "k1, zmm2, 0x5")]
    [DataRow("62F57C082ECA", "vucomish", "xmm1, xmm2")]
    public void Decode_Fp16(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the half-precision conversions.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F57D485BCA", "vcvtph2dq", "zmm1, ymm2")]
    [DataRow("62F57C485BCA", "vcvtdq2ph", "ymm1, zmm2")]
    [DataRow("62F5FD485ACA", "vcvtpd2ph", "xmm1, zmm2")]
    [DataRow("62F57C485ACA", "vcvtph2pd", "zmm1, xmm2")]
    [DataRow("62F57E487DCA", "vcvtw2ph", "zmm1, zmm2")]
    [DataRow("62F57F487DCA", "vcvtuw2ph", "zmm1, zmm2")]
    [DataRow("62F57E082DCA", "vcvtsh2si", "ecx, xmm2")]
    [DataRow("62F56E082AC9", "vcvtsi2sh", "xmm1, xmm2, ecx")]
    [DataRow("62F57D487BCA", "vcvtph2qq", "zmm1, xmm2")]
    [DataRow("62F67D4813CA", "vcvtph2psx", "zmm1, ymm2")]
    public void Decode_Fp16Convert(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the BF16 instructions of AVX-512 and AVX10.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F27E4872CA", "vcvtneps2bf16", "ymm1, zmm2")]
    [DataRow("62F26F4872CB", "vcvtne2ps2bf16", "zmm1, zmm2, zmm3")]
    [DataRow("62F26E4852CB", "vdpbf16ps", "zmm1, zmm2, zmm3")]
    [DataRow("62F56D4858CB", "vaddbf16", "zmm1, zmm2, zmm3")]
    [DataRow("62F66C4898CB", "vfmadd132bf16", "zmm1, zmm2, zmm3")]
    [DataRow("62F57D082FCA", "vcomisbf16", "xmm1, xmm2")]
    [DataRow("62F37F4866CA05", "vfpclassbf16", "k1, zmm2, 0x5")]
    public void Decode_Bf16(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the AVX10.2 conversions, comparisons and moves.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F27C4874CB", "vcvtbiasph2bf8", "ymm1, zmm0, zmm3")]
    [DataRow("62F26F4874CB", "vcvt2ph2bf8", "zmm1, zmm2, zmm3")]
    [DataRow("62F57F481ECA", "vcvthf82ph", "zmm1, ymm2")]
    [DataRow("62F57C4869CA", "vcvtph2ibs", "zmm1, zmm2")]
    [DataRow("62F57D7869CA", "vcvtps2ibs", "zmm1, zmm2{rz-sae}")]
    [DataRow("62F1FF082ECA", "vucomxsd", "xmm1, xmm2")]
    [DataRow("62F36D4852CB05", "vminmaxps", "zmm1, zmm2, zmm3, 0x5")]
    [DataRow("62F3ED0853CB05", "vminmaxsd", "xmm1, xmm2, xmm3, 0x5")]
    [DataRow("62F17E087ECA", "vmovd", "xmm1, xmm2")]
    [DataRow("62F57E086ECA", "vmovw", "xmm1, xmm2")]
    [DataRow("62F26C4852CB", "vdpphps", "zmm1, zmm2, zmm3")]
    [DataRow("62F57C486DCA", "vcvttps2dqs", "zmm1, zmm2")]
    [DataRow("62F57F486F08", "vmovrsb", "zmm1, zmmword ptr [rax]")]
    [DataRow("62F3ED48DCCB05", "vpmldsabflydq", "zmm1, zmm2, zmm3, 0x5")]
    public void Decode_Avx10(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);
}
