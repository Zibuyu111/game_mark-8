using System;
using Mark8Comic.Core.Intel8008;

namespace Mark8Comic.Core.Tests
{
    // 跳转、调用、返回、RST、输入输出的用例。
    // 地址编码（第 2 字节是低 8 位、第 3 字节是高 6 位）和端口编码（INP/OUT 的
    // MMM 三位）出自《Intel 8008 Manual》Rev.2 第 45、46 页；
    // 状态数出自第 48 页微程序表：JMP=11、条件跳转 9/11、CAL=11、条件调用 9/11、
    // RET=5、条件返回 3/5、RST=5、INP=8、OUT=6、HLT=4。
    internal static class CpuControlIoTests
    {
        private static void Assert(bool cond, string what)
        {
            if (!cond) throw new Exception(what);
        }

        private static void AssertEq(long actual, long expected, string what)
        {
            if (actual != expected) throw new Exception(what + "：期望 " + expected + "，实际 " + actual);
        }

        private static Machine8008 Load(byte[] program, out Cpu8008 cpu)
        {
            Machine8008 m = new Machine8008();
            Array.Copy(program, m.Memory, program.Length);
            cpu = new Cpu8008(m);
            return m;
        }

        // ---------- 无条件 JMP（01XXX100，11 个状态） ----------

        [CoreTest]
        public static void JumpUnconditional()
        {
            byte[] program =
            {
                0x44, 0x08, 0x00, // JMP 0008H（第 2 字节低 8 位、第 3 字节高 6 位）
                0x06, 0x11,       // （被跳过）MVI A,11H
                0x00,             // HLT
                0x00, 0x00,       // 填充
                0x06, 0x22,       // 0008: MVI A,22H（MVI A 的编码是 06H）
                0x00,             // HLT
            };
            Cpu8008 cpu; Machine8008 m = Load(program, out cpu);
            cpu.Step(); // JMP
            AssertEq(cpu.Pc, 0x0008, "JMP 落到目标地址");
            cpu.Run(1000);
            AssertEq(cpu.GetReg(Reg8008.A), 0x22, "JMP 跳过了第一条 MVI");
            Assert(cpu.IsHalted, "执行到停机");
            AssertEq(m.States, 11 + 8 + 4, "JMP+MVI+HLT = 23 个状态");
        }

        // ---------- 条件跳转：9 个状态（不跳）/11 个状态（跳） ----------

        [CoreTest]
        public static void JumpIfZeroBothWays()
        {
            byte[] taken =
            {
                0xA8,             // XRA A：A=0，Z=1
                0x68, 0x06, 0x00, // JZ 0006H
                0x00, 0x00,       // （不落的填充）
                0x06, 0x55,       // 0006: MVI A,55H
                0x00,             // HLT
            };
            Cpu8008 cpu; Machine8008 m = Load(taken, out cpu);
            cpu.Step(); // XRA A
            int states = cpu.Step(); // JZ
            AssertEq(cpu.Pc, 0x0006, "Z=1 时 JZ 跳");
            AssertEq(states, 11, "条件跳转成立 11 个状态");
            cpu.Run(1000);
            AssertEq(cpu.GetReg(Reg8008.A), 0x55, "跳过去后执行 MVI A,55H");

            byte[] notTaken =
            {
                0x06, 0x55,       // MVI A,55H
                0xA0,             // ANA A：55H 非零，Z=0
                0x68, 0x09, 0x00, // JZ 0009H（不成立）
                0x06, 0x77,       // 0006: MVI A,77H
                0x00,             // 0008: HLT
                0x00, 0x00,       // 0009: JZ 的目标（不落）
                0x00,             // HLT
            };
            Cpu8008 cpu2; Machine8008 m2 = Load(notTaken, out cpu2);
            cpu2.Step(); cpu2.Step();
            int states2 = cpu2.Step(); // JZ
            AssertEq(cpu2.Pc, 0x0006, "Z=0 时 JZ 顺序执行（PC 已走过 3 字节）");
            AssertEq(states2, 9, "条件跳转不成立 9 个状态");
            cpu2.Run(1000);
            AssertEq(cpu2.GetReg(Reg8008.A), 0x77, "不跳，顺序走完");
            AssertEq(m2.States, 8 + 5 + 9 + 8 + 4, "全程 34 个状态");
        }

        [CoreTest]
        public static void JumpOnCarryBothWays()
        {
            // JC = 60H（条件真跳），JNC = 40H（条件假跳）
            byte[] p2 =
            {
                0x06, 0x01,       // 0000 MVI A,01H
                0x14, 0x02,       // 0002 SUI 02H：借位 → C=1
                0x60, 0x08, 0x00, // 0004 JC 0008H：C=1 → 跳（11）
                0x00, 0x00, 0x00,
                0x06, 0x66,       // 0008 MVI A,66H
                0x00,             // HLT
            };
            Cpu8008 cpu; Machine8008 m = Load(p2, out cpu);
            cpu.Step(); cpu.Step(); cpu.Step(); // MVI, SUI, JC
            AssertEq(cpu.Pc, 0x0008, "C=1 时 JC 跳");
            AssertEq(m.States, 8 + 8 + 11, "前三条 27 个状态");
        }

        [CoreTest]
        public static void JumpOnSignAndParity()
        {
            // JM = 70H（S=1 跳），JPE = 78H（P=1 跳），JP = 50H（S=0 跳）
            byte[] program =
            {
                0x06, 0xFF,       // 0000 MVI A,FFH
                0xA0,             // 0002 ANA A：S=1，P=1（8 个 1），Z=0
                0x70, 0x06, 0x00, // 0003 JM 0006H → 跳（11）
                0x06, 0x07,       // 0006 MVI A,07H（三个 1 → P=0）
                0xA0,             // 0008 ANA A：S=0，P=0
                0x50, 0x0C, 0x00, // 0009 JP 000CH → S=0，跳（11）
                0x06, 0xFF,       // 000C MVI A,FFH
                0xA0,             // 000E ANA A：P=1
                0x78, 0x12, 0x00, // 000F JPE 0012H → 跳（11）
                0x06, 0x07,       // 0012 MVI A,07H
                0xA0,             // 0014 ANA A：P=0
                0x78, 0x18, 0x00, // 0015 JPE 0018H → 不跳（9）
                0x06, 0x42,       // 0018 MVI A,42H
                0x00,             // 001A HLT
            };
            Cpu8008 cpu; Machine8008 m = Load(program, out cpu);
            cpu.Run(100000);
            AssertEq(cpu.GetReg(Reg8008.A), 0x42, "走完 S、P 两组条件跳转");
            Assert(cpu.IsHalted, "停机");
        }

        // ---------- CALL / RET ----------

        [CoreTest]
        public static void CallAndReturn()
        {
            byte[] program =
            {
                0x46, 0x08, 0x00, // 0000 CALL 0008H（11 个状态）
                0x06, 0x99,       // 0003 MVI A,99H（返回后执行）
                0x00,             // 0005 HLT
                0x00,             // 0006 填充
                0x00,             // 0007 填充
                0x06, 0x11,       // 0008 MVI A,11H
                0x07,             // 000A RET（5 个状态）
            };
            Cpu8008 cpu; Machine8008 m = Load(program, out cpu);
            int s1 = cpu.Step(); // CALL
            AssertEq(cpu.Pc, 0x0008, "CALL 进入子程序");
            AssertEq(cpu.StackDepth, 1, "返回地址压栈");
            AssertEq(s1, 11, "CALL 11 个状态");
            int s2 = cpu.Step(); // MVI
            int s3 = cpu.Step(); // RET
            AssertEq(cpu.Pc, 0x0003, "RET 回到 CALL 的下一条");
            AssertEq(cpu.StackDepth, 0, "返回后栈空");
            AssertEq(s3, 5, "RET 5 个状态");
            cpu.Run(1000);
            AssertEq(cpu.GetReg(Reg8008.A), 0x99, "返回后执行 MVI A,99H");
            Assert(cpu.IsHalted, "停机");
        }

        [CoreTest]
        public static void SevenNestedCallsThenReturnAll()
        {
            // 7 层嵌套调用（F-339：子程序最多 7 层），返回后停机
            byte[] program = new byte[64];
            for (int i = 0; i < 7; i++)
            {
                int at = i * 8;
                program[at] = 0x46;                                // CALL 下一层
                program[at + 1] = (byte)((i + 1) * 8);
                program[at + 2] = 0x00;
                program[at + 3] = i == 0 ? (byte)0x00 : (byte)0x07; // 顶层返回点停机，其余 RET
            }
            program[56] = 0x06; program[57] = 0x2A;                // 最内层 MVI A,2AH
            program[58] = 0x07;                                    // RET
            Cpu8008 cpu; Machine8008 m = Load(program, out cpu);
            cpu.Run(100000);
            AssertEq(cpu.GetReg(Reg8008.A), 0x2A, "七层嵌套调用后层层返回");
            AssertEq(cpu.StackDepth, 0, "栈空");
            Assert(cpu.IsHalted, "回到顶层停机");
        }

        [CoreTest]
        public static void EighthCallOverflowsTheStack()
        {
            // 第 8 次调用把最早的返回地址挤掉（8008 的下压栈行为）
            byte[] program = new byte[96];
            for (int i = 0; i < 8; i++)
            {
                int at = i * 4;
                program[at] = 0x46;
                program[at + 1] = (byte)((i + 1) * 4);
                program[at + 2] = 0x00;
                program[at + 3] = 0x07;
            }
            program[32] = 0x06; program[33] = 0x5A; program[34] = 0x07;
            Cpu8008 cpu; Machine8008 m = Load(program, out cpu);
            long used = cpu.Run(60000);
            AssertEq(cpu.GetReg(Reg8008.A), 0x5A, "栈溢出后机器仍在运行，最内层已执行");
            Assert(!cpu.IsHalted, "控制流已乱，仍在循环跑");
            Assert(used >= 60000 - 60, "预算用满");
        }

        // ---------- 条件调用 / 条件返回 ----------

        [CoreTest]
        public static void ConditionalCallNotTakenCostsNineStates()
        {
            byte[] program =
            {
                0x06, 0x01,       // MVI A,01H
                0xA0,             // ANA A：Z=0
                0x6A, 0x0A, 0x00, // CZ 000AH：Z=0，条件不成立 → 9 个状态
                0x06, 0x77,       // MVI A,77H
                0x00,             // HLT
            };
            Cpu8008 cpu; Machine8008 m = Load(program, out cpu);
            cpu.Step(); cpu.Step();
            int s = cpu.Step(); // CZ
            AssertEq(cpu.Pc, 0x0006, "CZ 没调用，PC 走过 3 字节");
            AssertEq(s, 9, "条件调用不成立 9 个状态");
            AssertEq(cpu.StackDepth, 0, "没压栈");
            cpu.Run(1000);
            AssertEq(cpu.GetReg(Reg8008.A), 0x77, "顺序执行");
        }

        [CoreTest]
        public static void ConditionalCallTakenAndConditionalReturn()
        {
            byte[] program =
            {
                0x06, 0x01,       // 0000 MVI A,01H
                0xA0,             // 0002 ANA A：Z=0
                0x4A, 0x0A, 0x00, // 0003 CNZ 000AH：零标志为假 → 调用（11）
                0x06, 0x77,       // 0006 MVI A,77H
                0x00,             // 0008 HLT
                0x00,
                0x06, 0x11,       // 000A MVI A,11H
                0x0B,             // 000C RNZ：Z=0 → 返回（5）
                0x00,
            };
            Cpu8008 cpu; Machine8008 m = Load(program, out cpu);
            cpu.Step(); cpu.Step();
            int sCall = cpu.Step(); // CNZ
            AssertEq(sCall, 11, "条件调用成立 11 个状态");
            AssertEq(cpu.StackDepth, 1, "压栈");
            cpu.Step(); // MVI A,11H
            int sRet = cpu.Step(); // RNZ
            AssertEq(sRet, 5, "条件返回成立 5 个状态");
            AssertEq(cpu.Pc, 0x0006, "回到主程序");

            byte[] program2 =
            {
                0x06, 0x00,       // MVI A,0
                0xA0,             // ANA A：Z=1
                0x0B,             // RNZ：零标志为假才返回，Z=1 → 不返回（3）
                0x06, 0x22,       // MVI A,22H
                0x00,             // HLT
            };
            Cpu8008 cpu2; Machine8008 m2 = Load(program2, out cpu2);
            cpu2.Step(); cpu2.Step();
            int s = cpu2.Step();
            AssertEq(s, 3, "条件返回不成立 3 个状态");
            AssertEq(cpu2.Pc, 0x0004, "PC 只走过 1 字节");
            cpu2.Run(1000);
            AssertEq(cpu2.GetReg(Reg8008.A), 0x22, "不返回，顺序走完");

            byte[] program3 =
            {
                0x06, 0x11,       // MVI A,11H
                0xA0,             // ANA A：Z=0
                0x0B,             // RNZ：零标志为假 → 返回（5）；栈是空的，回到地址 0
                0x06, 0x33,       // 回到 0 之后不会再执行到这里
                0x00,
            };
            Cpu8008 cpu3; Machine8008 m3 = Load(program3, out cpu3);
            cpu3.Step(); cpu3.Step();
            int s3 = cpu3.Step();
            AssertEq(s3, 5, "条件返回成立 5 个状态");
            AssertEq(cpu3.Pc, 0x0000, "空栈时返回地址是 0（8008 栈读出的是复位值）");
        }

        // ---------- RST ----------

        [CoreTest]
        public static void RestartJumpsToPageZeroSlot()
        {
            byte[] program = new byte[48];
            program[0] = 0x2D;                    // RST 5（00AAA101，AAA=101）→ 地址 5*8=40
            program[40] = 0x06; program[41] = 0x55;
            program[42] = 0x00;                   // HLT
            Cpu8008 cpu; Machine8008 m = Load(program, out cpu);
            int s = cpu.Step();
            AssertEq(cpu.Pc, 40, "RST 5 跳到第 0 页的 8*5=40 入口（八进制 050）");
            AssertEq(cpu.StackDepth, 1, "RST 压栈");
            AssertEq(s, 5, "RST 5 个状态（F-325）");
            cpu.Run(1000);
            AssertEq(cpu.GetReg(Reg8008.A), 0x55, "执行入口处的程序");
        }

        // ---------- IN / OUT ----------

        [CoreTest]
        public static void InputReadsPortIntoAccumulator()
        {
            byte[] p = { 0x43, 0x00 }; // INP 1（0100MMM1，MMM=001）
            Cpu8008 cpu; Machine8008 m = Load(p, out cpu);
            m.InputPortSource = delegate(int port) { return (byte)(0x50 + port); };
            int states = cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.A), 0x51, "IN 1 读到 0x50+1");
            AssertEq(states, 8, "IN 的状态数（F-326）");
            Assert(!cpu.ZF && !cpu.CF, "IN 不影响标志");
        }

        [CoreTest]
        public static void OutputFiresPortWrittenWithMmmPort()
        {
            byte[] program = { 0x06, 0x7E, 0x57, 0x00 }; // MVI A,7EH; OUT 3（57H = 01 010 111）
            Cpu8008 cpu; Machine8008 m = Load(program, out cpu);
            int gotPort = -1;
            byte gotVal = 0;
            long gotStates = -1;
            m.PortWritten += delegate(int port, byte value, long states)
            {
                gotPort = port;
                gotVal = value;
                gotStates = states;
            };
            int s1 = cpu.Step(); // MVI A：8 个状态
            int s2 = cpu.Step(); // OUT：6 个状态
            AssertEq(gotPort, 3, "OUT 的端口是 MMM 三位（57H → 3 号端口）");
            AssertEq(gotVal, 0x7E, "OUT 送出累加器");
            AssertEq(s2, 6, "OUT 的状态数（F-327）");
            AssertEq(gotStates, 8, "事件的状态数是 OUT 开始前的累计值");
            Assert(!cpu.ZF && !cpu.CF, "OUT 不影响标志");
        }

        [CoreTest]
        public static void OutputPortIsThreeBitFieldRegardlessOfRr()
        {
            byte[] program = { 0x06, 0x00, 0x67, 0x00 }; // 67H = 01 10 011 1（RR=10，MMM=011）
            Cpu8008 cpu; Machine8008 m = Load(program, out cpu);
            int gotPort = -1;
            m.PortWritten += delegate(int port, byte value, long states) { gotPort = port; };
            cpu.Step();
            cpu.Step();
            AssertEq(gotPort, 3, "RR=10 的 OUT 也按 MMM=011 报端口 3（Mark-8 只接这三根线）");
        }

        [CoreTest]
        public static void InputPortIsThreeBitField()
        {
            byte[] p = { 0x4F, 0x00 }; // 4FH = 0100 111 1 → MMM=111 → 端口 7
            Cpu8008 cpu; Machine8008 m = Load(p, out cpu);
            m.InputPortSource = delegate(int port) { return (byte)(0xA0 + port); };
            cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.A), 0xA7, "INP 7 读到 0xA0+7");
        }

        // ---------- HLT / Run / Reset ----------

        [CoreTest]
        public static void HltVariants()
        {
            byte[] p = { 0x01, 0x00 }; // 00000001 也是 HLT（0000000X）
            Cpu8008 cpu; Machine8008 m = Load(p, out cpu);
            int s = cpu.Step();
            Assert(cpu.IsHalted, "01H 停机");
            AssertEq(s, 4, "停机 4 个状态（F-328）");
            cpu.Reset();
            Assert(!cpu.IsHalted, "Reset 解除停机");
            AssertEq(cpu.Pc, 0, "Reset 后 PC=0（F-341）");
            AssertEq(cpu.StackDepth, 0, "Reset 后栈空");
            AssertEq(m.States, 4, "Machine.Reset 没调，机器状态数还在");
        }

        [CoreTest]
        public static void RunBudgetStopsTheMachine()
        {
            byte[] p = { 0x44, 0x00, 0x00 }; // 死循环 JMP 0
            Cpu8008 cpu; Machine8008 m = Load(p, out cpu);
            long used = cpu.Run(500);
            Assert(!cpu.IsHalted, "预算用完时没停机");
            Assert(used >= 500 && used < 600, "消耗的状态数在预算附近，实际 " + used);
            AssertEq(m.States, used, "机器累计状态数一致");
        }

        [CoreTest]
        public static void MachineResetClearsMemoryAndStates()
        {
            Machine8008 m = new Machine8008();
            Cpu8008 cpu = new Cpu8008(m);
            byte[] p = { 0x06, 0x11, 0x00 };
            Array.Copy(p, m.Memory, p.Length);
            cpu.Run(100);
            Assert(m.States > 0, "跑过之后状态数大于 0");
            m.Reset();
            AssertEq(m.States, 0, "Machine.Reset 清状态数");
            AssertEq(m.Memory[0], 0, "Machine.Reset 清内存");
            AssertEq(cpu.GetReg(Reg8008.A), 0x11, "CPU 的寄存器不受 Machine.Reset 影响（CPU 有自己的 Reset）");
        }

        [CoreTest]
        public static void DefaultInputReturnsZero()
        {
            byte[] p = { 0x41, 0x00 }; // INP 0
            Cpu8008 cpu; Load(p, out cpu);
            cpu.Step();
            AssertEq(cpu.GetReg(Reg8008.A), 0, "没接输入源时读到 0");
        }

        [CoreTest]
        public static void CpuResetClearsEverything()
        {
            byte[] p = { 0x46, 0x10, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00,
                         0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00 }; // CALL 0010H
            Cpu8008 cpu; Machine8008 m = Load(p, out cpu);
            cpu.Step();
            AssertEq(cpu.StackDepth, 1, "压栈");
            cpu.Reset();
            AssertEq(cpu.Pc, 0, "PC 清零");
            AssertEq(cpu.StackDepth, 0, "栈清零");
            Assert(!cpu.ZF && !cpu.SF && !cpu.PF && !cpu.CF, "标志清零");
        }
    }
}
