using Dotsider.Core.Analysis.Models;

namespace Dotsider.Core.Analysis.Disasm.x64;

/// <summary>
/// The x87 floating-point instructions, opcodes D8 to DF.
/// </summary>
internal static partial class XarchTables
{
    private static void AddX87() => Add(MapOneByte, NativeInstructionCategory.Float, """
        D8/0 fadd Md
        D8/1 fmul Md
        D8/2 fcom Md
        D8/3 fcomp Md
        D8/4 fsub Md
        D8/5 fsubr Md
        D8/6 fdiv Md
        D8/7 fdivr Md
        D8/0 fadd st(0),STi
        D8/1 fmul st(0),STi
        D8/2 fcom STi
        D8/3 fcomp STi
        D8/4 fsub st(0),STi
        D8/5 fsubr st(0),STi
        D8/6 fdiv st(0),STi
        D8/7 fdivr st(0),STi

        D9/0 fld Md
        D9/2 fst Md
        D9/3 fstp Md
        D9/4 fldenvw M o16
        D9/4 fldenv M
        D9/5 fldcw Mw
        D9/6 fnstenvw M o16
        D9/6 fnstenv M
        D9/7 fnstcw Mw
        D9/0 fld STi
        D9/1 fxch STi
        D9=D0 fnop -
        D9/3 fstp STi
        D9=E0 fchs -
        D9=E1 fabs -
        D9=E4 ftst -
        D9=E5 fxam -
        D9=E8 fld1 -
        D9=E9 fldl2t -
        D9=EA fldl2e -
        D9=EB fldpi -
        D9=EC fldlg2 -
        D9=ED fldln2 -
        D9=EE fldz -
        D9=F0 f2xm1 -
        D9=F1 fyl2x -
        D9=F2 fptan -
        D9=F3 fpatan -
        D9=F4 fxtract -
        D9=F5 fprem1 -
        D9=F6 fdecstp -
        D9=F7 fincstp -
        D9=F8 fprem -
        D9=F9 fyl2xp1 -
        D9=FA fsqrt -
        D9=FB fsincos -
        D9=FC frndint -
        D9=FD fscale -
        D9=FE fsin -
        D9=FF fcos -

        DA/0 fiadd Md
        DA/1 fimul Md
        DA/2 ficom Md
        DA/3 ficomp Md
        DA/4 fisub Md
        DA/5 fisubr Md
        DA/6 fidiv Md
        DA/7 fidivr Md
        DA/0 fcmovb st(0),STi
        DA/1 fcmove st(0),STi
        DA/2 fcmovbe st(0),STi
        DA/3 fcmovu st(0),STi
        DA=E9 fucompp -

        DB/0 fild Md
        DB/1 fisttp Md
        DB/2 fist Md
        DB/3 fistp Md
        DB/5 fld Mt
        DB/7 fstp Mt
        DB/0 fcmovnb st(0),STi
        DB/1 fcmovne st(0),STi
        DB/2 fcmovnbe st(0),STi
        DB/3 fcmovnu st(0),STi
        ; 8087, 80287 and 80387 leftovers that later processors treat as no-operations
        DB=E0 fneni -
        DB=E1 fndisi -
        DB=E2 fnclex -
        DB=E3 fninit -
        DB=E4 fnsetpm -
        DB=E5 frstpm -
        DB/5 fucomi st(0),STi
        DB/6 fcomi st(0),STi

        DC/0 fadd Mq
        DC/1 fmul Mq
        DC/2 fcom Mq
        DC/3 fcomp Mq
        DC/4 fsub Mq
        DC/5 fsubr Mq
        DC/6 fdiv Mq
        DC/7 fdivr Mq
        ; The reversed forms swap places when st(i) is the destination.
        DC/0 fadd STi,st(0)
        DC/1 fmul STi,st(0)
        DC/2 fcom STi
        DC/3 fcomp STi
        DC/4 fsubr STi,st(0)
        DC/5 fsub STi,st(0)
        DC/6 fdivr STi,st(0)
        DC/7 fdiv STi,st(0)

        DD/0 fld Mq
        DD/1 fisttp Mq
        DD/2 fst Mq
        DD/3 fstp Mq
        DD/4 frstorw M o16
        DD/4 frstor M
        DD/6 fnsavew M o16
        DD/6 fnsave M
        DD/7 fnstsw Mw
        DD/0 ffree STi
        DD/1 fxch STi
        DD/2 fst STi
        DD/3 fstp STi
        DD/4 fucom STi
        DD/5 fucomp STi

        DE/0 fiadd Mw
        DE/1 fimul Mw
        DE/2 ficom Mw
        DE/3 ficomp Mw
        DE/4 fisub Mw
        DE/5 fisubr Mw
        DE/6 fidiv Mw
        DE/7 fidivr Mw
        DE/0 faddp STi,st(0)
        DE/1 fmulp STi,st(0)
        DE/2 fcomp STi
        DE=D9 fcompp -
        DE/4 fsubrp STi,st(0)
        DE/5 fsubp STi,st(0)
        DE/6 fdivrp STi,st(0)
        DE/7 fdivp STi,st(0)

        DF/0 fild Mw
        DF/1 fisttp Mw
        DF/2 fist Mw
        DF/3 fistp Mw
        DF/4 fbld Mt
        DF/5 fild Mq
        DF/6 fbstp Mt
        DF/7 fistp Mq
        DF/0 ffreep STi
        DF/1 fxch STi
        DF/2 fstp STi
        DF/3 fstp STi
        DF=E0 fnstsw ax
        DF/5 fucomip st(0),STi
        DF/6 fcomip st(0),STi
        """);
}
