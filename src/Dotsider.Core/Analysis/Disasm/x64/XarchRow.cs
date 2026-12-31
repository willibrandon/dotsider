using Dotsider.Core.Analysis.Models;

namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// One instruction form from the x86-64 tables. A row lists everything that selects it, so an
/// encoding decodes only when a row describes it exactly.
/// </summary>
internal sealed record XarchRow
{
    /// <summary>The mnemonic.</summary>
    public required string Mnemonic { get; init; }

    /// <summary>The encoding space.</summary>
    public required XarchEncoding Encoding { get; init; }

    /// <summary>The opcode map.</summary>
    public required int Map { get; init; }

    /// <summary>The opcode byte.</summary>
    public required int Opcode { get; init; }

    /// <summary>The operands in Intel order.</summary>
    public required XarchOperandSpec[] Operands { get; init; }

    /// <summary>The mandatory prefix.</summary>
    public XarchPrefix Prefix { get; init; }

    /// <summary>The required W bit, or null when W does not select the row.</summary>
    public bool? W { get; init; }

    /// <summary>The accepted vector lengths as a sum of 16, 32 and 64, or 0 for any.</summary>
    public int VectorLengths { get; init; }

    /// <summary>The required ModRM.reg value, or -1.</summary>
    public int Reg { get; init; } = -1;

    /// <summary>The required ModRM byte, or -1.</summary>
    public int ModRm { get; init; } = -1;

    /// <summary>Whether the row needs a register (true) or memory (false) in ModRM.rm, or null for either.</summary>
    public bool? RegisterForm { get; init; }

    /// <summary>The row's other properties.</summary>
    public XarchRowFlags Flags { get; init; }

    /// <summary>The size in bytes of a broadcast element, or 0 when the row cannot broadcast.</summary>
    public int BroadcastSize { get; init; }

    /// <summary>The scale of an EVEX 8-bit displacement when it is not the memory operand's size, else 0.</summary>
    public int DisplacementScale { get; init; }

    /// <summary>The instruction's category.</summary>
    public required NativeInstructionCategory Category { get; init; }

    /// <summary>How the instruction affects control flow.</summary>
    public required NativeFlowKind Flow { get; init; }

    /// <summary>Whether the encoding has a ModRM byte.</summary>
    public required bool HasModRm { get; init; }

    /// <summary>Whether an operand is encoded in vvvv. Otherwise those bits must be unused.</summary>
    public required bool UsesVvvv { get; init; }

    /// <summary>Whether the row has a flag.</summary>
    /// <param name="flag">The flag to test.</param>
    public bool Has(XarchRowFlags flag) => (Flags & flag) != 0;
}
