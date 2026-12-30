namespace Dotsider.Tests;

/// <summary>Tests that the x86-64 disassembler decodes instruction prefixes to the names and operands in the vendor manuals.</summary>
[TestClass]
public class XarchPrefixTests
{
    /// <summary>Decodes segment overrides, on the memory operand or, when that is implied, on the mnemonic.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("64488B042528000000", "mov", "rax, qword ptr fs:[0x28]")]
    [DataRow("65488B4708", "mov", "rax, qword ptr gs:[rdi+0x8]")]
    [DataRow("65A4", "gs movsb", "")]
    [DataRow("64488D07", "lea", "rax, fs:[rdi]")]
    [DataRow("2ED7", "xlat", "")]
    [DataRow("658B042530000000", "mov", "eax, dword ptr gs:[0x30]")]
    [DataRow("36880424", "mov", "byte ptr [rsp], al")]
    public void Decode_Segment(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes repeat prefixes on the instructions that they repeat, and drops them elsewhere.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("F3A4", "rep movsb", "")]
    [DataRow("F348AB", "rep stosq", "")]
    [DataRow("F3A6", "repe cmpsb", "")]
    [DataRow("F2A6", "repne cmpsb", "")]
    [DataRow("F2AE", "repne scasb", "")]
    [DataRow("F3AA", "rep stosb", "")]
    [DataRow("F36E", "rep outsb", "")]
    [DataRow("F301C8", "add", "eax, ecx")]
    [DataRow("F3C3", "rep ret", "")]
    public void Decode_Repeat(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes lock, bound and no-track prefixes.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("F0480FC10F", "lock xadd", "qword ptr [rdi], rcx")]
    [DataRow("F083470801", "lock add", "dword ptr [rdi+0x8], 0x1")]
    [DataRow("F3F00FB10F", "xrelease lock cmpxchg", "dword ptr [rdi], ecx")]
    [DataRow("F28707", "xacquire xchg", "dword ptr [rdi], eax")]
    [DataRow("F2E800000000", "bnd call", "0x1006")]
    [DataRow("F2C3", "bnd ret", "")]
    [DataRow("F27405", "bnd je", "0x1008")]
    [DataRow("3EFF27", "notrack jmp", "qword ptr [rdi]")]
    public void Decode_LockAndBranchHint(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes 32-bit addresses, which use 32-bit register names.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("678B07", "mov", "eax, dword ptr [edi]")]
    [DataRow("678B448B10", "mov", "eax, dword ptr [ebx+ecx*4+0x10]")]
    [DataRow("678B0510000000", "mov", "eax, dword ptr [eip+0x10]")]
    [DataRow("67488D0424", "lea", "rax, [esp]")]
    [DataRow("67AC", "lodsb", "")]
    [DataRow("67F3A4", "rep movsb", "")]
    public void Decode_AddressSize(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes REX.W together with 66, and prefixes in any order.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("66480FAFC1", "imul", "rax, rcx")]
    [DataRow("6648C7C100000000", "mov", "rcx, 0x0")]
    [DataRow("664801C8", "add", "rax, rcx")]
    [DataRow("6666662E0F1F840000000000", "nop", "word ptr [rax+rax*1]")]
    [DataRow("486601C8", "add", "ax, cx")]
    [DataRow("6690", "nop", "")]
    [DataRow("678B0425F0FFFFFF", "mov", "eax, dword ptr [0xfffffff0]")]
    [DataRow("8B0425F0FFFFFF", "mov", "eax, dword ptr [0xfffffffffffffff0]")]
    [DataRow("4190", "xchg", "r8d, eax")]
    [DataRow("F390", "pause", "")]
    [DataRow("F34190", "pause", "")]
    public void Decode_OperandSize(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes each form of base, index, scale and displacement.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("8B0424", "mov", "eax, dword ptr [rsp]")]
    [DataRow("8B0C2510000000", "mov", "ecx, dword ptr [0x10]")]
    [DataRow("8B0C6510000000", "mov", "ecx, dword ptr [0x10]")]
    [DataRow("8B4500", "mov", "eax, dword ptr [rbp]")]
    [DataRow("418B4500", "mov", "eax, dword ptr [r13]")]
    [DataRow("428B0CA0", "mov", "ecx, dword ptr [rax+r12*4]")]
    [DataRow("438B0CAC", "mov", "ecx, dword ptr [r12+r13*4]")]
    [DataRow("8B0D10000000", "mov", "ecx, dword ptr [rip+0x10]")]
    [DataRow("8B8F00FFFFFF", "mov", "ecx, dword ptr [rdi-0x100]")]
    [DataRow("8B0C20", "mov", "ecx, dword ptr [rax]")]
    public void Decode_Address(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);
}
