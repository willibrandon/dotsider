namespace Dotsider.Tests;

/// <summary>Tests that the x86-64 disassembler decodes the general-purpose instructions to the names and operands in the vendor manuals.</summary>
[TestClass]
public class XarchGeneralPurposeTests
{
    /// <summary>Decodes instructions whose operands are implied, which show a 16-bit operand size in the name.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("669C", "pushfw", "")]
    [DataRow("669D", "popfw", "")]
    [DataRow("66C8100001", "enterw", "0x10, 0x1")]
    [DataRow("66C9", "leavew", "")]
    [DataRow("66C21000", "retw", "0x10")]
    [DataRow("66C3", "retw", "")]
    [DataRow("66CA1000", "retfw", "0x10")]
    [DataRow("66CB", "retfw", "")]
    [DataRow("66CF", "iretw", "")]
    [DataRow("9C", "pushf", "")]
    [DataRow("9D", "popf", "")]
    [DataRow("C8100001", "enter", "0x10, 0x1")]
    [DataRow("C9", "leave", "")]
    [DataRow("C21000", "ret", "0x10")]
    [DataRow("C3", "ret", "")]
    [DataRow("48CB", "retfq", "")]
    [DataRow("48CF", "iretq", "")]
    [DataRow("CF", "iret", "")]
    [DataRow("66681122", "pushw", "0x2211")]
    [DataRow("666A11", "pushw", "0x11")]
    [DataRow("66E81000", "callw", "0x1014")]
    [DataRow("66E91000", "jmpw", "0x1014")]
    [DataRow("660F801000", "jow", "0x1015")]
    [DataRow("660F811000", "jnow", "0x1015")]
    [DataRow("660F821000", "jbw", "0x1015")]
    [DataRow("660F831000", "jaew", "0x1015")]
    [DataRow("660F841000", "jew", "0x1015")]
    [DataRow("660F851000", "jnew", "0x1015")]
    [DataRow("660F861000", "jbew", "0x1015")]
    [DataRow("660F871000", "jaw", "0x1015")]
    [DataRow("660F881000", "jsw", "0x1015")]
    [DataRow("660F891000", "jnsw", "0x1015")]
    [DataRow("660F8A1000", "jpw", "0x1015")]
    [DataRow("660F8B1000", "jnpw", "0x1015")]
    [DataRow("660F8C1000", "jlw", "0x1015")]
    [DataRow("660F8D1000", "jgew", "0x1015")]
    [DataRow("660F8E1000", "jlew", "0x1015")]
    [DataRow("660F8F1000", "jgw", "0x1015")]
    [DataRow("66FF10", "call", "word ptr [rax]")]
    [DataRow("66FF30", "push", "word ptr [rax]")]
    [DataRow("6669C11122", "imul", "ax, cx, 0x2211")]
    public void Decode_OperandSizeInName(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the double shifts and compare-and-exchange instructions.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("0FA4C108", "shld", "ecx, eax, 0x8")]
    [DataRow("0FA5C1", "shld", "ecx, eax, cl")]
    [DataRow("480FACC108", "shrd", "rcx, rax, 0x8")]
    [DataRow("660FADC1", "shrd", "cx, ax, cl")]
    [DataRow("0FC70F", "cmpxchg8b", "qword ptr [rdi]")]
    [DataRow("480FC70F", "cmpxchg16b", "xmmword ptr [rdi]")]
    [DataRow("F00FC70F", "lock cmpxchg8b", "qword ptr [rdi]")]
    [DataRow("480FB111", "cmpxchg", "qword ptr [rcx], rdx")]
    [DataRow("0FC1C1", "xadd", "ecx, eax")]
    public void Decode_DoubleShiftAndExchange(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes MOVBE, MOVNTI and every operand size of CRC32.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("0F38F001", "movbe", "eax, dword ptr [rcx]")]
    [DataRow("660F38F001", "movbe", "ax, word ptr [rcx]")]
    [DataRow("480F38F101", "movbe", "qword ptr [rcx], rax")]
    [DataRow("0FC301", "movnti", "dword ptr [rcx], eax")]
    [DataRow("480FC301", "movnti", "qword ptr [rcx], rax")]
    [DataRow("F20F38F0C1", "crc32", "eax, cl")]
    [DataRow("F20F38F1C1", "crc32", "eax, ecx")]
    [DataRow("66F20F38F1C1", "crc32", "eax, cx")]
    [DataRow("F2480F38F0C1", "crc32", "rax, cl")]
    [DataRow("F2480F38F1C1", "crc32", "rax, rcx")]
    public void Decode_MoveAndChecksum(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the random-number and processor-ID instructions.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("0FC7F1", "rdrand", "ecx")]
    [DataRow("660FC7F1", "rdrand", "cx")]
    [DataRow("480FC7F1", "rdrand", "rcx")]
    [DataRow("0FC7F9", "rdseed", "ecx")]
    [DataRow("480FC7F9", "rdseed", "rcx")]
    [DataRow("F30FC7F9", "rdpid", "rcx")]
    public void Decode_RandomAndProcessorId(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the instructions that always fault.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("0F0B", "ud2", "")]
    [DataRow("0FB9C1", "ud1", "eax, ecx")]
    [DataRow("0FFFC1", "ud0", "eax, ecx")]
    [DataRow("D6", "udb", "")]
    public void Decode_Undefined(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes pushes and pops of FS and GS.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("0FA0", "push", "fs")]
    [DataRow("0FA1", "pop", "fs")]
    [DataRow("0FA8", "push", "gs")]
    [DataRow("0FA9", "pop", "gs")]
    [DataRow("660FA0", "pushw", "fs")]
    [DataRow("660FA1", "popw", "fs")]
    public void Decode_SegmentStack(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the bit counts and scans that a prefix tells apart.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("F30FB8C1", "popcnt", "eax, ecx")]
    [DataRow("F30FBCC1", "tzcnt", "eax, ecx")]
    [DataRow("F30FBDC1", "lzcnt", "eax, ecx")]
    [DataRow("0FBCC1", "bsf", "eax, ecx")]
    [DataRow("0FBDC1", "bsr", "eax, ecx")]
    [DataRow("F3480FB8C1", "popcnt", "rax, rcx")]
    public void Decode_BitCounts(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes moves with absolute addresses and segment registers.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("48A18877665544332211", "mov", "rax, qword ptr [0x1122334455667788]")]
    [DataRow("A21122334455667788", "mov", "byte ptr [0x8877665544332211], al")]
    [DataRow("8ED8", "mov", "ds, ax")]
    [DataRow("8CD8", "mov", "eax, ds")]
    [DataRow("488CD8", "mov", "rax, ds")]
    [DataRow("8C18", "mov", "word ptr [rax], ds")]
    [DataRow("67A111223344", "mov", "eax, dword ptr [0x44332211]")]
    public void Decode_AbsoluteAddressAndSegmentRegister(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes far calls and jumps, and counted branches.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("FF1F", "callf", "fword ptr [rdi]")]
    [DataRow("FF2F", "jmpf", "fword ptr [rdi]")]
    [DataRow("48FF2F", "jmpf", "tbyte ptr [rdi]")]
    [DataRow("48FF1F", "callf", "tbyte ptr [rdi]")]
    [DataRow("E205", "loop", "0x1007")]
    [DataRow("E305", "jrcxz", "0x1007")]
    [DataRow("67E305", "jecxz", "0x1008")]
    public void Decode_Flow(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);
}
