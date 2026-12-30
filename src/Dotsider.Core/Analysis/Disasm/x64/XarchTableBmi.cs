using Dotsider.Core.Analysis.Models;

namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// The general-purpose instructions that use a VEX prefix: BMI1, BMI2, BMI3 and CMPccXADD. APX promotes
/// them to EVEX, which adds registers and, for those that set flags, a form that does not.
/// </summary>
internal static partial class XarchTables
{
    private static void AddBmi()
    {
        Add(Map0F38, NativeInstructionCategory.Integer, """
            F2 andn Gy,By,Ey VEX.NP.128 EVEX.NP{gpr,nf}
            F3/1 blsr By,Ey VEX.NP.128 EVEX.NP{gpr,nf}
            F3/2 blsmsk By,Ey VEX.NP.128 EVEX.NP{gpr,nf}
            F3/3 blsi By,Ey VEX.NP.128 EVEX.NP{gpr,nf}
            F5 bzhi Gy,Ey,By VEX.NP.128 EVEX.NP{gpr,nf}
            F5 pext Gy,By,Ey VEX.F3.128 EVEX.F3{gpr}
            F5 pdep Gy,By,Ey VEX.F2.128 EVEX.F2{gpr}
            F6 mulx Gy,By,Ey VEX.F2.128 EVEX.F2{gpr}
            F7 bextr Gy,Ey,By VEX.NP.128 EVEX.NP{gpr,nf}
            F7 shlx Gy,Ey,By VEX.66.128 EVEX.66{gpr}
            F7 sarx Gy,Ey,By VEX.F3.128 EVEX.F3{gpr}
            F7 shrx Gy,Ey,By VEX.F2.128 EVEX.F2{gpr}
            E0+cc cmp{zc}xadd My,Gy,By VEX.66.128 EVEX.66{gpr}
            """);

        Add(Map0F3A, NativeInstructionCategory.Integer, "F0 rorx Gy,Ey,Ib VEX.F2.128 EVEX.F2{gpr}");

        Add(Map7, NativeInstructionCategory.Integer, """
            F5 bins Gy,By,Ey,Id VEX.NP.128 EVEX.NP{gpr}
            F7 bext Gy,Ey,Id VEX.NP.128 EVEX.NP{gpr}
            """);
    }
}
