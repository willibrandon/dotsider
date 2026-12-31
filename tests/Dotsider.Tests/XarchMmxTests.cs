namespace Dotsider.Tests;

/// <summary>Tests that the x86-64 disassembler decodes the MMX and 3DNow! instructions to the names and operands in the vendor manuals.</summary>
[TestClass]
public class XarchMmxTests
{
    /// <summary>Decodes the MMX moves in their register and memory forms.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("0F6EC1", "movd", "mm0, ecx")]
    [DataRow("480F6EC1", "movq", "mm0, rcx")]
    [DataRow("0F7EC1", "movd", "ecx, mm0")]
    [DataRow("480F7EC1", "movq", "rcx, mm0")]
    [DataRow("0F6FC1", "movq", "mm0, mm1")]
    [DataRow("0F7F07", "movq", "qword ptr [rdi], mm0")]
    [DataRow("0FE707", "movntq", "qword ptr [rdi], mm0")]
    [DataRow("0FF7C1", "maskmovq", "mm0, mm1")]
    [DataRow("F30FD6C1", "movq2dq", "xmm0, mm1")]
    [DataRow("F20FD6C1", "movdq2q", "mm0, xmm1")]
    public void Decode_Moves(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the packed integer instructions on MMX registers.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("0FFCC1", "paddb", "mm0, mm1")]
    [DataRow("0FEFC1", "pxor", "mm0, mm1")]
    [DataRow("0FF407", "pmuludq", "mm0, qword ptr [rdi]")]
    [DataRow("0F7401", "pcmpeqb", "mm0, qword ptr [rcx]")]
    [DataRow("0F63C1", "packsswb", "mm0, mm1")]
    [DataRow("0F6BC1", "packssdw", "mm0, mm1")]
    [DataRow("0F67C1", "packuswb", "mm0, mm1")]
    [DataRow("0F60C1", "punpcklbw", "mm0, mm1")]
    [DataRow("0F6AC1", "punpckhdq", "mm0, mm1")]
    [DataRow("0FD7C1", "pmovmskb", "eax, mm1")]
    [DataRow("0FE0C1", "pavgb", "mm0, mm1")]
    [DataRow("0F70C11B", "pshufw", "mm0, mm1, 0x1b")]
    [DataRow("0FC4C102", "pinsrw", "mm0, ecx, 0x2")]
    [DataRow("0FC5C102", "pextrw", "eax, mm1, 0x2")]
    [DataRow("0F71D105", "psrlw", "mm1, 0x5")]
    [DataRow("0F73F105", "psllq", "mm1, 0x5")]
    [DataRow("0F3800C1", "pshufb", "mm0, mm1")]
    [DataRow("0F381CC1", "pabsb", "mm0, mm1")]
    [DataRow("0F3A0FC108", "palignr", "mm0, mm1, 0x8")]
    [DataRow("0F77", "emms", "")]
    public void Decode_PackedInteger(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the conversions between MMX and XMM registers.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("0F2AC1", "cvtpi2ps", "xmm0, mm1")]
    [DataRow("660F2AC1", "cvtpi2pd", "xmm0, mm1")]
    [DataRow("0F2CC1", "cvttps2pi", "mm0, xmm1")]
    [DataRow("660F2DC1", "cvtpd2pi", "mm0, xmm1")]
    [DataRow("0F2A07", "cvtpi2ps", "xmm0, qword ptr [rdi]")]
    public void Decode_Conversions(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the 3DNow! instructions, whose opcode follows the operands.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("0F0FC19E", "pfadd", "mm0, mm1")]
    [DataRow("0F0F07B4", "pfmul", "mm0, qword ptr [rdi]")]
    [DataRow("0F0FC1BF", "pavgusb", "mm0, mm1")]
    [DataRow("0F0FC10D", "pi2fd", "mm0, mm1")]
    [DataRow("0F0FC186", "pfrcpv", "mm0, mm1")]
    [DataRow("0F0FC187", "pfrsqrtv", "mm0, mm1")]
    [DataRow("0F0FC1BB", "pswapd", "mm0, mm1")]
    [DataRow("0F0E", "femms", "")]
    public void Decode_ThreeDNow(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);
}
