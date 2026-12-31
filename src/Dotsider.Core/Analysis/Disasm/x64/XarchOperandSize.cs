namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// The size of an x86-64 operand. The letter in a table row follows the addressing code, so
/// <c>Ed</c> is a 32-bit register or memory operand and <c>Wh</c> is half a vector. For a vector
/// operand, a size below 128 bits applies to memory; the register is still an XMM register.
/// </summary>
internal enum XarchOperandSize : byte
{
    /// <summary>Memory without a size, such as an address or a state-save area.</summary>
    None,
    /// <summary><c>b</c>: 8 bits.</summary>
    Byte,
    /// <summary><c>w</c>: 16 bits.</summary>
    Word,
    /// <summary><c>d</c>: 32 bits.</summary>
    Dword,
    /// <summary><c>q</c>: 64 bits.</summary>
    Qword,
    /// <summary><c>t</c>: 80 bits.</summary>
    Tbyte,
    /// <summary><c>o</c>: 128 bits.</summary>
    Xmm,
    /// <summary><c>u</c>: 256 bits.</summary>
    Ymm,
    /// <summary><c>g</c>: 512 bits.</summary>
    Zmm,
    /// <summary><c>x</c>: the vector length.</summary>
    Vector,
    /// <summary><c>h</c>: half the vector length.</summary>
    HalfVector,
    /// <summary><c>c</c>: a quarter of the vector length.</summary>
    QuarterVector,
    /// <summary><c>e</c>: an eighth of the vector length.</summary>
    EighthVector,
    /// <summary><c>v</c>: the operand size (16, 32 or 64 bits).</summary>
    OperandSize,
    /// <summary><c>z</c>: the operand size, but never more than 32 bits.</summary>
    OperandSizeMax32,
    /// <summary><c>y</c>: 64 bits when W is set, otherwise 32.</summary>
    DwordOrQword,
    /// <summary><c>a</c>: the address size (32 or 64 bits).</summary>
    AddressSize,
    /// <summary><c>p</c>: a far pointer, a selector followed by an offset of the operand size.</summary>
    FarPointer,
}
