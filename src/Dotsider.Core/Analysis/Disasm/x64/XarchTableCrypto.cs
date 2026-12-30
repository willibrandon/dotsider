using Dotsider.Core.Analysis.Models;

namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// The cryptography instructions: AES, carry-less multiplication, Galois field arithmetic, SHA,
/// SHA-512, SM3, SM4 and Key Locker.
/// </summary>
internal static partial class XarchTables
{
    private static void AddCrypto()
    {
        Add(Map0F38, NativeInstructionCategory.Vector, """
            C8 sha1nexte Vo,Wo NP
            C9 sha1msg1 Vo,Wo NP
            CA sha1msg2 Vo,Wo NP
            CB sha256rnds2 Vo,Wo,xmm0 NP
            CC sha256msg1 Vo,Wo NP
            CD sha256msg2 Vo,Wo NP
            CB vsha512rnds2 V,H,Uo VEX.F2.256.W0
            CC vsha512msg1 V,Uo VEX.F2.256.W0
            CD vsha512msg2 V,U VEX.F2.256.W0
            CF (v)gf2p8mulb V,H,W 66 VEX.66.W0 EVEX.66.W0{kz}
            D8/0 aesencwide128kl M F3
            D8/1 aesdecwide128kl M F3
            D8/2 aesencwide256kl M F3
            D8/3 aesdecwide256kl M F3
            DA vsm3msg1 Vo,Ho,Wo VEX.NP.128.W0
            DA vsm3msg2 Vo,Ho,Wo VEX.66.128.W0
            DA vsm4key4 V,H,W VEX.F3.W0 EVEX.F3.W0
            DA vsm4rnds4 V,H,W VEX.F2.W0 EVEX.F2.W0
            DB (v)aesimc Vo,Wo 66 VEX.66.128
            DC (v)aesenc V,H,W 66 VEX.66 EVEX.66
            DC aesenc128kl Vo,M F3
            DC loadiwkey Vo,Uo F3
            DD (v)aesenclast V,H,W 66 VEX.66 EVEX.66
            DD aesdec128kl Vo,M F3
            DE (v)aesdec V,H,W 66 VEX.66 EVEX.66
            DE aesenc256kl Vo,M F3
            DF (v)aesdeclast V,H,W 66 VEX.66 EVEX.66
            DF aesdec256kl Vo,M F3
            FA encodekey128 Gd,Rd F3
            FB encodekey256 Gd,Rd F3
            """);

        Add(Map0F3A, NativeInstructionCategory.Vector, """
            44 (v)pclmulqdq V,H,W,Ib 66 VEX.66 EVEX.66
            CC sha1rnds4 Vo,Wo,Ib NP
            CE (v)gf2p8affineqb V,H,W,Ib 66 VEX.66.W1 EVEX.66.W1{kz,b64}
            CF (v)gf2p8affineinvqb V,H,W,Ib 66 VEX.66.W1 EVEX.66.W1{kz,b64}
            DE vsm3rnds2 Vo,Ho,Wo,Ib VEX.66.128.W0
            DF (v)aeskeygenassist Vo,Wo,Ib 66 VEX.66.128
            """);
    }
}
