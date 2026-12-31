using Dotsider.Core.Analysis.Models;

namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// The general-purpose instructions: arithmetic, moves, stack, strings, shifts, bit operations and
/// branches in the one-byte, 0F and 0F 38 maps.
/// </summary>
internal static partial class XarchTables
{
    private static readonly string[] AluOperations = ["add", "or", "adc", "sbb", "and", "sub", "xor", "cmp"];

    // C0/C1/D0-D3. /6 is an undocumented alias of /4.
    private static readonly string[] ShiftOperations = ["rol", "ror", "rcl", "rcr", "shl", "shr", "shl", "sar"];

    private static void AddGeneralPurpose()
    {
        for (var i = 0; i < 8; i++)
        {
            var name = AluOperations[i];
            Add(MapOneByte, NativeInstructionCategory.Integer, $"""
                {(i * 8) + 0:X2} {name} Eb,Gb
                {(i * 8) + 1:X2} {name} Ev,Gv
                {(i * 8) + 2:X2} {name} Gb,Eb
                {(i * 8) + 3:X2} {name} Gv,Ev
                {(i * 8) + 4:X2} {name} al,Ib
                {(i * 8) + 5:X2} {name} rAX,Isz
                80/{i} {name} Eb,Ib
                81/{i} {name} Ev,Isz
                83/{i} {name} Ev,Isb
                """);
        }

        for (var i = 0; i < 8; i++)
        {
            var name = ShiftOperations[i];
            Add(MapOneByte, NativeInstructionCategory.Integer, $"""
                C0/{i} {name} Eb,Ib
                C1/{i} {name} Ev,Ib
                D0/{i} {name} Eb,1
                D1/{i} {name} Ev,1
                D2/{i} {name} Eb,cl
                D3/{i} {name} Ev,cl
                """);
        }

        // These come before xchg, which 90 encodes when the register is not eax.
        Add(MapOneByte, NativeInstructionCategory.System, """
            90 pause - F3
            90 nop - nob
            """);

        Add(MapOneByte, NativeInstructionCategory.Integer, """
            50+r pushp Zv W1 d64 rex2
            50+r push Zv d64
            58+r popp Zv W1 d64 rex2
            58+r pop Zv d64
            63 movsxd Gv,Ew o16
            63 movsxd Gv,Ed
            68 pushw Isz d64 o16
            68 push Isz d64
            69 imul Gv,Ev,Isz
            6A pushw Isb d64 o16
            6A push Isb d64
            6B imul Gv,Ev,Isb
            6C insb - rep
            6D insw - o16 rep
            6D insd - rep
            6E outsb - rep ds
            6F outsw - o16 rep ds
            6F outsd - rep ds
            84 test Eb,Gb
            85 test Ev,Gv
            86 xchg Eb,Gb
            87 xchg Ev,Gv
            88 mov Eb,Gb
            89 mov Ev,Gv
            8A mov Gb,Eb
            8B mov Gv,Ev
            8C mov Rv/Mw,Sw
            8D lea Gv,M
            8E/0 mov Sw,Ew
            8E/2 mov Sw,Ew
            8E/3 mov Sw,Ew
            8E/4 mov Sw,Ew
            8E/5 mov Sw,Ew
            8F/0 pop Ev d64
            90+r xchg Zv,rAX
            98 cbw - o16
            98 cdqe - o64
            98 cwde -
            99 cwd - o16
            99 cqo - o64
            99 cdq -
            9C pushfw - d64 o16
            9C pushf - d64
            9D popfw - d64 o16
            9D popf - d64
            9E sahf -
            9F lahf -
            A0 mov al,Ob
            A1 mov rAX,Ov norex2
            A2 mov Ob,al
            A3 mov Ov,rAX
            A4 movsb - rep ds
            A5 movsw - o16 rep ds
            A5 movsq - o64 rep ds
            A5 movsd - rep ds
            A6 cmpsb - repe ds
            A7 cmpsw - o16 repe ds
            A7 cmpsq - o64 repe ds
            A7 cmpsd - repe ds
            A8 test al,Ib
            A9 test rAX,Isz
            AA stosb - rep
            AB stosw - o16 rep
            AB stosq - o64 rep
            AB stosd - rep
            AC lodsb - rep ds
            AD lodsw - o16 rep ds
            AD lodsq - o64 rep ds
            AD lodsd - rep ds
            AE scasb - repe
            AF scasw - o16 repe
            AF scasq - o64 repe
            AF scasd - repe
            B0+r mov Zb,Ib
            B8+r movabs Zv,Iv o64
            B8+r mov Zv,Iv
            C6/0 mov Eb,Ib
            C7/0 mov Ev,Isz
            C8 enterw Iw,Ib d64 o16
            C8 enter Iw,Ib d64
            C9 leavew - d64 o16
            C9 leave - d64
            D7 xlat - ds
            E4 in al,Ib
            E5 in eAX,Ib
            E6 out Ib,al
            E7 out Ib,eAX
            EC in al,dx
            ED in eAX,dx
            EE out dx,al
            EF out dx,eAX
            F6/0 test Eb,Ib
            F6/1 test Eb,Ib
            F6/2 not Eb
            F6/3 neg Eb
            F6/4 mul Eb
            F6/5 imul Eb
            F6/6 div Eb
            F6/7 idiv Eb
            F7/0 test Ev,Isz
            F7/1 test Ev,Isz
            F7/2 not Ev
            F7/3 neg Ev
            F7/4 mul Ev
            F7/5 imul Ev
            F7/6 div Ev
            F7/7 idiv Ev
            FE/0 inc Eb
            FE/1 dec Eb
            FF/0 inc Ev
            FF/1 dec Ev
            FF/6 push Ev d64
            """);

        // Intel ignores 66 on near branches, AMD honors it. The listing follows AMD, as objdump does.
        Add(MapOneByte, NativeInstructionCategory.Control, """
            A1 jmpabs JAq NP.W0 rex2 nosize
            70+cc j{cc} Jb
            C2 retw Iw d64 o16
            C2 ret Iw d64
            C3 retw - d64 o16
            C3 ret - d64
            CA retfw Iw o16
            CA retfq Iw o64
            CA retf Iw
            CB retfw - o16
            CB retfq - o64
            CB retf -
            CF iretw - o16
            CF iretq - o64
            CF iret -
            E0 loopne Jb
            E1 loope Jb
            E2 loop Jb
            E3 jecxz Jb a32
            E3 jrcxz Jb
            E8 callw Jz d64 o16
            E8 call Jz d64
            E9 jmpw Jz d64 o16
            E9 jmp Jz d64
            EB jmp Jb
            FF/2 call Ev d64
            FF/3 callf Mp
            FF/4 jmp Ev d64
            FF/5 jmpf Mp
            C6=F8 xabort Ib
            C7=F8 xbegin Jz
            """);

        Add(Map0F, NativeInstructionCategory.Control, """
            80+cc j{cc}w Jz d64 o16
            80+cc j{cc} Jz d64
            """);

        Add(Map0F, NativeInstructionCategory.Integer, """
            40+cc cmov{cc} Gv,Ev
            90+cc set{cc} Eb
            A0 pushw fs d64 o16
            A0 push fs d64
            A1 popw fs d64 o16
            A1 pop fs d64
            A8 pushw gs d64 o16
            A8 push gs d64
            A9 popw gs d64 o16
            A9 pop gs d64
            A3 bt Ev,Gv
            A4 shld Ev,Gv,Ib
            A5 shld Ev,Gv,cl
            AB bts Ev,Gv
            AC shrd Ev,Gv,Ib
            AD shrd Ev,Gv,cl
            AF imul Gv,Ev
            B0 cmpxchg Eb,Gb
            B1 cmpxchg Ev,Gv
            B2 lss Gv,Mp
            B3 btr Ev,Gv
            B4 lfs Gv,Mp
            B5 lgs Gv,Mp
            B6 movzx Gv,Eb
            B7 movzx Gv,Ew
            B8 popcnt Gv,Ev F3
            BA/4 bt Ev,Ib
            BA/5 bts Ev,Ib
            BA/6 btr Ev,Ib
            BA/7 btc Ev,Ib
            BB btc Ev,Gv
            BC tzcnt Gv,Ev F3
            BC bsf Gv,Ev
            BD lzcnt Gv,Ev F3
            BD bsr Gv,Ev
            BE movsx Gv,Eb
            BF movsx Gv,Ew
            C0 xadd Eb,Gb
            C1 xadd Ev,Gv
            C3 movnti My,Gy NP
            C7/1 cmpxchg16b Mo W1
            C7/1 cmpxchg8b Mq
            C7/6 rdrand Rv NFx
            C7/7 rdseed Rv NFx
            C8+r bswap Zv
            """);

        Add(Map0F38, NativeInstructionCategory.Integer, """
            F0 crc32 Gy,Eb F2
            F0 movbe Gv,Mv NFx
            F1 crc32 Gy,Ev F2
            F1 movbe Mv,Gv NFx
            F6 adcx Gy,Ey 66
            F6 adox Gy,Ey F3
            F8 movdir64b Ga,Mg 66
            F9 movdiri My,Gy NP
            FC aadd My,Gy NP
            FC aand My,Gy 66
            FC aor My,Gy F2
            FC axor My,Gy F3
            8A movrs Gb,Mb NFx
            8B movrs Gv,Mv NFx
            """);
    }
}
