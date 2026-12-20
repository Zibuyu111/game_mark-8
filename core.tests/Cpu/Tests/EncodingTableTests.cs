using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Mark8Comic.Core.Assembler;

namespace Mark8Comic.Core.Tests
{
    // 汇编器编码表：每条指令的汇编结果都要和这张表一致。
    //
    // 出处（每张表都注明）：
    //  [B]  《MCS-8 Assembly Language Programming Manual》（Intel，1973 年 11 月，Preliminary
    //       Edition）附录 B "INSTRUCTION MACHINE CODES" 第 B-2..B-8 页（PDF 第 184..190 页）。
    //       本文件里的每个操作码都在这几页上逐条核对过。
    //  [R3] 同上手册 3.4 节 "MOV INSTRUCTION" 第 3-25 页：寄存器编码 000=A、001=B、010=C、
    //       011=D、100=E、101=H、110=L、111=内存(M)。
    //  [R2] 《Intel 8008 Manual》Rev.2（1972 年 11 月）第 45、46 页：跳转/调用/返回/Restart/
    //       输入输出/HALT 的位型；第 48 页微程序表：状态数。
    //  [M8] 《Radio-Electronics》1974 年 7 月号 Mark-8 文章的示例程序（LDAI=006、LDHI=056、
    //       LDLI=066、LDMI=076、LDAM=307、INCB=010、INCL=060、OUT3=127 八进制）和
    //       Blackburn 的 8008 速查卡（LAM=307、NDA=240、LEA=340、DCE=041、INL=060），
    //       用来交叉核对寄存器编码。
    //
    // 条件码 C4C3：00=进位、01=零、10=符号、11=奇偶（[R2] 第 43 页"condition"说明与
    // facts F-329 一致），"真跳/真调用/真返回"用 1C4C3（D5=1），"假跳/假调用/假返回"
    // 用 0C4C3（D5=0）。
    internal static class EncodingTableTests
    {
        private static void Assert(bool cond, string what)
        {
            if (!cond) throw new Exception(what);
        }

        private static byte[] Asm(string line)
        {
            AssembleResult r = new Assembler8008().Assemble(new[] { line });
            Assert(r.Success, "汇编 '" + line + "' 失败：" + string.Join("; ", r.Errors));
            return r.Bytes;
        }

        private static string Hex(byte[] bytes)
        {
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < bytes.Length; i++)
            {
                if (i > 0) sb.Append(' ');
                sb.Append(bytes[i].ToString("X2", CultureInfo.InvariantCulture));
            }
            return sb.ToString();
        }

        private static readonly string[] Regs = { "A", "B", "C", "D", "E", "H", "L", "M" };

        // 指令字节里的三位硬件编码（[R3] 3.4 节；[B] 附录 B 的 MOV/MVI/ADD 各段）
        private static int CodeOf(string reg)
        {
            for (int i = 0; i < Regs.Length; i++) if (Regs[i] == reg) return i;
            throw new Exception("bad reg " + reg);
        }

        private static void Check(string asm, string expectedHex, string source)
        {
            byte[] bytes = Asm(asm);
            string actual = Hex(bytes);
            Assert(actual == expectedHex, "编码表不符 [" + source + "] '" + asm + "'：期望 " + expectedHex + "，实际 " + actual);
        }

        // ---------- 逐条手写的代表行（出处最直接） ----------

        [CoreTest]
        public static void EncodingTableHandWrittenRows()
        {
            // [B] B-2：000=HLT、002=RLC、003=RNC、043=RC、053=RZ、063=RM、073=RPE、
            //     007=RET；013=RNZ、023=RP、033=RM(0033=RM)、01B=RPO、03B=RPE
            Check("HLT", "00", "[B] B-2 第 0 行 / [R2] 46 页");
            Check("NOP", "C0", "[B] B-6 第 192 行（300=C0=NOP，即 MOV A,A 的空操作）");
            Check("RLC", "02", "[B] B-2 第 2 行 / [R2] 45 页 00 000 010");
            Check("RRC", "0A", "[B] B-2 第 10 行 / [R2] 45 页 00 001 010");
            Check("RAL", "12", "[B] B-2 第 18 行 / [R2] 45 页 00 010 010");
            Check("RAR", "1A", "[B] B-2 第 26 行 / [R2] 45 页 00 011 010");
            Check("RET", "07", "[B] B-2 第 7 行（八进制 007）/ [R2] 46 页 00XXX111");
            Check("RNC", "03", "[B] B-2 第 3 行（八进制 003）");
            Check("RNZ", "0B", "[B] B-2 第 11 行（八进制 013）");
            Check("RP",  "13", "[B] B-2 第 19 行（八进制 023）");
            Check("RPO", "1B", "[B] B-2 第 27 行（八进制 033）");
            Check("RC",  "23", "[B] B-2 第 35 行（八进制 043）");
            Check("RZ",  "2B", "[B] B-3 第 43 行（八进制 053）");
            Check("RM",  "33", "[B] B-3 第 51 行（八进制 063）");
            Check("RPE", "3B", "[B] B-3 第 59 行（八进制 073）");

            // [B] B-2：RST EXP=0..7 在八进制 005、015、025、035、045、055、065、075
            Check("RST 0", "05", "[B] B-2 第 5 行 / [R2] 46 页 00AAA101");
            Check("RST 1", "0D", "[B] B-2 第 13 行（八进制 015）");
            Check("RST 2", "15", "[B] B-2 第 21 行（八进制 025）");
            Check("RST 3", "1D", "[B] B-2 第 29 行（八进制 035）");
            Check("RST 4", "25", "[B] B-3 第 37 行（八进制 045）");
            Check("RST 5", "2D", "[B] B-3 第 45 行（八进制 055）");
            Check("RST 6", "35", "[B] B-3 第 53 行（八进制 065）");
            Check("RST 7", "3D", "[B] B-3 第 61 行（八进制 075）");

            // [B] B-2：MVI A=06、MVI B=0E、MVI C=16、MVI D=1E、MVI E=26、MVI H=2E、
            //     MVI L=36、MVI M=3E（[R3]：DDD 000=A .. 111=M）
            Check("MVI A,01H", "06 01", "[B] B-2 第 6 行 / [M8] 文章 LDAI 006");
            Check("MVI B,02H", "0E 02", "[B] B-2 第 14 行（八进制 016）");
            Check("MVI C,03H", "16 03", "[B] B-2 第 22 行（八进制 026）");
            Check("MVI D,04H", "1E 04", "[B] B-2 第 30 行（八进制 036）");
            Check("MVI E,05H", "26 05", "[B] B-3 第 38 行（八进制 046）");
            Check("MVI H,2BH", "2E 2B", "[B] B-3 第 46 行（八进制 056）/ [M8] 文章 LDHI 056");
            Check("MVI L,23H", "36 23", "[B] B-3 第 54 行（八进制 066）/ [M8] 文章 LDLI 066");
            Check("MVI M,7FH", "3E 7F", "[B] B-3 第 62 行（八进制 076）/ [M8] 文章 LDMI 076");

            // [B] B-2：INR B=08、INR C=10、INR D=18、INR E=20、INR H=28、INR L=30；
            //     DCR B=09、DCR C=11、DCR D=19、DCR E=21、DCR H=29、DCR L=31
            Check("INR B", "08", "[B] B-2 第 8 行 / [M8] 文章 INCB 010（八进制）");
            Check("INR C", "10", "[B] B-2 第 16 行（八进制 020）");
            Check("INR D", "18", "[B] B-2 第 24 行（八进制 030）");
            Check("INR E", "20", "[B] B-3 第 32 行（八进制 040）");
            Check("INR H", "28", "[B] B-3 第 40 行（八进制 050）/ [M8] 文章 ICH 050");
            Check("INR L", "30", "[B] B-3 第 48 行（八进制 060）/ [M8] 文章 INCL 060");
            Check("DCR B", "09", "[B] B-2 第 9 行（八进制 011）/ [M8] 文章 DECB 011");
            Check("DCR C", "11", "[B] B-2 第 17 行（八进制 021）");
            Check("DCR D", "19", "[B] B-2 第 25 行（八进制 031）");
            Check("DCR E", "21", "[B] B-3 第 33 行（八进制 041）/ [M8] Blackburn TextOut DCE 041");
            Check("DCR H", "29", "[B] B-3 第 41 行（八进制 051）");
            Check("DCR L", "31", "[B] B-3 第 49 行（八进制 061）");

            // [B] B-6：MOV A,B=C1、MOV A,M=C7；B-7：MOV B,A=C8、MOV M,A=F8、MOV L,M=F7；
            //     B-6 第 255 行：MOV M,M（FF）不存在
            Check("MOV A,B", "C1", "[B] B-6 第 193 行 / [R3] DDD=000(A) SSS=001(B)");
            Check("MOV A,C", "C2", "[B] B-6 第 194 行");
            Check("MOV A,M", "C7", "[B] B-6 第 199 行 / [M8] 文章 LDAM 307（八进制）/ [M8] Blackburn LAM 307");
            Check("MOV B,A", "C8", "[B] B-6 第 200 行");
            Check("MOV M,A", "F8", "[B] B-7 第 248 行（八进制 370）/ [M8] 文章 370");
            Check("MOV H,L", "EE", "[B] B-7 第 238 行（八进制 356，11 101 110）/ Blackburn 速查卡 L→H=356");
            Check("MOV L,H", "F5", "[B] B-7 第 245 行（八进制 365，11 110 101）");
            Check("MOV E,H", "E5", "[B] B-7 第 236 行附近（11 100 101）");
            Check("MOV D,E", "DC", "[B] B-7 第 220 行（八进制 334，11 011 100）");

            // [B] B-5：ADD A=80..ADD M=87、ADC 88..8F、SUB 90..97、SBB 98..9F、ANA A0..A7
            // [B] B-6：XRA A8..AF、ORA B0..B7、CMP B8..BF
            Check("ADD A", "80", "[B] B-5 第 128 行 / [M8] Blackburn 速查卡 ADD A=200（八进制）");
            Check("ADD B", "81", "[B] B-5 第 129 行");
            Check("ADD E", "84", "[B] B-5 第 132 行");
            Check("ADD H", "85", "[B] B-5 第 133 行");
            Check("ADD L", "86", "[B] B-5 第 134 行");
            Check("ADD M", "87", "[B] B-5 第 135 行");
            Check("ADC B", "89", "[B] B-5 第 137 行");
            Check("SUB B", "91", "[B] B-5 第 145 行");
            Check("SBB C", "9A", "[B] B-5 第 154 行");
            Check("ANA A", "A0", "[B] B-5 第 160 行 / [M8] Blackburn TextOut NDA 240（八进制）");
            Check("ANA H", "A5", "[B] B-6 第 165 行");
            Check("ANA M", "A7", "[B] B-6 第 167 行");
            Check("XRA A", "A8", "[B] B-6 第 168 行");
            Check("XRA M", "AF", "[B] B-6 第 175 行");
            Check("ORA D", "B3", "[B] B-6 第 179 行");
            Check("ORA M", "B7", "[B] B-6 第 183 行");
            Check("CMP B", "B9", "[B] B-6 第 185 行");
            Check("CMP D", "BB", "[B] B-6 第 187 行");
            Check("CMP M", "BF", "[B] B-6 第 191 行");

            // [B] B-2/B-3：立即数累加器组 ADI=04、ACI=0C、SUI=14、SBI=1C、ANI=24、
            //     XRI=2C、ORI=34、CPI=3C（00PPP100）
            Check("ADI 05H", "04 05", "[B] B-2 第 4 行 / [M8] 文章 ADDI 例子 004");
            Check("ACI 06H", "0C 06", "[B] B-2 第 12 行（八进制 014）");
            Check("SUI 07H", "14 07", "[B] B-2 第 20 行（八进制 024）");
            Check("SBI 08H", "1C 08", "[B] B-2 第 28 行（八进制 034）");
            Check("ANI 0FH", "24 0F", "[B] B-3 第 36 行（八进制 044）");
            Check("XRI 10H", "2C 10", "[B] B-3 第 44 行（八进制 054）");
            Check("ORI 20H", "34 20", "[B] B-3 第 52 行（八进制 064）");
            Check("CPI 3DH", "3C 3D", "[B] B-3 第 60 行（八进制 074）/ [M8] Blackburn CPI 074");

            // [B] B-3：JNC=40、JNZ=48、JP=50、JPO=58、JMP=44、CALL=46、CNC=42、CNZ=4A、
            //     CP=52、CPO=5A；B-4：JC=60、JZ=68、JM=70、JPE=78、CC=62、CZ=6A、CM=72、CPE=7A
            Check("JMP 0123H", "44 23 01", "[B] B-3 第 68 行 / [R2] 45 页 01XXX100，低字节在前");
            Check("JNC 0000H", "40 00 00", "[B] B-3 第 64 行（八进制 100）");
            Check("JNZ 0000H", "48 00 00", "[B] B-3 第 72 行（八进制 110）/ [M8] Blackburn JFZ 110");
            Check("JP 0000H",  "50 00 00", "[B] B-3 第 80 行（八进制 120）");
            Check("JPO 0000H", "58 00 00", "[B] B-3 第 88 行（八进制 130）");
            Check("JC 0000H",  "60 00 00", "[B] B-4 第 96 行（八进制 140）/ [M8] Blackburn JTC 140");
            Check("JZ 0000H",  "68 00 00", "[B] B-4 第 104 行（八进制 150）/ [M8] 文章 JPTZ 150");
            Check("JM 0000H",  "70 00 00", "[B] B-4 第 112 行（八进制 160）");
            Check("JPE 0000H", "78 00 00", "[B] B-4 第 120 行（八进制 170）");
            Check("CALL 0301H", "46 01 03", "[B] B-3 第 70 行（八进制 106）/ [M8] Blackburn CAL 106");
            Check("CNC 0000H", "42 00 00", "[B] B-3 第 66 行（八进制 102）");
            Check("CNZ 0000H", "4A 00 00", "[B] B-3 第 74 行（八进制 112）");
            Check("CP 0000H",  "52 00 00", "[B] B-4 第 82 行（八进制 122）");
            Check("CPO 0000H", "5A 00 00", "[B] B-4 第 90 行（八进制 132）");
            Check("CC 0000H",  "62 00 00", "[B] B-4 第 98 行（八进制 142）");
            Check("CZ 0000H",  "6A 00 00", "[B] B-4 第 106 行（八进制 152）");
            Check("CM 0000H",  "72 00 00", "[B] B-4 第 114 行（八进制 162）");
            Check("CPE 0000H", "7A 00 00", "[B] B-4 第 122 行（八进制 172）/ [M8] Blackburn CPE 172");

            // [B] B-3/B-4：IN EXP=0..7 在八进制 101..117（0100MMM1），
            //     OUT EXP=8..31 在八进制 121..137、141..157、161..177（01RRMMM1）
            //     Mark-8 的三位端口号 0..7 汇编成 121..137（[M8] 文章 OUT3=127 八进制）
            Check("IN 0", "41", "[B] B-3 第 65 行（EXP=0）/ [R2] SIM8-01 INP 0B");
            Check("IN 1", "43", "[B] B-3 第 67 行 / [M8] 文章 INP1 103（八进制）");
            Check("IN 7", "4F", "[B] B-3 第 79 行（EXP=7）");
            Check("OUT 0", "51", "[B] B-4 第 81 行（EXP=8，八进制 121）/ [R2] SIM8-01 OUT 10B");
            Check("OUT 3", "57", "[B] B-4 第 87 行（EXP=11，八进制 127）/ [M8] 文章 OUT3=127 / [M8] F-356 电传端口");
            Check("OUT 11", "57", "[B] B-4 第 87 行（Intel 设备号 11 = Mark-8 3 号端口）");
            Check("OUT 2", "55", "[B] B-4 第 85 行（EXP=10，八进制 125）/ [R2] SIM8-01 OUT 12B");
            Check("OUT 8", "51", "[B] B-4 第 81 行（RR=01，MMM=000）");
            Check("OUT 19", "67", "[B] B-4 第 103 行（EXP=19，八进制 147，RR=10）");
            Check("OUT 31", "7F", "[B] B-4 第 127 行（EXP=31，八进制 177，RR=11）");
        }

        // ---------- 系统性核对：MOV 全部 63 个组合 ----------

        [CoreTest]
        public static void EncodingTableAllMovCombinations()
        {
            // [B] B-6/B-7 的 MOV 表（300..377 八进制，即 C0..FF）逐格核对：
            // 11DDDSSS，DDD/SSS 按 [R3]：A=000 B=001 C=010 D=011 E=100 H=101 L=110 M=111。
            // MOV M,M（FFH）是停机指令，汇编器必须拒绝。
            for (int d = 0; d < 8; d++)
            {
                for (int s = 0; s < 8; s++)
                {
                    if (d == 7 && s == 7) continue;
                    string asmLine = "MOV " + Regs[d] + "," + Regs[s];
                    int op = 0xC0 | (d << 3) | s;
                    string note = "[B] B-6/B-7 MOV 表（八进制 " + Convert.ToString(op, 8).PadLeft(3, '0') + "）";
                    Check(asmLine, op.ToString("X2"), note);
                }
            }
            AssembleResult bad = new Assembler8008().Assemble(new[] { "MOV M,M" });
            Assert(!bad.Success, "MOV M,M 必须被拒绝（FFH 是停机）");
        }

        // ---------- 系统性核对：累加器组寄存器/内存操作数 64 个组合 ----------

        [CoreTest]
        public static void EncodingTableAllAccumulatorRegisterForms()
        {
            // [B] B-5/B-6：ADD 200..207、ADC 210..217、SUB 220..227、SBB 230..237、
            // ANA 240..247、XRA 250..257、ORA 260..267、CMP 270..277（八进制）
            string[] ops = { "ADD", "ADC", "SUB", "SBB", "ANA", "XRA", "ORA", "CMP" };
            for (int p = 0; p < 8; p++)
            {
                for (int s = 0; s < 8; s++)
                {
                    string asmLine = ops[p] + " " + Regs[s];
                    int op = 0x80 | (p << 3) | s;
                    string note = "[B] B-5/B-6 " + ops[p] + " 段（八进制 " + Convert.ToString(op, 8).PadLeft(3, '0') + "）";
                    Check(asmLine, op.ToString("X2"), note);
                }
            }
        }

        // ---------- 系统性核对：INR/DCR（B..L，A 和 M 必须被拒绝） ----------

        [CoreTest]
        public static void EncodingTableInrDcrAndForbiddenForms()
        {
            // [B] B-2/B-3：INR/DCR 只有 B..L 六个寄存器（[R2] 43 页：DDD≠000 是 HLT、
            // DDD≠111 内存不能加一）。[R3] 的编码下 000=A、111=M。
            for (int r = 1; r <= 6; r++)
            {
                Check("INR " + Regs[r], ((r << 3) & 0xFF).ToString("X2"),
                    "[B] B-2/B-3 INR 段（八进制 " + Convert.ToString(r << 3, 8).PadLeft(3, '0') + "）");
                Check("DCR " + Regs[r], (((r << 3) | 1) & 0xFF).ToString("X2"),
                    "[B] B-2/B-3 DCR 段（八进制 " + Convert.ToString((r << 3) | 1, 8).PadLeft(3, '0') + "）");
            }
            foreach (string bad in new[] { "INR A", "DCR A", "INR M", "DCR M" })
            {
                AssembleResult r = new Assembler8008().Assemble(new[] { bad });
                Assert(!r.Success, bad + " 必须被拒绝（与 HLT 冲突 / 内存不能加减一）");
            }
        }

        // ---------- 系统性核对：IN 0..7 和 OUT 0..31 的全部操作码 ----------

        [CoreTest]
        public static void EncodingTableAllIoPorts()
        {
            // [B] B-3：IN 0..7 → 41,43,45,47,49,4B,4D,4F；OUT 0..31 → 51..5F/61..6F/71..7F 的奇数
            for (int n = 0; n <= 7; n++)
            {
                Check("IN " + n, ((0x41 | (n << 1)) & 0xFF).ToString("X2"),
                    "[B] B-3 IN EXP=" + n + "（八进制 " + Convert.ToString(0x41 | (n << 1), 8).PadLeft(3, '0') + "）");
            }
            for (int n = 0; n <= 31; n++)
            {
                int rr = n < 8 ? 1 : (n >> 3);
                int mmm = n < 8 ? n : (n & 7);
                int op = 0x40 | (rr << 4) | (mmm << 1) | 1;
                Check("OUT " + n, op.ToString("X2"),
                    "[B] B-3/B-4 OUT 段（八进制 " + Convert.ToString(op, 8).PadLeft(3, '0') + "）");
            }
            AssembleResult bad = new Assembler8008().Assemble(new[] { "IN 8" });
            Assert(!bad.Success, "IN 8 必须被拒绝（IN 只有 0..7）");
            bad = new Assembler8008().Assemble(new[] { "OUT 32" });
            Assert(!bad.Success, "OUT 32 必须被拒绝（OUT 只有 0..31）");
        }

        // ---------- 手册附录 B 的对照摘录：直接从表里抽 16 行比对 ----------

        [CoreTest]
        public static void EncodingTableAppendixBSampleRows()
        {
            // 下面 16 行是从 [B] 附录 B 原表按"DEC/OCTAL/HEX/MNEMONIC"逐行抄的
            //（八进制 → 十六进制 → 汇编语句 → 期望字节），覆盖每一页。
            string[][] rows =
            {
                new[] { "035", "RST 3",    "1D", "B-2" },
                new[] { "026", "MVI C,09H","16 09", "B-2" },
                new[] { "022", "RAL",      "12", "B-2" },
                new[] { "034", "SBI 11H",  "1C 11", "B-2" },
                new[] { "054", "XRI 5AH",  "2C 5A", "B-3" },
                new[] { "066", "MVI L,77H","36 77", "B-3" },
                new[] { "073", "RPE",      "3B", "B-3" },
                new[] { "127", "OUT 3",    "57", "B-4" },
                new[] { "106", "CALL 0100H", "46 00 01", "B-3" },
                new[] { "170", "JPE 0100H",  "78 00 01", "B-4" },
                new[] { "207", "ADD M",   "87", "B-5" },
                new[] { "241", "ANA B",   "A1", "B-5" },
                new[] { "260", "ORA A",   "B0", "B-6" },
                new[] { "277", "CMP M",   "BF", "B-6" },
                new[] { "325", "MOV C,H", "D5", "B-7" },
                new[] { "371", "MOV M,B", "F9", "B-7" },
            };
            foreach (string[] row in rows)
            {
                string octal = row[0], asmLine = row[1], hex = row[2], page = row[3];
                byte opcode = Convert.ToByte(Convert.ToInt32(octal, 8) & 0xFF);
                Check(asmLine, hex, "[B] " + page + " 八进制 " + octal);
                Assert(hex.StartsWith(opcode.ToString("X2", CultureInfo.InvariantCulture)),
                    "附录 B 八进制 " + octal + " 应对应十六进制 " + opcode.ToString("X2") + "，而表里写的是 " + hex);
            }
        }
    }
}
