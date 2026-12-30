using Dotsider.Core.Analysis.Models;

namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// The AVX-512 opmask instructions. They are VEX-encoded and reuse the opcodes of setcc and cmovcc.
/// </summary>
internal static partial class XarchTables
{
    private static void AddOpmask()
    {
        // The prefix and W together give the width.
        (string Suffix, string Encoding)[] widths = [("w", "NP.{0}W0"), ("b", "66.{0}W0"), ("q", "NP.{0}W1"), ("d", "66.{0}W1")];
        foreach (var (suffix, encoding) in widths)
        {
            var twoOperand = "VEX." + encoding.Replace("{0}", "128.");
            var threeOperand = "VEX." + encoding.Replace("{0}", "256.");
            var promoted = "EVEX." + encoding.Replace("{0}", "") + "{gpr}";
            Add(Map0F, NativeInstructionCategory.Vector, $"""
                41 kand{suffix} KG,KH,KR {threeOperand}
                42 kandn{suffix} KG,KH,KR {threeOperand}
                44 knot{suffix} KG,KR {twoOperand}
                45 kor{suffix} KG,KH,KR {threeOperand}
                46 kxnor{suffix} KG,KH,KR {threeOperand}
                47 kxor{suffix} KG,KH,KR {threeOperand}
                4A kadd{suffix} KG,KH,KR {threeOperand}
                90 kmov{suffix} KG,KE{suffix} {twoOperand} {promoted}
                91 kmov{suffix} M{suffix},KG {twoOperand} {promoted}
                98 kortest{suffix} KG,KR {twoOperand}
                99 ktest{suffix} KG,KR {twoOperand}
                """);
        }

        Add(Map0F, NativeInstructionCategory.Vector, """
            4B kunpckbw KG,KH,KR VEX.66.256.W0
            4B kunpckwd KG,KH,KR VEX.NP.256.W0
            4B kunpckdq KG,KH,KR VEX.NP.256.W1
            92 kmovw KG,Rd VEX.NP.128.W0 EVEX.NP.W0{gpr}
            92 kmovb KG,Rd VEX.66.128.W0 EVEX.66.W0{gpr}
            92 kmovd KG,Rd VEX.F2.128.W0 EVEX.F2.W0{gpr}
            92 kmovq KG,Rq VEX.F2.128.W1 EVEX.F2.W1{gpr}
            93 kmovw Gd,KR VEX.NP.128.W0 EVEX.NP.W0{gpr}
            93 kmovb Gd,KR VEX.66.128.W0 EVEX.66.W0{gpr}
            93 kmovd Gd,KR VEX.F2.128.W0 EVEX.F2.W0{gpr}
            93 kmovq Gq,KR VEX.F2.128.W1 EVEX.F2.W1{gpr}
            """);

        Add(Map0F3A, NativeInstructionCategory.Vector, """
            30 kshiftrb KG,KR,Ib VEX.66.128.W0
            30 kshiftrw KG,KR,Ib VEX.66.128.W1
            31 kshiftrd KG,KR,Ib VEX.66.128.W0
            31 kshiftrq KG,KR,Ib VEX.66.128.W1
            32 kshiftlb KG,KR,Ib VEX.66.128.W0
            32 kshiftlw KG,KR,Ib VEX.66.128.W1
            33 kshiftld KG,KR,Ib VEX.66.128.W0
            33 kshiftlq KG,KR,Ib VEX.66.128.W1
            """);
    }
}
