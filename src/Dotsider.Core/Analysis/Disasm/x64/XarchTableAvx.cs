using Dotsider.Core.Analysis.Models;

namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// The AVX and AVX2 instructions that have no SSE form, with their EVEX forms where the mnemonic is
/// the same, and the later VEX-only additions (AVX-IFMA, AVX-VNNI-INT8 and INT16, AVX-NE-CONVERT).
/// </summary>
internal static partial class XarchTables
{
    private static void AddAvx()
    {
        Add(Map0F38, NativeInstructionCategory.Vector, """
            0C vpermilps V,H,W VEX.66.W0 EVEX.66.W0{kz,b32}
            0D vpermilpd V,H,W VEX.66.W0 EVEX.66.W1{kz,b64}
            0E vtestps V,W VEX.66.W0
            0F vtestpd V,W VEX.66.W0
            13 vcvtph2ps V,Wh VEX.66.W0 EVEX.66.W0{kz,sae}
            16 vpermps V,H,W VEX.66.256.W0 EVEX.66.256.512.W0{kz,b32}
            18 vbroadcastss V,Wd VEX.66.W0 EVEX.66.W0{kz}
            19 vbroadcastsd V,Wq VEX.66.256.W0 EVEX.66.256.512.W1{kz}
            1A vbroadcastf128 V,Mo VEX.66.256.W0
            2C vmaskmovps V,H,Mx VEX.66.W0
            2D vmaskmovpd V,H,Mx VEX.66.W0
            2E vmaskmovps Mx,H,V VEX.66.W0
            2F vmaskmovpd Mx,H,V VEX.66.W0
            36 vpermd V,H,W VEX.66.256.W0 EVEX.66.256.512.W0{kz,b32}
            45 vpsrlvd V,H,W VEX.66.W0 EVEX.66.W0{kz,b32}
            45 vpsrlvq V,H,W VEX.66.W1 EVEX.66.W1{kz,b64}
            46 vpsravd V,H,W VEX.66.W0 EVEX.66.W0{kz,b32}
            46 vpsravq V,H,W EVEX.66.W1{kz,b64}
            47 vpsllvd V,H,W VEX.66.W0 EVEX.66.W0{kz,b32}
            47 vpsllvq V,H,W VEX.66.W1 EVEX.66.W1{kz,b64}
            50 vpdpbuud V,H,W VEX.NP.W0 EVEX.NP.W0{kz,b32}
            50 vpdpbusd V,H,W VEX.66.W0 EVEX.66.W0{kz,b32}
            50 vpdpbsud V,H,W VEX.F3.W0 EVEX.F3.W0{kz,b32}
            50 vpdpbssd V,H,W VEX.F2.W0 EVEX.F2.W0{kz,b32}
            51 vpdpbuuds V,H,W VEX.NP.W0 EVEX.NP.W0{kz,b32}
            51 vpdpbusds V,H,W VEX.66.W0 EVEX.66.W0{kz,b32}
            51 vpdpbsuds V,H,W VEX.F3.W0 EVEX.F3.W0{kz,b32}
            51 vpdpbssds V,H,W VEX.F2.W0 EVEX.F2.W0{kz,b32}
            52 vpdpwssd V,H,W VEX.66.W0 EVEX.66.W0{kz,b32}
            53 vpdpwssds V,H,W VEX.66.W0 EVEX.66.W0{kz,b32}
            58 vpbroadcastd V,Wd VEX.66.W0 EVEX.66.W0{kz}
            59 vpbroadcastq V,Wq VEX.66.W0 EVEX.66.W1{kz}
            5A vbroadcasti128 V,Mo VEX.66.256.W0
            72 vcvtneps2bf16 Vh,W VEX.F3.W0 EVEX.F3.W0{kz,b32}
            78 vpbroadcastb V,Wb VEX.66.W0 EVEX.66.W0{kz}
            79 vpbroadcastw V,Ww VEX.66.W0 EVEX.66.W0{kz}
            8C vpmaskmovd V,H,Mx VEX.66.W0
            8C vpmaskmovq V,H,Mx VEX.66.W1
            8E vpmaskmovd Mx,H,V VEX.66.W0
            8E vpmaskmovq Mx,H,V VEX.66.W1
            90 vpgatherdd V,Xdx,H VEX.66.W0 diff!
            90 vpgatherdq V,Xqh,H VEX.66.W1 diff!
            91 vpgatherqd Vh,Xdx,Hh VEX.66.W0 diff!
            91 vpgatherqq V,Xqx,H VEX.66.W1 diff!
            92 vgatherdps V,Xdx,H VEX.66.W0 diff!
            92 vgatherdpd V,Xqh,H VEX.66.W1 diff!
            93 vgatherqps Vh,Xdx,Hh VEX.66.W0 diff!
            93 vgatherqpd V,Xqx,H VEX.66.W1 diff!
            B0 vcvtneoph2ps V,Mx VEX.NP.W0
            B0 vcvtneeph2ps V,Mx VEX.66.W0
            B0 vcvtneebf162ps V,Mx VEX.F3.W0
            B0 vcvtneobf162ps V,Mx VEX.F2.W0
            B1 vbcstnesh2ps V,Mw VEX.66.W0
            B1 vbcstnebf162ps V,Mw VEX.F3.W0
            B4 vpmadd52luq V,H,W VEX.66.W1 EVEX.66.W1{kz,b64}
            B5 vpmadd52huq V,H,W VEX.66.W1 EVEX.66.W1{kz,b64}
            D2 vpdpwuud V,H,W VEX.NP.W0 EVEX.NP.W0{kz,b32}
            D2 vpdpwusd V,H,W VEX.66.W0 EVEX.66.W0{kz,b32}
            D2 vpdpwsud V,H,W VEX.F3.W0 EVEX.F3.W0{kz,b32}
            D3 vpdpwuuds V,H,W VEX.NP.W0 EVEX.NP.W0{kz,b32}
            D3 vpdpwusds V,H,W VEX.66.W0 EVEX.66.W0{kz,b32}
            D3 vpdpwsuds V,H,W VEX.F3.W0 EVEX.F3.W0{kz,b32}
            """);

        Add(Map0F3A, NativeInstructionCategory.Vector, """
            00 vpermq V,W,Ib VEX.66.256.W1 EVEX.66.256.512.W1{kz,b64}
            01 vpermpd V,W,Ib VEX.66.256.W1 EVEX.66.256.512.W1{kz,b64}
            02 vpblendd V,H,W,Ib VEX.66.W0
            04 vpermilps V,W,Ib VEX.66.W0 EVEX.66.W0{kz,b32}
            05 vpermilpd V,W,Ib VEX.66.W0 EVEX.66.W1{kz,b64}
            06 vperm2f128 V,H,W,Ib VEX.66.256.W0
            18 vinsertf128 V,H,Wo,Ib VEX.66.256.W0
            19 vextractf128 Wo,V,Ib VEX.66.256.W0
            1D vcvtps2ph Wh,V,Ib VEX.66.W0 EVEX.66.W0{kz,sae}
            38 vinserti128 V,H,Wo,Ib VEX.66.256.W0
            39 vextracti128 Wo,V,Ib VEX.66.256.W0
            46 vperm2i128 V,H,W,Ib VEX.66.256.W0
            4A vblendvps V,H,W,L VEX.66.W0
            4B vblendvpd V,H,W,L VEX.66.W0
            4C vpblendvb V,H,W,L VEX.66.W0
            """);
    }
}
