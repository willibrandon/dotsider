using Dotsider.Core.Analysis.Models;

namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// The instructions only AMD processors have had: SSE4A, FMA4, XOP, TBM and LWP. System instructions
/// from AMD are listed in <see cref="AddSystem"/> and 3DNow! in <see cref="AddMmx"/>.
/// </summary>
internal static partial class XarchTables
{
    private static void AddAmd()
    {
        Add(Map0F, NativeInstructionCategory.Vector, """
            78/0 extrq Uo,Ib,Ib 66
            78 insertq Vo,Uo,Ib,Ib F2
            79 extrq Vo,Uo 66
            79 insertq Vo,Uo F2
            """);

        AddFma4();

        Add(Map8, NativeInstructionCategory.Vector, """
            85 vpmacssww Vo,Ho,Wo,Lo XOP.NP.128.W0
            86 vpmacsswd Vo,Ho,Wo,Lo XOP.NP.128.W0
            87 vpmacssdql Vo,Ho,Wo,Lo XOP.NP.128.W0
            8E vpmacssdd Vo,Ho,Wo,Lo XOP.NP.128.W0
            8F vpmacssdqh Vo,Ho,Wo,Lo XOP.NP.128.W0
            95 vpmacsww Vo,Ho,Wo,Lo XOP.NP.128.W0
            96 vpmacswd Vo,Ho,Wo,Lo XOP.NP.128.W0
            97 vpmacsdql Vo,Ho,Wo,Lo XOP.NP.128.W0
            9E vpmacsdd Vo,Ho,Wo,Lo XOP.NP.128.W0
            9F vpmacsdqh Vo,Ho,Wo,Lo XOP.NP.128.W0
            A2 vpcmov V,H,W,L XOP.NP.W0
            A2 vpcmov V,H,L,W XOP.NP.W1
            A3 vpperm Vo,Ho,Wo,Lo XOP.NP.128.W0
            A3 vpperm Vo,Ho,Lo,Wo XOP.NP.128.W1
            A6 vpmadcsswd Vo,Ho,Wo,Lo XOP.NP.128.W0
            B6 vpmadcswd Vo,Ho,Wo,Lo XOP.NP.128.W0
            C0 vprotb Vo,Wo,Ib XOP.NP.128.W0
            C1 vprotw Vo,Wo,Ib XOP.NP.128.W0
            C2 vprotd Vo,Wo,Ib XOP.NP.128.W0
            C3 vprotq Vo,Wo,Ib XOP.NP.128.W0
            CC vpcomb Vo,Ho,Wo,Ib XOP.NP.128.W0
            CD vpcomw Vo,Ho,Wo,Ib XOP.NP.128.W0
            CE vpcomd Vo,Ho,Wo,Ib XOP.NP.128.W0
            CF vpcomq Vo,Ho,Wo,Ib XOP.NP.128.W0
            EC vpcomub Vo,Ho,Wo,Ib XOP.NP.128.W0
            ED vpcomuw Vo,Ho,Wo,Ib XOP.NP.128.W0
            EE vpcomud Vo,Ho,Wo,Ib XOP.NP.128.W0
            EF vpcomuq Vo,Ho,Wo,Ib XOP.NP.128.W0
            """);

        // The count comes from ModRM.rm when W is clear and from vvvv when it is set.
        string[] shifts =
            ["protb", "protw", "protd", "protq", "pshlb", "pshlw", "pshld", "pshlq", "pshab", "pshaw", "pshad", "pshaq"];
        for (var i = 0; i < shifts.Length; i++)
        {
            Add(Map9, NativeInstructionCategory.Vector, $"""
                {0x90 + i:X2} v{shifts[i]} Vo,Wo,Ho XOP.NP.128.W0
                {0x90 + i:X2} v{shifts[i]} Vo,Ho,Wo XOP.NP.128.W1
                """);
        }

        Add(Map9, NativeInstructionCategory.Vector, """
            80 vfrczps V,W XOP.NP.W0
            81 vfrczpd V,W XOP.NP.W0
            82 vfrczss Vo,Wd XOP.NP.128.W0
            83 vfrczsd Vo,Wq XOP.NP.128.W0
            C1 vphaddbw Vo,Wo XOP.NP.128.W0
            C2 vphaddbd Vo,Wo XOP.NP.128.W0
            C3 vphaddbq Vo,Wo XOP.NP.128.W0
            C6 vphaddwd Vo,Wo XOP.NP.128.W0
            C7 vphaddwq Vo,Wo XOP.NP.128.W0
            CB vphadddq Vo,Wo XOP.NP.128.W0
            D1 vphaddubw Vo,Wo XOP.NP.128.W0
            D2 vphaddubd Vo,Wo XOP.NP.128.W0
            D3 vphaddubq Vo,Wo XOP.NP.128.W0
            D6 vphadduwd Vo,Wo XOP.NP.128.W0
            D7 vphadduwq Vo,Wo XOP.NP.128.W0
            DB vphaddudq Vo,Wo XOP.NP.128.W0
            E1 vphsubbw Vo,Wo XOP.NP.128.W0
            E2 vphsubwd Vo,Wo XOP.NP.128.W0
            E3 vphsubdq Vo,Wo XOP.NP.128.W0
            """);

        Add(Map9, NativeInstructionCategory.Integer, """
            01/1 blcfill By,Ey XOP.NP.128
            01/2 blsfill By,Ey XOP.NP.128
            01/3 blcs By,Ey XOP.NP.128
            01/4 tzmsk By,Ey XOP.NP.128
            01/5 blcic By,Ey XOP.NP.128
            01/6 blsic By,Ey XOP.NP.128
            01/7 t1mskc By,Ey XOP.NP.128
            02/1 blcmsk By,Ey XOP.NP.128
            02/6 blci By,Ey XOP.NP.128
            12/0 llwpcb Ry XOP.NP.128
            12/1 slwpcb Ry XOP.NP.128
            """);

        Add(Map10, NativeInstructionCategory.Integer, """
            10 bextr Gy,Ey,Id XOP.NP.128
            12/0 lwpins By,Ed,Id XOP.NP.128
            12/1 lwpval By,Ed,Id XOP.NP.128
            """);
    }

    /// <summary>FMA4 and VPERMIL2, whose last two sources swap places with W.</summary>
    private static void AddFma4()
    {
        (int Opcode, string Name)[] operations =
            [(0x5C, "fmaddsub"), (0x5E, "fmsubadd"), (0x68, "fmadd"), (0x6C, "fmsub"), (0x78, "fnmadd"), (0x7C, "fnmsub")];
        foreach (var (opcode, name) in operations)
        {
            Add(Map0F3A, NativeInstructionCategory.Vector, $"""
                {opcode:X2} v{name}ps V,H,W,L VEX.66.W0
                {opcode:X2} v{name}ps V,H,L,W VEX.66.W1
                {opcode + 1:X2} v{name}pd V,H,W,L VEX.66.W0
                {opcode + 1:X2} v{name}pd V,H,L,W VEX.66.W1
                """);
            if (opcode < 0x68) continue;
            Add(Map0F3A, NativeInstructionCategory.Vector, $"""
                {opcode + 2:X2} v{name}ss Vo,Ho,Wd,Lo VEX.66.W0
                {opcode + 2:X2} v{name}ss Vo,Ho,Lo,Wd VEX.66.W1
                {opcode + 3:X2} v{name}sd Vo,Ho,Wq,Lo VEX.66.W0
                {opcode + 3:X2} v{name}sd Vo,Ho,Lo,Wq VEX.66.W1
                """);
        }

        Add(Map0F3A, NativeInstructionCategory.Vector, """
            48 vpermil2ps V,H,W,L,I4 VEX.66.W0
            48 vpermil2ps V,H,L,W,I4 VEX.66.W1
            49 vpermil2pd V,H,W,L,I4 VEX.66.W0
            49 vpermil2pd V,H,L,W,I4 VEX.66.W1
            """);
    }
}
