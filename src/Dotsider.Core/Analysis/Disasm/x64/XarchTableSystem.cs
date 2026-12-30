using Dotsider.Core.Analysis.Models;

namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// No-operations, traps, fences, prefetches, state save and restore, protection, virtualization and
/// the other system instructions, from both Intel and AMD.
/// </summary>
internal static partial class XarchTables
{
    private static void AddSystem()
    {
        Add(MapOneByte, NativeInstructionCategory.System, """
            9B fwait -
            CC int3 -
            CD int Ib
            D6 udb -
            F1 int1 -
            F4 hlt -
            F5 cmc -
            F8 clc -
            F9 stc -
            FA cli -
            FB sti -
            FC cld -
            FD std -
            """);

        AddDescriptorsAndVirtualization();

        Add(Map0F, NativeInstructionCategory.System, """
            05 syscall -
            06 clts -
            07 sysretq - W1
            07 sysret -
            08 invd -
            09 wbnoinvd - F3
            09 wbinvd -
            0B ud2 -
            0D/1 prefetchw Mb
            0D/2 prefetchwt1 Mb
            0D/3 prefetchw Mb
            0D prefetch Mb
            0D nop Ev,Gv
            18/0 prefetchnta Mb
            18/1 prefetcht0 Mb
            18/2 prefetcht1 Mb
            18/3 prefetcht2 Mb
            18/4 prefetchrst2 Mb
            18/6 prefetchit1 Mb rip
            18/7 prefetchit0 Mb rip
            1A bndldx BG,M NP norip
            1A bndmov BG,BEo 66
            1A bndcl BG,Eq F3
            1A bndcu BG,Eq F2
            1B bndstx M,BG NP norip
            1B bndmov BEo,BG 66
            1B bndmk BG,M F3 norip
            1B bndcn BG,Eq F2
            1C/0 cldemote Mb NP
            ; Memory tag checks, one per access size
            1C/1 chkldtag Mb NP.W0
            1C/2 chkldtag Mw NP.W0
            1C/3 chkldtag Md NP.W0
            1C/4 chkldtag Mq NP.W0
            1C/5 chkldtag Mo NP.W0
            1C/6 chkldtag Mu NP.W0
            1C/7 chkldtag Mg NP.W0
            1C chkldtagr Gq,Mq F3.W0 sib
            1C/1 chksttag Mb NP.W1
            1C/2 chksttag Mw NP.W1
            1C/3 chksttag Md NP.W1
            1C/4 chksttag Mq NP.W1
            1C/5 chksttag Mo NP.W1
            1C/6 chksttag Mu NP.W1
            1C/7 chksttag Mg NP.W1
            1C chksttagr Gq,Mq F3.W1 sib
            1E/1 rdsspq Rq F3.W1
            1E/1 rdsspd Rd F3
            1E/6 rddoitm Ry F3
            1E/6 wrdoitm Ry F2
            1E=FC setdoitm - F3
            1E=FA endbr64 - F3
            1E=FB endbr32 - F3
            18 nop Ev
            19 nop Ev
            1A nop Ev
            1B nop Ev
            1C nop Ev
            1D nop Ev
            1E nop Ev
            1F nop Ev
            20 mov Rq,Cq reg
            21 mov Rq,Dq reg
            22 mov Cq,Rq reg
            23 mov Dq,Rq reg
            30 wrmsr -
            31 rdtsc -
            32 rdmsr -
            33 rdpmc -
            34 sysenter -
            35 sysexitq - W1
            35 sysexit -
            37 getsec - NP
            78 vmread Eq,Gq NP
            79 vmwrite Gq,Eq NP
            A2 cpuid -
            AA rsm -
            B9 ud1 Gd,Ed
            FF ud0 Gd,Ed
            C7/3 xrstors64 M NP.W1 norex2
            C7/3 xrstors M NP norex2
            C7/4 xsavec64 M NP.W1 norex2
            C7/4 xsavec M NP norex2
            C7/5 xsaves64 M NP.W1 norex2
            C7/5 xsaves M NP norex2
            C7/6 vmptrld Mq NP
            C7/6 vmclear Mq 66
            C7/6 vmxon Mq F3
            C7/6 senduipi Rq F3
            C7/7 vmptrst Mq NP
            C7/7 rdpid Rq F3
            AE/0 fxsave64 M NP.W1
            AE/0 fxsave M NP
            AE/1 fxrstor64 M NP.W1
            AE/1 fxrstor M NP
            AE/4 xsave64 M NP.W1 norex2
            AE/4 xsave M NP norex2
            AE/5 xrstor64 M NP.W1 norex2
            AE/5 xrstor M NP norex2
            AE/6 xsaveopt64 M NP.W1 norex2
            AE/6 xsaveopt M NP norex2
            AE/7 clflush Mb NP
            AE/6 clwb Mb 66
            AE/7 clflushopt Mb 66
            AE/4 ptwrite Ey F3
            AE/6 clrssbsy Mq F3
            AE/0 rdfsbase Ry F3
            AE/1 rdgsbase Ry F3
            AE/2 wrfsbase Ry F3
            AE/3 wrgsbase Ry F3
            AE/5 incsspq Rq F3.W1
            AE/5 incsspd Rd F3
            AE/6 umonitor Ra F3
            AE/6 umwait Rd F2
            AE/6 tpause Rd 66
            AE/5:r lfence - NP
            AE/6:r mfence - NP
            AE/7:r sfence - NP
            ; VIA PadLock and its Zhaoxin additions
            A6=C0 sm2 - F2
            A6=C0 montmul - rep
            A6=C8 xsha1 - rep
            A6/2:r pauseopt - F2
            A6=D0 xsha256 - rep
            A6=D8 xsha384 - rep
            A6=E0 xsha512 - rep
            A6=E8 sm3 - F3
            A6=F0 montmul2 - rep
            A6=F8 xmodexp - rep
            A7=C0 xstore - rep
            A7=C8 xcryptecb - rep
            A7=D0 xcryptcbc - rep
            A7=D8 xcryptctr - rep
            A7=E0 xcryptcfb - rep
            A7=E8 xcryptofb - rep
            A7=F0 sm4 - F3
            A7=F8 xrng2 - rep
            """);

        Add(Map0F38, NativeInstructionCategory.System, """
            80/0 invtag Mb F2
            81 lodtagins Gq,Rq F2
            80 invept Gq,Mo 66
            81 invvpid Gq,Mo 66
            82 invpcid Gq,Mo 66
            F5 wrussq Mq,Gq 66.W1
            F5 wrussd Md,Gd 66
            F6 wrssq Mq,Gq NP.W1
            F6 wrssd Md,Gd NP
            F8 enqcmd Ga,Mg F2
            F8 enqcmds Ga,Mg F3
            F8 urdmsr Rq,Gq F2
            F8 uwrmsr Gq,Rq F3
            """);

        Add(Map0F3A, NativeInstructionCategory.System, "F0=C0 hreset Ib F3");

        Add(Map7, NativeInstructionCategory.System, """
            F6/0 rdmsr Rq,Id VEX.F2.128.W0 EVEX.F2.W0{gpr}
            F6/0 wrmsrns Id,Rq VEX.F3.128.W0 EVEX.F3.W0{gpr}
            F8/0 urdmsr Rq,Id VEX.F2.128.W0 EVEX.F2.W0{gpr}
            F8/0 uwrmsr Id,Rq VEX.F3.128.W0 EVEX.F3.W0{gpr}
            """);
    }

    private static void AddDescriptorsAndVirtualization() => Add(Map0F, NativeInstructionCategory.System, """
        00/0 sldt Rv/Mw
        00/1 str Rv/Mw
        00/2 lldt Ew
        00/3 ltr Ew
        00/4 verr Ew
        00/5 verw Ew
        00/6 lkgs Ew F2
        01=C0 enclv - NP
        01=C1 vmcall - NP
        01=C2 vmlaunch - NP
        01=C3 vmresume - NP
        01=C4 vmxoff - NP
        01=C5 pconfig - NP
        01=C6 wrmsrns - NP
        01=C6 rdmsrlist - F2
        01=C6 wrmsrlist - F3
        01=C7 pbndkb - NP
        01=C8 monitor - NP
        01=C9 mwait - NP
        01=CA clac - NP
        01=CA erets - F2
        01=CA eretu - F3
        01=CB stac - NP
        01=CC tdcall - 66
        01=CD seamret - 66
        01=CE seamops - 66
        01=CF seamcall - 66
        01=CF encls - NP
        01=D0 xgetbv - NP
        01=D1 xsetbv - NP
        01=D4 vmfunc - NP
        01=D5 xend - NP
        01=D6 xtest - NP
        01=D7 enclu - NP
        01=D8 vmrun -
        01=D9 vmgexit - F3
        01=D9 vmgexit - F2
        01=D9 vmmcall -
        01=DA vmload -
        01=DB vmsave -
        01=DC stgi -
        01=DD clgi -
        01=DE skinit -
        01=DF invlpga -
        01=E8 serialize - NP
        01=E8 xsusldtrk - F2
        01=E8 setssbsy - F3
        01=E9 xresldtrk - F2
        01=EA saveprevssp - F3
        01=EC uiret - F3
        01=ED testui - F3
        01=EE clui - F3
        01=EE rdpkru - NP
        01=EF stui - F3
        01=EF wrpkru - NP
        01=F8 swapgs -
        01=F9 rdtscp -
        01=FA mcommit - F3
        01=FA monitorx - NP
        01=FB mwaitx - NP
        01=FC clzero -
        01=FD rmpquery - F3
        01=FD rmpread - F2
        01=FD rdpru -
        01=FE rmpadjust - F3
        01=FE rmpupdate - F2
        01=FE invlpgb - NP
        01=FF psmash - F3
        01=FF pvalidate - F2
        01=FF tlbsync - NP
        01/0 sgdt M
        01/1 sidt M
        01/2 lgdt M
        01/3 lidt M
        01/4 smsw Rv/Mw
        01/5 rstorssp Mq F3
        01/6 lmsw Ew
        01/7 invlpg Mb
        02 lar Gv,Rv/Mw
        03 lsl Gv,Rz/Mw
        """);
}
