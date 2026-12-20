# 核心代码的接口约定（Core）

`Unity/Assets/Scripts/Core/` 下的代码不引用 UnityEngine，也不引用任何 JSON 库，能在 Unity 之外用 dotnet 编译和测试。读 JSON 的转换放在 Runtime。

- 命名空间：`Mark8Comic.Core.*`。
- 只用最基础的类库（System、System.Collections.Generic、System.Linq、System.Text、System.IO、System.Globalization）。
- 语法不超过 C# 8，不用 record、init、Index/Range、可空引用类型注解。Unity 2022.3 和 .NET 10 都要能编译。
- 时间单位是“状态”（state）：8008 每个状态占 2 个时钟周期。Mark-8 的时钟是两相 500 kHz，所以每秒 250000 个状态。

## Intel8008

```csharp
namespace Mark8Comic.Core.Intel8008
{
    // 寄存器编号，和指令里的三位编码一致：B=0 C=1 D=2 E=3 H=4 L=5 M=6 A=7
    public enum Reg8008 { B = 0, C, D, E, H, L, M = 6, A = 7 }

    // 内存、端口、累计的状态数
    public sealed class Machine8008
    {
        public Machine8008(int memoryBytes = 16384);
        public byte[] Memory { get; }            // 长度 memoryBytes，最大 16384
        public long States { get; }              // 机器开机以来经过的状态数
        public event Action<int, byte, long> PortWritten;   // (端口 0..7, 写入的字节, 当时的状态数)
        public Func<int, byte> InputPortSource { get; set; } // 读输入端口时调用，参数是端口号；默认返回 0
        public void Reset();
    }

    public sealed class Cpu8008
    {
        public Cpu8008(Machine8008 machine);
        public int Pc { get; }                    // 14 位
        public bool CF { get; } public bool PF { get; } public bool SF { get; } public bool ZF { get; }
        public bool IsHalted { get; }
        public int StackDepth { get; }            // 0 到 8
        public byte GetReg(Reg8008 reg);          // reg 为 M 时读 Memory[HL]
        public void SetReg(Reg8008 reg, byte value);
        public ushort HL { get; set; }
        public void Reset();                      // 寄存器、标志、PC、栈清零，解除停机
        public int Step();                        // 执行一条指令，返回它消耗的状态数；停机时返回 0
        public long Run(long maxStates);          // 连续执行到停机或用完预算，返回消耗的状态数
    }

    // 串行接收：盯着输出端口上的一位，按位时间解出字符
    public sealed class TeletypeReceiver
    {
        public TeletypeReceiver(int baud, double statesPerSecond, bool idleHigh);
        public void Feed(int bit, long states);   // 每次端口被写就调用一次，传入那一位的值和当时的状态数
        public string Output { get; }             // 已解出的字符
        public int FramingErrors { get; }
        public double MeasuredBaud { get; }       // 按起始位间隔估出来的波特率，没有两个字符时是 0
        public void Reset();
    }
}
```

`TeletypeReceiver.Feed` 在起始位（和空闲电平相反）出现后，在每一位的中点采样；一个字符是 1 个起始位、8 个数据位（低位先发）、2 个停止位。帧错误（停止位不是空闲电平）计入 `FramingErrors`，字符照样收下。

## 汇编器

```csharp
namespace Mark8Comic.Core.Assembler
{
    public sealed class AssembleResult
    {
        public bool Success;
        public string[] Errors;        // 每条带行号和原因
        public byte[] Bytes;           // 从 StartAddress 起的字节
        public int StartAddress;       // 默认 0，ORG 可以改
        public string[] Listing;       // 每行 "地址  字节  源码"，出错时为空数组
    }

    public sealed class Assembler8008
    {
        public AssembleResult Assemble(System.Collections.Generic.IEnumerable<string> lines);
    }
}
```

支持 Intel 8008 的全部助记符（以 1973 年 11 月的《MCS-8 Assembly Language Programming Manual》为准，`research/downloads/cpu_8008_tty/MCS8_Assembly_Language_Programming_Manual_Nov73.pdf`，文本在 `research/work_cpu_8008_tty/asm_nov73_raw.txt`）、标号（可前向引用）、`ORG`、`EQU`、`DB`、`DW`，以及十进制、十六进制（`H` 后缀或 `0x` 前缀）、八进制（`O`、`Q` 后缀或前导 0）、二进制（`B` 后缀）和字符字面量（`'H'`）。

## 运行一个程序

```csharp
namespace Mark8Comic.Core.Runtime8008
{
    public sealed class RunTarget
    {
        public double ClockHz = 500000;   // 时钟频率
        public int ClocksPerState = 2;
        public int MemoryBytes = 4096;
        public int TtyBaud = 110;
        public int TtyOutPort = 3;        // OUT 指令里的三位端口号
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
        // sourceLines：given 加各槽位选中的行拼起来的完整源码，从地址 0 开始
        public static RunResult Run(IEnumerable<string> sourceLines, RunTarget target);
    }
}
```
