namespace Dotsider.Tests;

/// <summary>Tests that the x86-64 disassembler decodes the EVEX-encoded vector instructions to the names and operands in the vendor manuals.</summary>
[TestClass]
public class XarchEvexTests
{
    /// <summary>Decodes the integer compares and tests that write an opmask.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F36D483FCB02", "vpcmpb", "k1, zmm2, zmm3, 0x2")]
    [DataRow("62F3ED483FCB02", "vpcmpw", "k1, zmm2, zmm3, 0x2")]
    [DataRow("62F36D483ECB02", "vpcmpub", "k1, zmm2, zmm3, 0x2")]
    [DataRow("62F3ED483ECB02", "vpcmpuw", "k1, zmm2, zmm3, 0x2")]
    [DataRow("62F36D481FCB02", "vpcmpd", "k1, zmm2, zmm3, 0x2")]
    [DataRow("62F3ED481ECB02", "vpcmpuq", "k1, zmm2, zmm3, 0x2")]
    [DataRow("62F26D4826CB", "vptestmb", "k1, zmm2, zmm3")]
    [DataRow("62F2ED4826CB", "vptestmw", "k1, zmm2, zmm3")]
    [DataRow("62F26D4827CB", "vptestmd", "k1, zmm2, zmm3")]
    [DataRow("62F2EE4827CB", "vptestnmq", "k1, zmm2, zmm3")]
    [DataRow("62F26E4826CB", "vptestnmb", "k1, zmm2, zmm3")]
    [DataRow("62F1ED48C2CB02", "vcmppd", "k1, zmm2, zmm3, 0x2")]
    public void Decode_Compare(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the moves whose element size matters only for masking.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F17F486FCA", "vmovdqu8", "zmm1, zmm2")]
    [DataRow("62F1FF486FCA", "vmovdqu16", "zmm1, zmm2")]
    [DataRow("62F17E486FCA", "vmovdqu32", "zmm1, zmm2")]
    [DataRow("62F1FE496FCA", "vmovdqu64", "zmm1{k1}, zmm2")]
    [DataRow("62F17D486FCA", "vmovdqa32", "zmm1, zmm2")]
    [DataRow("62F1FDC96FCA", "vmovdqa64", "zmm1{k1}{z}, zmm2")]
    [DataRow("62F17F487F08", "vmovdqu8", "zmmword ptr [rax], zmm1")]
    public void Decode_Move(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the masked blends, compresses and expands.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F26D4966CB", "vpblendmb", "zmm1{k1}, zmm2, zmm3")]
    [DataRow("62F2ED4966CB", "vpblendmw", "zmm1{k1}, zmm2, zmm3")]
    [DataRow("62F26D4964CB", "vpblendmd", "zmm1{k1}, zmm2, zmm3")]
    [DataRow("62F2ED4964CB", "vpblendmq", "zmm1{k1}, zmm2, zmm3")]
    [DataRow("62F26D4965CB", "vblendmps", "zmm1{k1}, zmm2, zmm3")]
    [DataRow("62F2ED4965CB", "vblendmpd", "zmm1{k1}, zmm2, zmm3")]
    [DataRow("62F27D4963CA", "vpcompressb", "zmm2{k1}, zmm1")]
    [DataRow("62F2FD4963CA", "vpcompressw", "zmm2{k1}, zmm1")]
    [DataRow("62F27D498BCA", "vpcompressd", "zmm2{k1}, zmm1")]
    [DataRow("62F2FD498A08", "vcompresspd", "zmmword ptr [rax]{k1}, zmm1")]
    [DataRow("62F27D4962CA", "vpexpandb", "zmm1{k1}, zmm2")]
    [DataRow("62F2FD4988CA", "vexpandpd", "zmm1{k1}, zmm2")]
    public void Decode_BlendAndCompress(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the narrowing moves.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F27E4830CA", "vpmovwb", "ymm2, zmm1")]
    [DataRow("62F27E4831CA", "vpmovdb", "xmm2, zmm1")]
    [DataRow("62F27E4832CA", "vpmovqb", "xmm2, zmm1")]
    [DataRow("62F27E4833CA", "vpmovdw", "ymm2, zmm1")]
    [DataRow("62F27E4834CA", "vpmovqw", "xmm2, zmm1")]
    [DataRow("62F27E4835CA", "vpmovqd", "ymm2, zmm1")]
    [DataRow("62F27E4823CA", "vpmovsdw", "ymm2, zmm1")]
    [DataRow("62F27E4810CA", "vpmovuswb", "ymm2, zmm1")]
    [DataRow("62F27E483108", "vpmovdb", "xmmword ptr [rax], zmm1")]
    public void Decode_Narrow(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the moves between vectors and opmasks.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F27E4828CA", "vpmovm2b", "zmm1, k2")]
    [DataRow("62F2FE4828CA", "vpmovm2w", "zmm1, k2")]
    [DataRow("62F27E4838CA", "vpmovm2d", "zmm1, k2")]
    [DataRow("62F2FE4838CA", "vpmovm2q", "zmm1, k2")]
    [DataRow("62F27E4829CA", "vpmovb2m", "k1, zmm2")]
    [DataRow("62F2FE4839CA", "vpmovq2m", "k1, zmm2")]
    [DataRow("62F2FE482ACA", "vpbroadcastmb2q", "zmm1, k2")]
    [DataRow("62F27E483ACA", "vpbroadcastmw2d", "zmm1, k2")]
    public void Decode_MaskConversion(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the unsigned and quadword conversions.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F17C4879CA", "vcvtps2udq", "zmm1, zmm2")]
    [DataRow("62F1FC4879CA", "vcvtpd2udq", "ymm1, zmm2")]
    [DataRow("62F17D4879CA", "vcvtps2uqq", "zmm1, ymm2")]
    [DataRow("62F1FD487BCA", "vcvtpd2qq", "zmm1, zmm2")]
    [DataRow("62F17E487ACA", "vcvtudq2pd", "zmm1, ymm2")]
    [DataRow("62F1FE487ACA", "vcvtuqq2pd", "zmm1, zmm2")]
    [DataRow("62F1FE48E6CA", "vcvtqq2pd", "zmm1, zmm2")]
    [DataRow("62F1FC485BCA", "vcvtqq2ps", "ymm1, zmm2")]
    [DataRow("62F17E0879CA", "vcvtss2usi", "ecx, xmm2")]
    [DataRow("62F1FF0879CA", "vcvtsd2usi", "rcx, xmm2")]
    [DataRow("62F1EE087BCA", "vcvtusi2ss", "xmm1, xmm2, rdx")]
    public void Decode_Convert(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes broadcasts from registers, opmasks and memory.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F27D487ACA", "vpbroadcastb", "zmm1, edx")]
    [DataRow("62F27D487BCA", "vpbroadcastw", "zmm1, edx")]
    [DataRow("62F27D487CCA", "vpbroadcastd", "zmm1, edx")]
    [DataRow("62F2FD487CCA", "vpbroadcastq", "zmm1, rdx")]
    [DataRow("62F27D481A08", "vbroadcastf32x4", "zmm1, xmmword ptr [rax]")]
    [DataRow("62F2FD481A08", "vbroadcastf64x2", "zmm1, xmmword ptr [rax]")]
    [DataRow("62F27D481B08", "vbroadcastf32x8", "zmm1, ymmword ptr [rax]")]
    [DataRow("62F2FD481B08", "vbroadcastf64x4", "zmm1, ymmword ptr [rax]")]
    [DataRow("62F27D485A08", "vbroadcasti32x4", "zmm1, xmmword ptr [rax]")]
    [DataRow("62F2FD485B08", "vbroadcasti64x4", "zmm1, ymmword ptr [rax]")]
    [DataRow("62F27D4819CA", "vbroadcastf32x2", "zmm1, xmm2")]
    [DataRow("62F2FD4859CA", "vpbroadcastq", "zmm1, xmm2")]
    public void Decode_Broadcast(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the inserts, extracts and shuffles of vector parts.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F36D4838CB01", "vinserti32x4", "zmm1, zmm2, xmm3, 0x1")]
    [DataRow("62F3ED4838CB01", "vinserti64x2", "zmm1, zmm2, xmm3, 0x1")]
    [DataRow("62F36D483ACB01", "vinserti32x8", "zmm1, zmm2, ymm3, 0x1")]
    [DataRow("62F3ED483ACB01", "vinserti64x4", "zmm1, zmm2, ymm3, 0x1")]
    [DataRow("62F36D4818CB01", "vinsertf32x4", "zmm1, zmm2, xmm3, 0x1")]
    [DataRow("62F3ED481ACB01", "vinsertf64x4", "zmm1, zmm2, ymm3, 0x1")]
    [DataRow("62F37D4839D101", "vextracti32x4", "xmm1, zmm2, 0x1")]
    [DataRow("62F3FD483BD101", "vextracti64x4", "ymm1, zmm2, 0x1")]
    [DataRow("62F37D4819D101", "vextractf32x4", "xmm1, zmm2, 0x1")]
    [DataRow("62F3FD481BD101", "vextractf64x4", "ymm1, zmm2, 0x1")]
    [DataRow("62F36D4823CB01", "vshuff32x4", "zmm1, zmm2, zmm3, 0x1")]
    [DataRow("62F3ED4823CB01", "vshuff64x2", "zmm1, zmm2, zmm3, 0x1")]
    [DataRow("62F36D4843CB01", "vshufi32x4", "zmm1, zmm2, zmm3, 0x1")]
    [DataRow("62F3ED4843CB01", "vshufi64x2", "zmm1, zmm2, zmm3, 0x1")]
    public void Decode_InsertAndExtract(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the permutes, whose element size comes from W.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F26D488DCB", "vpermb", "zmm1, zmm2, zmm3")]
    [DataRow("62F2ED488DCB", "vpermw", "zmm1, zmm2, zmm3")]
    [DataRow("62F26D4836CB", "vpermd", "zmm1, zmm2, zmm3")]
    [DataRow("62F2ED4836CB", "vpermq", "zmm1, zmm2, zmm3")]
    [DataRow("62F26D4816CB", "vpermps", "zmm1, zmm2, zmm3")]
    [DataRow("62F2ED4816CB", "vpermpd", "zmm1, zmm2, zmm3")]
    [DataRow("62F26D4875CB", "vpermi2b", "zmm1, zmm2, zmm3")]
    [DataRow("62F2ED4875CB", "vpermi2w", "zmm1, zmm2, zmm3")]
    [DataRow("62F26D4877CB", "vpermi2ps", "zmm1, zmm2, zmm3")]
    [DataRow("62F2ED4877CB", "vpermi2pd", "zmm1, zmm2, zmm3")]
    [DataRow("62F26D487FCB", "vpermt2ps", "zmm1, zmm2, zmm3")]
    [DataRow("62F2ED487FCB", "vpermt2pd", "zmm1, zmm2, zmm3")]
    [DataRow("62F26D487DCB", "vpermt2b", "zmm1, zmm2, zmm3")]
    [DataRow("62F2ED487DCB", "vpermt2w", "zmm1, zmm2, zmm3")]
    public void Decode_Permute(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the pairs that only W tells apart.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F26D4840CB", "vpmulld", "zmm1, zmm2, zmm3")]
    [DataRow("62F2ED4840CB", "vpmullq", "zmm1, zmm2, zmm3")]
    [DataRow("62F26D4846CB", "vpsravd", "zmm1, zmm2, zmm3")]
    [DataRow("62F2ED4846CB", "vpsravq", "zmm1, zmm2, zmm3")]
    [DataRow("62F16D48E2CB", "vpsrad", "zmm1, zmm2, xmm3")]
    [DataRow("62F1ED48E2CB", "vpsraq", "zmm1, zmm2, xmm3")]
    [DataRow("62F26D4847CB", "vpsllvd", "zmm1, zmm2, zmm3")]
    [DataRow("62F2ED4847CB", "vpsllvq", "zmm1, zmm2, zmm3")]
    [DataRow("62F26D4845CB", "vpsrlvd", "zmm1, zmm2, zmm3")]
    [DataRow("62F2ED4845CB", "vpsrlvq", "zmm1, zmm2, zmm3")]
    [DataRow("62F26D4839CB", "vpminsd", "zmm1, zmm2, zmm3")]
    [DataRow("62F2ED4839CB", "vpminsq", "zmm1, zmm2, zmm3")]
    [DataRow("62F26D483BCB", "vpminud", "zmm1, zmm2, zmm3")]
    [DataRow("62F2ED483BCB", "vpminuq", "zmm1, zmm2, zmm3")]
    [DataRow("62F26D483DCB", "vpmaxsd", "zmm1, zmm2, zmm3")]
    [DataRow("62F2ED483DCB", "vpmaxsq", "zmm1, zmm2, zmm3")]
    [DataRow("62F26D483FCB", "vpmaxud", "zmm1, zmm2, zmm3")]
    [DataRow("62F2ED483FCB", "vpmaxuq", "zmm1, zmm2, zmm3")]
    public void Decode_ElementSize(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes rotates, funnel shifts and word shifts.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F1754872CA05", "vprold", "zmm1, zmm2, 0x5")]
    [DataRow("62F1F54872CA05", "vprolq", "zmm1, zmm2, 0x5")]
    [DataRow("62F1754872C205", "vprord", "zmm1, zmm2, 0x5")]
    [DataRow("62F26D4815CB", "vprolvd", "zmm1, zmm2, zmm3")]
    [DataRow("62F2ED4814CB", "vprorvq", "zmm1, zmm2, zmm3")]
    [DataRow("62F36D4871CB05", "vpshldd", "zmm1, zmm2, zmm3, 0x5")]
    [DataRow("62F3ED4870CB05", "vpshldw", "zmm1, zmm2, zmm3, 0x5")]
    [DataRow("62F3ED4873CB05", "vpshrdq", "zmm1, zmm2, zmm3, 0x5")]
    [DataRow("62F2ED4870CB", "vpshldvw", "zmm1, zmm2, zmm3")]
    [DataRow("62F26D4873CB", "vpshrdvd", "zmm1, zmm2, zmm3")]
    [DataRow("62F2ED4812CB", "vpsllvw", "zmm1, zmm2, zmm3")]
    [DataRow("62F2ED4811CB", "vpsravw", "zmm1, zmm2, zmm3")]
    [DataRow("62F2ED4810CB", "vpsrlvw", "zmm1, zmm2, zmm3")]
    [DataRow("62F1FD4872E205", "vpsraq", "zmm0, zmm2, 0x5")]
    public void Decode_ShiftAndRotate(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the per-element counts and absolute values.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F27D4854CA", "vpopcntb", "zmm1, zmm2")]
    [DataRow("62F2FD4854CA", "vpopcntw", "zmm1, zmm2")]
    [DataRow("62F27D4855CA", "vpopcntd", "zmm1, zmm2")]
    [DataRow("62F2FD4855CA", "vpopcntq", "zmm1, zmm2")]
    [DataRow("62F2FD481FCA", "vpabsq", "zmm1, zmm2")]
    [DataRow("62F27D4844CA", "vplzcntd", "zmm1, zmm2")]
    [DataRow("62F2FD48C4CA", "vpconflictq", "zmm1, zmm2")]
    public void Decode_PopulationCount(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the approximation, range and classification instructions.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F27D484CCA", "vrcp14ps", "zmm1, zmm2")]
    [DataRow("62F2FD484ECA", "vrsqrt14pd", "zmm1, zmm2")]
    [DataRow("62F26D084DCB", "vrcp14ss", "xmm1, xmm2, xmm3")]
    [DataRow("62F36D4850CB05", "vrangeps", "zmm1, zmm2, zmm3, 0x5")]
    [DataRow("62F3ED0851CB05", "vrangesd", "xmm1, xmm2, xmm3, 0x5")]
    [DataRow("62F37D4856CA05", "vreduceps", "zmm1, zmm2, 0x5")]
    [DataRow("62F3FD0857CA05", "vreducesd", "xmm1, xmm0, xmm2, 0x5")]
    [DataRow("62F37D4866CA05", "vfpclassps", "k1, zmm2, 0x5")]
    [DataRow("62F3FD0867CA05", "vfpclasssd", "k1, xmm2, 0x5")]
    [DataRow("62F26D0843CB", "vgetexpss", "xmm1, xmm2, xmm3")]
    [DataRow("62F3ED0827CB05", "vgetmantsd", "xmm1, xmm2, xmm3, 0x5")]
    [DataRow("62F3ED0855CB05", "vfixupimmsd", "xmm1, xmm2, xmm3, 0x5")]
    [DataRow("62F26D482CCB", "vscalefps", "zmm1, zmm2, zmm3")]
    [DataRow("62F2ED482CCB", "vscalefpd", "zmm1, zmm2, zmm3")]
    [DataRow("62F26D082DCB", "vscalefss", "xmm1, xmm2, xmm3")]
    public void Decode_Approximate(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the fused multiply-adds by element type and by packed or scalar form.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F26D48A8CB", "vfmadd213ps", "zmm1, zmm2, zmm3")]
    [DataRow("62F2ED48A8CB", "vfmadd213pd", "zmm1, zmm2, zmm3")]
    [DataRow("62F26D08A9CB", "vfmadd213ss", "xmm1, xmm2, xmm3")]
    [DataRow("62F2ED08A9CB", "vfmadd213sd", "xmm1, xmm2, xmm3")]
    [DataRow("62F26D4897CB", "vfmsubadd132ps", "zmm1, zmm2, zmm3")]
    [DataRow("62F2ED48B7CB", "vfmsubadd231pd", "zmm1, zmm2, zmm3")]
    [DataRow("62F2ED48B4CB", "vpmadd52luq", "zmm1, zmm2, zmm3")]
    [DataRow("62F2ED48B5CB", "vpmadd52huq", "zmm1, zmm2, zmm3")]
    public void Decode_MultiplyAdd(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the remaining integer instructions.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F36D4842CB05", "vdbpsadbw", "zmm1, zmm2, zmm3, 0x5")]
    [DataRow("62F36D4803CB05", "valignd", "zmm1, zmm2, zmm3, 0x5")]
    [DataRow("62F3ED4803CB05", "valignq", "zmm1, zmm2, zmm3, 0x5")]
    [DataRow("62F2ED4883CB", "vpmultishiftqb", "zmm1, zmm2, zmm3")]
    [DataRow("62F26E4852CB", "vdpbf16ps", "zmm1, zmm2, zmm3")]
    [DataRow("62F26F4872CB", "vcvtne2ps2bf16", "zmm1, zmm2, zmm3")]
    [DataRow("62F26F4868CB", "vp2intersectd", "k1, zmm2, zmm3")]
    [DataRow("62F2EF4868CB", "vp2intersectq", "k1, zmm2, zmm3")]
    [DataRow("62F26D4850CB", "vpdpbusd", "zmm1, zmm2, zmm3")]
    public void Decode_OtherInteger(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes masks, zeroing, broadcasts, rounding and compressed displacements.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("62F16C4958CB", "vaddps", "zmm1{k1}, zmm2, zmm3")]
    [DataRow("62F16CC958CB", "vaddps", "zmm1{k1}{z}, zmm2, zmm3")]
    [DataRow("62F16C58584801", "vaddps", "zmm1, zmm2, dword ptr [rax+0x4]{1to16}")]
    [DataRow("62F1ED58584801", "vaddpd", "zmm1, zmm2, qword ptr [rax+0x8]{1to8}")]
    [DataRow("62F16C18584801", "vaddps", "xmm1, xmm2, dword ptr [rax+0x4]{1to4}")]
    [DataRow("62F16C7858CB", "vaddps", "zmm1, zmm2, zmm3{rz-sae}")]
    [DataRow("62F16C1858CB", "vaddps", "zmm1, zmm2, zmm3{rn-sae}")]
    [DataRow("62F16C18C2CB02", "vcmpps", "k1, zmm2, zmm3{sae}, 0x2")]
    [DataRow("62F16C48584801", "vaddps", "zmm1, zmm2, zmmword ptr [rax+0x40]")]
    [DataRow("62F16C28584801", "vaddps", "ymm1, ymm2, ymmword ptr [rax+0x20]")]
    [DataRow("62F16E08584801", "vaddss", "xmm1, xmm2, dword ptr [rax+0x4]")]
    [DataRow("62F1EF08584801", "vaddsd", "xmm1, xmm2, qword ptr [rax+0x8]")]
    [DataRow("62F27D49920488", "vgatherdps", "zmm0{k1}, dword ptr [rax+zmm1*4]")]
    [DataRow("62F27D49A20488", "vscatterdps", "dword ptr [rax+zmm1*4]{k1}, zmm0")]
    public void Decode_Decoration(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);
}
