using Dotsider.Core.Analysis.Models;
using System.Text;

namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// Renders x86-64 memory references and immediates to Intel-syntax text and structured
/// <see cref="NativeOperand"/> fields. Memory references carry a size hint (<c>dword ptr [..]</c>) matching disassembler convention.
/// </summary>
internal static class XarchOperandFormatter
{
    /// <summary>Returns the Intel size-hint word for an operand size in bytes.</summary>
    /// <param name="sizeBytes">The operand size (1/2/4/6/8/10/16/32/64).</param>
    public static string SizeHint(int sizeBytes) => sizeBytes switch
    {
        1 => "byte ptr",
        2 => "word ptr",
        4 => "dword ptr",
        6 => "fword ptr",
        8 => "qword ptr",
        10 => "tbyte ptr",
        16 => "xmmword ptr",
        32 => "ymmword ptr",
        64 => "zmmword ptr",
        _ => "",
    };

    /// <summary>
    /// Builds a memory-reference operand from its decoded parts, prefixing the size hint.
    /// </summary>
    /// <param name="sizeBytes">The referenced operand's size in bytes, or 0 for no hint.</param>
    /// <param name="baseReg">The base register name (<c>rip</c> or <c>eip</c> when RIP-relative), or null.</param>
    /// <param name="indexReg">The index register name, or null.</param>
    /// <param name="scale">The index scale (1/2/4/8), or 0 when there is no index.</param>
    /// <param name="disp">The displacement.</param>
    /// <param name="ripRelative">Whether the reference is RIP-relative.</param>
    /// <param name="segment">The overriding segment register's name, or null.</param>
    /// <param name="broadcastCount">The number of elements a single memory element is broadcast to, or 0.</param>
    public static NativeOperand Memory(
        int sizeBytes, string? baseReg, string? indexReg, int scale, long disp, bool ripRelative,
        string? segment = null, int broadcastCount = 0)
    {
        var inner = new StringBuilder();
        if (ripRelative)
        {
            // The RIP-relative displacement is always an encoded disp32, so it is always shown.
            inner.Append(baseReg).Append(disp < 0 ? $"-0x{-disp:x}" : $"+0x{disp:x}");
        }
        else
        {
            var wrote = false;
            if (baseReg is not null) { inner.Append(baseReg); wrote = true; }
            if (indexReg is not null)
            {
                if (wrote) inner.Append('+');
                inner.Append(indexReg).Append('*').Append(scale);
                wrote = true;
            }

            if (disp != 0 || !wrote)
            {
                if (wrote) inner.Append(disp < 0 ? $"-0x{-disp:x}" : $"+0x{disp:x}");
                else inner.Append($"0x{disp:x}");
            }
        }

        var hint = SizeHint(sizeBytes);
        var address = segment is null ? $"[{inner}]" : $"{segment}:[{inner}]";
        var text = hint.Length > 0 ? $"{hint} {address}" : address;
        if (broadcastCount > 0) text += $"{{1to{broadcastCount}}}";
        return new NativeOperand(
            NativeOperandKind.Memory, text,
            MemoryBase: ripRelative ? null : baseReg, MemoryIndex: indexReg, MemoryScale: scale,
            MemoryDisplacement: disp, IsRipRelative: ripRelative);
    }
}
