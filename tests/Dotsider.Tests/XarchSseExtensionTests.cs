namespace Dotsider.Tests;

/// <summary>Tests that the x86-64 disassembler decodes the SSE, SHA and Key Locker instructions to the names and operands in the vendor manuals.</summary>
[TestClass]
public class XarchSseExtensionTests
{
    /// <summary>Decodes the element inserts and extracts.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("660FC4C102", "pinsrw", "xmm0, ecx, 0x2")]
    [DataRow("660FC40702", "pinsrw", "xmm0, word ptr [rdi], 0x2")]
    [DataRow("660FC5C102", "pextrw", "eax, xmm1, 0x2")]
    [DataRow("660F3A14C102", "pextrb", "ecx, xmm0, 0x2")]
    [DataRow("660F3A150702", "pextrw", "word ptr [rdi], xmm0, 0x2")]
    [DataRow("660F3A16C102", "pextrd", "ecx, xmm0, 0x2")]
    [DataRow("66480F3A16C102", "pextrq", "rcx, xmm0, 0x2")]
    [DataRow("660F3A20C102", "pinsrb", "xmm0, ecx, 0x2")]
    [DataRow("660F3A22C102", "pinsrd", "xmm0, ecx, 0x2")]
    [DataRow("66480F3A22C102", "pinsrq", "xmm0, rcx, 0x2")]
    [DataRow("660F3A21C102", "insertps", "xmm0, xmm1, 0x2")]
    [DataRow("660F3A17C102", "extractps", "ecx, xmm0, 0x2")]
    public void Decode_InsertAndExtract(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the blends that read XMM0.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("660F3810C1", "pblendvb", "xmm0, xmm1, xmm0")]
    [DataRow("660F3814C1", "blendvps", "xmm0, xmm1, xmm0")]
    [DataRow("660F3815C1", "blendvpd", "xmm0, xmm1, xmm0")]
    public void Decode_ImpliedMask(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the moves whose register and memory forms have different names.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("0F12C1", "movhlps", "xmm0, xmm1")]
    [DataRow("0F16C1", "movlhps", "xmm0, xmm1")]
    [DataRow("0F1207", "movlps", "xmm0, qword ptr [rdi]")]
    [DataRow("0F1607", "movhps", "xmm0, qword ptr [rdi]")]
    [DataRow("660F1207", "movlpd", "xmm0, qword ptr [rdi]")]
    [DataRow("F20F12C1", "movddup", "xmm0, xmm1")]
    [DataRow("F30F12C1", "movsldup", "xmm0, xmm1")]
    [DataRow("F30F16C1", "movshdup", "xmm0, xmm1")]
    [DataRow("0F50C1", "movmskps", "eax, xmm1")]
    [DataRow("660FD607", "movq", "qword ptr [rdi], xmm0")]
    [DataRow("F30F7EC1", "movq", "xmm0, xmm1")]
    [DataRow("660F7EC1", "movd", "ecx, xmm0")]
    [DataRow("66480F6EC1", "movq", "xmm0, rcx")]
    [DataRow("0FAE5F10", "stmxcsr", "dword ptr [rdi+0x10]")]
    public void Decode_Moves(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes conversions that only a prefix tells apart.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("F20FE6C1", "cvtpd2dq", "xmm0, xmm1")]
    [DataRow("F30FE6C1", "cvtdq2pd", "xmm0, xmm1")]
    [DataRow("660FE6C1", "cvttpd2dq", "xmm0, xmm1")]
    [DataRow("F3480F2AC1", "cvtsi2ss", "xmm0, rcx")]
    [DataRow("F20F2DC1", "cvtsd2si", "eax, xmm1")]
    [DataRow("660F5AC1", "cvtpd2ps", "xmm0, xmm1")]
    [DataRow("F30F5BC1", "cvttps2dq", "xmm0, xmm1")]
    public void Decode_Conversions(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the SHA and Key Locker instructions.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("0F38C8C1", "sha1nexte", "xmm0, xmm1")]
    [DataRow("0F38CBC1", "sha256rnds2", "xmm0, xmm1, xmm0")]
    [DataRow("0F3ACCC102", "sha1rnds4", "xmm0, xmm1, 0x2")]
    [DataRow("F30F38DCC1", "loadiwkey", "xmm0, xmm1")]
    [DataRow("F30F38DC07", "aesenc128kl", "xmm0, [rdi]")]
    [DataRow("F30F38DD07", "aesdec128kl", "xmm0, [rdi]")]
    [DataRow("F30F38D807", "aesencwide128kl", "[rdi]")]
    [DataRow("F30F38FAC1", "encodekey128", "eax, ecx")]
    [DataRow("F30F38FBC1", "encodekey256", "eax, ecx")]
    public void Decode_ShaAndKeyLocker(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes AMD's SSE4a instructions.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("F20F78C10405", "insertq", "xmm0, xmm1, 0x4, 0x5")]
    [DataRow("F20F79C1", "insertq", "xmm0, xmm1")]
    [DataRow("660F78C00405", "extrq", "xmm0, 0x4, 0x5")]
    [DataRow("660F79C1", "extrq", "xmm0, xmm1")]
    [DataRow("F20F2B07", "movntsd", "qword ptr [rdi], xmm0")]
    [DataRow("F30F2B07", "movntss", "dword ptr [rdi], xmm0")]
    public void Decode_Sse4a(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);
}
