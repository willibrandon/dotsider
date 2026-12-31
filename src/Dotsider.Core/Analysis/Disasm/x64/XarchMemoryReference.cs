namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// A decoded ModRM/SIB memory reference before it is formatted. Register numbers are kept rather
/// than names because an index can be a general-purpose or a vector register.
/// </summary>
/// <param name="Base">The base register number, or -1.</param>
/// <param name="Index">The index register number, or -1.</param>
/// <param name="Scale">The index scale.</param>
/// <param name="Displacement">The displacement as encoded.</param>
/// <param name="IsDisp8">Whether the displacement is 8 bits, which EVEX scales.</param>
/// <param name="IsRipRelative">Whether the reference is relative to the next instruction.</param>
/// <param name="HasSib">Whether the reference has a SIB byte.</param>
internal readonly record struct XarchMemoryReference(
    int Base, int Index, int Scale, long Displacement, bool IsDisp8, bool IsRipRelative, bool HasSib);
