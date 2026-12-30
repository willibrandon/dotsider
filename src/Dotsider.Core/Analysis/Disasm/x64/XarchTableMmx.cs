using Dotsider.Core.Analysis.Models;

namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// The 64-bit MMX forms, including those SSE, SSE2 and SSSE3 added, and AMD's 3DNow!. The opcodes
/// are the ones the 128-bit integer instructions use with a 66 prefix.
/// </summary>
internal static partial class XarchTables
{
    private static void AddMmx()
    {
        Add(Map0F, NativeInstructionCategory.Vector, """
            0E femms -
            77 emms - NP
            60 punpcklbw P,Qd NP
            61 punpcklwd P,Qd NP
            62 punpckldq P,Qd NP
            63 packsswb P,Q NP
            64 pcmpgtb P,Q NP
            65 pcmpgtw P,Q NP
            66 pcmpgtd P,Q NP
            67 packuswb P,Q NP
            68 punpckhbw P,Q NP
            69 punpckhwd P,Q NP
            6A punpckhdq P,Q NP
            6B packssdw P,Q NP
            6E movq P,Eq NP.W1
            6E movd P,Ed NP
            6F movq P,Q NP
            70 pshufw P,Q,Ib NP
            71/2 psrlw N,Ib NP
            71/4 psraw N,Ib NP
            71/6 psllw N,Ib NP
            72/2 psrld N,Ib NP
            72/4 psrad N,Ib NP
            72/6 pslld N,Ib NP
            73/2 psrlq N,Ib NP
            73/6 psllq N,Ib NP
            74 pcmpeqb P,Q NP
            75 pcmpeqw P,Q NP
            76 pcmpeqd P,Q NP
            7E movq Eq,P NP.W1
            7E movd Ed,P NP
            7F movq Q,P NP
            C4 pinsrw P,Rd/Mw,Ib NP
            C5 pextrw Gd,N,Ib NP
            D1 psrlw P,Q NP
            D2 psrld P,Q NP
            D3 psrlq P,Q NP
            D4 paddq P,Q NP
            D5 pmullw P,Q NP
            D7 pmovmskb Gd,N NP
            D8 psubusb P,Q NP
            D9 psubusw P,Q NP
            DA pminub P,Q NP
            DB pand P,Q NP
            DC paddusb P,Q NP
            DD paddusw P,Q NP
            DE pmaxub P,Q NP
            DF pandn P,Q NP
            E0 pavgb P,Q NP
            E1 psraw P,Q NP
            E2 psrad P,Q NP
            E3 pavgw P,Q NP
            E4 pmulhuw P,Q NP
            E5 pmulhw P,Q NP
            E7 movntq Mq,P NP
            E8 psubsb P,Q NP
            E9 psubsw P,Q NP
            EA pminsw P,Q NP
            EB por P,Q NP
            EC paddsb P,Q NP
            ED paddsw P,Q NP
            EE pmaxsw P,Q NP
            EF pxor P,Q NP
            F1 psllw P,Q NP
            F2 pslld P,Q NP
            F3 psllq P,Q NP
            F4 pmuludq P,Q NP
            F5 pmaddwd P,Q NP
            F6 psadbw P,Q NP
            F7 maskmovq P,N NP ds
            F8 psubb P,Q NP
            F9 psubw P,Q NP
            FA psubd P,Q NP
            FB psubq P,Q NP
            FC paddb P,Q NP
            FD paddw P,Q NP
            FE paddd P,Q NP
            2A cvtpi2ps Vo,Q NP
            2A cvtpi2pd Vo,Q 66
            2C cvttps2pi P,Wq NP
            2C cvttpd2pi P,Wo 66
            2D cvtps2pi P,Wq NP
            2D cvtpd2pi P,Wo 66
            D6 movq2dq Vo,N F3
            D6 movdq2q P,Uo F2
            """);

        Add(Map0F38, NativeInstructionCategory.Vector, """
            00 pshufb P,Q NP
            01 phaddw P,Q NP
            02 phaddd P,Q NP
            03 phaddsw P,Q NP
            04 pmaddubsw P,Q NP
            05 phsubw P,Q NP
            06 phsubd P,Q NP
            07 phsubsw P,Q NP
            08 psignb P,Q NP
            09 psignw P,Q NP
            0A psignd P,Q NP
            0B pmulhrsw P,Q NP
            1C pabsb P,Q NP
            1D pabsw P,Q NP
            1E pabsd P,Q NP
            """);

        Add(Map0F3A, NativeInstructionCategory.Vector, "0F palignr P,Q,Ib NP");

        Add(Map3DNow, NativeInstructionCategory.Vector, """
            0C pi2fw P,Q
            0D pi2fd P,Q
            1C pf2iw P,Q
            1D pf2id P,Q
            86 pfrcpv P,Q
            87 pfrsqrtv P,Q
            8A pfnacc P,Q
            8E pfpnacc P,Q
            90 pfcmpge P,Q
            94 pfmin P,Q
            96 pfrcp P,Q
            97 pfrsqrt P,Q
            9A pfsub P,Q
            9E pfadd P,Q
            A0 pfcmpgt P,Q
            A4 pfmax P,Q
            A6 pfrcpit1 P,Q
            A7 pfrsqit1 P,Q
            AA pfsubr P,Q
            AE pfacc P,Q
            B0 pfcmpeq P,Q
            B4 pfmul P,Q
            B6 pfrcpit2 P,Q
            B7 pmulhrw P,Q
            BB pswapd P,Q
            BF pavgusb P,Q
            """);
    }
}
