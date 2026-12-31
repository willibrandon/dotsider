using Dotsider.Core.Analysis.Models;

namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// The FMA3 instructions in every element type. The high digit of the opcode gives the operand order
/// and the low digit the operation, and W selects single or double precision. Half precision and
/// BF16 use the same opcodes in EVEX map 6.
/// </summary>
internal static partial class XarchTables
{
    private static void AddFma()
    {
        // vfmaddsub and vfmsubadd exist only in packed form; for the others, odd opcodes are scalar.
        (int Low, string Name)[] operations =
        [
            (0x6, "fmaddsub"), (0x7, "fmsubadd"), (0x8, "fmadd"), (0xA, "fmsub"), (0xC, "fnmadd"), (0xE, "fnmsub"),
        ];
        (int High, string Order)[] orders = [(0x90, "132"), (0xA0, "213"), (0xB0, "231")];

        foreach (var (high, order) in orders)
        {
            foreach (var (low, operation) in operations)
            {
                var name = $"v{operation}{order}";
                var packed = high | low;
                Add(Map0F38, NativeInstructionCategory.Vector, $$"""
                    {{packed:X2}} {{name}}ps V,H,W VEX.66.W0 EVEX.66.W0{kz,b32,er}
                    {{packed:X2}} {{name}}pd V,H,W VEX.66.W1 EVEX.66.W1{kz,b64,er}
                    """);
                Add(Map6, NativeInstructionCategory.Vector, $$"""
                    {{packed:X2}} {{name}}ph V,H,W EVEX.66.W0{kz,b16,er}
                    """);
                if (low < 8) continue;

                var scalar = packed + 1;
                Add(Map0F38, NativeInstructionCategory.Vector, $$"""
                    {{scalar:X2}} {{name}}ss Vo,Ho,Wd VEX.66.W0 EVEX.66.W0{kz,er}
                    {{scalar:X2}} {{name}}sd Vo,Ho,Wq VEX.66.W1 EVEX.66.W1{kz,er}
                    """);
                Add(Map6, NativeInstructionCategory.Vector, $$"""
                    {{scalar:X2}} {{name}}sh Vo,Ho,Ww EVEX.66.W0{kz,er}
                    {{packed:X2}} {{name}}bf16 V,H,W EVEX.NP.W0{kz,b16}
                    """);
            }
        }
    }
}
