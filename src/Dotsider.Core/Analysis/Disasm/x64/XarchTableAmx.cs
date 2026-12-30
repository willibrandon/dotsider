using Dotsider.Core.Analysis.Models;

namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// The AMX tile instructions.
/// </summary>
internal static partial class XarchTables
{
    private static void AddAmx()
    {
        Add(Map0F38, NativeInstructionCategory.Vector, """
            49/0 ldtilecfg M VEX.NP.128.W0 EVEX.NP.W0{gpr}
            49/0 sttilecfg M VEX.66.128.W0 EVEX.66.W0{gpr}
            49=C0 tilerelease - VEX.NP.128.W0
            49=C0 tilezero TG VEX.F2.128.W0
            49=C8 tilezero TG VEX.F2.128.W0
            49=D0 tilezero TG VEX.F2.128.W0
            49=D8 tilezero TG VEX.F2.128.W0
            49=E0 tilezero TG VEX.F2.128.W0
            49=E8 tilezero TG VEX.F2.128.W0
            49=F0 tilezero TG VEX.F2.128.W0
            49=F8 tilezero TG VEX.F2.128.W0
            4A tileloaddrs TG,M VEX.F2.128.W0 EVEX.F2.W0{gpr} sib
            4A tileloaddrst1 TG,M VEX.66.128.W0 EVEX.66.W0{gpr} sib
            4B tileloadd TG,M VEX.F2.128.W0 EVEX.F2.W0{gpr} sib
            4B tileloaddt1 TG,M VEX.66.128.W0 EVEX.66.W0{gpr} sib
            4B tilestored M,TG VEX.F3.128.W0 EVEX.F3.W0{gpr} sib
            48 tmmultf32ps TG,TR,TH VEX.66.128.W0 diff!
            4A tcvtrowd2ps V,TR,Bd EVEX.F3.512.W0
            4A tilemovrow V,TR,Bd EVEX.66.512.W0
            5C tdpbf16ps TG,TR,TH VEX.F3.128.W0 diff!
            5C tdpfp16ps TG,TR,TH VEX.F2.128.W0 diff!
            5E tdpbuud TG,TR,TH VEX.NP.128.W0 diff!
            5E tdpbusd TG,TR,TH VEX.66.128.W0 diff!
            5E tdpbsud TG,TR,TH VEX.F3.128.W0 diff!
            5E tdpbssd TG,TR,TH VEX.F2.128.W0 diff!
            6C tcmmrlfp16ps TG,TR,TH VEX.NP.128.W0 diff!
            6C tcmmimfp16ps TG,TR,TH VEX.66.128.W0 diff!
            6D tcvtrowps2phh V,TR,Bd EVEX.NP.512.W0
            6D tcvtrowps2phl V,TR,Bd EVEX.66.512.W0
            6D tcvtrowps2bf16l V,TR,Bd EVEX.F3.512.W0
            6D tcvtrowps2bf16h V,TR,Bd EVEX.F2.512.W0
            """);

        Add(Map0F3A, NativeInstructionCategory.Vector, """
            07 tilemovrow V,TR,Ib EVEX.66.512.W0
            07 tcvtrowd2ps V,TR,Ib EVEX.F3.512.W0
            07 tcvtrowps2phh V,TR,Ib EVEX.NP.512.W0
            07 tcvtrowps2bf16h V,TR,Ib EVEX.F2.512.W0
            77 tcvtrowps2phl V,TR,Ib EVEX.F2.512.W0
            77 tcvtrowps2bf16l V,TR,Ib EVEX.F3.512.W0
            """);

        Add(Map5, NativeInstructionCategory.Vector, """
            FD tdpbf8ps TG,TR,TH VEX.NP.128.W0 diff!
            FD tdphf8ps TG,TR,TH VEX.66.128.W0 diff!
            FD tdphbf8ps TG,TR,TH VEX.F3.128.W0 diff!
            FD tdpbhf8ps TG,TR,TH VEX.F2.128.W0 diff!
            """);
    }
}
