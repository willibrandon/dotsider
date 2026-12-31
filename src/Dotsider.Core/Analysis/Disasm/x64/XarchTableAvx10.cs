using Dotsider.Core.Analysis.Models;

namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// The AVX10.2 instructions and their extensions: BF16 arithmetic, 8-bit floating-point and saturating conversions,
/// minimum and maximum selection, the read-shared vector loads (MOVRS), and ML-DSA.
/// </summary>
internal static partial class XarchTables
{
    private static void AddAvx10()
    {
        Add(Map0F, NativeInstructionCategory.Vector, """
            2E vucomxss Vo,Wd EVEX.F3.W0{sae}
            2E vucomxsd Vo,Wq EVEX.F2.W1{sae}
            2F vcomxss Vo,Wd EVEX.F3.W0{sae}
            2F vcomxsd Vo,Wq EVEX.F2.W1{sae}
            7E vmovd Vo,Wd EVEX.F3.128.W0
            D6 vmovd Wd,Vo EVEX.66.128.W0
            """);

        Add(Map0F38, NativeInstructionCategory.Vector, """
            52 vdpphps V,H,W EVEX.NP.W0{kz,b32}
            67 vcvt2ps2phx V,H,W EVEX.66.W0{kz,b32,er}
            74 vcvtbiasph2bf8 Vh,H,W EVEX.NP.W0{kz,b16}
            74 vcvtph2bf8 Vh,W EVEX.F3.W0{kz,b16}
            74 vcvt2ph2bf8 V,H,W EVEX.F2.W0{kz,b16}
            """);

        Add(Map0F3A, NativeInstructionCategory.Vector, """
            DC vpmldsabflydq V,H,W,Ib EVEX.66.W1
            08 vrndscalebf16 V,W,Ib EVEX.F2.W0{kz,b16}
            26 vgetmantbf16 V,W,Ib EVEX.F2.W0{kz,b16}
            52 vminmaxps V,H,W,Ib EVEX.66.W0{kz,b32,sae}
            52 vminmaxpd V,H,W,Ib EVEX.66.W1{kz,b64,sae}
            52 vminmaxph V,H,W,Ib EVEX.NP.W0{kz,b16,sae}
            52 vminmaxbf16 V,H,W,Ib EVEX.F2.W0{kz,b16}
            53 vminmaxss Vo,Ho,Wd,Ib EVEX.66.W0{kz,sae}
            53 vminmaxsd Vo,Ho,Wq,Ib EVEX.66.W1{kz,sae}
            53 vminmaxsh Vo,Ho,Ww,Ib EVEX.NP.W0{kz,sae}
            56 vreducebf16 V,W,Ib EVEX.F2.W0{kz,b16}
            66 vfpclassbf16 KG,W,Ib EVEX.F2.W0{k,b16}
            C2 vcmpbf16 KG,H,W,Ib EVEX.F2.W0{k,b16}
            """);

        Add(Map5, NativeInstructionCategory.Vector, """
            18 vcvtbiasph2hf8 Vh,H,W EVEX.NP.W0{kz,b16}
            18 vcvtph2hf8 Vh,W EVEX.F3.W0{kz,b16}
            18 vcvt2ph2hf8 V,H,W EVEX.F2.W0{kz,b16}
            1B vcvtbiasph2hf8s Vh,H,W EVEX.NP.W0{kz,b16}
            1B vcvtph2hf8s Vh,W EVEX.F3.W0{kz,b16}
            1B vcvt2ph2hf8s V,H,W EVEX.F2.W0{kz,b16}
            1E vcvthf82ph V,Wh EVEX.F2.W0{kz}
            2E vucomxsh Vo,Ww EVEX.F3.W0{sae}
            2F vcomisbf16 Vo,Ww EVEX.66.W0
            2F vcomxsh Vo,Ww EVEX.F3.W0{sae}
            51 vsqrtbf16 V,W EVEX.66.W0{kz,b16}
            58 vaddbf16 V,H,W EVEX.66.W0{kz,b16}
            59 vmulbf16 V,H,W EVEX.66.W0{kz,b16}
            5C vsubbf16 V,H,W EVEX.66.W0{kz,b16}
            5D vminbf16 V,H,W EVEX.66.W0{kz,b16}
            5E vdivbf16 V,H,W EVEX.66.W0{kz,b16}
            5F vmaxbf16 V,H,W EVEX.66.W0{kz,b16}
            68 vcvttph2ibs V,W EVEX.NP.W0{kz,b16,sae}
            68 vcvttps2ibs V,W EVEX.66.W0{kz,b32,sae}
            68 vcvttbf162ibs V,W EVEX.F2.W0{kz,b16}
            69 vcvtph2ibs V,W EVEX.NP.W0{kz,b16,er}
            69 vcvtps2ibs V,W EVEX.66.W0{kz,b32,er}
            69 vcvtbf162ibs V,W EVEX.F2.W0{kz,b16}
            6A vcvttph2iubs V,W EVEX.NP.W0{kz,b16,sae}
            6A vcvttps2iubs V,W EVEX.66.W0{kz,b32,sae}
            6A vcvttbf162iubs V,W EVEX.F2.W0{kz,b16}
            6B vcvtph2iubs V,W EVEX.NP.W0{kz,b16,er}
            6B vcvtps2iubs V,W EVEX.66.W0{kz,b32,er}
            6B vcvtbf162iubs V,W EVEX.F2.W0{kz,b16}
            6C vcvttps2udqs V,W EVEX.NP.W0{kz,b32,sae}
            6C vcvttpd2udqs Vh,W EVEX.NP.W1{kz,b64,sae}
            6C vcvttps2uqqs V,Wh EVEX.66.W0{kz,b32,sae}
            6C vcvttpd2uqqs V,W EVEX.66.W1{kz,b64,sae}
            6C vcvttss2usis Gy,Wd EVEX.F3{sae}
            6C vcvttsd2usis Gy,Wq EVEX.F2{sae}
            6D vcvttps2dqs V,W EVEX.NP.W0{kz,b32,sae}
            6D vcvttpd2dqs Vh,W EVEX.NP.W1{kz,b64,sae}
            6D vcvttps2qqs V,Wh EVEX.66.W0{kz,b32,sae}
            6D vcvttpd2qqs V,W EVEX.66.W1{kz,b64,sae}
            6D vcvttss2sis Gy,Wd EVEX.F3{sae}
            6D vcvttsd2sis Gy,Wq EVEX.F2{sae}
            6E vmovw Vo,Ww EVEX.F3.128.W0
            6F vmovrsb V,Mx EVEX.F2.W0{kz}
            6F vmovrsw V,Mx EVEX.F2.W1{kz}
            6F vmovrsd V,Mx EVEX.F3.W0{kz}
            6F vmovrsq V,Mx EVEX.F3.W1{kz}
            74 vcvtbiasph2bf8s Vh,H,W EVEX.NP.W0{kz,b16}
            74 vcvtph2bf8s Vh,W EVEX.F3.W0{kz,b16}
            74 vcvt2ph2bf8s V,H,W EVEX.F2.W0{kz,b16}
            7E vmovw Ww,Vo EVEX.F3.128.W0
            """);

        Add(Map6, NativeInstructionCategory.Vector, """
            2C vscalefbf16 V,H,W EVEX.NP.W0{kz,b16}
            42 vgetexpbf16 V,W EVEX.NP.W0{kz,b16}
            4C vrcpbf16 V,W EVEX.NP.W0{kz,b16}
            4E vrsqrtbf16 V,W EVEX.NP.W0{kz,b16}
            """);
    }
}
