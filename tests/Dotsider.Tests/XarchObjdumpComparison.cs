using Dotsider.Core.Analysis.Disasm.x64;
using Dotsider.Core.Analysis.Models;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Text.RegularExpressions;

namespace Dotsider.Tests;

/// <summary>
/// Disassembles the same encodings with GNU objdump and with dotsider, and reports where they
/// disagree. Each encoding sits in its own slot padded with <c>nop</c>, so one wrong length cannot
/// affect the next encoding.
/// </summary>
internal static partial class XarchObjdumpComparison
{
    /// <summary>The bytes given to each encoding.</summary>
    public const int SlotSize = 32;

    /// <summary>The objdump to run: DOTSIDER_OBJDUMP when set, otherwise the one on the path.</summary>
    public static string Executable =>
        Environment.GetEnvironmentVariable("DOTSIDER_OBJDUMP") is { Length: > 0 } path ? path : "objdump";

    /// <summary>
    /// Compares every slot and returns one line per kind of difference, with an example.
    /// </summary>
    /// <param name="code">The slots, back to back.</param>
    /// <param name="cancellationToken">Cancels the comparison.</param>
    public static async Task<IReadOnlyList<string>> CompareAsync(byte[] code, CancellationToken cancellationToken)
    {
        var differences = new SortedDictionary<string, (int Count, string Example)>(StringComparer.Ordinal);
        await foreach (var (address, length, text) in ReadSlotsAsync(code, cancellationToken))
        {
            var slot = code.AsSpan(address, SlotSize);
            var ours = XarchDecoder.Decode(slot, 0, (ulong)address);
            if (Compare(slot, ours, length, text) is not { } difference) continue;
            var bytes = Convert.ToHexString(slot[..Math.Max(length, ours.Length)]);
            differences[difference] = differences.TryGetValue(difference, out var seen)
                ? (seen.Count + 1, seen.Example)
                : (1, $"{bytes}: objdump '{text}', dotsider '{ours.Mnemonic} {ours.OperandText}'");
        }

        return [.. differences.Select(d => $"{d.Key} (x{d.Value.Count}) {d.Value.Example}")];
    }

    /// <summary>
    /// Takes the table rows away one at a time and returns those whose absence
    /// <see cref="CompareAsync"/> would report. A row matters only to the slots it decodes, so those
    /// are the only ones decoded again without it.
    /// </summary>
    /// <param name="code">The slots, back to back.</param>
    /// <param name="cancellationToken">Cancels the comparison.</param>
    public static async Task<IReadOnlySet<XarchRow>> FindRequiredRowsAsync(byte[] code, CancellationToken cancellationToken)
    {
        var required = new HashSet<XarchRow>(ReferenceEqualityComparer.Instance);
        await foreach (var (address, length, text) in ReadSlotsAsync(code, cancellationToken))
        {
            var slot = code.AsSpan(address, SlotSize);
            XarchDecoder.Decode(slot, 0, (ulong)address, null, out var row);
            if (row is null || required.Contains(row)) continue;
            var without = XarchDecoder.Decode(slot, 0, (ulong)address, row, out _);
            if (Compare(slot, without, length, text) is not null) required.Add(row);
        }

        return required;
    }

    // Returns what kind of difference one encoding shows, or null when both disassemblers agree or
    // the reason they do not is listed.
    private static string? Compare(ReadOnlySpan<byte> slot, NativeInstruction ours, int length, string text)
    {
        text = ShowIgnoredBits(text, ours);
        var isKnown = !Unnamed().IsMatch(text);
        if (ours.IsFallback)
        {
            if (!isKnown) return null;
            var (lostName, lostOperands) = Normalize(text, "");
            return IsAcceptedByObjdumpOnly(lostName, lostOperands, text, slot) ? null : $"missing: {lostName}";
        }

        if (!isKnown)
            return UnknownToObjdump.Contains(BareName(ours.Mnemonic)) ? null : $"extra: {ours.Mnemonic}";

        var (theirName, theirOperands) = Normalize(text, ours.Mnemonic);
        var (ourName, ourOperands) = NormalizeOurs(ours.Mnemonic, ours.OperandText, text);
        if (length != ours.Length) return $"length: {ourName}";
        if (theirName != ourName) return AreSameInstruction(theirName, ourName, slot) ? null : $"name: {theirName} / {ourName}";
        return HaveSameOperands(ourName, theirOperands, ourOperands, slot) ? null : $"operands: {ourName}";
    }

    // Runs objdump and returns the first line of every slot.
    private static async IAsyncEnumerable<(int Address, int Length, string Text)> ReadSlotsAsync(
        byte[] code, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        var path = Path.Join(Path.GetTempPath(), $"dotsider-objdump-{Guid.NewGuid():N}.bin");
        await File.WriteAllBytesAsync(path, code, cancellationToken);
        try
        {
            var next = 0;
            await foreach (var line in RunObjdumpAsync(path, cancellationToken))
            {
                // Lines inside a slot are the tail of an encoding or its padding.
                if (line.Address < next) continue;
                Assert.AreEqual(next, line.Address, "objdump skipped the start of a slot.");
                next += SlotSize;
                yield return line;
            }

            Assert.AreEqual(code.Length, next, "objdump stopped before the last slot.");
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static async IAsyncEnumerable<(int Address, int Length, string Text)> RunObjdumpAsync(
        string path, [EnumeratorCancellation] CancellationToken cancellationToken)
    {
        string[] arguments = ["-D", "-z", "-b", "binary", "-m", "i386:x86-64", "-M", "intel", "--insn-width=16", path];
        var start = new ProcessStartInfo(Executable, arguments) { RedirectStandardOutput = true, UseShellExecute = false };
        using var process = Process.Start(start)!;
        try
        {
            while (await process.StandardOutput.ReadLineAsync(cancellationToken) is { } line)
            {
                var parts = line.Split('\t');
                if (parts.Length < 2 || !parts[0].EndsWith(':')) continue;
                var address = Convert.ToInt32(parts[0].Trim(' ', ':'), 16);
                var length = parts[1].AsSpan().Trim().Length / 3 + 1;
                yield return (address, length, parts.Length > 2 ? parts[2].Trim() : "");
            }

            await process.WaitForExitAsync(cancellationToken);
            Assert.AreEqual(0, process.ExitCode, "objdump failed.");
        }
        finally
        {
            if (!process.HasExited) process.Kill();
        }
    }

    // An opmask or tile register in ModRM.rm has no high bits. The SDM (Table 2-41) ignores B and X
    // there, and the APX manual B4, while objdump prints (bad) in place of the register.
    private static string ShowIgnoredBits(string text, NativeInstruction ours)
    {
        var at = text.IndexOf("(bad)", StringComparison.Ordinal);
        if (at <= 0 || text[at - 1] is not (' ' or ',')) return text;
        var position = text.AsSpan(0, at).Count(',');
        return position < ours.Operands.Count && ours.Operands[position].Text is ['k' or 't', ..] and var register
            ? text.Replace("(bad)", register)
            : text;
    }

    // Puts objdump's text into dotsider's form. Only spelling changes here: the operands, their
    // order, their sizes and their registers still have to agree.
    private static (string Name, string Operands) Normalize(string text, string ourName)
    {
        text = Comment().Replace(text, "").ToLowerInvariant().Replace("(8087 only)", "").Replace("(287 only)", "");
        text = FlagList().Replace(text, m => m.Value.Replace(" ", ""));
        text = AbsoluteAddress().Replace(text, m => $"{(m.Groups[1].Value == "ds" ? "" : m.Groups[1].Value + ":")}[{m.Groups[2].Value}]");
        text = NullAddress().Replace(text, m => $"[0x{(m.Groups[1].Value == "-" ? -1 : 1) * Convert.ToInt64(m.Groups[2].Value, 16):x}]");
        text = text.Replace("repz ", "repe ").Replace("repnz ", "repne ").Replace("oword ptr", "xmmword ptr");
        text = text.Replace(" bcst ", " ptr ").Replace(", ", ",");

        // Prefixes that change nothing are words of their own in objdump, and dotsider leaves them out.
        var shown = BarePrefix(ourName);
        while (PrefixWord().Match(text) is { Success: true } prefix && !shown.StartsWith(prefix.Value.TrimEnd(), StringComparison.Ordinal))
        {
            text = text[prefix.Length..];
        }

        while (PrefixWord().Match(text) is { Success: true } prefix) text = text[prefix.Length..];

        var space = text.IndexOf(' ');
        var name = space < 0 ? text : text[..space];
        var operands = space < 0 ? "" : text[(space + 1)..].Trim();
        operands = StackTop().Replace(operands, "st(0)");
        operands = RoundingOperand().Replace(operands, "{$1}");
        operands = NullIndex().Replace(operands, "");
        operands = NegativeDisplacement().Replace(
            operands, m => $"-0x{-Convert.ToInt64(m.Groups[1].Value, 16):x}");
        operands = operands.Replace("+0x0]", "]").Replace(" ", "");

        // String instructions: objdump writes the implied operands, dotsider writes the size.
        if (StringName().IsMatch(name) && operands.Contains("ptr", StringComparison.Ordinal) && operands.Contains('['))
        {
            var suffix = operands.Contains("byteptr") ? "b" : operands.Contains("qwordptr") ? "q" : operands.Contains("dwordptr") ? "d" : "w";
            return (name + suffix, "");
        }

        // Comparisons: objdump builds the predicate into the name, dotsider keeps the immediate.
        if (name != ourName) name = Predicate().Replace(name, "$1$3");
        if (name is "call" or "jmp" && BareName(ourName) == name + "f") name += "f";
        if (name == "movabs" && operands.Contains('[')) name = "mov";

        return (Spellings.GetValueOrDefault(name, name), operands);
    }

    private static (string Name, string Operands) NormalizeOurs(string name, string operands, string text)
    {
        operands = operands.Replace(" ", "");
        if (name.IndexOf(" {dfv", StringComparison.Ordinal) is >= 0 and var flags)
            (name, operands) = (name[..flags], name[(flags + 1)..] + operands);
        name = BareName(name);

        // objdump gives the broadcast count only where the operands leave it unclear.
        if (text.Contains("BCST", StringComparison.Ordinal) && !text.Contains("{1to", StringComparison.Ordinal))
            operands = BroadcastCount().Replace(operands, "");
        if (Compares().IsMatch(name) && !text.Contains(",0x", StringComparison.Ordinal) && operands.LastIndexOf(",0x", StringComparison.Ordinal) is > 0 and var comma)
            operands = operands[..comma];

        // objdump gives no size for memory whose size it does not track.
        if (!text.Contains("PTR", StringComparison.Ordinal) && !text.Contains("BCST", StringComparison.Ordinal))
            operands = PointerSize().Replace(operands, "");
        return (name, operands);
    }

    private static string BarePrefix(string name) =>
        name.LastIndexOf(' ') is >= 0 and var space ? name[..space] : "";

    private static string BareName(string name) =>
        name.LastIndexOf(' ') is >= 0 and var space ? name[(space + 1)..] : name;

    // objdump marks what it cannot name with (bad), {bad}, {rn-bad}, ?, or, in a comparison, {banltd}.
    [GeneratedRegex(@"[({-]bad|\{ba|\?")]
    private static partial Regex Unnamed();
    [GeneratedRegex(@"\s*[#<].*$")]
    private static partial Regex Comment();
    [GeneratedRegex(@"^(data16|addr32|rex(2|\.\w+)?|rex|\{(evex|vex|rex2 [^}]*|rex2|load|nf)\}|[c-gs]s|rep|repe|repne|lock|bnd|notrack|xacquire|xrelease) ")]
    private static partial Regex PrefixWord();
    [GeneratedRegex(@"\{dfv=[^}]*\} ?")]
    private static partial Regex FlagList();
    [GeneratedRegex(@"\{1to\d+\}")]
    private static partial Regex BroadcastCount();
    [GeneratedRegex(@"\bst\b(?!\()")]
    private static partial Regex StackTop();
    [GeneratedRegex(@"\+[er]iz\*\d")]
    private static partial Regex NullIndex();
    [GeneratedRegex(@"\+0x(ffffffff[0-9a-f]{8})")]
    private static partial Regex NegativeDisplacement();
    [GeneratedRegex(@", ?\{((?:r.-)?sae)\}")]
    private static partial Regex RoundingOperand();
    [GeneratedRegex("^(ins|outs|movs|lods|stos|scas|cmps)$")]
    private static partial Regex StringName();
    [GeneratedRegex(@"^(v?cmp|vcmpbf|vpcmp|vpcom)(eq|lt|le|unord|neq|n?lt|n?le|ord|nge|ngt|ge|gt|false|true)(?:_[a-z]+)?([ps][sdh]|16|u?[bwdq])$")]
    private static partial Regex Predicate();
    [GeneratedRegex(@"^(v?cmp([ps][sdh]|bf16)|vpcmpu?[bwdq]|vpcomu?[bwdq])$")]
    private static partial Regex Compares();
    [GeneratedRegex(@"\b[cd]r\d+\b")]
    private static partial Regex ControlRegister();
    [GeneratedRegex(@"^byteptr([c-gs]s:)?\[[er]bx\]$")]
    private static partial Regex ImpliedTable();
    [GeneratedRegex(@"\bxmm(1[6-9]|2\d|3[01])\b")]
    private static partial Regex HighXmm();
    [GeneratedRegex(@"\b[xyz]?mm(?=\d)")]
    private static partial Regex VectorRegister();
    [GeneratedRegex(@"\b[c-gs]s\b(?!:)")]
    private static partial Regex SegmentRegister();
    [GeneratedRegex(@"\b([dfg]s):(0x[0-9a-f]+)")]
    private static partial Regex AbsoluteAddress();
    [GeneratedRegex(@"\[[er]iz\*\d([+-])0x([0-9a-f]+)\]")]
    private static partial Regex NullAddress();
    [GeneratedRegex(@"\w+ptr")]
    private static partial Regex PointerSize();
    [GeneratedRegex(@"\b(r\d+[bwd]?|[re]?(ax|bx|cx|dx|si|di|bp|sp)|[abcd][lh]|(si|di|bp|sp)l)\b")]
    private static partial Regex GeneralRegister();
}
