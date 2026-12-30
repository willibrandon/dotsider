namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// The mandatory-prefix requirement of an x86-64 table row. VEX and EVEX encode the same choice in
/// their <c>pp</c> field.
/// </summary>
internal enum XarchPrefix : byte
{
    /// <summary>The row accepts any prefix. A 66 prefix selects 16-bit operands.</summary>
    Any,
    /// <summary><c>NP</c>: none of 66, F3 or F2.</summary>
    None,
    /// <summary><c>NFx</c>: neither F3 nor F2. A 66 prefix selects 16-bit operands.</summary>
    NoRepeat,
    /// <summary>66 is part of the opcode.</summary>
    OperandSize,
    /// <summary>F3 is part of the opcode.</summary>
    F3,
    /// <summary>F2 is part of the opcode.</summary>
    F2,
}
