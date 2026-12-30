namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// Where an x86-64 operand is encoded. The letters follow the addressing codes in the Intel opcode
/// maps (<c>E</c> is ModRM.rm, <c>G</c> is ModRM.reg, <c>H</c> is VEX.vvvv, and so on).
/// </summary>
internal enum XarchAddressing : byte
{
    /// <summary><c>E</c>: ModRM.rm, a general-purpose register or memory.</summary>
    GprOrMemory,
    /// <summary><c>R</c>: ModRM.rm, a general-purpose register only.</summary>
    GprRm,
    /// <summary><c>G</c>: ModRM.reg, a general-purpose register.</summary>
    GprReg,
    /// <summary><c>B</c>: VEX/EVEX.vvvv, a general-purpose register.</summary>
    GprVvvv,
    /// <summary><c>Z</c>: the low three opcode bits, a general-purpose register.</summary>
    GprOpcode,
    /// <summary><c>M</c>: ModRM.rm, memory only.</summary>
    Memory,
    /// <summary><c>X</c>: ModRM.rm, memory with a vector index (gather and scatter).</summary>
    VectorIndexedMemory,
    /// <summary><c>O</c>: an absolute address encoded in the instruction.</summary>
    MemoryOffset,
    /// <summary><c>V</c>: ModRM.reg, a vector register.</summary>
    VectorReg,
    /// <summary><c>W</c>: ModRM.rm, a vector register or memory.</summary>
    VectorOrMemory,
    /// <summary><c>U</c>: ModRM.rm, a vector register only.</summary>
    VectorRm,
    /// <summary><c>H</c>: VEX/EVEX.vvvv, a vector register. Legacy encodings do not have it.</summary>
    VectorVvvv,
    /// <summary><c>L</c>: the high bits of the trailing immediate, a vector register.</summary>
    VectorImmediate,
    /// <summary><c>P</c>: ModRM.reg, an MMX register.</summary>
    MmxReg,
    /// <summary><c>Q</c>: ModRM.rm, an MMX register or memory.</summary>
    MmxOrMemory,
    /// <summary><c>N</c>: ModRM.rm, an MMX register only.</summary>
    MmxRm,
    /// <summary><c>KG</c>: ModRM.reg, an opmask register.</summary>
    MaskReg,
    /// <summary><c>KE</c>: ModRM.rm, an opmask register or memory.</summary>
    MaskOrMemory,
    /// <summary><c>KR</c>: ModRM.rm, an opmask register only.</summary>
    MaskRm,
    /// <summary><c>KH</c>: VEX.vvvv, an opmask register.</summary>
    MaskVvvv,
    /// <summary><c>TG</c>: ModRM.reg, a tile register.</summary>
    TileReg,
    /// <summary><c>TR</c>: ModRM.rm, a tile register only.</summary>
    TileRm,
    /// <summary><c>TH</c>: VEX/EVEX.vvvv, a tile register.</summary>
    TileVvvv,
    /// <summary><c>BG</c>: ModRM.reg, a bounds register.</summary>
    BoundReg,
    /// <summary><c>BE</c>: ModRM.rm, a bounds register or memory.</summary>
    BoundOrMemory,
    /// <summary><c>S</c>: ModRM.reg, a segment register.</summary>
    SegmentReg,
    /// <summary><c>C</c>: ModRM.reg, a control register.</summary>
    ControlReg,
    /// <summary><c>D</c>: ModRM.reg, a debug register.</summary>
    DebugReg,
    /// <summary><c>STi</c>: ModRM.rm, an x87 stack register.</summary>
    X87Rm,
    /// <summary><c>I</c>: an immediate shown as encoded.</summary>
    Immediate,
    /// <summary><c>Is</c>: an immediate sign-extended to the operand size.</summary>
    SignedImmediate,
    /// <summary><c>I4</c>: the low four bits of the trailing immediate that also names an <c>L</c> register.</summary>
    ImmediateLowNibble,
    /// <summary><c>J</c>: a branch target relative to the next instruction.</summary>
    Relative,
    /// <summary><c>JA</c>: a 64-bit absolute branch target.</summary>
    Absolute,
    /// <summary><c>rAX</c>: the accumulator at the operand size.</summary>
    Accumulator,
    /// <summary>A register or constant that the opcode implies, shown by name.</summary>
    Fixed,
}
