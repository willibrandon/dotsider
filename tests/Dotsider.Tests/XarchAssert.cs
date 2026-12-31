using Dotsider.Core.Analysis.Disasm;
using Dotsider.Core.Analysis.Models;

namespace Dotsider.Tests;

/// <summary>Checks how the x86-64 disassembler decodes one instruction.</summary>
internal static class XarchAssert
{
    /// <summary>The address that the checked instruction is decoded at.</summary>
    public const ulong Address = 0x1000;

    /// <summary>
    /// Checks that the bytes are one instruction with the given name and operands. NOPs follow the
    /// bytes, so an instruction that is decoded too long or too short is reported.
    /// </summary>
    public static void DecodesTo(string code, string mnemonic, string operands)
    {
        var instruction = Decode(code);
        Assert.IsFalse(instruction.IsFallback, $"{code} is not decoded.");
        Assert.AreEqual($"{mnemonic} {operands}", $"{instruction.Mnemonic} {instruction.OperandText}");
        Assert.AreEqual(code.Length / 2, instruction.Length, $"The length of {code} is wrong.");
    }

    /// <summary>Checks that the bytes do not start an instruction, and that decoding resumes after one byte.</summary>
    public static void DoesNotDecode(string code)
    {
        var instruction = Decode(code);
        Assert.IsTrue(instruction.IsFallback, $"{code} is decoded as {instruction.Mnemonic} {instruction.OperandText}.");
        Assert.AreEqual(1, instruction.Length);
    }

    private static NativeInstruction Decode(string code)
    {
        byte[] bytes = [.. Convert.FromHexString(code), .. Enumerable.Repeat((byte)0x90, 16)];
        return NativeDisassembler.Disassemble(bytes, Address, NativeArchitecture.X64)[0];
    }
}
