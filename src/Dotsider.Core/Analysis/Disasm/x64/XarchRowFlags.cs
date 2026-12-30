namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// Properties of an x86-64 table row beyond its opcode and operands.
/// </summary>
[Flags]
internal enum XarchRowFlags : uint
{
    /// <summary>No special properties.</summary>
    None = 0,
    /// <summary><c>d64</c>: the operand size is 64 bits unless a 66 prefix applies without W.</summary>
    Default64 = 1 << 0,
    /// <summary><c>f64</c>: the operand size is always 64 bits.</summary>
    Force64 = 1 << 1,
    /// <summary><c>o16</c>: matches only 16-bit operands.</summary>
    OperandSize16 = 1 << 2,
    /// <summary><c>o64</c>: matches only 64-bit operands.</summary>
    OperandSize64 = 1 << 3,
    /// <summary><c>a32</c>: matches only 32-bit addresses.</summary>
    AddressSize32 = 1 << 4,
    /// <summary><c>rep</c>: F3 and F2 repeat the instruction.</summary>
    Repeat = 1 << 5,
    /// <summary><c>repe</c>: F3 repeats while equal and F2 while not equal.</summary>
    RepeatWhileEqual = 1 << 6,
    /// <summary><c>nob</c>: does not match when the register is extended (<c>90</c> is <c>nop</c>, but <c>41 90</c> is not).</summary>
    NoExtendedRegister = 1 << 7,
    /// <summary><c>reg</c>: ModRM.rm is a register whatever ModRM.mod says.</summary>
    IgnoresMod = 1 << 8,
    /// <summary><c>rip</c>: matches only RIP-relative memory.</summary>
    RipRelativeOnly = 1 << 9,
    /// <summary><c>norip</c>: does not match RIP-relative memory.</summary>
    NoRipRelative = 1 << 23,
    /// <summary><c>sib</c>: matches only memory encoded with a SIB byte.</summary>
    SibOnly = 1 << 10,
    /// <summary><c>k</c>: the destination can be masked.</summary>
    Mask = 1 << 11,
    /// <summary><c>z</c>: masking can zero the destination.</summary>
    Zeroing = 1 << 12,
    /// <summary><c>k!</c>: a mask is required.</summary>
    MaskRequired = 1 << 13,
    /// <summary><c>er</c>: the register form can override rounding.</summary>
    Rounding = 1 << 14,
    /// <summary><c>sae</c>: the register form can suppress exceptions.</summary>
    SuppressExceptions = 1 << 15,
    /// <summary><c>noer</c>: a rounding override is accepted and ignored.</summary>
    IgnoresRounding = 1 << 24,
    /// <summary><c>norex2</c>: undefined with a REX2 prefix.</summary>
    NoRex2 = 1 << 25,
    /// <summary><c>rex2</c>: exists only with a REX2 prefix.</summary>
    Rex2Only = 1 << 26,
    /// <summary><c>diff</c>: undefined when the destination register is also a source.</summary>
    DistinctDestination = 1 << 28,
    /// <summary><c>diff!</c>: undefined when any two registers are the same.</summary>
    DistinctRegisters = 1 << 29,
    /// <summary><c>norsp</c>: undefined when a register is the stack pointer.</summary>
    NoStackPointer = 1 << 30,
    /// <summary><c>nosize</c>: does not match with a 66 or 67 prefix, which the manuals write as NO66 and NO67.</summary>
    NoSizePrefix = 1u << 31,
    /// <summary><c>ds</c>: reads or writes memory that is not an operand, so a segment override goes on the mnemonic.</summary>
    ImplicitMemory = 1 << 27,
    /// <summary><c>gpr</c>: a general-purpose instruction promoted to EVEX, whose displacement is not scaled.</summary>
    Promoted = 1 << 16,
    /// <summary><c>nd</c>: EVEX.ND adds a destination register.</summary>
    NewDestination = 1 << 17,
    /// <summary><c>nd!</c>: EVEX.ND must be set.</summary>
    NewDestinationRequired = 1 << 18,
    /// <summary><c>nf</c>: EVEX.NF leaves the flags unchanged.</summary>
    NoFlags = 1 << 19,
    /// <summary><c>nf!</c>: EVEX.NF must be set and selects a different form.</summary>
    NoFlagsRequired = 1 << 20,
    /// <summary><c>zu</c>: EVEX.ND zeroes the upper part of the destination.</summary>
    ZeroUpper = 1 << 21,
    /// <summary><c>scc</c>: the instruction runs only when a source condition holds.</summary>
    SourceCondition = 1 << 22,
}
