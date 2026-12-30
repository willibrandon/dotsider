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
    public void Decode_UndefinedEncoding_IsNotDecoded(string code) => XarchAssert.DoesNotDecode(code);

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
