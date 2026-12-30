namespace Dotsider.Tests;

/// <summary>Tests that the x86-64 disassembler decodes AMD's XOP and FMA4 instructions to the names and operands in the vendor manuals.</summary>
[TestClass]
public class XarchAmdTests
{
    /// <summary>Decodes FMA4 with its fourth register in the immediate.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("C4E37169C230", "vfmaddpd", "xmm0, xmm1, xmm2, xmm3")]
    [DataRow("C4E3F169C230", "vfmaddpd", "xmm0, xmm1, xmm3, xmm2")]
    [DataRow("C4E3716BC230", "vfmaddsd", "xmm0, xmm1, xmm2, xmm3")]
    [DataRow("C4E3F16A0730", "vfmaddss", "xmm0, xmm1, xmm3, dword ptr [rdi]")]
    [DataRow("C4E3715CC230", "vfmaddsubps", "xmm0, xmm1, xmm2, xmm3")]
    [DataRow("C4E3F15FC230", "vfmsubaddpd", "xmm0, xmm1, xmm3, xmm2")]
    [DataRow("C4E37149C231", "vpermil2pd", "xmm0, xmm1, xmm2, xmm3, 0x1")]
    public void Decode_Fma4(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the XOP vector instructions.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("8FE97890C1", "vprotb", "xmm0, xmm1, xmm0")]
    [DataRow("8FE9F09007", "vprotb", "xmm0, xmm1, xmmword ptr [rdi]")]
    [DataRow("8FE878C0C105", "vprotb", "xmm0, xmm1, 0x5")]
    [DataRow("8FE870CCC202", "vpcomb", "xmm0, xmm1, xmm2, 0x2")]
    [DataRow("8FE870A3C230", "vpperm", "xmm0, xmm1, xmm2, xmm3")]
    [DataRow("8FE8F0A2C230", "vpcmov", "xmm0, xmm1, xmm3, xmm2")]
    [DataRow("8FE97880C1", "vfrczps", "xmm0, xmm1")]
    [DataRow("8FE97893C1", "vprotq", "xmm0, xmm1, xmm0")]
    [DataRow("8FE978C1C1", "vphaddbw", "xmm0, xmm1")]
    [DataRow("8FE870B6C230", "vpmadcswd", "xmm0, xmm1, xmm2, xmm3")]
    public void Decode_Xop(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the trailing-bit and profiling instructions.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("8FE97801C9", "blcfill", "eax, ecx")]
    [DataRow("8FE9F801D1", "blsfill", "rax, rcx")]
    [DataRow("8FEA7810C105010000", "bextr", "eax, ecx, 0x105")]
    [DataRow("8FE97812C1", "llwpcb", "ecx")]
    [DataRow("8FEA7012C105000000", "lwpins", "ecx, ecx, 0x5")]
    public void Decode_Tbm(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);
}
