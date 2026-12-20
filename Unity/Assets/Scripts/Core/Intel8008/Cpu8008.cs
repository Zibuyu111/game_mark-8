using System;

namespace Mark8Comic.Core.Intel8008
{
    // Intel 8008 CPU。状态数按 1972 年 11 月《Intel 8008 Manual》Rev.2 第 48 页的
    // 微程序表（每个状态 2 个时钟周期）：
    //   Lr1r2=5  LrM=8  LMr=7  LrI=8  LMI=9  INr/DCr=5
    //   ALU r=5  ALU M=8  ALU I=8  循环移位=5
    //   JMP=11  条件跳转 9(不跳)/11(跳)  CAL=11  条件调用 9/11
    //   RET=5  条件返回 3(不返回)/5(返回)  RST=5  INP=8  OUT=6  HLT=4
    // 与 facts.md F-309..F-328 一致。
    //
    // 寄存器的硬件编码（指令字节里的三位）：
    //   A=000, B=001, C=010, D=011, E=100, H=101, L=110, M=111
    // 出处：MCS-8 Assembly Language Programming Manual (Nov 73) 3.4 节与附录 B；
    // Intel 8008 Manual Rev.2 (Nov 72) 2.1.1 节；Mark-8 文章的示例程序
    //（LDAI=006、LDHI=056、LDLI=066、LDMI=076、LDAM=307）；Blackburn 的
    // 8008 速查卡与其在真机上跑过的 TextOut 程序（LAM=307、LEA=340、INL=060）。
    public sealed class Cpu8008
    {
        // Reg8008（接口枚举）-> 指令字节里的三位硬件编码。
        internal static readonly int[] CodeOfReg = { 1, 2, 3, 4, 5, 6, 7, 0 }; // B C D E H L M A

        private readonly Machine8008 _machine;
        private readonly byte[] _reg = new byte[8]; // 下标即硬件编码：0=A 1=B 2=C 3=D 4=E 5=H 6=L（7=M 不用）

        private int _pc;           // 14 位
        private bool _cf, _zf, _sf, _pf;
        private bool _halted;
        private readonly int[] _stack = new int[8]; // 14 位返回地址，最多 7 层（第 8 层被 PC 占用）
        private int _depth;                          // 已压入的返回地址数，0..7

        public Cpu8008(Machine8008 machine)
        {
            if (machine == null) throw new ArgumentNullException("machine");
            _machine = machine;
        }

        private Machine8008 M { get { return _machine; } }

        public int Pc { get { return _pc; } }
        public bool CF { get { return _cf; } }
        public bool PF { get { return _pf; } }
        public bool SF { get { return _sf; } }
        public bool ZF { get { return _zf; } }
        public bool IsHalted { get { return _halted; } }

        // 已压栈的返回地址数（0..7）。8008 的地址栈共 8 级，其中一级是程序计数器，
        // 所以子程序最多嵌套 7 层（1972 年 11 月手册 2.1.2 节）。
        public int StackDepth { get { return _depth; } }

        public byte GetReg(Reg8008 reg)
        {
            int code = CodeOfReg[(int)reg];
            if (code == 7) return M.Memory[MEmAddr()];
            return _reg[code];
        }

        public void SetReg(Reg8008 reg, byte value)
        {
            int code = CodeOfReg[(int)reg];
            if (code == 7) { M.Memory[MEmAddr()] = value; return; }
            _reg[code] = value;
        }

        // H:L 组成的内存指针。8008 用 H 的高 6 位加 L 的 8 位构成 14 位地址。
        public ushort HL
        {
            get { return (ushort)((_reg[5] << 8) | _reg[6]); }
            set { _reg[5] = (byte)((value >> 8) & 0x3F); _reg[6] = (byte)(value & 0xFF); }
        }

        private int MEmAddr()
        {
            return MemIndex(((_reg[5] << 8) | _reg[6]) & 0x3FFF);
        }

        // 内存比 16K 小时，地址按模折回（真实机器上这些地址本来就不存在）
        private int MemIndex(int addr)
        {
            int n = M.Memory.Length;
            return ((addr % n) + n) % n;
        }

        public void Reset()
        {
            // 复位后寄存器、标志、程序计数器和栈全部为 0，程序从地址 0 开始
            //（1972 年 11 月手册第 11 页 START-UP OF THE 8008；facts F-340、F-341）。
            Array.Clear(_reg, 0, _reg.Length);
            _pc = 0;
            _cf = _zf = _sf = _pf = false;
            _halted = false;
            Array.Clear(_stack, 0, _stack.Length);
            _depth = 0;
        }

        private byte FetchByte()
        {
            byte b = M.Memory[MemIndex(_pc)];
            _pc = (_pc + 1) & 0x3FFF;
            return b;
        }

        private byte GetOperand(int code)
        {
            if (code == 7) return M.Memory[MEmAddr()];
            return _reg[code];
        }

        private void SetOperand(int code, byte value)
        {
            if (code == 7) { M.Memory[MEmAddr()] = value; return; }
            _reg[code] = value;
        }

        // 结果的零、符号、奇偶标志（奇偶：1 的个数为偶数时置 1）
        private void SetZsp(int value)
        {
            value &= 0xFF;
            _zf = value == 0;
            _sf = (value & 0x80) != 0;
            int bits = value - ((value >> 1) & 0x55);
            bits = (bits & 0x33) + ((bits >> 2) & 0x33);
            bits = (bits & 0x0F) + (bits >> 4);
            _pf = (bits & 1) == 0;
        }

        private bool CondTrue(int cond) // 0=进位 1=零 2=符号 3=奇偶
        {
            switch (cond)
            {
                case 0: return _cf;
                case 1: return _zf;
                case 2: return _sf;
                default: return _pf;
            }
        }

        private void PushReturn(int addr)
        {
            // 栈满（7 层返回地址已占满）时再压入会把最早的返回地址挤掉，
            // 与 8008 的下压栈行为一致。
            if (_depth < 7)
            {
                _stack[_depth] = addr & 0x3FFF;
                _depth++;
            }
            else
            {
                for (int i = 0; i < 6; i++) _stack[i] = _stack[i + 1];
                _stack[6] = addr & 0x3FFF;
            }
        }

        private int PopReturn()
        {
            if (_depth > 0)
            {
                _depth--;
                return _stack[_depth];
            }
            return 0; // 空栈时返回 0
        }

        // 执行一条指令，返回它消耗的状态数；停机时返回 0。
        // OUT 事件里的状态数是这条指令开始前的累计值（数据传送发生在指令中段）。
        public int Step()
        {
            if (_halted) return 0;
            byte op = M.Memory[MemIndex(_pc)];
            _pc = (_pc + 1) & 0x3FFF;
            int states = Execute(op);
            M.AdvanceStates(states);
            return states;
        }

        private int Execute(byte op)
        {
            // ---- HLT：0000000X 或 11111111（Rev.2 手册第 46 页）----
            if ((op & 0xFE) == 0x00 || op == 0xFF)
            {
                _halted = true;
                return 4;
            }

            int top = op >> 6; // 高两位

            if (top == 3)
            {
                // 11DDDSSS：MOV（DDD=111 即 LMr，SSS=111 即 LrM；11 111 111 已按 HLT 处理）
                // 寄存器到寄存器 5 个状态（facts F-309），LrM 8 个（F-310），LMr 7 个（F-311）
                int ddd = (op >> 3) & 7;
                int sss = op & 7;
                SetOperand(ddd, GetOperand(sss));
                return ddd == 7 ? 7 : (sss == 7 ? 8 : 5);
            }

            if (top == 2)
            {
                // 10PPPSSS：累加器组运算
                return Alu((op >> 3) & 7, op & 7);
            }

            if (top == 1)
            {
                if ((op & 1) != 0)
                {
                    int port = (op >> 1) & 7;
                    if (((op >> 4) & 3) == 0)
                    {
                        // 0100MMM1 INP：8 个状态
                        SetOperand(0, M.ReadInput(port));
                        return 8;
                    }
                    // 01RRMMM1 OUT：6 个状态（RR≠00；Mark-8 解码 MMM 三位选端口）
                    M.FirePortWritten(port, _reg[0]);
                    return 6;
                }
                int low3 = op & 7;
                int cond = (op >> 3) & 3;
                bool taken = (op & 0x20) != 0; // JTc：条件为真
                if (low3 == 0)
                {
                    // 条件跳转：9 个状态（不跳）/11 个状态（跳）
                    int lo = FetchByte();
                    int hi = FetchByte();
                    if (CondTrue(cond) == taken)
                    {
                        _pc = ((hi & 0x3F) << 8) | lo;
                        return 11;
                    }
                    return 9;
                }
                if (low3 == 4)
                {
                    // 01XXX100 JMP：11 个状态
                    int lo = FetchByte();
                    int hi = FetchByte();
                    _pc = ((hi & 0x3F) << 8) | lo;
                    return 11;
                }
                if (low3 == 2)
                {
                    // 条件调用：9/11
                    int lo = FetchByte();
                    int hi = FetchByte();
                    if (CondTrue(cond) == taken)
                    {
                        PushReturn(_pc);
                        _pc = ((hi & 0x3F) << 8) | lo;
                        return 11;
                    }
                    return 9;
                }
                if (low3 == 6)
                {
                    // 01XXX110 CAL：11 个状态
                    int lo = FetchByte();
                    int hi = FetchByte();
                    PushReturn(_pc);
                    _pc = ((hi & 0x3F) << 8) | lo;
                    return 11;
                }
                return 5; // 其余组合按空操作处理（手册未定义）
            }

            // top == 0
            int low = op & 7;
            switch (low)
            {
                case 2:
                {
                    // 0000 0 010 循环移位，只影响进位
                    int which = (op >> 3) & 7;
                    if (which > 3) return 5; // 未定义
                    int a = _reg[0];
                    if (which == 0) { _cf = (a & 0x80) != 0; a = (byte)((a << 1) | (a >> 7)); }      // RLC
                    else if (which == 1) { _cf = (a & 1) != 0; a = (byte)((a >> 1) | (a << 7)); }   // RRC
                    else if (which == 2) { int c = _cf ? 1 : 0; _cf = (a & 0x80) != 0; a = (byte)((a << 1) | c); } // RAL
                    else { int c = _cf ? 1 : 0; _cf = (a & 1) != 0; a = (byte)((a >> 1) | (c << 7)); }            // RAR
                    _reg[0] = (byte)a;
                    return 5;
                }
                case 3:
                {
                    // 000C4C3011 / 001C4C3011 条件返回：3（不返回）/5（返回）
                    if (CondTrue((op >> 3) & 3) == ((op & 0x20) != 0))
                    {
                        _pc = PopReturn();
                        return 5;
                    }
                    return 3;
                }
                case 5:
                {
                    // 00AAA101 RST：压栈并跳到 AAA*8（第 0 页的 8 个入口）
                    PushReturn(_pc);
                    _pc = ((op >> 3) & 7) << 3;
                    return 5;
                }
                case 7:
                    // 00XXX111 RET：5 个状态
                    _pc = PopReturn();
                    return 5;
                case 6:
                {
                    // 00DDD110 LrI / LMI：8 个状态（LMI=9）
                    int ddd = (op >> 3) & 7;
                    byte b2 = FetchByte();
                    SetOperand(ddd, b2);
                    return ddd == 7 ? 9 : 8;
                }
                case 4:
                {
                    // 00PPP100 立即数累加器运算：8 个状态
                    byte b2 = FetchByte();
                    return AluImm((op >> 3) & 7, b2);
                }
                case 0:
                {
                    // 00DDD000 INR（DDD=0..6 中 B..L 有效；DDD=0 只可能是 0x00=HLT，已处理）
                    int ddd = (op >> 3) & 7;
                    if (ddd == 7) return 5; // 0x38 未定义
                    int v = (_reg[ddd] + 1) & 0xFF;
                    _reg[ddd] = (byte)v;
                    SetZsp(v);
                    return 5;
                }
                default:
                {
                    // 00DDD001 DCR
                    int ddd = (op >> 3) & 7;
                    if (ddd == 7) return 5; // 0x39 未定义
                    int v = (_reg[ddd] - 1) & 0xFF;
                    _reg[ddd] = (byte)v;
                    SetZsp(v);
                    return 5;
                }
            }
        }

        private int Alu(int ppp, int sss)
        {
            byte src = GetOperand(sss);
            int states = sss == 7 ? 8 : 5; // 访存 8 个状态
            return DoAlu(ppp, src, states);
        }

        private int AluImm(int ppp, byte data)
        {
            return DoAlu(ppp, data, 8);
        }

        // 减法类指令的进位 = 借位：结果为负（不够减）时置 1，为正（够减）时清 0
        //（1973 年 11 月手册 3.2.1 节，第 3-17 页）。
        private int DoAlu(int ppp, byte src, int states)
        {
            int a = _reg[0];
            switch (ppp)
            {
                case 0: // AD
                {
                    int r = a + src;
                    _cf = r > 0xFF;
                    _reg[0] = (byte)r;
                    SetZsp(r);
                    break;
                }
                case 1: // AC
                {
                    int r = a + src + (_cf ? 1 : 0);
                    _cf = r > 0xFF;
                    _reg[0] = (byte)r;
                    SetZsp(r);
                    break;
                }
                case 2: // SU
                {
                    int r = a - src;
                    _cf = a < src;
                    _reg[0] = (byte)r;
                    SetZsp(r);
                    break;
                }
                case 3: // SB
                {
                    int b = src + (_cf ? 1 : 0);
                    int r = a - b;
                    _cf = a < b;
                    _reg[0] = (byte)r;
                    SetZsp(r);
                    break;
                }
                case 4: // ND
                    _reg[0] = (byte)(a & src);
                    _cf = false; // 逻辑运算把进位清 0（facts F-319）
                    SetZsp(_reg[0]);
                    break;
                case 5: // XR
                    _reg[0] = (byte)(a ^ src);
                    _cf = false;
                    SetZsp(_reg[0]);
                    break;
                case 6: // OR
                    _reg[0] = (byte)(a | src);
                    _cf = false;
                    SetZsp(_reg[0]);
                    break;
                default: // CP：不改累加器
                    int d = a - src;
                    _cf = a < src;
                    SetZsp(d);
                    break;
            }
            return states;
        }

        // 连续执行到停机或用完状态预算（以状态数为单位），返回消耗的状态数。
        // 跨越预算的那条指令仍会执行完。
        public long Run(long maxStates)
        {
            long used = 0;
            while (!_halted)
            {
                int s = Step();
                if (s == 0) break; // Step 在停机时返回 0，双保险
                used += s;
                if (used >= maxStates) break;
            }
            return used;
        }
    }
}
