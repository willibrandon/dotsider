namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// The encoding spaces of x86-64. The same opcode byte means different things in each, so every
/// table row belongs to exactly one.
/// </summary>
internal enum XarchEncoding : byte
{
    /// <summary>Legacy prefixes with an optional REX or REX2 prefix.</summary>
    Legacy,
    /// <summary>A two- or three-byte VEX prefix.</summary>
    Vex,
    /// <summary>A four-byte EVEX prefix.</summary>
    Evex,
    /// <summary>AMD's three-byte XOP prefix.</summary>
    Xop,
}
