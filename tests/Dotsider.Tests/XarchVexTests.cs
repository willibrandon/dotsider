namespace Dotsider.Tests;

/// <summary>Tests that the x86-64 disassembler decodes the VEX-encoded instructions to the names and operands in the vendor manuals.</summary>
[TestClass]
public class XarchVexTests
{
    /// <summary>Decodes scalar and packed forms by their own names.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("C4E2792D07", "vmaskmovpd", "xmm0, xmm0, xmmword ptr [rdi]")]
    [DataRow("C4E2792C07", "vmaskmovps", "xmm0, xmm0, xmmword ptr [rdi]")]
    [DataRow("C4E2792E07", "vmaskmovps", "xmmword ptr [rdi], xmm0, xmm0")]
    [DataRow("C4E2718E07", "vpmaskmovd", "xmmword ptr [rdi], xmm1, xmm0")]
    [DataRow("C4E279978705000000", "vfmsubadd132ps", "xmm0, xmm0, xmmword ptr [rdi+0x5]")]
    [DataRow("C4E2F1A7C2", "vfmsubadd213pd", "xmm0, xmm1, xmm2")]
    [DataRow("C4E27197C2", "vfmsubadd132ps", "xmm0, xmm1, xmm2")]
    [DataRow("C4E2719BC2", "vfmsub132ss", "xmm0, xmm1, xmm2")]
    [DataRow("C4E2F1ADC2", "vfnmadd213sd", "xmm0, xmm1, xmm2")]
    public void Decode_Scalar(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes instructions whose element size comes from W.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("C4E2714607", "vpsravd", "xmm0, xmm1, xmmword ptr [rdi]")]
    [DataRow("C4E2714707", "vpsllvd", "xmm0, xmm1, xmmword ptr [rdi]")]
    [DataRow("C4E2F14707", "vpsllvq", "xmm0, xmm1, xmmword ptr [rdi]")]
    [DataRow("C4E2714507", "vpsrlvd", "xmm0, xmm1, xmmword ptr [rdi]")]
    [DataRow("C4E2F14507", "vpsrlvq", "xmm0, xmm1, xmmword ptr [rdi]")]
    [DataRow("C4E2718C07", "vpmaskmovd", "xmm0, xmm1, xmmword ptr [rdi]")]
    [DataRow("C4E2F18C07", "vpmaskmovq", "xmm0, xmm1, xmmword ptr [rdi]")]
    [DataRow("C4E37122C102", "vpinsrd", "xmm0, xmm1, ecx, 0x2")]
    [DataRow("C4E3F122C102", "vpinsrq", "xmm0, xmm1, rcx, 0x2")]
    [DataRow("C4E37916C102", "vpextrd", "ecx, xmm0, 0x2")]
    [DataRow("C4E3F916C102", "vpextrq", "rcx, xmm0, 0x2")]
    [DataRow("C4E37120C102", "vpinsrb", "xmm0, xmm1, ecx, 0x2")]
    [DataRow("C4E171C4C102", "vpinsrw", "xmm0, xmm1, ecx, 0x2")]
    public void Decode_ElementSize(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the compare-and-add instructions.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("C4E271E007", "cmpoxadd", "dword ptr [rdi], eax, ecx")]
    [DataRow("C4E271E407", "cmpzxadd", "dword ptr [rdi], eax, ecx")]
    [DataRow("C4E2F1E707", "cmpnbexadd", "qword ptr [rdi], rax, rcx")]
    public void Decode_CompareAndAdd(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the VEX forms of the neural-network and multiply-add instructions.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("C4E27150C2", "vpdpbusd", "xmm0, xmm1, xmm2")]
    [DataRow("C4E27350C2", "vpdpbssd", "xmm0, xmm1, xmm2")]
    [DataRow("C4E27251C2", "vpdpbsuds", "xmm0, xmm1, xmm2")]
    [DataRow("C4E271D2C2", "vpdpwusd", "xmm0, xmm1, xmm2")]
    [DataRow("C4E270D3C2", "vpdpwuuds", "xmm0, xmm1, xmm2")]
    [DataRow("C4E2F1B4C2", "vpmadd52luq", "xmm0, xmm1, xmm2")]
    [DataRow("C4E2F1B5C2", "vpmadd52huq", "xmm0, xmm1, xmm2")]
    public void Decode_Integer(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes SHA-512, SM3 and SM4.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("C4E27FCCC1", "vsha512msg1", "ymm0, xmm1")]
    [DataRow("C4E27FCDC1", "vsha512msg2", "ymm0, ymm1")]
    [DataRow("C4E277CBC2", "vsha512rnds2", "ymm0, ymm1, xmm2")]
    [DataRow("C4E270DAC2", "vsm3msg1", "xmm0, xmm1, xmm2")]
    [DataRow("C4E271DAC2", "vsm3msg2", "xmm0, xmm1, xmm2")]
    [DataRow("C4E371DEC204", "vsm3rnds2", "xmm0, xmm1, xmm2, 0x4")]
    [DataRow("C4E272DAC2", "vsm4key4", "xmm0, xmm1, xmm2")]
    [DataRow("C4E273DAC2", "vsm4rnds4", "xmm0, xmm1, xmm2")]
    public void Decode_Crypto(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the conversions to and from smaller floating-point formats.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("C4E27913C1", "vcvtph2ps", "xmm0, xmm1")]
    [DataRow("C4E3791DC104", "vcvtps2ph", "xmm1, xmm0, 0x4")]
    [DataRow("C4E27A72C1", "vcvtneps2bf16", "xmm0, xmm1")]
    [DataRow("C4E279B107", "vbcstnesh2ps", "xmm0, word ptr [rdi]")]
    [DataRow("C4E27AB107", "vbcstnebf162ps", "xmm0, word ptr [rdi]")]
    public void Decode_HalfPrecisionConversion(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the instructions that VEX.L or the register form renames.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("C5F877", "vzeroupper", "")]
    [DataRow("C5FC77", "vzeroall", "")]
    [DataRow("C5F012C2", "vmovhlps", "xmm0, xmm1, xmm2")]
    [DataRow("C5F016C2", "vmovlhps", "xmm0, xmm1, xmm2")]
    [DataRow("C5F01207", "vmovlps", "xmm0, xmm1, qword ptr [rdi]")]
    [DataRow("C5FB10C1", "vmovsd", "xmm0, xmm0, xmm1")]
    [DataRow("C5F310C2", "vmovsd", "xmm0, xmm1, xmm2")]
    [DataRow("C5F8AE17", "vldmxcsr", "dword ptr [rdi]")]
    public void Decode_ZeroAndMove(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the bit-manipulation instructions, including the newer BMI3 pair.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("C4E270F2C2", "andn", "eax, ecx, edx")]
    [DataRow("C4E2F0F2C2", "andn", "rax, rcx, rdx")]
    [DataRow("C4E270F5C1", "bzhi", "eax, ecx, ecx")]
    [DataRow("C4E2F8F3C9", "blsr", "rax, rcx")]
    [DataRow("C4E37BF0C105", "rorx", "eax, ecx, 0x5")]
    [DataRow("C4E778F7C105010000", "bext", "eax, ecx, 0x105")]
    [DataRow("C4E770F5C205010000", "bins", "eax, ecx, edx, 0x105")]
    public void Decode_Bmi(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);
}
