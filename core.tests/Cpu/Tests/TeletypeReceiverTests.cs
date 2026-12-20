using System;
using System.Collections.Generic;
using Mark8Comic.Core.Intel8008;

namespace Mark8Comic.Core.Tests
{
    // 电传串行接收的用例：手工构造位流解出字符、帧错误计数、按起始位间隔估波特率。
    // 帧格式：1 起始位 + 8 数据位（低位先发）+ 2 停止位（facts F-354、F-357）。
    // 为了让算术干净，测试用 statesPerSecond=2200000、baud=1100 → 一位正好 2000 个状态；
    // 采样点在 (1.5+i)*2000，落在每个位槽的中点附近。
    internal static class TeletypeReceiverTests
    {
        private const double StatesPerSecond = 2200000;
        private const int Baud = 1100;
        private const long Bit = 2000; // 一个位时间的状态数

        private static void Assert(bool cond, string what)
        {
            if (!cond) throw new Exception(what);
        }

        private static void AssertEq(double actual, double expected, string what)
        {
            if (Math.Abs(actual - expected) > 0.5) throw new Exception(what + "：期望 " + expected + "，实际 " + actual);
        }

        private static void AssertEq(long actual, long expected, string what)
        {
            if (actual != expected) throw new Exception(what + "：期望 " + expected + "，实际 " + actual);
        }

        // 把一个字符按"低位先发 + 两个停止位"展开成 11 个位槽
        private static List<int> Slots(char c)
        {
            List<int> slots = new List<int> { 0 }; // 起始位
            for (int i = 0; i < 8; i++) slots.Add((c >> i) & 1);
            slots.Add(1); // 停止位 1
            slots.Add(1); // 停止位 2
            return slots;
        }

        // 按位槽逐个写入（每个槽的开始时刻写一次，就像 TTYOUT 的 OUT 序列）
        private static void Send(TeletypeReceiver tty, string text)
        {
            long t = 0;
            foreach (char c in text)
            {
                foreach (int bit in Slots(c))
                {
                    tty.Feed(bit, t);
                    t += Bit;
                }
            }
            // 让最后一帧的停止位采样点也落进来
            tty.Feed(1, t);
            tty.Feed(1, t + 3 * Bit);
        }

        [CoreTest]
        public static void DecodesManualBitStream()
        {
            TeletypeReceiver tty = new TeletypeReceiver(Baud, StatesPerSecond, true);
            // 手工发一个 'A'（41H = 01000001，低位先发：1,0,0,0,0,0,1,0）
            long t = 0;
            tty.Feed(1, t);      // 空闲
            t += Bit;
            tty.Feed(0, t);      // 起始位 @2000
            t += Bit;
            int[] bits = { 1, 0, 0, 0, 0, 0, 1, 0 };
            foreach (int b in bits) { tty.Feed(b, t); t += Bit; }
            tty.Feed(1, t); tty.Feed(1, t + Bit); // 两个停止位（都写 1）
            tty.Feed(1, t + 2 * Bit);             // 保持在空闲
            Assert(tty.Output == "A", "解出 'A'，实际 '" + Show(tty.Output) + "'");
            AssertEq(tty.FramingErrors, 0, "无帧错误");
        }

        [CoreTest]
        public static void DecodesAStringBackToBack()
        {
            TeletypeReceiver tty = new TeletypeReceiver(Baud, StatesPerSecond, true);
            Send(tty, "AB3");
            Assert(tty.Output == "AB3", "背靠背三个字符，实际 '" + Show(tty.Output) + "'");
            AssertEq(tty.FramingErrors, 0, "无帧错误");
        }

        [CoreTest]
        public static void LowBitGoesFirst()
        {
            TeletypeReceiver tty = new TeletypeReceiver(Baud, StatesPerSecond, true);
            // 0x01 和 0x80 只差位的顺序：低位先发时先发 1 的那个解成 0x01
            Send(tty, "\u0001\u0080");
            Assert(tty.Output.Length == 2, "收到两个字符，实际 " + tty.Output.Length + " 个");
            Assert(tty.Output[0] == '\u0001' && tty.Output[1] == '\u0080', "低位先发：第一字符 01H，第二 80H");
        }

        [CoreTest]
        public static void FramingErrorCountedButCharStillTaken()
        {
            TeletypeReceiver tty = new TeletypeReceiver(Baud, StatesPerSecond, true);
            long t = 0;
            tty.Feed(0, t); t += Bit;                 // 起始位
            int[] bits = { 0, 1, 0, 1, 1, 0, 1, 0 };  // 'Z' = 5AH，低位先发
            foreach (int b in bits) { tty.Feed(b, t); t += Bit; }
            tty.Feed(0, t); t += Bit;                 // 第一个停止位是 0 → 帧错误
            tty.Feed(1, t); t += Bit;                 // 第二个停止位 1
            tty.Feed(1, t); t += Bit;
            Assert(tty.Output == "Z", "停止位错了字符照样收下，实际 '" + Show(tty.Output) + "'");
            AssertEq(tty.FramingErrors, 1, "帧错误计 1 次（每字符最多一次）");

            Send(tty, "OK", 5 * Bit * 5); // 时间轴接着走，再发两个正常字符
            Assert(tty.Output == "ZOK", "帧错误之后继续收字符");
            AssertEq(tty.FramingErrors, 1, "帧错误只计那一次");
        }

        [CoreTest]
        public static void IdleLowVariantWorks()
        {
            // 空闲电平 0（某些电流环接口的接法）：起始位是 1
            TeletypeReceiver tty = new TeletypeReceiver(Baud, StatesPerSecond, false);
            List<int> slots = Slots('W'); // 57H：1,1,1,0,1,0,1,0 → 取反
            long t = 0;
            for (int i = 0; i < slots.Count; i++)
            {
                tty.Feed(slots[i] == 1 ? 0 : 1, t);
                t += Bit;
            }
            tty.Feed(0, t); tty.Feed(0, t + Bit); tty.Feed(0, t + 2 * Bit);
            Assert(tty.Output == "W", "空闲低电平也能解出字符，实际 '" + Show(tty.Output) + "'");
            AssertEq(tty.FramingErrors, 0, "无帧错误");
        }

        [CoreTest]
        public static void MeasuredBaudFromStartBitGaps()
        {
            TeletypeReceiver tty = new TeletypeReceiver(Baud, StatesPerSecond, true);
            AssertEq(tty.MeasuredBaud, 0, "不到两个字符时是 0");
            Send(tty, "AB"); // 背靠背：起始位间隔正好 11 个位时间 = 22000 状态
            AssertEq(tty.MeasuredBaud, 1100, "11 个位时间的间隔估回 1100 波特");
        }

        [CoreTest]
        public static void MeasuredBaudWithIdleGapIsLower()
        {
            TeletypeReceiver tty = new TeletypeReceiver(Baud, StatesPerSecond, true);
            Send(tty, "A");
            // 空闲 4 个位时间再发下一个字符
            tty.Feed(1, 22000);
            tty.Feed(1, 22000 + 4 * Bit);
            Send(tty, "B", 22000 + 4 * Bit);
            double baud = tty.MeasuredBaud;
            Assert(baud > 800 && baud < 815, "有空闲间隔时估计值偏低：实际 " + baud);
        }

        [CoreTest]
        public static void ResetClearsEverything()
        {
            TeletypeReceiver tty = new TeletypeReceiver(Baud, StatesPerSecond, true);
            Send(tty, "HI");
            Assert(tty.Output == "HI", "先收到 HI");
            tty.Reset();
            Assert(tty.Output == "", "Reset 清输出");
            AssertEq(tty.FramingErrors, 0, "Reset 清帧错误");
            AssertEq(tty.MeasuredBaud, 0, "Reset 清波特率估计");
            Send(tty, "!");
            Assert(tty.Output == "!", "Reset 后重新收");
        }

        private static void Send(TeletypeReceiver tty, string text, long startAt)
        {
            long t = startAt;
            foreach (char c in text)
            {
                foreach (int bit in Slots(c))
                {
                    tty.Feed(bit, t);
                    t += Bit;
                }
            }
            tty.Feed(1, t);
            tty.Feed(1, t + 3 * Bit);
        }

        private static string Show(string s)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in s) sb.Append(c >= 32 && c < 127 ? c.ToString() : "\\x" + ((int)c).ToString("X2"));
            return sb.ToString();
        }
    }
}
