using Dotsider.Core.Analysis.Models;

namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// The SSE to SSE4.2 instructions together with their VEX and EVEX forms where the mnemonic is the
/// same apart from the leading <c>v</c>. Forms that EVEX renames, such as <c>vpandd</c>, are listed
/// next to the instruction they come from.
/// </summary>
internal static partial class XarchTables
{
    private static void AddSse()
    {
        AddSseMovesAndArithmetic();
        AddSsePackedInteger();
        AddSse38();
        AddSse3A();
    }

    private static void AddSseMovesAndArithmetic() => Add(Map0F, NativeInstructionCategory.Vector, """
        10 (v)movups V,W NP VEX.NP EVEX.NP.W0{kz}
        10 (v)movupd V,W 66 VEX.66 EVEX.66.W1{kz}
        10 (v)movss Vo,Md F3 VEX.F3 EVEX.F3.W0{kz}
        10 (v)movss Vo,Ho,Uo F3 VEX.F3 EVEX.F3.W0{kz}
        10 (v)movsd Vo,Mq F2 VEX.F2 EVEX.F2.W1{kz}
        10 (v)movsd Vo,Ho,Uo F2 VEX.F2 EVEX.F2.W1{kz}
        11 (v)movups W,V NP VEX.NP EVEX.NP.W0{kz}
        11 (v)movupd W,V 66 VEX.66 EVEX.66.W1{kz}
        11 (v)movss Md,Vo F3 VEX.F3 EVEX.F3.W0{k}
        11 (v)movss Uo,Ho,Vo F3 VEX.F3 EVEX.F3.W0{kz}
        11 (v)movsd Mq,Vo F2 VEX.F2 EVEX.F2.W1{k}
        11 (v)movsd Uo,Ho,Vo F2 VEX.F2 EVEX.F2.W1{kz}
        12 (v)movlps Vo,Ho,Mq NP VEX.NP.128 EVEX.NP.128.W0
        12 (v)movhlps Vo,Ho,Uo NP VEX.NP.128 EVEX.NP.128.W0
        12 (v)movlpd Vo,Ho,Mq 66 VEX.66.128 EVEX.66.128.W1
        12 (v)movsldup V,W F3 VEX.F3 EVEX.F3.W0{kz}
        12 (v)movddup Vo,Wq F2 VEX.F2.128 EVEX.F2.128.W1{kz}
        12 vmovddup V,W VEX.F2.256 EVEX.F2.256.512.W1{kz}
        13 (v)movlps Mq,Vo NP VEX.NP.128 EVEX.NP.128.W0
        13 (v)movlpd Mq,Vo 66 VEX.66.128 EVEX.66.128.W1
        14 (v)unpcklps V,H,W NP VEX.NP EVEX.NP.W0{kz,b32}
        14 (v)unpcklpd V,H,W 66 VEX.66 EVEX.66.W1{kz,b64}
        15 (v)unpckhps V,H,W NP VEX.NP EVEX.NP.W0{kz,b32}
        15 (v)unpckhpd V,H,W 66 VEX.66 EVEX.66.W1{kz,b64}
        16 (v)movhps Vo,Ho,Mq NP VEX.NP.128 EVEX.NP.128.W0
        16 (v)movlhps Vo,Ho,Uo NP VEX.NP.128 EVEX.NP.128.W0
        16 (v)movhpd Vo,Ho,Mq 66 VEX.66.128 EVEX.66.128.W1
        16 (v)movshdup V,W F3 VEX.F3 EVEX.F3.W0{kz}
        17 (v)movhps Mq,Vo NP VEX.NP.128 EVEX.NP.128.W0
        17 (v)movhpd Mq,Vo 66 VEX.66.128 EVEX.66.128.W1
        28 (v)movaps V,W NP VEX.NP EVEX.NP.W0{kz}
        28 (v)movapd V,W 66 VEX.66 EVEX.66.W1{kz}
        29 (v)movaps W,V NP VEX.NP EVEX.NP.W0{kz}
        29 (v)movapd W,V 66 VEX.66 EVEX.66.W1{kz}
        2A (v)cvtsi2ss Vo,Ho,Ey F3 VEX.F3 EVEX.F3{er}
        2A (v)cvtsi2sd Vo,Ho,Ey F2 VEX.F2 EVEX.F2.W0{noer} EVEX.F2.W1{er}
        2B (v)movntps Mx,V NP VEX.NP EVEX.NP.W0
        2B (v)movntpd Mx,V 66 VEX.66 EVEX.66.W1
        2B movntss Md,Vo F3
        2B movntsd Mq,Vo F2
        2C (v)cvttss2si Gy,Wd F3 VEX.F3 EVEX.F3{sae}
        2C (v)cvttsd2si Gy,Wq F2 VEX.F2 EVEX.F2{sae}
        2D (v)cvtss2si Gy,Wd F3 VEX.F3 EVEX.F3{er}
        2D (v)cvtsd2si Gy,Wq F2 VEX.F2 EVEX.F2{er}
        2E (v)ucomiss Vo,Wd NP VEX.NP EVEX.NP.W0{sae}
        2E (v)ucomisd Vo,Wq 66 VEX.66 EVEX.66.W1{sae}
        2F (v)comiss Vo,Wd NP VEX.NP EVEX.NP.W0{sae}
        2F (v)comisd Vo,Wq 66 VEX.66 EVEX.66.W1{sae}
        50 (v)movmskps Gd,U NP VEX.NP
        50 (v)movmskpd Gd,U 66 VEX.66
        51 (v)sqrtps V,W NP VEX.NP EVEX.NP.W0{kz,b32,er}
        51 (v)sqrtpd V,W 66 VEX.66 EVEX.66.W1{kz,b64,er}
        51 (v)sqrtss Vo,Ho,Wd F3 VEX.F3 EVEX.F3.W0{kz,er}
        51 (v)sqrtsd Vo,Ho,Wq F2 VEX.F2 EVEX.F2.W1{kz,er}
        52 (v)rsqrtps V,W NP VEX.NP
        52 (v)rsqrtss Vo,Ho,Wd F3 VEX.F3
        53 (v)rcpps V,W NP VEX.NP
        53 (v)rcpss Vo,Ho,Wd F3 VEX.F3
        54 (v)andps V,H,W NP VEX.NP EVEX.NP.W0{kz,b32}
        54 (v)andpd V,H,W 66 VEX.66 EVEX.66.W1{kz,b64}
        55 (v)andnps V,H,W NP VEX.NP EVEX.NP.W0{kz,b32}
        55 (v)andnpd V,H,W 66 VEX.66 EVEX.66.W1{kz,b64}
        56 (v)orps V,H,W NP VEX.NP EVEX.NP.W0{kz,b32}
        56 (v)orpd V,H,W 66 VEX.66 EVEX.66.W1{kz,b64}
        57 (v)xorps V,H,W NP VEX.NP EVEX.NP.W0{kz,b32}
        57 (v)xorpd V,H,W 66 VEX.66 EVEX.66.W1{kz,b64}
        58 (v)addps V,H,W NP VEX.NP EVEX.NP.W0{kz,b32,er}
        58 (v)addpd V,H,W 66 VEX.66 EVEX.66.W1{kz,b64,er}
        58 (v)addss Vo,Ho,Wd F3 VEX.F3 EVEX.F3.W0{kz,er}
        58 (v)addsd Vo,Ho,Wq F2 VEX.F2 EVEX.F2.W1{kz,er}
        59 (v)mulps V,H,W NP VEX.NP EVEX.NP.W0{kz,b32,er}
        59 (v)mulpd V,H,W 66 VEX.66 EVEX.66.W1{kz,b64,er}
        59 (v)mulss Vo,Ho,Wd F3 VEX.F3 EVEX.F3.W0{kz,er}
        59 (v)mulsd Vo,Ho,Wq F2 VEX.F2 EVEX.F2.W1{kz,er}
        5A (v)cvtps2pd V,Wh NP VEX.NP EVEX.NP.W0{kz,b32,sae}
        5A (v)cvtpd2ps Vh,W 66 VEX.66 EVEX.66.W1{kz,b64,er}
        5A (v)cvtss2sd Vo,Ho,Wd F3 VEX.F3 EVEX.F3.W0{kz,sae}
        5A (v)cvtsd2ss Vo,Ho,Wq F2 VEX.F2 EVEX.F2.W1{kz,er}
        5B (v)cvtdq2ps V,W NP VEX.NP EVEX.NP.W0{kz,b32,er}
        5B (v)cvtps2dq V,W 66 VEX.66 EVEX.66.W0{kz,b32,er}
        5B (v)cvttps2dq V,W F3 VEX.F3 EVEX.F3.W0{kz,b32,sae}
        5C (v)subps V,H,W NP VEX.NP EVEX.NP.W0{kz,b32,er}
        5C (v)subpd V,H,W 66 VEX.66 EVEX.66.W1{kz,b64,er}
        5C (v)subss Vo,Ho,Wd F3 VEX.F3 EVEX.F3.W0{kz,er}
        5C (v)subsd Vo,Ho,Wq F2 VEX.F2 EVEX.F2.W1{kz,er}
        5D (v)minps V,H,W NP VEX.NP EVEX.NP.W0{kz,b32,sae}
        5D (v)minpd V,H,W 66 VEX.66 EVEX.66.W1{kz,b64,sae}
        5D (v)minss Vo,Ho,Wd F3 VEX.F3 EVEX.F3.W0{kz,sae}
        5D (v)minsd Vo,Ho,Wq F2 VEX.F2 EVEX.F2.W1{kz,sae}
        5E (v)divps V,H,W NP VEX.NP EVEX.NP.W0{kz,b32,er}
        5E (v)divpd V,H,W 66 VEX.66 EVEX.66.W1{kz,b64,er}
        5E (v)divss Vo,Ho,Wd F3 VEX.F3 EVEX.F3.W0{kz,er}
        5E (v)divsd Vo,Ho,Wq F2 VEX.F2 EVEX.F2.W1{kz,er}
        5F (v)maxps V,H,W NP VEX.NP EVEX.NP.W0{kz,b32,sae}
        5F (v)maxpd V,H,W 66 VEX.66 EVEX.66.W1{kz,b64,sae}
        5F (v)maxss Vo,Ho,Wd F3 VEX.F3 EVEX.F3.W0{kz,sae}
        5F (v)maxsd Vo,Ho,Wq F2 VEX.F2 EVEX.F2.W1{kz,sae}
        7C (v)haddpd V,H,W 66 VEX.66
        7C (v)haddps V,H,W F2 VEX.F2
        7D (v)hsubpd V,H,W 66 VEX.66
        7D (v)hsubps V,H,W F2 VEX.F2
        AE/2 (v)ldmxcsr Md NP VEX.NP.128
        AE/3 (v)stmxcsr Md NP VEX.NP.128
        C2 (v)cmpps V,H,W,Ib NP VEX.NP
        C2 (v)cmppd V,H,W,Ib 66 VEX.66
        C2 (v)cmpss Vo,Ho,Wd,Ib F3 VEX.F3
        C2 (v)cmpsd Vo,Ho,Wq,Ib F2 VEX.F2
        C2 vcmpps KG,H,W,Ib EVEX.NP.W0{k,b32,sae}
        C2 vcmppd KG,H,W,Ib EVEX.66.W1{k,b64,sae}
        C2 vcmpss KG,Ho,Wd,Ib EVEX.F3.W0{k,sae}
        C2 vcmpsd KG,Ho,Wq,Ib EVEX.F2.W1{k,sae}
        C6 (v)shufps V,H,W,Ib NP VEX.NP EVEX.NP.W0{kz,b32}
        C6 (v)shufpd V,H,W,Ib 66 VEX.66 EVEX.66.W1{kz,b64}
        D0 (v)addsubpd V,H,W 66 VEX.66
        D0 (v)addsubps V,H,W F2 VEX.F2
        E6 (v)cvttpd2dq Vh,W 66 VEX.66 EVEX.66.W1{kz,b64,sae}
        E6 (v)cvtdq2pd V,Wh F3 VEX.F3 EVEX.F3.W0{kz,b32,noer}
        E6 (v)cvtpd2dq Vh,W F2 VEX.F2 EVEX.F2.W1{kz,b64,er}
        """);

    private static void AddSsePackedInteger() => Add(Map0F, NativeInstructionCategory.Vector, """
        60 (v)punpcklbw V,H,W 66 VEX.66 EVEX.66{kz}
        61 (v)punpcklwd V,H,W 66 VEX.66 EVEX.66{kz}
        62 (v)punpckldq V,H,W 66 VEX.66 EVEX.66.W0{kz,b32}
        63 (v)packsswb V,H,W 66 VEX.66 EVEX.66{kz}
        64 (v)pcmpgtb V,H,W 66 VEX.66
        64 vpcmpgtb KG,H,W EVEX.66{k}
        65 (v)pcmpgtw V,H,W 66 VEX.66
        65 vpcmpgtw KG,H,W EVEX.66{k}
        66 (v)pcmpgtd V,H,W 66 VEX.66
        66 vpcmpgtd KG,H,W EVEX.66.W0{k,b32}
        67 (v)packuswb V,H,W 66 VEX.66 EVEX.66{kz}
        68 (v)punpckhbw V,H,W 66 VEX.66 EVEX.66{kz}
        69 (v)punpckhwd V,H,W 66 VEX.66 EVEX.66{kz}
        6A (v)punpckhdq V,H,W 66 VEX.66 EVEX.66.W0{kz,b32}
        6B (v)packssdw V,H,W 66 VEX.66 EVEX.66.W0{kz,b32}
        6C (v)punpcklqdq V,H,W 66 VEX.66 EVEX.66.W1{kz,b64}
        6D (v)punpckhqdq V,H,W 66 VEX.66 EVEX.66.W1{kz,b64}
        6E (v)movq Vo,Eq 66.W1 VEX.66.128.W1 EVEX.66.128.W1
        6E (v)movd Vo,Ed 66 VEX.66.128.W0 EVEX.66.128.W0
        6F (v)movdqa V,W 66 VEX.66
        6F vmovdqa32 V,W EVEX.66.W0{kz}
        6F vmovdqa64 V,W EVEX.66.W1{kz}
        6F (v)movdqu V,W F3 VEX.F3
        6F vmovdqu32 V,W EVEX.F3.W0{kz}
        6F vmovdqu64 V,W EVEX.F3.W1{kz}
        6F vmovdqu8 V,W EVEX.F2.W0{kz}
        6F vmovdqu16 V,W EVEX.F2.W1{kz}
        70 (v)pshufd V,W,Ib 66 VEX.66 EVEX.66.W0{kz,b32}
        70 (v)pshufhw V,W,Ib F3 VEX.F3 EVEX.F3{kz}
        70 (v)pshuflw V,W,Ib F2 VEX.F2 EVEX.F2{kz}
        71/2 (v)psrlw H,U,Ib 66 VEX.66
        71/2 vpsrlw H,W,Ib EVEX.66{kz}
        71/4 (v)psraw H,U,Ib 66 VEX.66
        71/4 vpsraw H,W,Ib EVEX.66{kz}
        71/6 (v)psllw H,U,Ib 66 VEX.66
        71/6 vpsllw H,W,Ib EVEX.66{kz}
        72/2 (v)psrld H,U,Ib 66 VEX.66
        72/2 vpsrld H,W,Ib EVEX.66.W0{kz,b32}
        72/4 (v)psrad H,U,Ib 66 VEX.66
        72/4 vpsrad H,W,Ib EVEX.66.W0{kz,b32}
        72/4 vpsraq H,W,Ib EVEX.66.W1{kz,b64}
        72/6 (v)pslld H,U,Ib 66 VEX.66
        72/6 vpslld H,W,Ib EVEX.66.W0{kz,b32}
        73/2 (v)psrlq H,U,Ib 66 VEX.66
        73/2 vpsrlq H,W,Ib EVEX.66.W1{kz,b64}
        73/3 (v)psrldq H,U,Ib 66 VEX.66
        73/3 vpsrldq H,W,Ib EVEX.66
        73/6 (v)psllq H,U,Ib 66 VEX.66
        73/6 vpsllq H,W,Ib EVEX.66.W1{kz,b64}
        73/7 (v)pslldq H,U,Ib 66 VEX.66
        73/7 vpslldq H,W,Ib EVEX.66
        74 (v)pcmpeqb V,H,W 66 VEX.66
        74 vpcmpeqb KG,H,W EVEX.66{k}
        75 (v)pcmpeqw V,H,W 66 VEX.66
        75 vpcmpeqw KG,H,W EVEX.66{k}
        76 (v)pcmpeqd V,H,W 66 VEX.66
        76 vpcmpeqd KG,H,W EVEX.66.W0{k,b32}
        77 vzeroupper - VEX.NP.128
        77 vzeroall - VEX.NP.256
        7E (v)movq Eq,Vo 66.W1 VEX.66.128.W1 EVEX.66.128.W1
        7E (v)movd Ed,Vo 66 VEX.66.128.W0 EVEX.66.128.W0
        7E (v)movq Vo,Wq F3 VEX.F3.128 EVEX.F3.128.W1
        7F (v)movdqa W,V 66 VEX.66
        7F vmovdqa32 W,V EVEX.66.W0{kz}
        7F vmovdqa64 W,V EVEX.66.W1{kz}
        7F (v)movdqu W,V F3 VEX.F3
        7F vmovdqu32 W,V EVEX.F3.W0{kz}
        7F vmovdqu64 W,V EVEX.F3.W1{kz}
        7F vmovdqu8 W,V EVEX.F2.W0{kz}
        7F vmovdqu16 W,V EVEX.F2.W1{kz}
        C4 (v)pinsrw Vo,Ho,Rd/Mw,Ib 66 VEX.66.128 EVEX.66.128
        C5 (v)pextrw Gd,Uo,Ib 66 VEX.66.128 EVEX.66.128
        D1 (v)psrlw V,H,Wo 66 VEX.66 EVEX.66{kz}
        D2 (v)psrld V,H,Wo 66 VEX.66 EVEX.66.W0{kz}
        D3 (v)psrlq V,H,Wo 66 VEX.66 EVEX.66.W1{kz}
        D4 (v)paddq V,H,W 66 VEX.66 EVEX.66.W1{kz,b64}
        D5 (v)pmullw V,H,W 66 VEX.66 EVEX.66{kz}
        D6 (v)movq Wq,Vo 66 VEX.66.128 EVEX.66.128.W1
        D7 (v)pmovmskb Gd,U 66 VEX.66
        D8 (v)psubusb V,H,W 66 VEX.66 EVEX.66{kz}
        D9 (v)psubusw V,H,W 66 VEX.66 EVEX.66{kz}
        DA (v)pminub V,H,W 66 VEX.66 EVEX.66{kz}
        DB (v)pand V,H,W 66 VEX.66
        DB vpandd V,H,W EVEX.66.W0{kz,b32}
        DB vpandq V,H,W EVEX.66.W1{kz,b64}
        DC (v)paddusb V,H,W 66 VEX.66 EVEX.66{kz}
        DD (v)paddusw V,H,W 66 VEX.66 EVEX.66{kz}
        DE (v)pmaxub V,H,W 66 VEX.66 EVEX.66{kz}
        DF (v)pandn V,H,W 66 VEX.66
        DF vpandnd V,H,W EVEX.66.W0{kz,b32}
        DF vpandnq V,H,W EVEX.66.W1{kz,b64}
        E0 (v)pavgb V,H,W 66 VEX.66 EVEX.66{kz}
        E1 (v)psraw V,H,Wo 66 VEX.66 EVEX.66{kz}
        E2 (v)psrad V,H,Wo 66 VEX.66 EVEX.66.W0{kz}
        E2 vpsraq V,H,Wo EVEX.66.W1{kz}
        E3 (v)pavgw V,H,W 66 VEX.66 EVEX.66{kz}
        E4 (v)pmulhuw V,H,W 66 VEX.66 EVEX.66{kz}
        E5 (v)pmulhw V,H,W 66 VEX.66 EVEX.66{kz}
        E7 (v)movntdq Mx,V 66 VEX.66 EVEX.66.W0
        E8 (v)psubsb V,H,W 66 VEX.66 EVEX.66{kz}
        E9 (v)psubsw V,H,W 66 VEX.66 EVEX.66{kz}
        EA (v)pminsw V,H,W 66 VEX.66 EVEX.66{kz}
        EB (v)por V,H,W 66 VEX.66
        EB vpord V,H,W EVEX.66.W0{kz,b32}
        EB vporq V,H,W EVEX.66.W1{kz,b64}
        EC (v)paddsb V,H,W 66 VEX.66 EVEX.66{kz}
        ED (v)paddsw V,H,W 66 VEX.66 EVEX.66{kz}
        EE (v)pmaxsw V,H,W 66 VEX.66 EVEX.66{kz}
        EF (v)pxor V,H,W 66 VEX.66
        EF vpxord V,H,W EVEX.66.W0{kz,b32}
        EF vpxorq V,H,W EVEX.66.W1{kz,b64}
        F0 (v)lddqu V,Mx F2 VEX.F2
        F1 (v)psllw V,H,Wo 66 VEX.66 EVEX.66{kz}
        F2 (v)pslld V,H,Wo 66 VEX.66 EVEX.66.W0{kz}
        F3 (v)psllq V,H,Wo 66 VEX.66 EVEX.66.W1{kz}
        F4 (v)pmuludq V,H,W 66 VEX.66 EVEX.66.W1{kz,b64}
        F5 (v)pmaddwd V,H,W 66 VEX.66 EVEX.66{kz}
        F6 (v)psadbw V,H,W 66 VEX.66 EVEX.66
        F7 (v)maskmovdqu Vo,Uo 66 VEX.66.128 ds
        F8 (v)psubb V,H,W 66 VEX.66 EVEX.66{kz}
        F9 (v)psubw V,H,W 66 VEX.66 EVEX.66{kz}
        FA (v)psubd V,H,W 66 VEX.66 EVEX.66.W0{kz,b32}
        FB (v)psubq V,H,W 66 VEX.66 EVEX.66.W1{kz,b64}
        FC (v)paddb V,H,W 66 VEX.66 EVEX.66{kz}
        FD (v)paddw V,H,W 66 VEX.66 EVEX.66{kz}
        FE (v)paddd V,H,W 66 VEX.66 EVEX.66.W0{kz,b32}
        """);

    private static void AddSse38() => Add(Map0F38, NativeInstructionCategory.Vector, """
        00 (v)pshufb V,H,W 66 VEX.66 EVEX.66{kz}
        01 (v)phaddw V,H,W 66 VEX.66
        02 (v)phaddd V,H,W 66 VEX.66
        03 (v)phaddsw V,H,W 66 VEX.66
        04 (v)pmaddubsw V,H,W 66 VEX.66 EVEX.66{kz}
        05 (v)phsubw V,H,W 66 VEX.66
        06 (v)phsubd V,H,W 66 VEX.66
        07 (v)phsubsw V,H,W 66 VEX.66
        08 (v)psignb V,H,W 66 VEX.66
        09 (v)psignw V,H,W 66 VEX.66
        0A (v)psignd V,H,W 66 VEX.66
        0B (v)pmulhrsw V,H,W 66 VEX.66 EVEX.66{kz}
        10 pblendvb V,W,xmm0 66
        14 blendvps V,W,xmm0 66
        15 blendvpd V,W,xmm0 66
        17 (v)ptest V,W 66 VEX.66
        1C (v)pabsb V,W 66 VEX.66 EVEX.66{kz}
        1D (v)pabsw V,W 66 VEX.66 EVEX.66{kz}
        1E (v)pabsd V,W 66 VEX.66 EVEX.66.W0{kz,b32}
        20 (v)pmovsxbw V,Wh 66 VEX.66 EVEX.66{kz}
        21 (v)pmovsxbd V,Wc 66 VEX.66 EVEX.66{kz}
        22 (v)pmovsxbq V,We 66 VEX.66 EVEX.66{kz}
        23 (v)pmovsxwd V,Wh 66 VEX.66 EVEX.66{kz}
        24 (v)pmovsxwq V,Wc 66 VEX.66 EVEX.66{kz}
        25 (v)pmovsxdq V,Wh 66 VEX.66 EVEX.66.W0{kz}
        28 (v)pmuldq V,H,W 66 VEX.66 EVEX.66.W1{kz,b64}
        29 (v)pcmpeqq V,H,W 66 VEX.66
        29 vpcmpeqq KG,H,W EVEX.66.W1{k,b64}
        2A (v)movntdqa V,Mx 66 VEX.66 EVEX.66.W0
        2B (v)packusdw V,H,W 66 VEX.66 EVEX.66.W0{kz,b32}
        30 (v)pmovzxbw V,Wh 66 VEX.66 EVEX.66{kz}
        31 (v)pmovzxbd V,Wc 66 VEX.66 EVEX.66{kz}
        32 (v)pmovzxbq V,We 66 VEX.66 EVEX.66{kz}
        33 (v)pmovzxwd V,Wh 66 VEX.66 EVEX.66{kz}
        34 (v)pmovzxwq V,Wc 66 VEX.66 EVEX.66{kz}
        35 (v)pmovzxdq V,Wh 66 VEX.66 EVEX.66.W0{kz}
        37 (v)pcmpgtq V,H,W 66 VEX.66
        37 vpcmpgtq KG,H,W EVEX.66.W1{k,b64}
        38 (v)pminsb V,H,W 66 VEX.66 EVEX.66{kz}
        39 (v)pminsd V,H,W 66 VEX.66 EVEX.66.W0{kz,b32}
        39 vpminsq V,H,W EVEX.66.W1{kz,b64}
        3A (v)pminuw V,H,W 66 VEX.66 EVEX.66{kz}
        3B (v)pminud V,H,W 66 VEX.66 EVEX.66.W0{kz,b32}
        3B vpminuq V,H,W EVEX.66.W1{kz,b64}
        3C (v)pmaxsb V,H,W 66 VEX.66 EVEX.66{kz}
        3D (v)pmaxsd V,H,W 66 VEX.66 EVEX.66.W0{kz,b32}
        3D vpmaxsq V,H,W EVEX.66.W1{kz,b64}
        3E (v)pmaxuw V,H,W 66 VEX.66 EVEX.66{kz}
        3F (v)pmaxud V,H,W 66 VEX.66 EVEX.66.W0{kz,b32}
        3F vpmaxuq V,H,W EVEX.66.W1{kz,b64}
        40 (v)pmulld V,H,W 66 VEX.66 EVEX.66.W0{kz,b32}
        40 vpmullq V,H,W EVEX.66.W1{kz,b64}
        41 (v)phminposuw Vo,Wo 66 VEX.66.128
        """);

    private static void AddSse3A() => Add(Map0F3A, NativeInstructionCategory.Vector, """
        08 (v)roundps V,W,Ib 66 VEX.66
        08 vrndscaleps V,W,Ib EVEX.66.W0{kz,b32,sae}
        09 (v)roundpd V,W,Ib 66 VEX.66
        09 vrndscalepd V,W,Ib EVEX.66.W1{kz,b64,sae}
        0A (v)roundss Vo,Ho,Wd,Ib 66 VEX.66
        0A vrndscaless Vo,Ho,Wd,Ib EVEX.66.W0{kz,sae}
        0B (v)roundsd Vo,Ho,Wq,Ib 66 VEX.66
        0B vrndscalesd Vo,Ho,Wq,Ib EVEX.66.W1{kz,sae}
        0C (v)blendps V,H,W,Ib 66 VEX.66
        0D (v)blendpd V,H,W,Ib 66 VEX.66
        0E (v)pblendw V,H,W,Ib 66 VEX.66
        0F (v)palignr V,H,W,Ib 66 VEX.66 EVEX.66{kz}
        14 (v)pextrb Rd/Mb,Vo,Ib 66 VEX.66.128 EVEX.66.128
        15 (v)pextrw Rd/Mw,Vo,Ib 66 VEX.66.128 EVEX.66.128
        16 (v)pextrq Eq,Vo,Ib 66.W1 VEX.66.128.W1 EVEX.66.128.W1
        16 (v)pextrd Ed,Vo,Ib 66 VEX.66.128.W0 EVEX.66.128.W0
        17 (v)extractps Ed,Vo,Ib 66 VEX.66.128 EVEX.66.128
        20 (v)pinsrb Vo,Ho,Rd/Mb,Ib 66 VEX.66.128 EVEX.66.128
        21 (v)insertps Vo,Ho,Wd,Ib 66 VEX.66.128 EVEX.66.128.W0
        22 (v)pinsrq Vo,Ho,Eq,Ib 66.W1 VEX.66.128.W1 EVEX.66.128.W1
        22 (v)pinsrd Vo,Ho,Ed,Ib 66 VEX.66.128.W0 EVEX.66.128.W0
        40 (v)dpps V,H,W,Ib 66 VEX.66
        41 (v)dppd Vo,Ho,Wo,Ib 66 VEX.66.128
        42 (v)mpsadbw V,H,W,Ib 66 VEX.66 EVEX.F3.W0{kz}
        42 vdbpsadbw V,H,W,Ib EVEX.66.W0{kz}
        60 (v)pcmpestrm Vo,Wo,Ib 66 VEX.66.128
        61 (v)pcmpestri Vo,Wo,Ib 66 VEX.66.128
        62 (v)pcmpistrm Vo,Wo,Ib 66 VEX.66.128
        63 (v)pcmpistri Vo,Wo,Ib 66 VEX.66.128
        """);
}
