namespace Dotsider.Tests;

/// <summary>Tests that the x86-64 disassembler decodes the APX encodings to the names and operands in the vendor manuals.</summary>
[TestClass]
public class XarchApxTests
{
    /// <summary>Decodes REX2 prefixes, which reach r16 to r31 and hold the 0F map bit.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("D51101C8", "add", "r24d, ecx")]
    [DataRow("D51901C8", "add", "r24, rcx")]
    [DataRow("D5408BC1", "mov", "r16d, ecx")]
    [DataRow("D59DAFC1", "imul", "r8, r25")]
    [DataRow("D54401C8", "add", "eax, r25d")]
    [DataRow("D508B81122334455667788", "movabs", "rax, 0x8877665544332211")]
    [DataRow("D500A11122334455667788", "jmpabs", "0x8877665544332211")]
    [DataRow("62F4FF08F007", "invtag", "byte ptr [rdi]")]
    [DataRow("62F4FF08F1CA", "lodtagins", "rcx, rdx")]
    [DataRow("62F76C08F5CB10000000", "bins", "ecx, edx, ebx, 0x10")]
    [DataRow("62F7FC08F7CA10000000", "bext", "rcx, rdx, 0x10")]
    [DataRow("D5185C", "popp", "r20")]
    [DataRow("D508C3", "ret", "")]
    [DataRow("D519FFE0", "jmp", "r24")]
    public void Decode_Rex2(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the three-operand forms.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F4741801C8", "add", "ecx, eax, ecx")]
    [DataRow("62F4F41801C8", "add", "rcx, rax, rcx")]
    [DataRow("62F4751801C8", "add", "cx, ax, cx")]
    [DataRow("62F4741883C005", "add", "ecx, eax, 0x5")]
    [DataRow("62F47418FFC0", "inc", "ecx, eax")]
    [DataRow("62F47418D3E0", "shl", "ecx, eax, cl")]
    [DataRow("62F474184FC1", "cmovg", "ecx, eax, ecx")]
    [DataRow("62F47418AF07", "imul", "ecx, eax, dword ptr [rdi]")]
    public void Decode_NewDestination(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the forms that leave the flags alone.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F47C0C01C8", "{nf} add", "eax, ecx")]
    [DataRow("62F4741C01C8", "{nf} add", "ecx, eax, ecx")]
    [DataRow("62F47C0CF7E1", "{nf} mul", "ecx")]
    [DataRow("62F47C0CF5C1", "{nf} lzcnt", "eax, ecx")]
    [DataRow("62F47C0CF4C1", "{nf} tzcnt", "eax, ecx")]
    [DataRow("62F47C0C88C1", "{nf} popcnt", "eax, ecx")]
    [DataRow("62F2740CF2C2", "{nf} andn", "eax, ecx, edx")]
    public void Decode_NoFlags(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes conditional compares and tests with their default flags.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F4040039C8", "ccmpo {dfv=}", "eax, ecx")]
    [DataRow("62F4640539C8", "ccmpne {dfv=of,sf}", "eax, ecx")]
    [DataRow("62F40C0485C8", "cteste {dfv=cf}", "eax, ecx")]
    [DataRow("62F44C0A83F905", "ccmpt {dfv=of,cf}", "ecx, 0x5")]
    [DataRow("62F4040A39C8", "ccmpt {dfv=}", "eax, ecx")]
    public void Decode_ConditionalCompare(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the conditional moves that suppress faults, and the zero-extending sets.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F47C0C44C1", "cfcmove", "ecx, eax")]
    [DataRow("62F474184407", "cmove", "ecx, eax, dword ptr [rdi]")]
    [DataRow("62F47C084407", "cfcmove", "eax, dword ptr [rdi]")]
    [DataRow("62F47F0844C1", "sete", "cl")]
    [DataRow("62F47C1869C105000000", "imulzu", "eax, ecx, 0x5")]
    public void Decode_ConditionalMove(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the paired and hinted pushes and pops.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F47418FFF1", "push2", "rcx, rcx")]
    [DataRow("62F474188FC2", "pop2", "rcx, rdx")]
    [DataRow("62F4F418FFF1", "push2p", "rcx, rcx")]
    [DataRow("62F4F4188FC2", "pop2p", "rcx, rdx")]
    [DataRow("D50850", "pushp", "rax")]
    [DataRow("D50858", "popp", "rax")]
    public void Decode_Stack(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes instructions that APX moves to EVEX to reach the new registers.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62FC7C0860C1", "movbe", "eax, r17d")]
    [DataRow("62F47C0861C1", "movbe", "ecx, eax")]
    [DataRow("62FC7D08F800", "movdir64b", "rax, zmmword ptr [r16]")]
    [DataRow("62EC7C08F0C1", "crc32", "r16d, r17b")]
    [DataRow("62F27D08E007", "cmpoxadd", "dword ptr [rdi], eax, eax")]
    [DataRow("62FA7C08F7C1", "bextr", "eax, r17d, eax")]
    [DataRow("62F17D0890C1", "kmovb", "k0, k1")]
    [DataRow("62F27F084B0418", "tileloadd", "tmm0, [rax+rbx*1]")]
    public void Decode_Promoted(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);
}
