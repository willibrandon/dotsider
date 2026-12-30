namespace Dotsider.Tests;

/// <summary>Tests that the x86-64 disassembler decodes the system instructions to the names and operands in the vendor manuals.</summary>
[TestClass]
public class XarchSystemTests
{
    /// <summary>Decodes access to model-specific, counter and control registers.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("0F32", "rdmsr", "")]
    [DataRow("0F30", "wrmsr", "")]
    [DataRow("0F33", "rdpmc", "")]
    [DataRow("0F31", "rdtsc", "")]
    [DataRow("0F01F9", "rdtscp", "")]
    [DataRow("0F05", "syscall", "")]
    [DataRow("0F07", "sysret", "")]
    [DataRow("480F07", "sysretq", "")]
    [DataRow("0F34", "sysenter", "")]
    [DataRow("0F35", "sysexit", "")]
    [DataRow("480F35", "sysexitq", "")]
    [DataRow("0F06", "clts", "")]
    [DataRow("0F20C0", "mov", "rax, cr0")]
    [DataRow("440F22C1", "mov", "cr8, rcx")]
    [DataRow("0F21F8", "mov", "rax, dr7")]
    public void Decode_SystemRegisters(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the 0F AE and 0F C7 state-save instructions.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("0FAE07", "fxsave", "[rdi]")]
    [DataRow("480FAE07", "fxsave64", "[rdi]")]
    [DataRow("0FAE0F", "fxrstor", "[rdi]")]
    [DataRow("480FAE0F", "fxrstor64", "[rdi]")]
    [DataRow("0FAE17", "ldmxcsr", "dword ptr [rdi]")]
    [DataRow("0FAE1F", "stmxcsr", "dword ptr [rdi]")]
    [DataRow("0FAE27", "xsave", "[rdi]")]
    [DataRow("480FAE27", "xsave64", "[rdi]")]
    [DataRow("0FAE2F", "xrstor", "[rdi]")]
    [DataRow("0FAE37", "xsaveopt", "[rdi]")]
    [DataRow("0FC75F10", "xrstors", "[rdi+0x10]")]
    [DataRow("0FC76710", "xsavec", "[rdi+0x10]")]
    [DataRow("480FC76F10", "xsaves64", "[rdi+0x10]")]
    public void Decode_StateSave(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the fences and cache-line instructions.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("0FAEE8", "lfence", "")]
    [DataRow("0FAEF0", "mfence", "")]
    [DataRow("0FAEF8", "sfence", "")]
    [DataRow("0FAE3F", "clflush", "byte ptr [rdi]")]
    [DataRow("660FAE3F", "clflushopt", "byte ptr [rdi]")]
    [DataRow("660FAE37", "clwb", "byte ptr [rdi]")]
    [DataRow("0F09", "wbinvd", "")]
    [DataRow("F30F09", "wbnoinvd", "")]
    [DataRow("0F08", "invd", "")]
    [DataRow("0F1C07", "cldemote", "byte ptr [rdi]")]
    public void Decode_CacheAndFence(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes each prefetch hint under its own name.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("0F1807", "prefetchnta", "byte ptr [rdi]")]
    [DataRow("0F180F", "prefetcht0", "byte ptr [rdi]")]
    [DataRow("0F1817", "prefetcht1", "byte ptr [rdi]")]
    [DataRow("0F181F", "prefetcht2", "byte ptr [rdi]")]
    [DataRow("0F1827", "prefetchrst2", "byte ptr [rdi]")]
    [DataRow("0F183D10000000", "prefetchit0", "byte ptr [rip+0x10]")]
    [DataRow("0F183510000000", "prefetchit1", "byte ptr [rip+0x10]")]
    [DataRow("0F0D07", "prefetch", "byte ptr [rdi]")]
    [DataRow("0F0D0F", "prefetchw", "byte ptr [rdi]")]
    [DataRow("0F0D17", "prefetchwt1", "byte ptr [rdi]")]
    [DataRow("0F0D1F", "prefetchw", "byte ptr [rdi]")]
    [DataRow("0F0D27", "prefetch", "byte ptr [rdi]")]
    public void Decode_Prefetch(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the FS and GS base instructions.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("F30FAEC1", "rdfsbase", "ecx")]
    [DataRow("F3480FAEC9", "rdgsbase", "rcx")]
    [DataRow("F30FAED1", "wrfsbase", "ecx")]
    [DataRow("F3480FAED9", "wrgsbase", "rcx")]
    public void Decode_BaseRegisters(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the user-mode wait instructions and PTWRITE.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("F30FAEF1", "umonitor", "rcx")]
    [DataRow("F20FAEF1", "umwait", "ecx")]
    [DataRow("660FAEF1", "tpause", "ecx")]
    [DataRow("F30FAE27", "ptwrite", "dword ptr [rdi]")]
    [DataRow("F3480FAEE1", "ptwrite", "rcx")]
    public void Decode_WaitAndTrace(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the descriptor-table and machine-status instructions.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("0F0107", "sgdt", "[rdi]")]
    [DataRow("0F010F", "sidt", "[rdi]")]
    [DataRow("0F0117", "lgdt", "[rdi]")]
    [DataRow("0F011F", "lidt", "[rdi]")]
    [DataRow("0F01E1", "smsw", "ecx")]
    [DataRow("660F01E1", "smsw", "cx")]
    [DataRow("0F0127", "smsw", "word ptr [rdi]")]
    [DataRow("0F01F1", "lmsw", "cx")]
    [DataRow("0F0137", "lmsw", "word ptr [rdi]")]
    [DataRow("0F013F", "invlpg", "byte ptr [rdi]")]
    [DataRow("0F00C1", "sldt", "ecx")]
    [DataRow("0F00D9", "ltr", "cx")]
    [DataRow("0F02C1", "lar", "eax, ecx")]
    [DataRow("0F03C1", "lsl", "eax, ecx")]
    public void Decode_DescriptorTables(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the 0F 01 instructions that are selected by the whole ModRM byte.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("0F01D0", "xgetbv", "")]
    [DataRow("0F01D1", "xsetbv", "")]
    [DataRow("0F01F8", "swapgs", "")]
    [DataRow("0F01C8", "monitor", "")]
    [DataRow("0F01C9", "mwait", "")]
    [DataRow("0F01E8", "serialize", "")]
    [DataRow("0F01EE", "rdpkru", "")]
    [DataRow("0F01EF", "wrpkru", "")]
    [DataRow("0F01CA", "clac", "")]
    [DataRow("0F01CB", "stac", "")]
    [DataRow("0F01D5", "xend", "")]
    [DataRow("0F01D6", "xtest", "")]
    [DataRow("0F01CF", "encls", "")]
    [DataRow("0F01C5", "pconfig", "")]
    [DataRow("0F01D7", "enclu", "")]
    [DataRow("0F01FA", "monitorx", "")]
    [DataRow("0F01FB", "mwaitx", "")]
    [DataRow("0F01FC", "clzero", "")]
    [DataRow("0F01FD", "rdpru", "")]
    public void Decode_Group0F01(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the VMX, SVM and SNP instructions.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("0F01C1", "vmcall", "")]
    [DataRow("F20F01C1", "vmcall", "")]
    [DataRow("660F01C2", "vmlaunch", "")]
    [DataRow("F30F01C3", "vmresume", "")]
    [DataRow("F20F01C4", "vmxoff", "")]
    [DataRow("F20F01C8", "monitor", "")]
    [DataRow("F20F01C9", "mwait", "")]
    [DataRow("0F01C2", "vmlaunch", "")]
    [DataRow("0F01C3", "vmresume", "")]
    [DataRow("0F01C4", "vmxoff", "")]
    [DataRow("0F01D4", "vmfunc", "")]
    [DataRow("0FC737", "vmptrld", "qword ptr [rdi]")]
    [DataRow("660FC737", "vmclear", "qword ptr [rdi]")]
    [DataRow("F30FC737", "vmxon", "qword ptr [rdi]")]
    [DataRow("0FC73F", "vmptrst", "qword ptr [rdi]")]
    [DataRow("0F78C1", "vmread", "rcx, rax")]
    [DataRow("0F79C1", "vmwrite", "rax, rcx")]
    [DataRow("660F388007", "invept", "rax, xmmword ptr [rdi]")]
    [DataRow("660F388107", "invvpid", "rax, xmmword ptr [rdi]")]
    [DataRow("660F388207", "invpcid", "rax, xmmword ptr [rdi]")]
    [DataRow("0F01D8", "vmrun", "")]
    [DataRow("0F01D9", "vmmcall", "")]
    [DataRow("0F01DA", "vmload", "")]
    [DataRow("0F01DB", "vmsave", "")]
    [DataRow("0F01DC", "stgi", "")]
    [DataRow("0F01DD", "clgi", "")]
    [DataRow("0F01DE", "skinit", "")]
    [DataRow("0F01DF", "invlpga", "")]
    [DataRow("F30F01FE", "rmpadjust", "")]
    [DataRow("F20F01FE", "rmpupdate", "")]
    [DataRow("F30F01FF", "psmash", "")]
    [DataRow("F20F01FF", "pvalidate", "")]
    [DataRow("F30F01FD", "rmpquery", "")]
    [DataRow("F20F01FD", "rmpread", "")]
    public void Decode_Virtualization(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the transactional-memory instructions and their prefix hints.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("C7F810000000", "xbegin", "0x1016")]
    [DataRow("C6F805", "xabort", "0x5")]
    [DataRow("F2F00FB10F", "xacquire lock cmpxchg", "dword ptr [rdi], ecx")]
    [DataRow("F3C60700", "xrelease mov", "byte ptr [rdi], 0x0")]
    public void Decode_Transactions(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the control-flow enforcement instructions.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("F30F1EFA", "endbr64", "")]
    [DataRow("F30F1EFB", "endbr32", "")]
    [DataRow("F30F1EC9", "rdsspd", "ecx")]
    [DataRow("F3480F1EC9", "rdsspq", "rcx")]
    [DataRow("F30FAEE9", "incsspd", "ecx")]
    [DataRow("F3480FAEE9", "incsspq", "rcx")]
    [DataRow("F30F012F", "rstorssp", "qword ptr [rdi]")]
    [DataRow("F30F01EA", "saveprevssp", "")]
    [DataRow("F30F01E8", "setssbsy", "")]
    [DataRow("F30FAE37", "clrssbsy", "qword ptr [rdi]")]
    [DataRow("0F38F60F", "wrssd", "dword ptr [rdi], ecx")]
    [DataRow("480F38F60F", "wrssq", "qword ptr [rdi], rcx")]
    [DataRow("660F38F50F", "wrussd", "dword ptr [rdi], ecx")]
    [DataRow("66480F38F50F", "wrussq", "qword ptr [rdi], rcx")]
    [DataRow("3EFFE0", "notrack jmp", "rax")]
    public void Decode_ShadowStack(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the user-interrupt, FRED and MSR-list instructions.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("F30F01EC", "uiret", "")]
    [DataRow("F30F01ED", "testui", "")]
    [DataRow("F30F01EE", "clui", "")]
    [DataRow("F30F01EF", "stui", "")]
    [DataRow("F30FC7F1", "senduipi", "rcx")]
    [DataRow("F20F01CA", "erets", "")]
    [DataRow("F30F01CA", "eretu", "")]
    [DataRow("F20F01C6", "rdmsrlist", "")]
    [DataRow("F30F01C6", "wrmsrlist", "")]
    [DataRow("0F01C6", "wrmsrns", "")]
    [DataRow("F20F38F8C1", "urdmsr", "rcx, rax")]
    [DataRow("F30F38F8C1", "uwrmsr", "rax, rcx")]
    public void Decode_UserInterrupts(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the direct-store and enqueue instructions.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("0F38F90F", "movdiri", "dword ptr [rdi], ecx")]
    [DataRow("480F38F90F", "movdiri", "qword ptr [rdi], rcx")]
    [DataRow("660F38F80F", "movdir64b", "rcx, zmmword ptr [rdi]")]
    [DataRow("F20F38F80F", "enqcmd", "rcx, zmmword ptr [rdi]")]
    [DataRow("F30F38F80F", "enqcmds", "rcx, zmmword ptr [rdi]")]
    public void Decode_DirectStore(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the memory-tagging and data-independent-timing instructions, whose opcodes were once all NOPs.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("0F1C0F", "chkldtag", "byte ptr [rdi]")]
    [DataRow("0F1C17", "chkldtag", "word ptr [rdi]")]
    [DataRow("0F1C1F", "chkldtag", "dword ptr [rdi]")]
    [DataRow("0F1C27", "chkldtag", "qword ptr [rdi]")]
    [DataRow("0F1C2F", "chkldtag", "xmmword ptr [rdi]")]
    [DataRow("0F1C37", "chkldtag", "ymmword ptr [rdi]")]
    [DataRow("0F1C3F", "chkldtag", "zmmword ptr [rdi]")]
    [DataRow("480F1C0F", "chksttag", "byte ptr [rdi]")]
    [DataRow("480F1C17", "chksttag", "word ptr [rdi]")]
    [DataRow("480F1C1F", "chksttag", "dword ptr [rdi]")]
    [DataRow("480F1C27", "chksttag", "qword ptr [rdi]")]
    [DataRow("480F1C2F", "chksttag", "xmmword ptr [rdi]")]
    [DataRow("480F1C37", "chksttag", "ymmword ptr [rdi]")]
    [DataRow("480F1C3F", "chksttag", "zmmword ptr [rdi]")]
    [DataRow("F30F1C0C18", "chkldtagr", "rcx, qword ptr [rax+rbx*1]")]
    [DataRow("F3480F1C0C18", "chksttagr", "rcx, qword ptr [rax+rbx*1]")]
    [DataRow("F20F388007", "invtag", "byte ptr [rdi]")]
    [DataRow("F20F3881C1", "lodtagins", "rax, rcx")]
    [DataRow("F30F1EF1", "rddoitm", "ecx")]
    [DataRow("F20F1EF1", "wrdoitm", "ecx")]
    [DataRow("F30F1EFC", "setdoitm", "")]
    public void Decode_MemoryTagging(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the NOP opcodes, including the forms that share an opcode with a newer instruction.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("0F0DC1", "nop", "ecx, eax")]
    [DataRow("0F1801", "prefetchnta", "byte ptr [rcx]")]
    [DataRow("0F18C1", "nop", "ecx")]
    [DataRow("0F1901", "nop", "dword ptr [rcx]")]
    [DataRow("0F1AC1", "nop", "ecx")]
    [DataRow("0F1BC1", "nop", "ecx")]
    [DataRow("0F1CC1", "nop", "ecx")]
    [DataRow("F30F1C01", "nop", "dword ptr [rcx]")]
    [DataRow("F3480F1C01", "nop", "qword ptr [rcx]")]
    [DataRow("F30F1C4110", "nop", "dword ptr [rcx+0x10]")]
    [DataRow("F30F1C8110000000", "nop", "dword ptr [rcx+0x10]")]
    [DataRow("F30F1C0510000000", "nop", "dword ptr [rip+0x10]")]
    [DataRow("F30F1CC1", "nop", "ecx")]
    [DataRow("F3480F1CC1", "nop", "rcx")]
    [DataRow("66F30F1C0C18", "nop", "word ptr [rax+rbx*1]")]
    [DataRow("67F30F1C0C18", "nop", "dword ptr [eax+ebx*1]")]
    [DataRow("F20F1C01", "nop", "dword ptr [rcx]")]
    [DataRow("F20F1C0C18", "nop", "dword ptr [rax+rbx*1]")]
    [DataRow("0F1D01", "nop", "dword ptr [rcx]")]
    [DataRow("0F1EC1", "nop", "ecx")]
    [DataRow("0F1F4000", "nop", "dword ptr [rax]")]
    [DataRow("660F1F440000", "nop", "word ptr [rax+rax*1]")]
    public void Decode_Nop(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);

    /// <summary>Decodes the VIA and Zhaoxin instructions.</summary>
    [TestMethod]
    [Timeout(30_000, CooperativeCancellation = true)]
    [DataRow("F30FA7C8", "rep xcryptecb", "")]
    [DataRow("F30FA6D0", "rep xsha256", "")]
    [DataRow("0FA7C0", "xstore", "")]
    [DataRow("F30FA6E8", "sm3", "")]
    [DataRow("F30FA7F0", "sm4", "")]
    [DataRow("F20FA6C0", "sm2", "")]
    [DataRow("F30FA6F0", "rep montmul2", "")]
    [DataRow("F30FA6F8", "rep xmodexp", "")]
    [DataRow("F20FA6D0", "pauseopt", "")]
    public void Decode_PadLock(string code, string mnemonic, string operands) =>
        XarchAssert.DecodesTo(code, mnemonic, operands);
}
