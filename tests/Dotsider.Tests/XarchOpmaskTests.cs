namespace Dotsider.Tests;

/// <summary>Tests that the x86-64 disassembler decodes the opmask instructions to the names and operands in the vendor manuals.</summary>
[TestClass]
public class XarchOpmaskTests
{
    /// <summary>Decodes opmask moves at every width.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("C5F990C1", "kmovb", "k0, k1")]
    [DataRow("C5F890C1", "kmovw", "k0, k1")]
    [DataRow("C4E1F990C1", "kmovd", "k0, k1")]
    [DataRow("C4E1F890C1", "kmovq", "k0, k1")]
    [DataRow("C5F99007", "kmovb", "k0, byte ptr [rdi]")]
    [DataRow("C5F99107", "kmovb", "byte ptr [rdi], k0")]
    [DataRow("C4E1F89107", "kmovq", "qword ptr [rdi], k0")]
    [DataRow("C5F992C1", "kmovb", "k0, ecx")]
    [DataRow("C5FB92C1", "kmovd", "k0, ecx")]
    [DataRow("C4E1FB92C1", "kmovq", "k0, rcx")]
    [DataRow("C5F993C1", "kmovb", "eax, k1")]
    [DataRow("C5F893C1", "kmovw", "eax, k1")]
    [DataRow("C5FB93C1", "kmovd", "eax, k1")]
    [DataRow("C4E1FB93C1", "kmovq", "rax, k1")]
    public void Decode_Moves(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes opmask logic at every width.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("C5F541C2", "kandb", "k0, k1, k2")]
    [DataRow("C5F441C2", "kandw", "k0, k1, k2")]
    [DataRow("C4E1F541C2", "kandd", "k0, k1, k2")]
    [DataRow("C4E1F441C2", "kandq", "k0, k1, k2")]
    [DataRow("C5F542C2", "kandnb", "k0, k1, k2")]
    [DataRow("C5F445C2", "korw", "k0, k1, k2")]
    [DataRow("C4E1F446C2", "kxnorq", "k0, k1, k2")]
    [DataRow("C5F547C2", "kxorb", "k0, k1, k2")]
    [DataRow("C5F944C1", "knotb", "k0, k1")]
    [DataRow("C4E1F844C1", "knotq", "k0, k1")]
    [DataRow("C4E1F44AC2", "kaddq", "k0, k1, k2")]
    [DataRow("C5F54BC2", "kunpckbw", "k0, k1, k2")]
    [DataRow("C5F44BC2", "kunpckwd", "k0, k1, k2")]
    [DataRow("C4E1F44BC2", "kunpckdq", "k0, k1, k2")]
    public void Decode_Logic(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes opmask tests and shifts.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("C5F998C1", "kortestb", "k0, k1")]
    [DataRow("C5F898C1", "kortestw", "k0, k1")]
    [DataRow("C4E1F898C1", "kortestq", "k0, k1")]
    [DataRow("C5F999C1", "ktestb", "k0, k1")]
    [DataRow("C4E1F899C1", "ktestq", "k0, k1")]
    [DataRow("C4E37932C105", "kshiftlb", "k0, k1, 0x5")]
    [DataRow("C4E3F932C105", "kshiftlw", "k0, k1, 0x5")]
    [DataRow("C4E37931C105", "kshiftrd", "k0, k1, 0x5")]
    [DataRow("C4E3F933C105", "kshiftlq", "k0, k1, 0x5")]
    public void Decode_TestAndShift(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);
}
