using Dotsider.Core.Analysis.Models;
using System.Buffers.Binary;
using System.Text;
using System.Text.RegularExpressions;

namespace Dotsider.Core.Analysis;

/// <summary>
/// Reads the runtime version of a Native AOT image from the code of <c>RhGetRuntimeVersion</c>.
/// <para>
/// The runtime has exported that function since .NET 8. It stores the length of the version string
/// through its argument and returns the string's address, so its code gives the exact address and
/// length without symbols:
/// </para>
/// <code>
/// mov dword ptr [rdi], 7
/// lea rax, [rip + version]
/// ret
/// </code>
/// <para>
/// The string has to have that length, end with a null and be a whole version. Other text in the
/// image that looks like a version, such as <c>libssl.so.1.0.0</c>, is never considered.
/// </para>
/// </summary>
internal static partial class NativeAotRuntimeVersionReader
{
    // "1.0.0", and more than any prerelease version uses.
    private const int MinVersionLength = 5;
    private const int MaxVersionLength = 127;

    /// <summary>
    /// Returns the runtime version, or null when the image does not have the function, as before
    /// .NET 8, or when two functions of that form return different versions.
    /// </summary>
    /// <param name="image">The raw bytes of a PE, ELF, or thin Mach-O image.</param>
    public static string? Read(ReadOnlySpan<byte> image)
    {
        if (NativeAddressSpace.Create(image) is not { } space) return null;

        var architecture = NativeSymbolReader.ReadArchitecture(image);
        var versions = new HashSet<string>(StringComparer.Ordinal);
        foreach (var segment in space.Segments.Where(segment => segment.IsExecutable))
        {
            var code = image.Slice(segment.FileOffset, segment.FileSize);
            var reader = new VersionStringReader(image, space, versions);
            switch (architecture)
            {
                case NativeArchitecture.X64: ScanX64(code, segment.VirtualAddress, reader); break;
                case NativeArchitecture.X86: ScanX86(code, reader); break;
                case NativeArchitecture.Arm64: ScanArm64(code, segment.VirtualAddress, reader); break;
                case NativeArchitecture.Arm32: ScanThumb(code, segment.VirtualAddress, reader); break;
            }
        }

        return versions.Count == 1 ? versions.First() : null;
    }

    // mov dword ptr [rdi or rcx], length; lea rax, [rip + version]; pop rbp when there is a frame; ret
    private static void ScanX64(ReadOnlySpan<byte> code, ulong address, VersionStringReader reader)
    {
        // The upper bytes of the length and the start of the lea.
        ReadOnlySpan<byte> pattern = [0, 0, 0, 0x48, 0x8D, 0x05];
        for (var at = 0; code[at..].IndexOf(pattern) is >= 0 and var next; at++)
        {
            at += next;
            var end = at + pattern.Length + sizeof(int);
            if (at < 3 || code[at - 3] != 0xC7 || code[at - 2] is not (0x07 or 0x01) || end >= code.Length) continue;

            var afterFrame = code[end] == 0x5D ? end + 1 : end;
            if (afterFrame >= code.Length || code[afterFrame] != 0xC3) continue;

            var displacement = BinaryPrimitives.ReadInt32LittleEndian(code[(end - sizeof(int))..]);
            reader.Read(address + (ulong)end + (ulong)displacement, code[at - 1]);
        }
    }

    // mov dword ptr [ecx], length; mov eax, version; ret
    private static void ScanX86(ReadOnlySpan<byte> code, VersionStringReader reader)
    {
        ReadOnlySpan<byte> pattern = [0, 0, 0, 0xB8];
        for (var at = 0; code[at..].IndexOf(pattern) is >= 0 and var next; at++)
        {
            at += next;
            var end = at + pattern.Length + sizeof(int);
            if (at < 3 || code[at - 3] != 0xC7 || code[at - 2] != 0x01 || end >= code.Length || code[end] != 0xC3) continue;
            reader.Read(BinaryPrimitives.ReadUInt32LittleEndian(code[(end - sizeof(int))..]), code[at - 1]);
        }
    }

    // The compilers order these instructions differently, and linkers turn adrp and add into adr. So
    // this follows the values of the registers, and starts again at any instruction the function does
    // not use.
    private static void ScanArm64(ReadOnlySpan<byte> code, ulong address, VersionStringReader reader)
    {
        Span<ulong?> registers = stackalloc ulong?[32];
        ulong? length = null;
        for (var at = 0; at + 4 <= code.Length; at += 4)
        {
            var instruction = BinaryPrimitives.ReadUInt32LittleEndian(code[at..]);
            var pc = address + (ulong)at;
            var rd = (int)(instruction & 31);
            var rn = (int)(instruction >> 5 & 31);
            if ((instruction & 0xFFE00000) == 0x52800000) // mov wd, #imm
                registers[rd] = instruction >> 5 & 0xFFFF;
            else if ((instruction & 0xFFE0FFE0) == 0xAA0003E0) // mov xd, xm
                registers[rd] = registers[(int)(instruction >> 16 & 31)];
            else if ((instruction & 0x1F000000) == 0x10000000) // adr or adrp xd, target
            {
                var offset = (long)((int)(instruction << 8) >> 13 << 2 | (int)(instruction >> 29 & 3));
                registers[rd] = (int)instruction < 0 ? (pc & ~0xFFFUL) + (ulong)(offset << 12) : pc + (ulong)offset;
            }
            else if ((instruction & 0xFFC00000) == 0x91000000) // add xd, xn, #imm
                registers[rd] = registers[rn] + (instruction >> 10 & 0xFFF);
            else if ((instruction & 0xFFFFFC00) == 0xB9000000) // str wd, [xn]
                length = registers[rd];
            else if ((instruction & 0xFFFFF01F) != 0xD503201F // nop, bti and paciasp
                && instruction is not (0xA9BF7BFD or 0xA8C17BFD)) // save and restore the frame
            {
                if (instruction == 0xD65F03C0) reader.Read(registers[0], length); // ret
                registers.Clear();
                length = null;
            }
        }
    }

    // As above, for the Thumb code that the runtime uses on 32-bit Arm.
    private static void ScanThumb(ReadOnlySpan<byte> code, ulong address, VersionStringReader reader)
    {
        Span<ulong?> registers = stackalloc ulong?[16];
        ulong? length = null;
        for (var at = 0; at + 2 <= code.Length; at += 2)
        {
            var instruction = BinaryPrimitives.ReadUInt16LittleEndian(code[at..]);
            var pc = address + (ulong)at + 4;
            var low = instruction & 7;
            var high = instruction >> 8 & 7;
            if ((instruction & 0xF800) == 0x2000) // movs rd, #imm
                registers[high] = (ulong)(instruction & 0xFF);
            else if ((instruction & 0xF800) == 0x4800) // ldr rd, [pc, #imm]
            {
                var literal = (pc & ~3UL) + (ulong)(instruction & 0xFF) * 4 - address;
                registers[high] = literal + 4 <= (ulong)code.Length
                    ? BinaryPrimitives.ReadUInt32LittleEndian(code[(int)literal..])
                    : null;
            }
            else if ((instruction & 0xFFF8) == 0x4478) // add rd, pc
                registers[low] = registers[low] + pc & uint.MaxValue;
            else if ((instruction & 0xFF00) == 0x4600) // mov rd, rm
                registers[low | instruction >> 4 & 8] = registers[instruction >> 3 & 15];
            else if ((instruction & 0xFFC0) == 0x6000) // str rd, [rn]
                length = registers[low];
            else if (instruction != 0xB580) // push {r7, lr}
            {
                if (instruction is 0x4770 or 0xBD80) reader.Read(registers[0], length); // bx lr, or pop {r7, pc}
                registers.Clear();
                length = null;
            }
        }
    }

    [GeneratedRegex(@"^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?\z")]
    private static partial Regex WholeVersion();

    /// <summary>Checks what a candidate function returns, and collects the versions.</summary>
    /// <param name="image">The raw bytes of the image.</param>
    /// <param name="space">Maps the string's address to a file offset.</param>
    /// <param name="versions">The versions found so far.</param>
    private readonly ref struct VersionStringReader(
        ReadOnlySpan<byte> image, NativeAddressSpace space, HashSet<string> versions)
    {
        private readonly ReadOnlySpan<byte> _image = image;

        /// <summary>Adds the string when it has exactly this length and is a whole version.</summary>
        /// <param name="address">The address the function returns, or null when it is not known.</param>
        /// <param name="length">The length the function stores, or null when it is not known.</param>
        public void Read(ulong? address, ulong? length)
        {
            if (address is not { } start || length is not (>= MinVersionLength and <= MaxVersionLength)) return;

            var count = (int)length.Value;
            if (!space.TryGetFileOffset(start, out var offset, out var available) || available <= count) return;
            if (_image[offset + count] != 0) return;

            var text = Encoding.Latin1.GetString(_image.Slice(offset, count));
            if (WholeVersion().IsMatch(text)) versions.Add(text);
        }
    }
}
