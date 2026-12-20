using System;
using System.Collections.Generic;
using Mark8Comic.Core.Assembler;
using Mark8Comic.Core.Intel8008;

namespace Mark8Comic.Core.Runtime8008
{
    public sealed class RunTarget
    {
        public double ClockHz = 500000;   // 时钟频率（Mark-8 的两相 500 kHz 时钟）
        public int ClocksPerState = 2;    // 8008 每个状态占 2 个时钟周期
        public int MemoryBytes = 4096;
        public int TtyBaud = 110;         // Teletype Model 33 的 110 波特
        public int TtyOutPort = 3;        // OUT 指令里的三位端口号（Mark-8 的电传在 3 号端口）
        public int TtyOutBit = 0;         // 看这个端口的第几位
        public int TtyIdleLevel = 1;      // 空闲（停止位）时这一位是几
        public double MaxSeconds = 30;    // 最多模拟多久
    }

    public sealed class RunResult
    {
        public bool Assembled;            // 汇编是否成功
        public string[] AsmErrors;        // 汇编错误，带行号
        public bool Ran;                  // 是否跑起来了
        public bool Halted;               // 是否执行到停机
        public string Output;             // 电传解出的字符
        public int FramingErrors;
        public double MeasuredBaud;
        public double SimulatedSeconds;
        public long Instructions;
    }

    public static class ProgramRunner
    {
        // sourceLines：given 加各槽位选中的行拼起来的完整源码（槽位在前，given 在后，
        // 顺序由调用方决定），从地址 0 开始汇编（源码里可以用 ORG 把数据放到别处）。
        public static RunResult Run(IEnumerable<string> sourceLines, RunTarget target)
        {
            RunResult result = new RunResult();
            if (target == null) target = new RunTarget();

            Assembler8008 assembler = new Assembler8008();
            AssembleResult asm = assembler.Assemble(sourceLines);
            result.Assembled = asm.Success;
            result.AsmErrors = asm.Errors;
            if (!asm.Success)
            {
                result.Output = "";
                return result;
            }

            double statesPerSecond = target.ClockHz / Math.Max(1, target.ClocksPerState);

            Machine8008 machine = new Machine8008(target.MemoryBytes);
            TeletypeReceiver tty = new TeletypeReceiver(target.TtyBaud, statesPerSecond, target.TtyIdleLevel == 1);
            machine.PortWritten += delegate(int port, byte value, long states)
            {
                if (port != target.TtyOutPort) return;
                int bit = (value >> target.TtyOutBit) & 1;
                tty.Feed(bit, states);
            };

            // 装入：镜像从汇编的 StartAddress（默认 0）开始铺进内存
            for (int i = 0; i < asm.Bytes.Length; i++)
            {
                int addr = asm.StartAddress + i;
                if (addr >= 0 && addr < machine.Memory.Length) machine.Memory[addr] = asm.Bytes[i];
            }

            Cpu8008 cpu = new Cpu8008(machine);
            cpu.Reset();

            long budget = (long)Math.Ceiling(target.MaxSeconds * statesPerSecond);
            long used = 0;
            long instructions = 0;
            RunCounted(cpu, budget, ref used, ref instructions);
            tty.Flush(); // 停机后把最后一帧还没采样的停止位收完

            result.Ran = true;
            result.Halted = cpu.IsHalted;
            result.Output = tty.Output;
            result.FramingErrors = tty.FramingErrors;
            result.MeasuredBaud = tty.MeasuredBaud;
            result.SimulatedSeconds = used / statesPerSecond;
            result.Instructions = instructions;
            return result;
        }

        // 状态预算内的连续执行，同时数指令条数。
        private static void RunCounted(Cpu8008 cpu, long budget, ref long used, ref long instructions)
        {
            while (!cpu.IsHalted)
            {
                int s = cpu.Step();
                if (s == 0) break;
                used += s;
                instructions++;
                if (used >= budget) break;
            }
        }
    }
}
