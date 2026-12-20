using System;
using System.Collections.Generic;
using System.Text;

namespace Mark8Comic.Core.Intel8008
{
    // 串行电传接收模型：盯着一个输出端口上的一位，按状态数换算时间解出字符。
    //
    // 帧格式：1 个起始位（与空闲电平相反）+ 8 个数据位（低位先发）+ 2 个停止位
    //（Teletype Model 33 的 110 波特帧；Blackburn 的 TTYOUT 每字符发 11 个位时间，
    // facts F-357）。起始位出现后，在每一位的中点采样：
    //   数据位 i 在起始位前沿后 (1.5 + i) 个位时间，两个停止位在 9.5 和 10.5 个位时间。
    // 位时间 = statesPerSecond / baud（8008 每个状态 2 个时钟周期，
    // 500 kHz 时钟下每秒 250000 个状态；110 波特一位 ≈ 2272.7 个状态）。
    //
        // Feed 的 states 参数是端口被写时机器累计的状态数，必须单调不减。
        // 采样用的是采样时刻线上的电平，也就是最近一次 Feed 写入的位。
        // 停止位不是空闲电平记一次帧错误（每个字符最多一次），字符照样收下。
        //
        // idleHigh=false 表示整条线反相（空闲电平 0，起始位 1，数据位也按反相收，
        // 收进来以后取反还原字符）。本片子里用的是 idleHigh=true。
        public sealed class TeletypeReceiver
        {
        private readonly double _statesPerSecond;
        private readonly double _bitTime;
        private readonly bool _idleHigh;

        private readonly StringBuilder _output = new StringBuilder();
        private int _framingErrors;

        private long _lastStates;   // 最近一次写入的状态数
        private int _lastBit;       // 线上当前电平（最近一次写入的位）
        private bool _hasLine;      // 是否已收到过写入

        private readonly List<long> _sampleAt = new List<long>();   // 等待采样的时间点
        private readonly List<int> _sampleSlot = new List<int>();   // 每个点是帧里的第几位（0..7 数据，8、9 停止位）

        private readonly List<int> _bits = new List<int>();         // 当前帧已收到的数据位
        private int _stop1Level = -1;                               // 第一个停止位采样到的电平
        private bool _inFrame;

        private readonly List<long> _startEdges = new List<long>(); // 每个字符起始位前沿的状态数

        public TeletypeReceiver(int baud, double statesPerSecond, bool idleHigh)
        {
            if (baud <= 0) throw new ArgumentOutOfRangeException("baud");
            if (statesPerSecond <= 0) throw new ArgumentOutOfRangeException("statesPerSecond");
            _statesPerSecond = statesPerSecond;
            _bitTime = statesPerSecond / baud;
            _idleHigh = idleHigh;
            _lastBit = idleHigh ? 1 : 0;
        }

        public string Output { get { return _output.ToString(); } }
        public int FramingErrors { get { return _framingErrors; } }

        // 按起始位间隔估计的波特率：相邻两个起始位前沿的平均间隔对应
        // 11 个位时间（起始 + 8 数据 + 2 停止）。不足两个字符时返回 0。
        // 发送方在字符之间有空闲时，估计值会偏低。
        public double MeasuredBaud
        {
            get
            {
                if (_startEdges.Count < 2) return 0;
                double sum = 0;
                for (int i = 1; i < _startEdges.Count; i++) sum += _startEdges[i] - _startEdges[i - 1];
                double avg = sum / (_startEdges.Count - 1);
                if (avg <= 0) return 0;
                return 11.0 * _statesPerSecond / avg;
            }
        }

        public void Reset()
        {
            _output.Length = 0;
            _framingErrors = 0;
            _lastStates = 0;
            _lastBit = _idleHigh ? 1 : 0;
            _hasLine = false;
            _sampleAt.Clear();
            _sampleSlot.Clear();
            _bits.Clear();
            _stop1Level = -1;
            _inFrame = false;
            _startEdges.Clear();
        }

        // 把还没采样到的点全部解掉（电平保持不变）。
        // 程序停机后线上不会再有新的写入，但最后一个字符的停止位
        // 采样点还在等——模拟结束时调一次，把它收完。
        public void Flush()
        {
            ResolveEarlier(long.MaxValue);
        }

        public void Feed(int bit, long states)
        {
            if (_hasLine && states < _lastStates) return; // 时间不倒退
            _hasLine = true;

            // 早于这次写入的采样点：用写入前的电平
            ResolveEarlier(states);
            _lastStates = states;
            _lastBit = bit != 0 ? 1 : 0;
            // 正好压在这次写入时刻的采样点：用写入后的电平
            ResolveEarlier(states + 1);

            if (!_inFrame && _lastBit != (_idleHigh ? 1 : 0))
            {
                // 起始位前沿：开始一帧，排下 10 个中点采样（8 数据位 + 2 停止位）
                _inFrame = true;
                _bits.Clear();
                _stop1Level = -1;
                _startEdges.Add(states);
                for (int i = 0; i < 10; i++)
                {
                    long t = states + (long)Math.Round((1.5 + i) * _bitTime);
                    _sampleAt.Add(t);
                    _sampleSlot.Add(i);
                }
            }
        }

        // 解掉所有 t < upTo 的等待采样点
        private void ResolveEarlier(long upTo)
        {
            while (_sampleAt.Count > 0 && _sampleAt[0] < upTo)
            {
                long t = _sampleAt[0];
                int value = _lastBit;
                int slot = _sampleSlot[0];
                _sampleAt.RemoveAt(0);
                _sampleSlot.RemoveAt(0);
                if (_inFrame)
                {
                    int dataBit = _idleHigh ? value : 1 - value; // 反相线上数据位要取反还原
                    if (slot < 8)
                    {
                        _bits.Add(dataBit);
                    }
                    else if (slot == 8)
                    {
                        _stop1Level = value;
                    }
                    else
                    {
                        // 第二个停止位采样完，一帧结束
                        int idle = _idleHigh ? 1 : 0;
                        if (_stop1Level != idle || value != idle) _framingErrors++;
                        FinishFrame();
                    }
                }
            }
        }

        private void FinishFrame()
        {
            _inFrame = false;
            int b = 0;
            for (int i = 0; i < 8 && i < _bits.Count; i++)
            {
                if (_bits[i] != 0) b |= 1 << i;
            }
            _output.Append((char)b);
            _bits.Clear();
        }
    }
}
