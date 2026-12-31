using Dotsider.Core.Analysis.Models;

namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// The AVX512-FP16 instructions, in EVEX maps 5 and 6 with a few in 0F 3A. Their fused multiply-adds
/// are listed with the other element types in <see cref="AddFma"/>.
/// </summary>
internal static partial class XarchTables
{
    private static void AddFp16()
    {
        Add(Map5, NativeInstructionCategory.Vector, """
            10 vmovsh Vo,Mw EVEX.F3.W0{kz}
            10 vmovsh Vo,Ho,Uo EVEX.F3.W0{kz}
            11 vmovsh Mw,Vo EVEX.F3.W0{k}
            11 vmovsh Uo,Ho,Vo EVEX.F3.W0{kz}
            1D vcvtss2sh Vo,Ho,Wd EVEX.NP.W0{kz,er}
            1D vcvtps2phx Vh,W EVEX.66.W0{kz,b32,er}
            2A vcvtsi2sh Vo,Ho,Ey EVEX.F3{er}
            2C vcvttsh2si Gy,Ww EVEX.F3{sae}
            2D vcvtsh2si Gy,Ww EVEX.F3{er}
            2E vucomish Vo,Ww EVEX.NP.W0{sae}
            2F vcomish Vo,Ww EVEX.NP.W0{sae}
            51 vsqrtph V,W EVEX.NP.W0{kz,b16,er}
            51 vsqrtsh Vo,Ho,Ww EVEX.F3.W0{kz,er}
            58 vaddph V,H,W EVEX.NP.W0{kz,b16,er}
            58 vaddsh Vo,Ho,Ww EVEX.F3.W0{kz,er}
            59 vmulph V,H,W EVEX.NP.W0{kz,b16,er}
            59 vmulsh Vo,Ho,Ww EVEX.F3.W0{kz,er}
            5A vcvtph2pd V,Wc EVEX.NP.W0{kz,b16,sae}
            5A vcvtpd2ph Vc,W EVEX.66.W1{kz,b64,er}
            5A vcvtsh2sd Vo,Ho,Ww EVEX.F3.W0{kz,sae}
            5A vcvtsd2sh Vo,Ho,Wq EVEX.F2.W1{kz,er}
            5B vcvtdq2ph Vh,W EVEX.NP.W0{kz,b32,er}
            5B vcvtqq2ph Vc,W EVEX.NP.W1{kz,b64,er}
            5B vcvtph2dq V,Wh EVEX.66.W0{kz,b16,er}
            5B vcvttph2dq V,Wh EVEX.F3.W0{kz,b16,sae}
            5C vsubph V,H,W EVEX.NP.W0{kz,b16,er}
            5C vsubsh Vo,Ho,Ww EVEX.F3.W0{kz,er}
            5D vminph V,H,W EVEX.NP.W0{kz,b16,sae}
            5D vminsh Vo,Ho,Ww EVEX.F3.W0{kz,sae}
            5E vdivph V,H,W EVEX.NP.W0{kz,b16,er}
            5E vdivsh Vo,Ho,Ww EVEX.F3.W0{kz,er}
            5F vmaxph V,H,W EVEX.NP.W0{kz,b16,sae}
            5F vmaxsh Vo,Ho,Ww EVEX.F3.W0{kz,sae}
            6E vmovw Vo,Rd/Mw EVEX.66.128
            78 vcvttph2udq V,Wh EVEX.NP.W0{kz,b16,sae}
            78 vcvttph2uqq V,Wc EVEX.66.W0{kz,b16,sae}
            78 vcvttsh2usi Gy,Ww EVEX.F3{sae}
            79 vcvtph2udq V,Wh EVEX.NP.W0{kz,b16,er}
            79 vcvtph2uqq V,Wc EVEX.66.W0{kz,b16,er}
            79 vcvtsh2usi Gy,Ww EVEX.F3{er}
            7A vcvttph2qq V,Wc EVEX.66.W0{kz,b16,sae}
            7A vcvtudq2ph Vh,W EVEX.F2.W0{kz,b32,er}
            7A vcvtuqq2ph Vc,W EVEX.F2.W1{kz,b64,er}
            7B vcvtph2qq V,Wc EVEX.66.W0{kz,b16,er}
            7B vcvtusi2sh Vo,Ho,Ey EVEX.F3{er}
            7C vcvttph2uw V,W EVEX.NP.W0{kz,b16,sae}
            7C vcvttph2w V,W EVEX.66.W0{kz,b16,sae}
            7D vcvtph2uw V,W EVEX.NP.W0{kz,b16,er}
            7D vcvtph2w V,W EVEX.66.W0{kz,b16,er}
            7D vcvtw2ph V,W EVEX.F3.W0{kz,b16,er}
            7D vcvtuw2ph V,W EVEX.F2.W0{kz,b16,er}
            7E vmovw Rd/Mw,Vo EVEX.66.128
            """);

        Add(Map6, NativeInstructionCategory.Vector, """
            13 vcvtsh2ss Vo,Ho,Ww EVEX.NP.W0{kz,sae}
            13 vcvtph2psx V,Wh EVEX.66.W0{kz,b16,sae}
            2C vscalefph V,H,W EVEX.66.W0{kz,b16,er}
            2D vscalefsh Vo,Ho,Ww EVEX.66.W0{kz,er}
            42 vgetexpph V,W EVEX.66.W0{kz,b16,sae}
            43 vgetexpsh Vo,Ho,Ww EVEX.66.W0{kz,sae}
            4C vrcpph V,W EVEX.66.W0{kz,b16}
            4D vrcpsh Vo,Ho,Ww EVEX.66.W0{kz}
            4E vrsqrtph V,W EVEX.66.W0{kz,b16}
            4F vrsqrtsh Vo,Ho,Ww EVEX.66.W0{kz}
            56 vfmaddcph V,H,W EVEX.F3.W0{kz,b32,er} diff
            56 vfcmaddcph V,H,W EVEX.F2.W0{kz,b32,er} diff
            57 vfmaddcsh Vo,Ho,Wd EVEX.F3.W0{kz,er} diff
            57 vfcmaddcsh Vo,Ho,Wd EVEX.F2.W0{kz,er} diff
            D6 vfmulcph V,H,W EVEX.F3.W0{kz,b32,er} diff
            D6 vfcmulcph V,H,W EVEX.F2.W0{kz,b32,er} diff
            D7 vfmulcsh Vo,Ho,Wd EVEX.F3.W0{kz,er} diff
            D7 vfcmulcsh Vo,Ho,Wd EVEX.F2.W0{kz,er} diff
            """);

        Add(Map0F3A, NativeInstructionCategory.Vector, """
            08 vrndscaleph V,W,Ib EVEX.NP.W0{kz,b16,sae}
            0A vrndscalesh Vo,Ho,Ww,Ib EVEX.NP.W0{kz,sae}
            26 vgetmantph V,W,Ib EVEX.NP.W0{kz,b16,sae}
            27 vgetmantsh Vo,Ho,Ww,Ib EVEX.NP.W0{kz,sae}
            56 vreduceph V,W,Ib EVEX.NP.W0{kz,b16,sae}
            57 vreducesh Vo,Ho,Ww,Ib EVEX.NP.W0{kz,sae}
            66 vfpclassph KG,W,Ib EVEX.NP.W0{k,b16}
            67 vfpclasssh KG,Ww,Ib EVEX.NP.W0{k}
            C2 vcmpph KG,H,W,Ib EVEX.NP.W0{k,b16,sae}
            C2 vcmpsh KG,Ho,Ww,Ib EVEX.F3.W0{k,sae}
            """);
    }
}
