namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// One operand of an <see cref="XarchRow"/>: where it is encoded and how large it is.
/// </summary>
/// <param name="Addressing">Where the operand is encoded.</param>
/// <param name="Size">The operand's size.</param>
/// <param name="MemorySize">The size when the operand is memory; it differs for operands such as <c>Rd/Mb</c>.</param>
/// <param name="FixedName">The text of a <see cref="XarchAddressing.Fixed"/> operand, else null.</param>
/// <param name="IndexSize">The size of the vector index for <see cref="XarchAddressing.VectorIndexedMemory"/>.</param>
internal readonly record struct XarchOperandSpec(
    XarchAddressing Addressing,
    XarchOperandSize Size,
    XarchOperandSize MemorySize,
    string? FixedName = null,
    XarchOperandSize IndexSize = XarchOperandSize.None)
{
    /// <summary>Whether the operand uses the ModRM byte.</summary>
    public bool UsesModRm => UsesRm || Addressing is XarchAddressing.GprReg or XarchAddressing.VectorReg
        or XarchAddressing.MmxReg or XarchAddressing.MaskReg or XarchAddressing.TileReg or XarchAddressing.BoundReg
        or XarchAddressing.SegmentReg or XarchAddressing.ControlReg or XarchAddressing.DebugReg;

    /// <summary>Whether the operand is encoded in ModRM.rm.</summary>
    public bool UsesRm => RequiresRegister || RequiresMemory || Addressing is XarchAddressing.GprOrMemory
        or XarchAddressing.VectorOrMemory or XarchAddressing.MmxOrMemory or XarchAddressing.MaskOrMemory
        or XarchAddressing.BoundOrMemory;

    /// <summary>Whether the operand exists only when ModRM.mod is 3.</summary>
    public bool RequiresRegister => Addressing is XarchAddressing.GprRm or XarchAddressing.VectorRm
        or XarchAddressing.MmxRm or XarchAddressing.MaskRm or XarchAddressing.TileRm or XarchAddressing.X87Rm;

    /// <summary>Whether the operand exists only when ModRM.mod is not 3.</summary>
    public bool RequiresMemory => Addressing is XarchAddressing.Memory or XarchAddressing.VectorIndexedMemory;

    /// <summary>Whether the operand is encoded in VEX/EVEX.vvvv.</summary>
    public bool UsesVvvv => Addressing is XarchAddressing.GprVvvv or XarchAddressing.VectorVvvv
        or XarchAddressing.MaskVvvv or XarchAddressing.TileVvvv;

    /// <summary>Whether the operand is a vector register.</summary>
    public bool IsVector => Addressing is XarchAddressing.VectorReg or XarchAddressing.VectorOrMemory
        or XarchAddressing.VectorRm or XarchAddressing.VectorVvvv or XarchAddressing.VectorImmediate;
}
