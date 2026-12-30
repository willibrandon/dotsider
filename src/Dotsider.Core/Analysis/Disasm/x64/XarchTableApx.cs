using Dotsider.Core.Analysis.Models;

namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// The APX instructions: general-purpose instructions promoted to EVEX map 4, which can take a
/// separate destination (<c>nd</c>) or leave the flags alone (<c>nf</c>), and the new ones. A REX2
/// prefix mostly just adds registers to the legacy instructions; the few it changes are listed with them.
/// </summary>
internal static partial class XarchTables
{
    private static void AddApx()
    {
        // ADC and SBB read the carry flag, so they have no form that leaves flags alone.
        for (var i = 0; i < 7; i++)
        {
            var name = AluOperations[i];
            var flags = name is "adc" or "sbb" ? "nd" : "nd nf";
            Add(Map4, NativeInstructionCategory.Integer, $"""
                {(i * 8) + 0:X2} {name} Eb,Gb EVEX.NP {flags}
                {(i * 8) + 1:X2} {name} Ev,Gv EVEX {flags}
                {(i * 8) + 2:X2} {name} Gb,Eb EVEX.NP {flags}
                {(i * 8) + 3:X2} {name} Gv,Ev EVEX {flags}
                80/{i} {name} Eb,Ib EVEX.NP {flags}
                81/{i} {name} Ev,Isz EVEX {flags}
                83/{i} {name} Ev,Isb EVEX {flags}
                """);
        }

        for (var i = 0; i < 8; i++)
        {
            var name = ShiftOperations[i];
            var flags = name is "rcl" or "rcr" ? "nd" : "nd nf";
            Add(Map4, NativeInstructionCategory.Integer, $"""
                C0/{i} {name} Eb,Ib EVEX.NP {flags}
                C1/{i} {name} Ev,Ib EVEX {flags}
                D0/{i} {name} Eb,1 EVEX.NP {flags}
                D1/{i} {name} Ev,1 EVEX {flags}
                D2/{i} {name} Eb,cl EVEX.NP {flags}
                D3/{i} {name} Ev,cl EVEX {flags}
                """);
        }

        Add(Map4, NativeInstructionCategory.Integer, """
            24 shld Ev,Gv,Ib EVEX nd nf
            2C shrd Ev,Gv,Ib EVEX nd nf
            A5 shld Ev,Gv,cl EVEX nd nf
            AD shrd Ev,Gv,cl EVEX nd nf
            38 ccmp Eb,Gb EVEX.NP scc
            39 ccmp Ev,Gv EVEX scc
            3A ccmp Gb,Eb EVEX.NP scc
            3B ccmp Gv,Ev EVEX scc
            80/7 ccmp Eb,Ib EVEX.NP scc
            81/7 ccmp Ev,Isz EVEX scc
            83/7 ccmp Ev,Isb EVEX scc
            84 ctest Eb,Gb EVEX.NP scc
            85 ctest Ev,Gv EVEX scc
            F6/0 ctest Eb,Ib EVEX.NP scc
            F6/1 ctest Eb,Ib EVEX.NP scc
            F7/0 ctest Ev,Isz EVEX scc
            F7/1 ctest Ev,Isz EVEX scc
            ; ND and NF together choose between the four conditional moves.
            40+cc cfcmov{cc} Bv,Gv,Ev EVEX nd! nf!
            40+cc cmov{cc} Bv,Gv,Ev EVEX nd!
            40+cc cfcmov{cc} Ev,Gv EVEX nf!
            40+cc cfcmov{cc} Gv,Ev EVEX
            40+cc set{zu}{cc} Eb EVEX.F2 zu
            60 movbe Gv,Ev EVEX
            61 movbe Ev,Gv EVEX
            66 adcx Gy,Ey EVEX.66 nd
            66 adox Gy,Ey EVEX.F3 nd
            69 imul{zu} Gv,Ev,Isz EVEX zu nf
            6B imul{zu} Gv,Ev,Isb EVEX zu nf
            AF imul Gv,Ev EVEX nd nf
            88 popcnt Gv,Ev EVEX nf
            F4 tzcnt Gv,Ev EVEX nf
            F5 lzcnt Gv,Ev EVEX nf
            8A movrs Gb,Mb EVEX.NP.W0
            8B movrs Gv,Mv EVEX
            8F/0 pop2 Bq,Rq EVEX.NP.W0 nd! diff! norsp
            8F/0 pop2p Bq,Rq EVEX.NP.W1 nd! diff! norsp
            FF/6 push2 Bq,Rq EVEX.NP.W0 nd! norsp
            FF/6 push2p Bq,Rq EVEX.NP.W1 nd! norsp
            F0/0 invtag Mb EVEX.F2.W1
            F1 lodtagins Gq,Rq EVEX.F2.W1
            F0 crc32 Gy,Eb EVEX.NP
            F1 crc32 Gy,Ev EVEX
            F6/2 not Eb EVEX.NP nd
            F6/3 neg Eb EVEX.NP nd nf
            F6/4 mul Eb EVEX.NP nf
            F6/5 imul Eb EVEX.NP nf
            F6/6 div Eb EVEX.NP nf
            F6/7 idiv Eb EVEX.NP nf
            F7/2 not Ev EVEX nd
            F7/3 neg Ev EVEX nd nf
            F7/4 mul Ev EVEX nf
            F7/5 imul Ev EVEX nf
            F7/6 div Ev EVEX nf
            F7/7 idiv Ev EVEX nf
            F8 movdir64b Ga,Mg EVEX.66
            F9 movdiri My,Gy EVEX.NP
            FC aadd My,Gy EVEX.NP
            FC aand My,Gy EVEX.66
            FC aor My,Gy EVEX.F2
            FC axor My,Gy EVEX.F3
            FE/0 inc Eb EVEX.NP nd nf
            FE/1 dec Eb EVEX.NP nd nf
            FF/0 inc Ev EVEX nd nf
            FF/1 dec Ev EVEX nd nf
            """);

        Add(Map4, NativeInstructionCategory.System, """
            65 wrussd Md,Gd EVEX.66.W0
            65 wrussq Mq,Gq EVEX.66.W1
            66 wrssd Md,Gd EVEX.NP.W0
            66 wrssq Mq,Gq EVEX.NP.W1
            F0 invept Gq,Mo EVEX.F3
            F1 invvpid Gq,Mo EVEX.F3
            F2 invpcid Gq,Mo EVEX.F3
            F8 enqcmd Ga,Mg EVEX.F2
            F8 enqcmds Ga,Mg EVEX.F3
            F8 urdmsr Rq,Gq EVEX.F2.W0
            F8 uwrmsr Gq,Rq EVEX.F3.W0
            """);
    }
}
