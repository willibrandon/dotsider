namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// Everything the prefixes of an x86-64 instruction say, whichever encoding space they belong to.
/// Fields that VEX, XOP and EVEX store inverted are held here the right way round.
/// </summary>
internal ref struct XarchPrefixes
{
    /// <summary>The encoding space.</summary>
    public XarchEncoding Encoding;

    /// <summary>The opcode map selected by the prefixes, or the legacy escape bytes.</summary>
    public int Map;

    /// <summary>A 66 prefix, or its <c>pp</c> value.</summary>
    public bool OperandSize;

    /// <summary>A 67 prefix.</summary>
    public bool AddressSize;

    /// <summary>An F0 prefix.</summary>
    public bool Lock;

    /// <summary>A 3E prefix, which doubles as <c>notrack</c>.</summary>
    public bool Ds;

    /// <summary>The effective repeat prefix (F3 or F2, or its <c>pp</c> value), or 0.</summary>
    public byte Repeat;

    /// <summary>The overriding segment register's name (<c>fs</c> or <c>gs</c>), or null.</summary>
    public string? Segment;

    /// <summary>A REX, REX2 or EVEX prefix, any of which removes the <c>ah</c>–<c>bh</c> registers.</summary>
    public bool HasRex;

    /// <summary>A REX2 prefix.</summary>
    public bool HasRex2;

    /// <summary>The W bit.</summary>
    public bool W;

    /// <summary>The high bits of ModRM.reg (8 and 16).</summary>
    public int RegHigh;

    /// <summary>The high bits of a SIB index (8 and 16).</summary>
    public int IndexHigh;

    /// <summary>The high bits of ModRM.rm, a SIB base or an opcode register (8 and 16).</summary>
    public int BaseHigh;

    /// <summary>The high bits of a vector register in ModRM.rm (8 and 16).</summary>
    public int VectorRmHigh;

    /// <summary>The vvvv register, including EVEX.V'.</summary>
    public int Vvvv;

    /// <summary>The vector length in bytes, or 0 for the reserved EVEX length.</summary>
    public int VectorLength;

    /// <summary>The low three bits of the last EVEX byte: a mask register, or NF and reserved bits.</summary>
    public int Mask;

    /// <summary>EVEX.z.</summary>
    public bool Zeroing;

    /// <summary>EVEX.b, which is also EVEX.ND.</summary>
    public bool Broadcast;

    /// <summary>The raw EVEX.L'L bits, which hold the rounding mode when rounding is overridden.</summary>
    public int LengthBits;

    /// <summary>EVEX.V' as a number (0 or 16).</summary>
    public int VvvvHigh;

    /// <summary>Whether EVEX.X4 is set, which is reserved unless there is a SIB index.</summary>
    public bool HasIndex4;

    /// <summary>EVEX.NF.</summary>
    public readonly bool NoFlags => (Mask & 4) != 0;

    /// <summary>The source condition of CCMP and CTEST.</summary>
    public readonly int SourceCondition => Mask | (VvvvHigh == 0 ? 8 : 0);
}
