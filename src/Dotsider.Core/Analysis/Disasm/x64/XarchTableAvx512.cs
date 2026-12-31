using Dotsider.Core.Analysis.Models;

namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// The AVX-512 instructions that exist only with an EVEX prefix, including the ones Knights Landing
/// and Knights Mill added.
/// </summary>
internal static partial class XarchTables
{
    private static void AddAvx512()
    {
        Add(Map0F, NativeInstructionCategory.Vector, """
            5B vcvtqq2ps Vh,W EVEX.NP.W1{kz,b64,er}
            72/0 vprord H,W,Ib EVEX.66.W0{kz,b32}
            72/0 vprorq H,W,Ib EVEX.66.W1{kz,b64}
            72/1 vprold H,W,Ib EVEX.66.W0{kz,b32}
            72/1 vprolq H,W,Ib EVEX.66.W1{kz,b64}
            78 vcvttps2udq V,W EVEX.NP.W0{kz,b32,sae}
            78 vcvttpd2udq Vh,W EVEX.NP.W1{kz,b64,sae}
            78 vcvttps2uqq V,Wh EVEX.66.W0{kz,b32,sae}
            78 vcvttpd2uqq V,W EVEX.66.W1{kz,b64,sae}
            78 vcvttss2usi Gy,Wd EVEX.F3{sae}
            78 vcvttsd2usi Gy,Wq EVEX.F2{sae}
            79 vcvtps2udq V,W EVEX.NP.W0{kz,b32,er}
            79 vcvtpd2udq Vh,W EVEX.NP.W1{kz,b64,er}
            79 vcvtps2uqq V,Wh EVEX.66.W0{kz,b32,er}
            79 vcvtpd2uqq V,W EVEX.66.W1{kz,b64,er}
            79 vcvtss2usi Gy,Wd EVEX.F3{er}
            79 vcvtsd2usi Gy,Wq EVEX.F2{er}
            7A vcvttps2qq V,Wh EVEX.66.W0{kz,b32,sae}
            7A vcvttpd2qq V,W EVEX.66.W1{kz,b64,sae}
            7A vcvtudq2pd V,Wh EVEX.F3.W0{kz,b32,noer}
            7A vcvtuqq2pd V,W EVEX.F3.W1{kz,b64,er}
            7A vcvtudq2ps V,W EVEX.F2.W0{kz,b32,er}
            7A vcvtuqq2ps Vh,W EVEX.F2.W1{kz,b64,er}
            7B vcvtps2qq V,Wh EVEX.66.W0{kz,b32,er}
            7B vcvtpd2qq V,W EVEX.66.W1{kz,b64,er}
            7B vcvtusi2ss Vo,Ho,Ey EVEX.F3{er}
            7B vcvtusi2sd Vo,Ho,Ey EVEX.F2.W0{noer} EVEX.F2.W1{er}
            E6 vcvtqq2pd V,W EVEX.F3.W1{kz,b64,er}
            """);

        AddAvx512Permutes();
        AddAvx512Arithmetic();
        AddAvx512WithImmediate();
        AddKnights();
    }

    /// <summary>Moves between lanes, lengths, element widths and register files.</summary>
    private static void AddAvx512Permutes() => Add(Map0F38, NativeInstructionCategory.Vector, """
        10 vpmovuswb Wh,V EVEX.F3.W0{kz}
        11 vpmovusdb Wc,V EVEX.F3.W0{kz}
        12 vpmovusqb We,V EVEX.F3.W0{kz}
        13 vpmovusdw Wh,V EVEX.F3.W0{kz}
        14 vpmovusqw Wc,V EVEX.F3.W0{kz}
        15 vpmovusqd Wh,V EVEX.F3.W0{kz}
        16 vpermpd V,H,W EVEX.66.256.512.W1{kz,b64}
        19 vbroadcastf32x2 V,Wq EVEX.66.256.512.W0{kz}
        1A vbroadcastf32x4 V,Mo EVEX.66.256.512.W0{kz}
        1A vbroadcastf64x2 V,Mo EVEX.66.256.512.W1{kz}
        1B vbroadcastf32x8 V,Mu EVEX.66.512.W0{kz}
        1B vbroadcastf64x4 V,Mu EVEX.66.512.W1{kz}
        20 vpmovswb Wh,V EVEX.F3.W0{kz}
        21 vpmovsdb Wc,V EVEX.F3.W0{kz}
        22 vpmovsqb We,V EVEX.F3.W0{kz}
        23 vpmovsdw Wh,V EVEX.F3.W0{kz}
        24 vpmovsqw Wc,V EVEX.F3.W0{kz}
        25 vpmovsqd Wh,V EVEX.F3.W0{kz}
        28 vpmovm2b V,KR EVEX.F3.W0
        28 vpmovm2w V,KR EVEX.F3.W1
        29 vpmovb2m KG,U EVEX.F3.W0
        29 vpmovw2m KG,U EVEX.F3.W1
        2A vpbroadcastmb2q V,KR EVEX.F3.W1
        30 vpmovwb Wh,V EVEX.F3.W0{kz}
        31 vpmovdb Wc,V EVEX.F3.W0{kz}
        32 vpmovqb We,V EVEX.F3.W0{kz}
        33 vpmovdw Wh,V EVEX.F3.W0{kz}
        34 vpmovqw Wc,V EVEX.F3.W0{kz}
        35 vpmovqd Wh,V EVEX.F3.W0{kz}
        36 vpermq V,H,W EVEX.66.256.512.W1{kz,b64}
        38 vpmovm2d V,KR EVEX.F3.W0
        38 vpmovm2q V,KR EVEX.F3.W1
        39 vpmovd2m KG,U EVEX.F3.W0
        39 vpmovq2m KG,U EVEX.F3.W1
        3A vpbroadcastmw2d V,KR EVEX.F3.W0
        59 vbroadcasti32x2 V,Wq EVEX.66.W0{kz}
        5A vbroadcasti32x4 V,Mo EVEX.66.256.512.W0{kz}
        5A vbroadcasti64x2 V,Mo EVEX.66.256.512.W1{kz}
        5B vbroadcasti32x8 V,Mu EVEX.66.512.W0{kz}
        5B vbroadcasti64x4 V,Mu EVEX.66.512.W1{kz}
        62 vpexpandb V,W EVEX.66.W0{kz,n1}
        62 vpexpandw V,W EVEX.66.W1{kz,n2}
        63 vpcompressb W,V EVEX.66.W0{kz,n1}
        63 vpcompressw W,V EVEX.66.W1{kz,n2}
        64 vpblendmd V,H,W EVEX.66.W0{kz,b32}
        64 vpblendmq V,H,W EVEX.66.W1{kz,b64}
        65 vblendmps V,H,W EVEX.66.W0{kz,b32}
        65 vblendmpd V,H,W EVEX.66.W1{kz,b64}
        66 vpblendmb V,H,W EVEX.66.W0{kz}
        66 vpblendmw V,H,W EVEX.66.W1{kz}
        75 vpermi2b V,H,W EVEX.66.W0{kz}
        75 vpermi2w V,H,W EVEX.66.W1{kz}
        76 vpermi2d V,H,W EVEX.66.W0{kz,b32}
        76 vpermi2q V,H,W EVEX.66.W1{kz,b64}
        77 vpermi2ps V,H,W EVEX.66.W0{kz,b32}
        77 vpermi2pd V,H,W EVEX.66.W1{kz,b64}
        7A vpbroadcastb V,Rd EVEX.66.W0{kz}
        7B vpbroadcastw V,Rd EVEX.66.W0{kz}
        7C vpbroadcastd V,Rd EVEX.66.W0{kz}
        7C vpbroadcastq V,Rq EVEX.66.W1{kz}
        7D vpermt2b V,H,W EVEX.66.W0{kz}
        7D vpermt2w V,H,W EVEX.66.W1{kz}
        7E vpermt2d V,H,W EVEX.66.W0{kz,b32}
        7E vpermt2q V,H,W EVEX.66.W1{kz,b64}
        7F vpermt2ps V,H,W EVEX.66.W0{kz,b32}
        7F vpermt2pd V,H,W EVEX.66.W1{kz,b64}
        88 vexpandps V,W EVEX.66.W0{kz,n4}
        88 vexpandpd V,W EVEX.66.W1{kz,n8}
        89 vpexpandd V,W EVEX.66.W0{kz,n4}
        89 vpexpandq V,W EVEX.66.W1{kz,n8}
        8A vcompressps W,V EVEX.66.W0{kz,n4}
        8A vcompresspd W,V EVEX.66.W1{kz,n8}
        8B vpcompressd W,V EVEX.66.W0{kz,n4}
        8B vpcompressq W,V EVEX.66.W1{kz,n8}
        8D vpermb V,H,W EVEX.66.W0{kz}
        8D vpermw V,H,W EVEX.66.W1{kz}
        90 vpgatherdd V,Xdx EVEX.66.W0{k!} diff
        90 vpgatherdq V,Xqh EVEX.66.W1{k!} diff
        91 vpgatherqd Vh,Xdx EVEX.66.W0{k!} diff
        91 vpgatherqq V,Xqx EVEX.66.W1{k!} diff
        92 vgatherdps V,Xdx EVEX.66.W0{k!} diff
        92 vgatherdpd V,Xqh EVEX.66.W1{k!} diff
        93 vgatherqps Vh,Xdx EVEX.66.W0{k!} diff
        93 vgatherqpd V,Xqx EVEX.66.W1{k!} diff
        A0 vpscatterdd Xdx,V EVEX.66.W0{k!}
        A0 vpscatterdq Xqh,V EVEX.66.W1{k!}
        A1 vpscatterqd Xdx,Vh EVEX.66.W0{k!}
        A1 vpscatterqq Xqx,V EVEX.66.W1{k!}
        A2 vscatterdps Xdx,V EVEX.66.W0{k!}
        A2 vscatterdpd Xqh,V EVEX.66.W1{k!}
        A3 vscatterqps Xdx,Vh EVEX.66.W0{k!}
        A3 vscatterqpd Xqx,V EVEX.66.W1{k!}
        """);

    private static void AddAvx512Arithmetic() => Add(Map0F38, NativeInstructionCategory.Vector, """
        10 vpsrlvw V,H,W EVEX.66.W1{kz}
        11 vpsravw V,H,W EVEX.66.W1{kz}
        12 vpsllvw V,H,W EVEX.66.W1{kz}
        14 vprorvd V,H,W EVEX.66.W0{kz,b32}
        14 vprorvq V,H,W EVEX.66.W1{kz,b64}
        15 vprolvd V,H,W EVEX.66.W0{kz,b32}
        15 vprolvq V,H,W EVEX.66.W1{kz,b64}
        1F vpabsq V,W EVEX.66.W1{kz,b64}
        26 vptestmb KG,H,W EVEX.66.W0{k}
        26 vptestmw KG,H,W EVEX.66.W1{k}
        26 vptestnmb KG,H,W EVEX.F3.W0{k}
        26 vptestnmw KG,H,W EVEX.F3.W1{k}
        27 vptestmd KG,H,W EVEX.66.W0{k,b32}
        27 vptestmq KG,H,W EVEX.66.W1{k,b64}
        27 vptestnmd KG,H,W EVEX.F3.W0{k,b32}
        27 vptestnmq KG,H,W EVEX.F3.W1{k,b64}
        2C vscalefps V,H,W EVEX.66.W0{kz,b32,er}
        2C vscalefpd V,H,W EVEX.66.W1{kz,b64,er}
        2D vscalefss Vo,Ho,Wd EVEX.66.W0{kz,er}
        2D vscalefsd Vo,Ho,Wq EVEX.66.W1{kz,er}
        42 vgetexpps V,W EVEX.66.W0{kz,b32,sae}
        42 vgetexppd V,W EVEX.66.W1{kz,b64,sae}
        43 vgetexpss Vo,Ho,Wd EVEX.66.W0{kz,sae}
        43 vgetexpsd Vo,Ho,Wq EVEX.66.W1{kz,sae}
        44 vplzcntd V,W EVEX.66.W0{kz,b32}
        44 vplzcntq V,W EVEX.66.W1{kz,b64}
        4C vrcp14ps V,W EVEX.66.W0{kz,b32}
        4C vrcp14pd V,W EVEX.66.W1{kz,b64}
        4D vrcp14ss Vo,Ho,Wd EVEX.66.W0{kz}
        4D vrcp14sd Vo,Ho,Wq EVEX.66.W1{kz}
        4E vrsqrt14ps V,W EVEX.66.W0{kz,b32}
        4E vrsqrt14pd V,W EVEX.66.W1{kz,b64}
        4F vrsqrt14ss Vo,Ho,Wd EVEX.66.W0{kz}
        4F vrsqrt14sd Vo,Ho,Wq EVEX.66.W1{kz}
        52 vdpbf16ps V,H,W EVEX.F3.W0{kz,b32}
        54 vpopcntb V,W EVEX.66.W0{kz}
        54 vpopcntw V,W EVEX.66.W1{kz}
        55 vpopcntd V,W EVEX.66.W0{kz,b32}
        55 vpopcntq V,W EVEX.66.W1{kz,b64}
        68 vp2intersectd KG,H,W EVEX.F2.W0{b32}
        68 vp2intersectq KG,H,W EVEX.F2.W1{b64}
        70 vpshldvw V,H,W EVEX.66.W1{kz}
        71 vpshldvd V,H,W EVEX.66.W0{kz,b32}
        71 vpshldvq V,H,W EVEX.66.W1{kz,b64}
        72 vpshrdvw V,H,W EVEX.66.W1{kz}
        72 vcvtne2ps2bf16 V,H,W EVEX.F2.W0{kz,b32}
        73 vpshrdvd V,H,W EVEX.66.W0{kz,b32}
        73 vpshrdvq V,H,W EVEX.66.W1{kz,b64}
        83 vpmultishiftqb V,H,W EVEX.66.W1{kz,b64}
        8F vpshufbitqmb KG,H,W EVEX.66.W0{k}
        C4 vpconflictd V,W EVEX.66.W0{kz,b32}
        C4 vpconflictq V,W EVEX.66.W1{kz,b64}
        """);

    private static void AddAvx512WithImmediate() => Add(Map0F3A, NativeInstructionCategory.Vector, """
        03 valignd V,H,W,Ib EVEX.66.W0{kz,b32}
        03 valignq V,H,W,Ib EVEX.66.W1{kz,b64}
        18 vinsertf32x4 V,H,Wo,Ib EVEX.66.256.512.W0{kz}
        18 vinsertf64x2 V,H,Wo,Ib EVEX.66.256.512.W1{kz}
        19 vextractf32x4 Wo,V,Ib EVEX.66.256.512.W0{kz}
        19 vextractf64x2 Wo,V,Ib EVEX.66.256.512.W1{kz}
        1A vinsertf32x8 V,H,Wu,Ib EVEX.66.512.W0{kz}
        1A vinsertf64x4 V,H,Wu,Ib EVEX.66.512.W1{kz}
        1B vextractf32x8 Wu,V,Ib EVEX.66.512.W0{kz}
        1B vextractf64x4 Wu,V,Ib EVEX.66.512.W1{kz}
        1E vpcmpud KG,H,W,Ib EVEX.66.W0{k,b32}
        1E vpcmpuq KG,H,W,Ib EVEX.66.W1{k,b64}
        1F vpcmpd KG,H,W,Ib EVEX.66.W0{k,b32}
        1F vpcmpq KG,H,W,Ib EVEX.66.W1{k,b64}
        23 vshuff32x4 V,H,W,Ib EVEX.66.256.512.W0{kz,b32}
        23 vshuff64x2 V,H,W,Ib EVEX.66.256.512.W1{kz,b64}
        25 vpternlogd V,H,W,Ib EVEX.66.W0{kz,b32}
        25 vpternlogq V,H,W,Ib EVEX.66.W1{kz,b64}
        26 vgetmantps V,W,Ib EVEX.66.W0{kz,b32,sae}
        26 vgetmantpd V,W,Ib EVEX.66.W1{kz,b64,sae}
        27 vgetmantss Vo,Ho,Wd,Ib EVEX.66.W0{kz,sae}
        27 vgetmantsd Vo,Ho,Wq,Ib EVEX.66.W1{kz,sae}
        38 vinserti32x4 V,H,Wo,Ib EVEX.66.256.512.W0{kz}
        38 vinserti64x2 V,H,Wo,Ib EVEX.66.256.512.W1{kz}
        39 vextracti32x4 Wo,V,Ib EVEX.66.256.512.W0{kz}
        39 vextracti64x2 Wo,V,Ib EVEX.66.256.512.W1{kz}
        3A vinserti32x8 V,H,Wu,Ib EVEX.66.512.W0{kz}
        3A vinserti64x4 V,H,Wu,Ib EVEX.66.512.W1{kz}
        3B vextracti32x8 Wu,V,Ib EVEX.66.512.W0{kz}
        3B vextracti64x4 Wu,V,Ib EVEX.66.512.W1{kz}
        3E vpcmpub KG,H,W,Ib EVEX.66.W0{k}
        3E vpcmpuw KG,H,W,Ib EVEX.66.W1{k}
        3F vpcmpb KG,H,W,Ib EVEX.66.W0{k}
        3F vpcmpw KG,H,W,Ib EVEX.66.W1{k}
        43 vshufi32x4 V,H,W,Ib EVEX.66.256.512.W0{kz,b32}
        43 vshufi64x2 V,H,W,Ib EVEX.66.256.512.W1{kz,b64}
        50 vrangeps V,H,W,Ib EVEX.66.W0{kz,b32,sae}
        50 vrangepd V,H,W,Ib EVEX.66.W1{kz,b64,sae}
        51 vrangess Vo,Ho,Wd,Ib EVEX.66.W0{kz,sae}
        51 vrangesd Vo,Ho,Wq,Ib EVEX.66.W1{kz,sae}
        54 vfixupimmps V,H,W,Ib EVEX.66.W0{kz,b32,sae}
        54 vfixupimmpd V,H,W,Ib EVEX.66.W1{kz,b64,sae}
        55 vfixupimmss Vo,Ho,Wd,Ib EVEX.66.W0{kz,sae}
        55 vfixupimmsd Vo,Ho,Wq,Ib EVEX.66.W1{kz,sae}
        56 vreduceps V,W,Ib EVEX.66.W0{kz,b32,sae}
        56 vreducepd V,W,Ib EVEX.66.W1{kz,b64,sae}
        57 vreducess Vo,Ho,Wd,Ib EVEX.66.W0{kz,sae}
        57 vreducesd Vo,Ho,Wq,Ib EVEX.66.W1{kz,sae}
        66 vfpclassps KG,W,Ib EVEX.66.W0{k,b32}
        66 vfpclasspd KG,W,Ib EVEX.66.W1{k,b64}
        67 vfpclassss KG,Wd,Ib EVEX.66.W0{k}
        67 vfpclasssd KG,Wq,Ib EVEX.66.W1{k}
        70 vpshldw V,H,W,Ib EVEX.66.W1{kz}
        71 vpshldd V,H,W,Ib EVEX.66.W0{kz,b32}
        71 vpshldq V,H,W,Ib EVEX.66.W1{kz,b64}
        72 vpshrdw V,H,W,Ib EVEX.66.W1{kz}
        73 vpshrdd V,H,W,Ib EVEX.66.W0{kz,b32}
        73 vpshrdq V,H,W,Ib EVEX.66.W1{kz,b64}
        """);

    /// <summary>AVX512ER, AVX512PF, AVX512-4FMAPS and AVX512-4VNNIW, which only the Knights processors had.</summary>
    private static void AddKnights() => Add(Map0F38, NativeInstructionCategory.Vector, """
        52 vp4dpwssd V,H,Mo EVEX.F2.512.W0{kz}
        53 vp4dpwssds V,H,Mo EVEX.F2.512.W0{kz}
        9A v4fmaddps V,H,Mo EVEX.F2.512.W0{kz}
        9B v4fmaddss Vo,Ho,Mo EVEX.F2.W0{kz}
        AA v4fnmaddps V,H,Mo EVEX.F2.512.W0{kz}
        AB v4fnmaddss Vo,Ho,Mo EVEX.F2.W0{kz}
        C6/1 vgatherpf0dps Xdx EVEX.66.512.W0{k!}
        C6/2 vgatherpf1dps Xdx EVEX.66.512.W0{k!}
        C6/5 vscatterpf0dps Xdx EVEX.66.512.W0{k!}
        C6/6 vscatterpf1dps Xdx EVEX.66.512.W0{k!}
        C6/1 vgatherpf0dpd Xqh EVEX.66.512.W1{k!}
        C6/2 vgatherpf1dpd Xqh EVEX.66.512.W1{k!}
        C6/5 vscatterpf0dpd Xqh EVEX.66.512.W1{k!}
        C6/6 vscatterpf1dpd Xqh EVEX.66.512.W1{k!}
        C7/1 vgatherpf0qps Xdx EVEX.66.512.W0{k!}
        C7/2 vgatherpf1qps Xdx EVEX.66.512.W0{k!}
        C7/5 vscatterpf0qps Xdx EVEX.66.512.W0{k!}
        C7/6 vscatterpf1qps Xdx EVEX.66.512.W0{k!}
        C7/1 vgatherpf0qpd Xqx EVEX.66.512.W1{k!}
        C7/2 vgatherpf1qpd Xqx EVEX.66.512.W1{k!}
        C7/5 vscatterpf0qpd Xqx EVEX.66.512.W1{k!}
        C7/6 vscatterpf1qpd Xqx EVEX.66.512.W1{k!}
        C8 vexp2ps V,W EVEX.66.512.W0{kz,b32,sae}
        C8 vexp2pd V,W EVEX.66.512.W1{kz,b64,sae}
        CA vrcp28ps V,W EVEX.66.512.W0{kz,b32,sae}
        CA vrcp28pd V,W EVEX.66.512.W1{kz,b64,sae}
        CB vrcp28ss Vo,Ho,Wd EVEX.66.W0{kz,sae}
        CB vrcp28sd Vo,Ho,Wq EVEX.66.W1{kz,sae}
        CC vrsqrt28ps V,W EVEX.66.512.W0{kz,b32,sae}
        CC vrsqrt28pd V,W EVEX.66.512.W1{kz,b64,sae}
        CD vrsqrt28ss Vo,Ho,Wd EVEX.66.W0{kz,sae}
        CD vrsqrt28sd Vo,Ho,Wq EVEX.66.W1{kz,sae}
        """);
}
