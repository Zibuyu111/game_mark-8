using System;

namespace Mark8Comic.Core.Intel8008
{
    // 寄存器编号（对外接口用）。注意：这里的数值只是 C# 枚举的句柄，
    // 不是指令字节里的三位编码。指令字节的硬件编码是
    // A=000, B=001, C=010, D=011, E=100, H=101, L=110, M=111
    //（1973 年 11 月 MCS-8 手册 3.4 节与附录 B；1972 年 11 月 8008 手册 2.1.1 节），
    // 与本枚举不同。Cpu8008 内部用 CodeOfReg 做映射，见 Cpu8008.cs。
    public enum Reg8008 { B = 0, C, D, E, H, L, M = 6, A = 7 }

    // 内存、端口、累计的状态数。
    // Mark-8：两相 500 kHz 时钟，每个状态 2 个时钟周期，每秒 250000 个状态。
    public sealed class Machine8008
    {
        private byte[] _memory;
        private long _states;

        public Machine8008(int memoryBytes = 16384)
        {
            if (memoryBytes < 1) memoryBytes = 1;
            if (memoryBytes > 16384) memoryBytes = 16384; // 8008 的程序计数器是 14 位，最多 16K
            _memory = new byte[memoryBytes];
        }

        public byte[] Memory { get { return _memory; } }

        // 机器开机以来经过的状态数（每执行一条指令加上它的状态数）
        public long States { get { return _states; } }

        // OUT 指令向输出端口写一个字节时触发。
        // port 是指令字节 01RRMMM1 里的三位端口号 MMM（0..7），与 RR 无关——
        // Mark-8 只把这三根线接到输出端口选择上（1974 年 7 月 Radio-Electronics
        // Mark-8 文章；Blackburn 的电传程序用 3 号端口）。
        public event Action<int, byte, long> PortWritten;

        // INP 指令读输入端口时调用；默认所有端口恒为 0。
        public Func<int, byte> InputPortSource { get; set; }

        public void Reset()
        {
            Array.Clear(_memory, 0, _memory.Length);
            _states = 0;
        }

        internal void AdvanceStates(int states)
        {
            _states += states;
        }

        internal void FirePortWritten(int port, byte value)
        {
            Action<int, byte, long> handler = PortWritten;
            if (handler != null) handler(port, value, _states);
        }

        internal byte ReadInput(int port)
        {
            Func<int, byte> source = InputPortSource;
            if (source == null) return 0;
            return source(port);
        }
    }
}
