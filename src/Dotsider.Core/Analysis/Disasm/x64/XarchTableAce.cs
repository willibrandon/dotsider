using Dotsider.Core.Analysis.Models;

namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// The AI Compute Extensions (ACE) that AMD and Intel define together, and the AVX10.3 vector
/// instructions from the same specification: outer products into tiles, conversions between the 4-, 6-, 8-
/// and 16-bit formats, byte unpacking, and bit-matrix products.
/// </summary>
internal static partial class XarchTables
{
    private static void AddAce()
    {
        Add(Map0F38, NativeInstructionCategory.Vector, """
            41 vpmovssdb Wc,V EVEX.F3.W0{kz}
            48 top1ps TG,U,H EVEX.NP.512.W0{er}
            48 top1pd TG,U,H EVEX.F2.512.W1{er}
            49=C0 bsrinit - VEX.F2.128.W1
            4A tilemovrow TG,U,Bd EVEX.66.512.W1
            4B tilemovcol TG,U,Bd EVEX.66.512.W1
            5C top2bf16ps TG,U,H EVEX.F3.512.W0
            5C top2phps TG,U,H EVEX.F2.512.W0
            5E top4buud TG,U,H EVEX.NP.512.W0
            5E top4busd TG,U,H EVEX.66.512.W0
            5E top4bsud TG,U,H EVEX.F3.512.W0
            5E top4bssd TG,U,H EVEX.F2.512.W0
            74 vcvtbiasbf162bf8 Vh,H,W EVEX.NP.W1{kz,b16}
            74 vcvtbf162bf8 Vh,W EVEX.F3.W1{kz,b16}
            74 vcvt2bf162bf8 V,H,W EVEX.F2.W1{kz,b16}
            """);

        Add(Map0F3A, NativeInstructionCategory.Vector, """
            07 tilemovrow TG,U,Ib EVEX.66.512.W1
            2F tilemovcol TG,U,Ib EVEX.66.512.W1
            3D vunpackb V,W,Ib EVEX.NP.W0{kz}
            8C top8fmxbf4ps TG,U,H,Ib EVEX.F3.512.W0
            8D top4mxbf8ps TG,U,H,Ib EVEX.NP.512.W0
            8D top4mxhf8ps TG,U,H,Ib EVEX.66.512.W0
            8D top4mxhbf8ps TG,U,H,Ib EVEX.F3.512.W0
            8D top4mxbhf8ps TG,U,H,Ib EVEX.F2.512.W0
            8E top8fmxnuups TG,U,H,Ib EVEX.NP.512.W0
            8E top8fmxnusps TG,U,H,Ib EVEX.66.512.W0
            8E top8fmxnsups TG,U,H,Ib EVEX.F3.512.W0
            8E top8fmxnssps TG,U,H,Ib EVEX.F2.512.W0
            8F top4mxbuups TG,U,H,Ib EVEX.NP.512.W0
            8F top4mxbusps TG,U,H,Ib EVEX.66.512.W0
            8F top4mxbsups TG,U,H,Ib EVEX.F3.512.W0
            8F top4mxbssps TG,U,H,Ib EVEX.F2.512.W0
            """);

        Add(Map5, NativeInstructionCategory.Vector, """
            16 vcvtbf162uf8 Vh,W EVEX.F3.W1{kz,b16}
            16 vcvt2bf162uf8 V,H,W EVEX.F2.W1{kz,b16}
            17 vcvtbf162uf8s Vh,W EVEX.F3.W1{kz,b16}
            17 vcvt2bf162uf8s V,H,W EVEX.F2.W1{kz,b16}
            18 vcvtbiasbf162hf8 Vh,H,W EVEX.NP.W1{kz,b16}
            18 vcvtbf162hf8 Vh,W EVEX.F3.W1{kz,b16}
            18 vcvt2bf162hf8 V,H,W EVEX.F2.W1{kz,b16}
            1B vcvtbiasbf162hf8s Vh,H,W EVEX.NP.W1{kz,b16}
            1B vcvtbf162hf8s Vh,W EVEX.F3.W1{kz,b16}
            1B vcvt2bf162hf8s V,H,W EVEX.F2.W1{kz,b16}
            75 vcvtph2uns Vc,W EVEX.F3.W0{b16}
            75 vcvt2ph2uns Vh,H,W EVEX.F2.W0{b16}
            76 vcvtbiasph2bf4s Vc,H,W EVEX.NP.W0{b16}
            76 vcvtph2bf4s Vc,W EVEX.F3.W0{b16}
            76 vcvt2ph2bf4s Vh,H,W EVEX.F2.W0{b16}
            77 vcvtph2sns Vc,W EVEX.F3.W0{b16}
            77 vcvt2ph2sns Vh,H,W EVEX.F2.W0{b16}
            75 vcvtbf162uns Vc,W EVEX.F3.W1{b16}
            75 vcvt2bf162uns Vh,H,W EVEX.F2.W1{b16}
            76 vcvtbiasbf162bf4s Vc,H,W EVEX.NP.W1{b16}
            76 vcvtbf162bf4s Vc,W EVEX.F3.W1{b16}
            76 vcvt2bf162bf4s Vh,H,W EVEX.F2.W1{b16}
            77 vcvtbf162sns Vc,W EVEX.F3.W1{b16}
            77 vcvt2bf162sns Vh,H,W EVEX.F2.W1{b16}
            74 vcvtbiasbf162bf8s Vh,H,W EVEX.NP.W1{kz,b16}
            74 vcvtbf162bf8s Vh,W EVEX.F3.W1{kz,b16}
            74 vcvt2bf162bf8s V,H,W EVEX.F2.W1{kz,b16}
            1F vcvthf82bf16 V,Wh EVEX.F2.W0{kz}
            1F vcvtbf82bf16 V,Wh EVEX.F2.W1{kz}
            36 vcvthf82ps V,Wc EVEX.NP.W0{kz}
            36 vcvtbf82ps V,Wc EVEX.NP.W1{kz}
            37 vcvtbf42hf8 V,Wh EVEX.NP.W0{kz}
            37 vcvthf62hf8 V,U EVEX.66.W0{kz}
            37 vcvtbf62hf8 V,U EVEX.66.W1{kz}
            38 vcvtbiasps2hf8 Vc,H,W EVEX.NP.W0{kz,b32}
            38 vcvtrops2hf8 Vc,W EVEX.66.W0{kz,b32}
            38 vcvtps2hf8 Vc,W EVEX.F3.W0{kz,b32}
            39 vcvtbiasps2bf8 Vc,H,W EVEX.NP.W0{kz,b32}
            39 vcvtps2bf8 Vc,W EVEX.F3.W0{kz,b32}
            3A vcvtbiasps2hf8s Vc,H,W EVEX.NP.W0{kz,b32}
            3A vcvtrops2hf8s Vc,W EVEX.66.W0{kz,b32}
            3A vcvtps2hf8s Vc,W EVEX.F3.W0{kz,b32}
            3B vcvtbiasps2bf8s Vc,H,W EVEX.NP.W0{kz,b32}
            3B vcvtps2bf8s Vc,W EVEX.F3.W0{kz,b32}
            3C vcvthf82hf6s U,V EVEX.F3.W0
            3D vcvthf82bf4s Wh,V EVEX.F3.W0
            3D vcvtbf82bf4s Wh,V EVEX.F3.W1
            3E vcvtbf82bf6s U,V EVEX.F3.W1
            """);

        Add(Map6, NativeInstructionCategory.Vector, """
            60 vpinterleavelb V,H,W EVEX.66.W0{kz}
            61 vpinterleavelw V,H,W EVEX.66.W0{kz}
            68 vpinterleavehb V,H,W EVEX.66.W0{kz}
            69 vpinterleavehw V,H,W EVEX.66.W0{kz}
            80 vbmacor16x16x16 V,H,W EVEX.NP.256.W0 EVEX.NP.512.W0
            80 vbmacxor16x16x16 V,H,W EVEX.NP.256.W1 EVEX.NP.512.W1
            81 vbitrev V,W EVEX.NP.W0{kz}
            95/0 bsrmovf bsr0,H,W EVEX.NP.512.W1
            95/0 bsrmovh bsr0,W EVEX.F2.512.W1
            95/0 bsrmovh W,bsr0 EVEX.F2.512.W0
            95/0 bsrmovl bsr0,W EVEX.F3.512.W1
            95/0 bsrmovl W,bsr0 EVEX.F3.512.W0
            """);
    }
}
