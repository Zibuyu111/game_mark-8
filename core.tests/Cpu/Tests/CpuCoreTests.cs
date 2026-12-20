using System;
using Mark8Comic.Core.Intel8008;

namespace Mark8Comic.Core.Tests
{
    // CPU 数据传送、算术逻辑、循环移位的用例。每条都同时断言结果和状态数。
    // 状态数出处：《Intel 8008 Manual》Rev.2（1972 年 11 月）第 48 页微程序表；
    // 标志行为出处：1973 年 11 月《MCS-8 Assembly Language Programming Manual》
    // 第 2.5 节（条件位）和 3.2.1 节（减法的进位 = 借位）。
    internal static class CpuCoreTests
    {
        private static Machine8008 NewMachine(out Cpu8008 cpu)
        {
            Machine8008 m = new Machine8008();
            cpu = new Cpu8008(m);
            return m;
        }

        // 往内存里放一段小程序并执行
        private static void Assert( bool cond, string what)
        {
            if (!cond) throw new Exception(what);
        }

        private static void AssertEq(long actual, long expected, string what)
        {
            if (actual != expected) throw new Exception(what + "：期望 " + expected + "，实际 " + actual);
        }

        // ---------- MOV（11DDDSSS） ----------

        [CoreTest]
        public static void MovRegisterToRegister()
        {
            Machine8008 m = NewMachine(out Cpu8008 cpu);
            cpu.SetReg(Reg8008.B, 0x5A);
            // MOV A,B = 11 000 001 = C1H；LrM 类（目标不是 M）8 个状态
            m.Memory[0] = 0xC1;
            int states = cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.A), 0x5A, "MOV A,B 的结果");
            AssertEq(states, 5, "MOV A,B 的状态数（Lr1r2 是 5 个状态，F-309）");
        }

        [CoreTest]
        public static void MovReverseDirection()
        {
            Machine8008 m = NewMachine(out Cpu8008 cpu);
            cpu.SetReg(Reg8008.A, 0x33);
            // MOV B,A = 11 001 000 = C8H
            m.Memory[0] = 0xC8;
            int states = cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.B), 0x33, "MOV B,A 的结果");
            AssertEq(states, 5, "MOV B,A 的状态数（Lr1r2 是 5 个状态，F-309）");
            AssertEq(cpu.GetReg(Reg8008.A), 0x33, "源寄存器不变");
        }

        [CoreTest]
        public static void MovSelfIsNoOp()
        {
            Machine8008 m = NewMachine(out Cpu8008 cpu);
            cpu.SetReg(Reg8008.D, 0x77);
            // MOV D,D = 11 011 011 = DBH，空操作（手册 3.4 节），5 个状态
            m.Memory[0] = 0xDB;
            int states = cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.D), 0x77, "MOV D,D 不改变内容");
            AssertEq(states, 5, "MOV D,D 的状态数");
        }

        [CoreTest]
        public static void MovFromMemoryUsesHL()
        {
            Machine8008 m = NewMachine(out Cpu8008 cpu);
            m.Memory[0x0100] = 0x99;
            cpu.HL = 0x0100;
            // LrM：MOV A,M = 11 000 111 = C7H，8 个状态（facts F-310）
            m.Memory[0] = 0xC7;
            int states = cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.A), 0x99, "MOV A,M 的结果");
            AssertEq(states, 8, "MOV A,M 的状态数");
        }

        [CoreTest]
        public static void MovToMemoryUsesHL()
        {
            Machine8008 m = NewMachine(out Cpu8008 cpu);
            cpu.SetReg(Reg8008.E, 0x42);
            cpu.HL = 0x0200;
            // LMr：MOV M,E = 11 111 100 = FCH，7 个状态（facts F-311）
            m.Memory[0] = 0xFC;
            int states = cpu.Step();
            AssertEq(m.Memory[0x0200], 0x42, "MOV M,E 的结果");
            AssertEq(states, 7, "MOV M,E 的状态数");
        }

        [CoreTest]
        public static void MovFFIsHalt()
        {
            Machine8008 m = NewMachine(out Cpu8008 cpu);
            m.Memory[0] = 0xFF; // 11 111 111 = LrM 的 HALT 编码
            int states = cpu.Step();
            Assert(cpu.IsHalted, "MOV 编码 11111111 应停机");
            AssertEq(states, 4, "停机的状态数");
        }

        // ---------- MVI（00DDD110） ----------

        [CoreTest]
        public static void MviAccumulatorAndMemory()
        {
            Machine8008 m = NewMachine(out Cpu8008 cpu);
            // MVI A,7BH = 06 7B（A 的编码是 000），8 个状态
            m.Memory[0] = 0x06; m.Memory[1] = 0x7B;
            // MVI M,5CH = 3E 5C（M 的编码是 111，即 LMI），9 个状态
            m.Memory[2] = 0x3E; m.Memory[3] = 0x5C;
            cpu.HL = 0x0300;
            int s1 = cpu.Step();
            int s2 = cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.A), 0x7B, "MVI A 的结果");
            AssertEq(s1, 8, "MVI A 的状态数");
            AssertEq(m.Memory[0x0300], 0x5C, "MVI M 的结果");
            AssertEq(s2, 9, "MVI M（LMI）的状态数");
        }

        [CoreTest]
        public static void MviDoesNotTouchFlags()
        {
            Machine8008 m = NewMachine(out Cpu8008 cpu);
            m.Memory[0] = 0x06; m.Memory[1] = 0x00; // MVI A,0
            cpu.Step();
            Assert(!cpu.ZF && !cpu.SF && !cpu.PF && !cpu.CF, "MVI 不影响标志");
        }

        // ---------- INR / DCR（00DDD000 / 00DDD001） ----------

        [CoreTest]
        public static void InrSetsZeroAndParityFlags()
        {
            Machine8008 m = NewMachine(out Cpu8008 cpu);
            cpu.SetReg(Reg8008.L, 0xFF);
            // INR L = 00 110 000 = 30H，5 个状态；影响 Z、S、P，不影响 C（F-314）
            m.Memory[0] = 0x30;
            cpu.SetReg(Reg8008.A, 1); // 随便放个值，保证后面进位标志测的是 INR 不动它
            int states = cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.L), 0x00, "INR L 从 FF 绕回 0");
            AssertEq(states, 5, "INR 的状态数");
            Assert(cpu.ZF, "绕回 0 应置零标志");
            Assert(cpu.PF, "0 有偶数个 1，奇偶标志置 1");
            Assert(!cpu.SF, "0 的符号位是 0");
            Assert(!cpu.CF, "INR 不影响进位");
        }

        [CoreTest]
        public static void DcrSetsSignFlag()
        {
            Machine8008 m = NewMachine(out Cpu8008 cpu);
            cpu.SetReg(Reg8008.C, 0x00);
            // DCR C = 00 010 001 = 11H，5 个状态
            m.Memory[0] = 0x11;
            int states = cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.C), 0xFF, "DCR C 从 0 到 FF");
            AssertEq(states, 5, "DCR 的状态数");
            Assert(cpu.SF, "FF 的最高位是 1，符号标志置 1");
            Assert(cpu.PF, "FF 有 8 个 1，偶数");
            Assert(!cpu.ZF, "结果非零");
        }

        // ---------- 累加器组：寄存器操作数（10PPPSSS，5 个状态） ----------

        [CoreTest]
        public static void AddRegister()
        {
            Machine8008 m = NewMachine(out Cpu8008 cpu);
            cpu.SetReg(Reg8008.A, 0x60);
            cpu.SetReg(Reg8008.E, 0x30);
            // ADD E = 10 000 100 = 84H（E 的编码是 100），5 个状态
            m.Memory[0] = 0x84;
            int states = cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.A), 0x90, "ADD E 的结果");
            AssertEq(states, 5, "ADD 的状态数");
            Assert(!cpu.CF && !cpu.ZF && cpu.SF && cpu.PF, "90H：无进位、非零、符号 1（最高位是 1）、两个 1（偶）");
        }

        [CoreTest]
        public static void AddCarryOut()
        {
            Machine8008 m = NewMachine(out Cpu8008 cpu);
            cpu.SetReg(Reg8008.A, 0xC0);
            cpu.SetReg(Reg8008.B, 0x80);
            m.Memory[0] = 0x81; // ADD B
            cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.A), 0x40, "C0H+80H=140H，留下 40H");
            Assert(cpu.CF, "结果超过 255，进位置 1");
        }

        [CoreTest]
        public static void AddWithCarry()
        {
            Machine8008 m = NewMachine(out Cpu8008 cpu);
            cpu.SetReg(Reg8008.A, 0x40);
            cpu.SetReg(Reg8008.B, 0x80);
            m.Memory[0] = 0x91; // SUB B：40-80 借位，进位=1，A=C0H
            cpu.Step();
            Assert(cpu.CF, "SUB 借位置进位");
            m.Memory[1] = 0x89; // ADC B（10 001 001）：C0+80+1 = 141H
            int s2 = cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.A), 0x41, "ADC B 的结果");
            AssertEq(s2, 5, "ADC 的状态数");
            Assert(cpu.CF, "ADC 也有进位");
        }

        [CoreTest]
        public static void SubBorrowSemantics()
        {
            Machine8008 m = NewMachine(out Cpu8008 cpu);
            // 1973 年 11 月手册 3.2.1 节：减法结果为正（够减）进位清 0，
            // 结果为负（不够减）进位置 1。
            cpu.SetReg(Reg8008.A, 197);
            cpu.SetReg(Reg8008.B, 98);
            m.Memory[0] = 0x91; // SUB B（B 的编码 001）
            cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.A), 99, "197-98=99");
            Assert(!cpu.CF, "够减，进位清 0");
            Assert(!cpu.ZF && !cpu.SF, "99 非零且为正");

            cpu.SetReg(Reg8008.A, 12);
            cpu.SetReg(Reg8008.B, 15);
            m.Memory[1] = 0x91;
            cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.A), 0xFD, "12-15=-3=FDH");
            Assert(cpu.CF, "不够减，进位置 1");
            Assert(cpu.SF, "结果的最高位是 1");
        }

        [CoreTest]
        public static void SubWithBorrow()
        {
            Machine8008 m = NewMachine(out Cpu8008 cpu);
            cpu.SetReg(Reg8008.A, 0x30);
            cpu.SetReg(Reg8008.B, 0x10);
            cpu.SetReg(Reg8008.C, 0x08);
            m.Memory[0] = 0x91; // SUB B → A=20，无借位，进位=0
            cpu.Step();
            m.Memory[1] = 0x9A; // SBB C（10 011 010）：20H-8-0=18H
            int states = cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.A), 0x18, "SBB C 的结果");
            AssertEq(states, 5, "SBB 的状态数");
        }

        [CoreTest]
        public static void AnaClearsCarry()
        {
            Machine8008 m = NewMachine(out Cpu8008 cpu);
            cpu.SetReg(Reg8008.A, 0xF0);
            cpu.SetReg(Reg8008.H, 0x0F);
            cpu.SetReg(Reg8008.B, 0xF0);
            m.Memory[0] = 0x81; // ADD B → 1E0H，进位=1
            cpu.Step();
            Assert(cpu.CF, "前置：进位 1");
            m.Memory[1] = 0xA5; // ANA H（10 100 101）→ F0&0F=00
            int states = cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.A), 0x00, "ANA H 的结果");
            AssertEq(states, 5, "ANA 的状态数");
            Assert(cpu.ZF, "结果为 0，零标志");
            Assert(!cpu.CF, "逻辑运算把进位清 0（F-319）");
        }

        [CoreTest]
        public static void XraSelfClearsAccumulator()
        {
            Machine8008 m = NewMachine(out Cpu8008 cpu);
            cpu.SetReg(Reg8008.A, 0x5A);
            m.Memory[0] = 0xA8; // XRA A（SSS=000）→ 0
            cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.A), 0x00, "XRA A 清累加器");
            Assert(cpu.ZF && !cpu.SF && cpu.PF && !cpu.CF, "0 的 Z、P 置位");
        }

        [CoreTest]
        public static void OraAndCmp()
        {
            Machine8008 m = NewMachine(out Cpu8008 cpu);
            cpu.SetReg(Reg8008.A, 0x30);
            cpu.SetReg(Reg8008.D, 0x0C);
            m.Memory[0] = 0xB3; // ORA D（ORA=10 110 011，D 的编码是 011）→ 3C
            cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.A), 0x3C, "ORA D 的结果");
            Assert(!cpu.CF, "ORA 清进位");

            cpu.SetReg(Reg8008.A, 0x30);
            m.Memory[1] = 0xBB; // CMP D（10 111 011）：30-0C=24，够减，进位清 0
            cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.A), 0x30, "CMP 不改累加器");
            Assert(!cpu.CF && !cpu.ZF, "30>0C：进位、零都清 0");

            cpu.SetReg(Reg8008.A, 0x0C);
            m.Memory[2] = 0xBB; // CMP D：0C-0C=0
            cpu.Step();
            Assert(cpu.ZF, "相等时零标志置 1");
            Assert(!cpu.CF, "相等时进位清 0");

            cpu.SetReg(Reg8008.A, 0x08);
            m.Memory[3] = 0xBB; // CMP D：08-0C 借位
            cpu.Step();
            Assert(cpu.CF, "A<操作数，进位置 1");
            AssertEq(cpu.GetReg(Reg8008.A), 0x08, "CMP 不改累加器");
        }

        // ---------- 累加器组：内存操作数（10PPP111，8 个状态） ----------

        [CoreTest]
        public static void AddFromMemory()
        {
            Machine8008 m = NewMachine(out Cpu8008 cpu);
            cpu.HL = 0x00F0;
            m.Memory[0x00F0] = 0x05;
            cpu.SetReg(Reg8008.A, 0x10);
            m.Memory[0] = 0x87; // ADD M = 10 000 111，8 个状态（F-317）
            int states = cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.A), 0x15, "ADD M 的结果");
            AssertEq(states, 8, "ADD M 的状态数");
        }

        [CoreTest]
        public static void CmpMemory()
        {
            Machine8008 m = NewMachine(out Cpu8008 cpu);
            cpu.HL = 0x1234;
            m.Memory[0x1234] = 0x10;
            cpu.SetReg(Reg8008.A, 0x10);
            m.Memory[0] = 0xBF; // CMP M
            int states = cpu.Step();
            Assert(cpu.ZF, "CMP M 相等");
            AssertEq(states, 8, "CMP M 的状态数");
        }

        // ---------- 立即数累加器运算（00PPP100，8 个状态） ----------

        [CoreTest]
        public static void ImmediateAluGroup()
        {
            Machine8008 m = NewMachine(out Cpu8008 cpu);
            // ADI 30H = 04 30
            m.Memory[0] = 0x04; m.Memory[1] = 0x30;
            int s = cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.A), 0x30, "ADI 30H");
            AssertEq(s, 8, "ADI 的状态数（F-318）");

            // CPI 31H = 3C 31：30-31 借位
            m.Memory[2] = 0x3C; m.Memory[3] = 0x31;
            cpu.Step();
            Assert(cpu.CF, "CPI 借位");
            AssertEq(cpu.GetReg(Reg8008.A), 0x30, "CPI 不改累加器");

            // ANI 0FH = 24 0F
            m.Memory[4] = 0x24; m.Memory[5] = 0x0F;
            cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.A), 0x00, "ANI 0FH");
            Assert(cpu.ZF && !cpu.CF, "ANI 结果 0，进位清 0");

            // SUI 01H = 14 01（A=0，借位）
            m.Memory[6] = 0x14; m.Memory[7] = 0x01;
            cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.A), 0xFF, "SUI 01H 从 0 到 FF");
            Assert(cpu.CF && cpu.SF, "借位且符号");

            // ORI 01H = 34 01
            m.Memory[8] = 0x34; m.Memory[9] = 0x01;
            cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.A), 0xFF, "ORI 01H");

            // XRI 0FFH = 2C FF
            m.Memory[10] = 0x2C; m.Memory[11] = 0xFF;
            cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.A), 0x00, "XRI 0FFH 取反");
        }

        // ---------- 循环移位（只影响进位，5 个状态） ----------

        [CoreTest]
        public static void RotateLeftCircular()
        {
            Machine8008 m = NewMachine(out Cpu8008 cpu);
            cpu.SetReg(Reg8008.A, 0xA5);
            m.Memory[0] = 0x02; // RLC = 00000010
            int states = cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.A), 0x4B, "A5H 循环左移一位");
            Assert(cpu.CF, "A7=1 转进进位");
            AssertEq(states, 5, "RLC 的状态数（F-320）");
        }

        [CoreTest]
        public static void RotateRightCircular()
        {
            Machine8008 m = NewMachine(out Cpu8008 cpu);
            cpu.SetReg(Reg8008.A, 0xA5);
            m.Memory[0] = 0x0A; // RRC = 00001010
            cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.A), 0xD2, "A5H 循环右移一位");
            Assert(cpu.CF, "A0=1 转进进位");
        }

        [CoreTest]
        public static void RotateThroughCarry()
        {
            Machine8008 m = NewMachine(out Cpu8008 cpu);
            cpu.SetReg(Reg8008.A, 0x80);
            m.Memory[0] = 0x12; // RAL：A7 转出进位，进位转进 A0
            cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.A), 0x00, "RAL：80H 左移，A7 出去，A0（原进位 0）进来");
            Assert(cpu.CF, "A7=1 转出进位");

            m.Memory[1] = 0x1A; // RAR：进位转进 A7，A0 转出进位
            cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.A), 0x80, "RAR：进位 1 转进最高位");
            Assert(!cpu.CF, "A0=0 转出进位");

            cpu.SetReg(Reg8008.A, 0x03);
            m.Memory[2] = 0x0A; // RRC：A0=1 转出
            cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.A), 0x81, "RRC：03H 右移，A0 转进 A7（循环右移）");
            Assert(cpu.CF, "A0=1 转出进位");
        }

        // ---------- 内存和寄存器视图 ----------

        [CoreTest]
        public static void RegViewsAndHL()
        {
            Machine8008 m = NewMachine(out Cpu8008 cpu);
            cpu.SetReg(Reg8008.H, 0x12);
            cpu.SetReg(Reg8008.L, 0x34);
            AssertEq(cpu.HL, 0x1234, "HL 视图");
            cpu.HL = 0x2B00;
            AssertEq(cpu.GetReg(Reg8008.H), 0x2B, "HL 写 H");
            AssertEq(cpu.GetReg(Reg8008.L), 0x00, "HL 写 L");
            cpu.SetReg(Reg8008.M, 0x66); // 写 Memory[HL]
            AssertEq(m.Memory[0x2B00], 0x66, "SetReg(M) 写内存");
            AssertEq(cpu.GetReg(Reg8008.M), 0x66, "GetReg(M) 读内存");
        }

        [CoreTest]
        public static void StepRunsOneInstructionAtATime()
        {
            Machine8008 m = NewMachine(out Cpu8008 cpu);
            m.Memory[0] = 0x06; m.Memory[1] = 0x11; // MVI A,11H（8 个状态）
            m.Memory[2] = 0x00;                      // HLT（4 个状态）
            int s1 = cpu.Step();
            int s2 = cpu.Step();
            int s3 = cpu.Step();
            AssertEq(s1, 8, "MVI 8 个状态");
            AssertEq(s2, 4, "HLT 4 个状态");
            AssertEq(s3, 0, "停机后 Step 返回 0");
            AssertEq(m.States, 12, "机器累计状态数");
        }
    }
}
