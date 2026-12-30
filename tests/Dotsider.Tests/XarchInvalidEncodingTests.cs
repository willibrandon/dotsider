using Dotsider.Core.Analysis.Disasm;
using Dotsider.Core.Analysis.Models;

namespace Dotsider.Tests;

/// <summary>Tests that the x86-64 disassembler rejects bytes that the vendor manuals do not define.</summary>
[TestClass]
public class XarchInvalidEncodingTests
{
    /// <summary>Verifies that opcodes and forms that raise an invalid-opcode fault are not decoded.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("06", DisplayName = "push es, which 64-bit mode removed")]
    [DataRow("9A00000000", DisplayName = "far call with an immediate address")]
    [DataRow("8DC0", DisplayName = "lea of a register")]
    [DataRow("0FC7C8", DisplayName = "cmpxchg8b of a register")]
    [DataRow("8EC8", DisplayName = "mov to cs")]
    [DataRow("8EF0", DisplayName = "mov to a seventh segment register")]
    [DataRow("FFF8", DisplayName = "undefined FF /7")]
    [DataRow("C6C8", DisplayName = "undefined C6 /1")]
    [DataRow("0FBAC005", DisplayName = "undefined 0F BA /0")]
    [DataRow("0F01D2", DisplayName = "undefined 0F 01 D2")]
    [DataRow("0F0FC100", DisplayName = "undefined 3DNow! opcode")]
    [DataRow("66C5F877", DisplayName = "66 before VEX")]
    [DataRow("48C5F877", DisplayName = "REX before VEX")]
    [DataRow("C4E078F2C2", DisplayName = "undefined VEX map 0")]
    [DataRow("62F07C4858CB", DisplayName = "undefined EVEX map 0")]
    [DataRow("62F16C6858CA", DisplayName = "EVEX vector length 3 without rounding")]
    [DataRow("62F1ECC858CB", DisplayName = "EVEX zeroing without a mask")]
    [DataRow("660FAEF8", DisplayName = "sfence with 66")]
    [DataRow("F20F01D0", DisplayName = "xgetbv with F2")]
    [DataRow("C4E17977", DisplayName = "vzeroupper with VEX.pp")]
    [DataRow("62F16D0858CB", DisplayName = "vaddpd with W0")]
    [DataRow("62F47C18F7F2", DisplayName = "promoted div with a new destination")]
    [DataRow("67D500A11122334455667788", DisplayName = "jmpabs with 67")]
    [DataRow("D58037", DisplayName = "getsec with REX2")]
    public void Decode_UndefinedEncoding_IsNotDecoded(string code) => XarchAssert.DoesNotDecode(code);

    /// <summary>Verifies the instructions that are undefined when two registers are the same, or when one is RSP.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("C4E26B5EC9", DisplayName = "tdpbssd tmm1, tmm1, tmm2")]
    [DataRow("C4E2735ECA", DisplayName = "tdpbssd tmm1, tmm2, tmm1")]
    [DataRow("C4E2735ED2", DisplayName = "tdpbssd tmm2, tmm2, tmm1")]
    [DataRow("C4E269900C08", DisplayName = "vpgatherdd xmm1, [rax+xmm1], xmm2")]
    [DataRow("C4E271900C10", DisplayName = "vpgatherdd xmm1, [rax+xmm2], xmm1")]
    [DataRow("C4E269900C10", DisplayName = "vpgatherdd xmm1, [rax+xmm2], xmm2")]
    [DataRow("62F27D49900C08", DisplayName = "vpgatherdd zmm1{k1}, [rax+zmm1]")]
    [DataRow("62F6764856CB", DisplayName = "vfmaddcph zmm1, zmm1, zmm3")]
    [DataRow("62F66F48D6C9", DisplayName = "vfcmulcph zmm1, zmm2, zmm1")]
    [DataRow("62F47418FFF4", DisplayName = "push2 rcx, rsp")]
    [DataRow("62F45C18FFF1", DisplayName = "push2 rsp, rcx")]
    [DataRow("62F474188FC1", DisplayName = "pop2 rcx, rcx")]
    public void Decode_ConflictingRegisters_IsNotDecoded(string code) => XarchAssert.DoesNotDecode(code);

    /// <summary>Verifies that the same instructions decode when their registers are allowed.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("C4E26B5ECB", "tdpbssd", "tmm1, tmm3, tmm2")]
    [DataRow("C4E261900C10", "vpgatherdd", "xmm1, dword ptr [rax+xmm2*1], xmm3")]
    [DataRow("62F27D49900C10", "vpgatherdd", "zmm1{k1}, dword ptr [rax+zmm2*1]")]
    [DataRow("62F66E4856CA", "vfmaddcph", "zmm1, zmm2, zmm2")]
    [DataRow("62F47418FFF1", "push2", "rcx, rcx")]
    public void Decode_AllowedRegisters_IsDecoded(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Verifies that an instruction cut off at any byte is not decoded, and that decoding still ends.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("48B81122334455667788")]
    [DataRow("66480FAFC1")]
    [DataRow("8B8C2510000000")]
    [DataRow("C4E37169C230")]
    [DataRow("62F36D483FCB02")]
    [DataRow("D580AFC1")]
    [DataRow("8FE870CCC202")]
    [DataRow("0F0FC19E")]
    public void Decode_TruncatedInstruction_IsNotDecoded(string code)
    {
        var bytes = Convert.FromHexString(code);
        Assert.HasCount(1, NativeDisassembler.Disassemble(bytes, XarchAssert.Address, NativeArchitecture.X64));
        for (var length = 1; length < bytes.Length; length++)
        {
            var instructions = NativeDisassembler.Disassemble(
                bytes.AsSpan(0, length).ToArray(), XarchAssert.Address, NativeArchitecture.X64);
            Assert.IsTrue(instructions[0].IsFallback, $"The first {length} bytes of {code} are decoded.");
            Assert.AreEqual(length, instructions.Sum(instruction => instruction.Length));
        }
    }

    /// <summary>Verifies that an instruction may have 15 bytes but not 16.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    public void Decode_MoreThanFifteenBytes_IsNotDecoded()
    {
        XarchAssert.DecodesTo(string.Concat(Enumerable.Repeat("66", 14)) + "90", "nop", "");
        XarchAssert.DoesNotDecode(string.Concat(Enumerable.Repeat("66", 15)) + "90");
    }
}
