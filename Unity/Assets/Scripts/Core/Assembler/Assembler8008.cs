using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace Mark8Comic.Core.Assembler
{
    public sealed class AssembleResult
    {
        public bool Success;
        public string[] Errors;        // 每条带行号和原因
        public byte[] Bytes;           // 从 StartAddress 起的字节（ORG 之间的空隙填 0）
        public int StartAddress;       // 默认 0，ORG 可以改
        public string[] Listing;       // 每行 "地址  字节  源码"，出错时为空数组
    }

    // Intel 8008 汇编器。助记符以 1973 年 11 月《MCS-8 Assembly Language Programming
    // Manual》为准（JMP/JNZ/MVI/ADD/ANI/OUT 这套，不是 1972 年手册的 JFZ/LrI/NDr）。
    // 支持标号（可前向引用）、ORG、EQU、DB、DW，以及十进制、十六进制（H 后缀或
    // 0x 前缀）、八进制（O、Q 后缀或前导 0）、二进制（B 后缀或 0b 前缀）和字符
    // 字面量（'H'）。表达式支持 + - * / MOD AND OR SHR SHL 和括号。
    //
    // 指令编码（寄存器 A=000 B=001 C=010 D=011 E=100 H=101 L=110 M=111，
    // 条件码 C4C3：00 进位 01 零 10 符号 11 奇偶）全部与
    // research/isa8008.md 的转写一致，出处见那里注明的手册页码。
    public sealed class Assembler8008
    {
        private static Dictionary<string, int> BuildDict(params object[] pairs)
        {
            Dictionary<string, int> d = new Dictionary<string, int>();
            for (int i = 0; i + 1 < pairs.Length; i += 2)
            {
                d[(string)pairs[i]] = pairs[i + 1] is string ? int.Parse((string)pairs[i + 1], CultureInfo.InvariantCulture) : (int)pairs[i + 1];
            }
            return d;
        }

        private static readonly Dictionary<string, int> RegCode = BuildDict(
            "A", 0, "B", 1, "C", 2, "D", 3, "E", 4, "H", 5, "L", 6, "M", 7);

        // 无操作数、1 字节的指令
        private static readonly Dictionary<string, int> SimpleOps = BuildDict(
            "HLT", 0x00, "NOP", 0xC0,
            "RLC", 0x02, "RRC", 0x0A, "RAL", 0x12, "RAR", 0x1A,
            "RET", 0x07);

        // 条件返回：3 或 5 个状态
        private static readonly Dictionary<string, int> RetOps = BuildDict(
            "RC", 0x23, "RNC", 0x03, "RZ", 0x2B, "RNZ", 0x0B,
            "RM", 0x33, "RP", 0x13, "RPE", 0x3B, "RPO", 0x1B);

        // 三字节跳转/调用
        private static readonly Dictionary<string, int> AddrOps = BuildDict(
            "JMP", 0x44, "CALL", 0x46,
            "JC", 0x60, "JNC", 0x40, "JZ", 0x68, "JNZ", 0x48,
            "JM", 0x70, "JP", 0x50, "JPE", 0x78, "JPO", 0x58,
            "CC", 0x62, "CNC", 0x42, "CZ", 0x6A, "CNZ", 0x4A,
            "CM", 0x72, "CP", 0x52, "CPE", 0x7A, "CPO", 0x5A);

        // 累加器组：寄存器/内存操作数（10PPPSSS）
        private static readonly Dictionary<string, int> AluRegOps = BuildDict(
            "ADD", 0, "ADC", 1, "SUB", 2, "SBB", 3,
            "ANA", 4, "XRA", 5, "ORA", 6, "CMP", 7);

        // 累加器组：立即数操作数（00PPP100）
        private static readonly Dictionary<string, int> AluImmOps = BuildDict(
            "ADI", 0, "ACI", 1, "SUI", 2, "SBI", 3,
            "ANI", 4, "XRI", 5, "ORI", 6, "CPI", 7);

        private static readonly string[] Keywords =
        {
            "AND", "OR", "MOD", "SHR", "SHL",
            "A", "B", "C", "D", "E", "H", "L", "M"
        };

        private readonly List<string> _errors = new List<string>();
        private readonly Dictionary<string, int> _symbols = new Dictionary<string, int>();

        public AssembleResult Assemble(IEnumerable<string> lines)
        {
            _errors.Clear();
            _symbols.Clear();

            List<string> source = new List<string>();
            if (lines != null) source.AddRange(lines);

            List<ParsedLine> parsed = ParseAll(source);

            // 第一遍：定标号地址、确定每行长度
            ComputeAddresses(parsed);

            // 第二遍：生成字节
            Dictionary<int, byte> image = new Dictionary<int, byte>();
            List<ListingLine> listing = new List<ListingLine>();
            EmitAll(parsed, image, listing);

            AssembleResult result = new AssembleResult();
            if (_errors.Count > 0)
            {
                result.Success = false;
                result.Errors = _errors.ToArray();
                result.Bytes = new byte[0];
                result.StartAddress = 0;
                result.Listing = new string[0];
                return result;
            }

            int min = int.MaxValue, max = int.MinValue;
            foreach (int addr in image.Keys)
            {
                if (addr < min) min = addr;
                if (addr > max) max = addr;
            }
            if (min == int.MaxValue) min = 0;
            if (max == int.MinValue) max = min - 1;
            byte[] bytes = new byte[max - min + 1];
            for (int addr = min; addr <= max; addr++) bytes[addr - min] = image.ContainsKey(addr) ? image[addr] : (byte)0;

            result.Success = true;
            result.Errors = new string[0];
            result.Bytes = bytes;
            result.StartAddress = min;
            result.Listing = new string[listing.Count];
            for (int i = 0; i < listing.Count; i++) result.Listing[i] = listing[i].ToString();
            return result;
        }

        // ------------------------------------------------------------------
        // 语句解析
        // ------------------------------------------------------------------

        private sealed class ParsedLine
        {
            public int No;              // 1 起的行号
            public string Text;         // 去掉注释后的原文
            public string Label;        // 可为 null（大写）
            public string Mnemonic;     // 大写，可为 null（纯标签行）
            public string Operands;     // 助记符后面的部分（可为 null）
            public int Size = -1;       // 生成的字节数（第一遍填）
        }

        private sealed class ListingLine
        {
            public int Address;
            public List<byte> Bytes = new List<byte>();
            public string Source;

            public override string ToString()
            {
                StringBuilder sb = new StringBuilder();
                sb.Append(Address.ToString("X4"));
                sb.Append("  ");
                for (int i = 0; i < Bytes.Count; i++)
                {
                    if (i > 0) sb.Append(' ');
                    sb.Append(Bytes[i].ToString("X2"));
                }
                while (sb.Length < 20) sb.Append(' ');
                sb.Append(Source);
                return sb.ToString();
            }
        }

        private List<ParsedLine> ParseAll(List<string> source)
        {
            List<ParsedLine> parsed = new List<ParsedLine>();
            bool ended = false;
            for (int i = 0; i < source.Count; i++)
            {
                if (ended) break;
                string text = StripComment(source[i]);
                if (text.Trim().Length == 0) continue;
                ParsedLine p = new ParsedLine();
                p.No = i + 1;
                p.Text = text.Trim();
                SplitLabelAndMnemonic(p); // 出错只记录，继续收集后面的错误
                if (p.Mnemonic == "END") ended = true;
                parsed.Add(p);
            }
            return parsed;
        }

        // 去掉分号注释；字符字面量里的分号不算注释
        private static string StripComment(string line)
        {
            if (line == null) return "";
            bool inQuote = false;
            StringBuilder sb = new StringBuilder();
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (c == '\n' || c == '\r') break;
                if (inQuote)
                {
                    sb.Append(c);
                    if (c == '\'') inQuote = false;
                    continue;
                }
                if (c == '\'')
                {
                    inQuote = true;
                    sb.Append(c);
                    continue;
                }
                if (c == ';') break;
                sb.Append(c);
            }
            return sb.ToString();
        }

        private static string FirstToken(string s)
        {
            int i = 0;
            while (i < s.Length && (s[i] == ' ' || s[i] == '\t')) i++;
            int start = i;
            while (i < s.Length && s[i] != ' ' && s[i] != '\t') i++;
            return i > start ? s.Substring(start, i - start) : "";
        }

        private static string RestAfterFirstToken(string s)
        {
            int i = 0;
            while (i < s.Length && (s[i] == ' ' || s[i] == '\t')) i++;
            while (i < s.Length && s[i] != ' ' && s[i] != '\t') i++;
            while (i < s.Length && (s[i] == ' ' || s[i] == '\t')) i++;
            return s.Substring(i);
        }

        private bool IsMnemonic(string token)
        {
            string t = token.ToUpperInvariant();
            return SimpleOps.ContainsKey(t) || RetOps.ContainsKey(t) || AddrOps.ContainsKey(t)
                || AluRegOps.ContainsKey(t) || AluImmOps.ContainsKey(t)
                || t == "MOV" || t == "MVI" || t == "INR" || t == "DCR"
                || t == "RST" || t == "IN" || t == "OUT"
                || t == "ORG" || t == "EQU" || t == "DB" || t == "DW" || t == "END";
        }

        private bool SplitLabelAndMnemonic(ParsedLine p)
        {
            string text = p.Text;
            string first = FirstToken(text);
            if (first.Length == 0) return true;

            if (first.EndsWith(":"))
            {
                p.Label = first.Substring(0, first.Length - 1).ToUpperInvariant();
                string rest = RestAfterFirstToken(text);
                if (rest.Length == 0) return true; // 纯标签行
                p.Mnemonic = FirstToken(rest).ToUpperInvariant();
                p.Operands = RestAfterFirstToken(rest);
                if (!IsMnemonic(p.Mnemonic))
                {
                    Error(p.No, "'" + p.Mnemonic + "' 不是助记符");
                    return false;
                }
                return true;
            }

            string f = first.ToUpperInvariant();
            if (IsMnemonic(first))
            {
                p.Mnemonic = f;
                p.Operands = RestAfterFirstToken(text);
                return true;
            }

            // 无冒号的标签：后面跟助记符或 EQU/DB/DW 这类伪指令
            string rest2 = RestAfterFirstToken(text);
            string second = FirstToken(rest2).ToUpperInvariant();
            if (second.Length > 0 && IsMnemonic(second))
            {
                p.Label = f;
                p.Mnemonic = second;
                p.Operands = RestAfterFirstToken(rest2);
                return true;
            }
            Error(p.No, "无法识别的语句：'" + first + "' 不是助记符");
            return false;
        }

        // ------------------------------------------------------------------
        // 第一遍：标号地址与行长
        // ------------------------------------------------------------------

        private void ComputeAddresses(List<ParsedLine> parsed)
        {
            int lc = 0;
            foreach (ParsedLine p in parsed)
            {
                if (p.Mnemonic == null)
                {
                    DefineLabel(p, lc);
                    continue;
                }
                switch (p.Mnemonic)
                {
                    case "EQU":
                    {
                        // EQU 和 ORG 的表达式只能引用前面已经定义的符号（标准两遍汇编的做法）；
                        // 指令和 DB/DW 的操作数可以前向引用标号（第二遍才求值）。
                        p.Size = 0;
                        if (p.Label == null) { Error(p.No, "EQU 前面要有标号"); break; }
                        if (IsReserved(p.Label)) break;
                        int value;
                        if (!TryEval(p.Operands, p.No, out value)) break;
                        if (value < 0 || value > 0x3FFF) { Error(p.No, "EQU 的值超出 0..3FFFH"); break; }
                        DefineValue(p, value);
                        break;
                    }
                    case "ORG":
                    {
                        int value;
                        if (!TryEval(p.Operands, p.No, out value)) break;
                        if (value < 0 || value > 0x3FFF) { Error(p.No, "ORG 的地址超出 0..3FFFH"); break; }
                        lc = value;
                        p.Size = 0;
                        break;
                    }
                    case "END":
                        p.Size = 0;
                        break;
                    case "DB":
                    {
                        List<string> items;
                        if (!SplitItems(p, out items)) break;
                        p.Size = items.Count;
                        if (p.Label != null) DefineLabel(p, lc);
                        lc += items.Count;
                        continue;
                    }
                    case "DW":
                    {
                        List<string> items;
                        if (!SplitItems(p, out items)) break;
                        p.Size = items.Count * 2;
                        if (p.Label != null) DefineLabel(p, lc);
                        lc += items.Count * 2;
                        continue;
                    }
                    default:
                    {
                        int size;
                        if (!TryInstrSize(p, out size)) break;
                        p.Size = size;
                        if (p.Label != null) DefineLabel(p, lc);
                        lc += size;
                        continue;
                    }
                }
                if (p.Label != null && p.Mnemonic != "EQU") DefineLabel(p, lc);
            }
        }

        private void DefineLabel(ParsedLine p, int addr)
        {
            DefineValue(p, addr & 0x3FFF);
        }

        private void DefineValue(ParsedLine p, int value)
        {
            if (p.Label == null) return;
            if (IsReserved(p.Label))
            {
                Error(p.No, "标号 '" + p.Label + "' 是保留字");
                return;
            }
            if (_symbols.ContainsKey(p.Label))
            {
                Error(p.No, "标号 '" + p.Label + "' 定义了两次");
                return;
            }
            _symbols[p.Label] = value;
        }

        private bool IsReserved(string name)
        {
            string t = name.ToUpperInvariant();
            if (IsMnemonic(t)) return true;
            foreach (string k in Keywords) if (k == t) return true;
            return false;
        }

        private bool SplitItems(ParsedLine p, out List<string> items)
        {
            items = new List<string>();
            if (string.IsNullOrWhiteSpace(p.Operands))
            {
                Error(p.No, p.Mnemonic + " 至少要一个数据项");
                return false;
            }
            bool inQuote = false;
            int start = 0;
            string s = p.Operands;
            for (int i = 0; i <= s.Length; i++)
            {
                if (i < s.Length && s[i] == '\'') inQuote = !inQuote;
                if (i == s.Length || (s[i] == ',' && !inQuote))
                {
                    string item = s.Substring(start, i - start).Trim();
                    if (item.Length == 0)
                    {
                        Error(p.No, p.Mnemonic + " 里有空的数据项");
                        return false;
                    }
                    items.Add(item);
                    start = i + 1;
                }
            }
            return true;
        }

        private bool TryInstrSize(ParsedLine p, out int size)
        {
            size = 0;
            string m = p.Mnemonic;
            if (SimpleOps.ContainsKey(m) || RetOps.ContainsKey(m))
            {
                if (!string.IsNullOrWhiteSpace(p.Operands)) { Error(p.No, m + " 不带操作数"); return false; }
                size = 1;
                return true;
            }
            if (m == "RST") { size = 1; return true; }
            if (m == "IN" || m == "OUT") { size = 1; return true; }
            if (m == "INR" || m == "DCR") { size = 1; return true; }
            if (m == "MOV")
            {
                string a, b;
                if (!SplitTwoOperands(p, out a, out b)) return false;
                size = 1;
                return true;
            }
            if (m == "MVI")
            {
                string a, b;
                if (!SplitTwoOperands(p, out a, out b)) return false;
                size = 2;
                return true;
            }
            if (AluRegOps.ContainsKey(m))
            {
                if (!RequireOneOperand(p)) return false;
                size = 1;
                return true;
            }
            if (AluImmOps.ContainsKey(m))
            {
                if (!RequireOneOperand(p)) return false;
                size = 2;
                return true;
            }
            if (AddrOps.ContainsKey(m))
            {
                if (!RequireOneOperand(p)) return false;
                size = 3;
                return true;
            }
            Error(p.No, "'" + m + "' 不是助记符");
            return false;
        }

        private bool RequireOneOperand(ParsedLine p)
        {
            if (string.IsNullOrWhiteSpace(p.Operands))
            {
                Error(p.No, p.Mnemonic + " 缺操作数");
                return false;
            }
            return true;
        }

        private bool SplitTwoOperands(ParsedLine p, out string a, out string b)
        {
            a = b = null;
            string s = p.Operands == null ? "" : p.Operands.Trim();
            int comma = FindComma(s);
            if (comma < 0)
            {
                Error(p.No, p.Mnemonic + " 需要两个操作数，用逗号隔开");
                return false;
            }
            a = s.Substring(0, comma).Trim();
            b = s.Substring(comma + 1).Trim();
            if (a.Length == 0 || b.Length == 0)
            {
                Error(p.No, p.Mnemonic + " 的操作数不能为空");
                return false;
            }
            return true;
        }

        private static int FindComma(string s)
        {
            bool inQuote = false;
            for (int i = 0; i < s.Length; i++)
            {
                if (s[i] == '\'') inQuote = !inQuote;
                else if (s[i] == ',' && !inQuote) return i;
            }
            return -1;
        }

        // ------------------------------------------------------------------
        // 第二遍：生成字节
        // ------------------------------------------------------------------

        private void EmitAll(List<ParsedLine> parsed, Dictionary<int, byte> image, List<ListingLine> listing)
        {
            int lc = 0;
            foreach (ParsedLine p in parsed)
            {
                if (p.Mnemonic == null) continue;
                switch (p.Mnemonic)
                {
                    case "EQU":
                        // 第一遍已经求值并定义，这里不再处理
                        break;
                    case "ORG":
                    {
                        int value;
                        if (!TryEval(p.Operands, p.No, out value)) { lc += Math.Max(0, p.Size); break; }
                        if (value < 0 || value > 0x3FFF) { Error(p.No, "ORG 的地址超出 0..3FFFH"); lc += Math.Max(0, p.Size); break; }
                        lc = value;
                        break;
                    }
                    case "END":
                        break;
                    case "DB":
                    {
                        List<string> items;
                        if (!SplitItems(p, out items)) { lc += Math.Max(0, p.Size); break; }
                        ListingLine line = NewListing(lc, p);
                        bool bad = false;
                        for (int i = 0; i < items.Count; i++)
                        {
                            int value;
                            if (!TryEval(items[i], p.No, out value)) { bad = true; continue; }
                            if (value < -128 || value > 255) { Error(p.No, "DB 的数据 " + items[i] + " 超出字节范围"); bad = true; continue; }
                            Put(image, line, lc, (byte)(value & 0xFF));
                            lc++;
                        }
                        if (!bad) listing.Add(line);
                        continue;
                    }
                    case "DW":
                    {
                        List<string> items;
                        if (!SplitItems(p, out items)) { lc += Math.Max(0, p.Size); break; }
                        ListingLine line = NewListing(lc, p);
                        bool bad = false;
                        for (int i = 0; i < items.Count; i++)
                        {
                            int value;
                            if (!TryEval(items[i], p.No, out value)) { bad = true; continue; }
                            if (value < 0 || value > 0x3FFF) { Error(p.No, "DW 的数据 " + items[i] + " 超出 14 位地址范围"); bad = true; continue; }
                            Put(image, line, lc, (byte)(value & 0xFF));      // 低字节在前
                            Put(image, line, lc + 1, (byte)((value >> 8) & 0x3F));
                            lc += 2;
                        }
                        if (!bad) listing.Add(line);
                        continue;
                    }
                    default:
                    {
                        List<byte> bytes;
                        if (!EmitInstruction(p, out bytes)) { lc += Math.Max(0, p.Size); break; }
                        ListingLine line = NewListing(lc, p);
                        for (int i = 0; i < bytes.Count; i++)
                        {
                            Put(image, line, lc + i, bytes[i]);
                        }
                        lc += bytes.Count;
                        listing.Add(line);
                        continue;
                    }
                }
            }
        }

        private static ListingLine NewListing(int addr, ParsedLine p)
        {
            return new ListingLine { Address = addr & 0x3FFF, Source = p.Text };
        }

        private static void Put(Dictionary<int, byte> image, ListingLine line, int addr, byte value)
        {
            image[addr & 0x3FFF] = value;
            line.Bytes.Add(value);
        }

        private bool EmitInstruction(ParsedLine p, out List<byte> bytes)
        {
            bytes = new List<byte>();
            string m = p.Mnemonic;

            int op;
            if (SimpleOps.TryGetValue(m, out op))
            {
                bytes.Add((byte)op);
                return true;
            }
            if (RetOps.TryGetValue(m, out op))
            {
                bytes.Add((byte)op);
                return true;
            }
            if (m == "RST")
            {
                int n;
                if (!RequireOneOperand(p) || !TryEval(p.Operands, p.No, out n)) return false;
                if (n < 0 || n > 7) { Error(p.No, "RST 的编号只能是 0..7"); return false; }
                bytes.Add((byte)(0x05 | (n << 3)));
                return true;
            }
            if (m == "INR" || m == "DCR")
            {
                int code;
                if (!RequireOneOperand(p) || !TryRegOperand(p, p.Operands, out code)) return false;
                if (code == 0) { Error(p.No, m + " 不能用 A（编码 000 与 HLT 冲突）"); return false; }
                if (code == 7) { Error(p.No, m + " 不能用 M（内存不能加一/减一）"); return false; }
                // 00DDD000 / 00DDD001：固定尾位 INR 是 000、DCR 是 001
                bytes.Add((byte)((code << 3) | (m == "INR" ? 0x00 : 0x01)));
                return true;
            }
            if (m == "MOV")
            {
                string a, b;
                if (!SplitTwoOperands(p, out a, out b)) return false;
                int d, s;
                if (!TryRegOperand(p, a, out d) || !TryRegOperand(p, b, out s)) return false;
                if (d == 7 && s == 7) { Error(p.No, "MOV M,M 不允许（编码 11111111 是停机指令）"); return false; }
                bytes.Add((byte)(0xC0 | (d << 3) | s));
                return true;
            }
            if (m == "MVI")
            {
                string a, b;
                if (!SplitTwoOperands(p, out a, out b)) return false;
                int d;
                if (!TryRegOperand(p, a, out d)) return false;
                int n;
                if (!TryEval(b, p.No, out n)) return false;
                if (n < -128 || n > 255) { Error(p.No, "立即数 " + b + " 超出字节范围"); return false; }
                bytes.Add((byte)(0x06 | (d << 3)));
                bytes.Add((byte)(n & 0xFF));
                return true;
            }
            if (m == "IN" || m == "OUT")
            {
                int n;
                if (!RequireOneOperand(p) || !TryEval(p.Operands, p.No, out n)) return false;
                if (m == "IN")
                {
                    if (n < 0 || n > 7) { Error(p.No, "IN 的设备号只能是 0..7"); return false; }
                    bytes.Add((byte)(0x41 | (n << 1)));
                    return true;
                }
                // OUT：0..7 按 Mark-8 的三位端口号（01 01 MMM 1），8..31 按
                // Intel 手册的五位设备号（01RRMMM1，RR≠00），两者殊途同归。
                if (n < 0 || n > 31) { Error(p.No, "OUT 的设备号只能是 0..31（Mark-8 端口 0..7 或 Intel 设备 8..31）"); return false; }
                int rr = n < 8 ? 1 : (n >> 3);
                int mmm = n < 8 ? n : (n & 7);
                bytes.Add((byte)(0x40 | (rr << 4) | (mmm << 1) | 1));
                return true;
            }
            if (AluRegOps.TryGetValue(m, out op))
            {
                int code;
                if (!RequireOneOperand(p) || !TryRegOperand(p, p.Operands, out code)) return false;
                bytes.Add((byte)(0x80 | (op << 3) | code));
                return true;
            }
            if (AluImmOps.TryGetValue(m, out op))
            {
                int n;
                if (!RequireOneOperand(p) || !TryEval(p.Operands, p.No, out n)) return false;
                if (n < -128 || n > 255) { Error(p.No, "立即数 " + p.Operands + " 超出字节范围"); return false; }
                bytes.Add((byte)(0x04 | (op << 3)));
                bytes.Add((byte)(n & 0xFF));
                return true;
            }
            if (AddrOps.TryGetValue(m, out op))
            {
                int addr;
                if (!RequireOneOperand(p) || !TryEval(p.Operands, p.No, out addr)) return false;
                if (addr < 0 || addr > 0x3FFF) { Error(p.No, "地址 " + p.Operands + " 超出 14 位范围"); return false; }
                bytes.Add((byte)op);
                bytes.Add((byte)(addr & 0xFF));              // 低字节在前
                bytes.Add((byte)((addr >> 8) & 0x3F));       // 高 6 位
                return true;
            }
            Error(p.No, "'" + m + "' 不是助记符");
            return false;
        }

        private bool TryRegOperand(ParsedLine p, string token, out int code)
        {
            code = -1;
            string t = token.Trim().ToUpperInvariant();
            int c;
            if (RegCode.TryGetValue(t, out c))
            {
                code = c;
                return true;
            }
            Error(p.No, "'" + token + "' 不是寄存器（A B C D E H L M）");
            return false;
        }

        // ------------------------------------------------------------------
        // 表达式
        // ------------------------------------------------------------------

        private void Error(int line, string message)
        {
            _errors.Add("第 " + line + " 行: " + message);
        }

        private bool TryEval(string expr, int line, out int value)
        {
            value = 0;
            if (expr == null || expr.Trim().Length == 0)
            {
                Error(line, "缺表达式");
                return false;
            }
            List<Tok> toks;
            try
            {
                toks = TokenizeExpr(expr);
            }
            catch (ArgumentException ex)
            {
                Error(line, ex.Message);
                return false;
            }
            int pos = 0;
            bool ok = EvalExpr(toks, ref pos, 0, line, out value);
            if (ok && pos != toks.Count)
            {
                Error(line, "表达式 " + expr + " 里有用不上的部分");
                ok = false;
            }
            return ok;
        }

        private sealed class Tok
        {
            public int Kind;        // 0=数/符号 1=运算符 2=括号
            public string Text;
        }

        private static List<Tok> TokenizeExpr(string s)
        {
            List<Tok> toks = new List<Tok>();
            int i = 0;
            while (i < s.Length)
            {
                char c = s[i];
                if (c == ' ' || c == '\t') { i++; continue; }
                if (c == '(' || c == ')')
                {
                    toks.Add(new Tok { Kind = 2, Text = c.ToString() });
                    i++;
                    continue;
                }
                if (c == '+' || c == '-' || c == '*' || c == '/')
                {
                    toks.Add(new Tok { Kind = 1, Text = c.ToString() });
                    i++;
                    continue;
                }
                if (c == '\'')
                {
                    int end = s.IndexOf('\'', i + 1);
                    if (end < 0 || end == i + 1 || end != i + 2)
                        throw new ArgumentException("字符字面量要用两个单引号包住一个字符，如 'H'");
                    toks.Add(new Tok { Kind = 0, Text = "#" + (int)s[i + 1] });
                    i = end + 1;
                    continue;
                }
                if (char.IsDigit(c))
                {
                    int j = i;
                    while (j < s.Length && (char.IsLetterOrDigit(s[j]))) j++;
                    string raw = s.Substring(i, j - i);
                    toks.Add(new Tok { Kind = 0, Text = "#" + ParseNumber(s, raw, i) });
                    i = j;
                    continue;
                }
                if (char.IsLetter(c) || c == '_')
                {
                    int j = i;
                    while (j < s.Length && (char.IsLetterOrDigit(s[j]) || s[j] == '_')) j++;
                    toks.Add(new Tok { Kind = 0, Text = s.Substring(i, j - i).ToUpperInvariant() });
                    i = j;
                    continue;
                }
                throw new ArgumentException("表达式里有看不懂的字符 '" + c + "'");
            }
            return toks;
        }

        // 十进制；十六进制 H 后缀或 0x 前缀；八进制 O、Q 后缀或前导 0；
        // 二进制 B 后缀或 0b 前缀。返回十进制值的字符串（"#" 前缀）。
        private static string ParseNumber(string whole, string raw, int offset)
        {
            string t = raw.ToUpperInvariant();
            long v;
            if (t.EndsWith("H") && t.Length >= 2)
            {
                string body = t.Substring(0, t.Length - 1);
                if (!TryParseDigits(body, 16, out v)) Fail(whole, offset);
                return v.ToString(CultureInfo.InvariantCulture);
            }
            if (t.EndsWith("O") || t.EndsWith("Q"))
            {
                string body = t.Substring(0, t.Length - 1);
                if (!TryParseDigits(body, 8, out v)) Fail(whole, offset);
                return v.ToString(CultureInfo.InvariantCulture);
            }
            if (t.EndsWith("B") && t.Length >= 2 && IsAll(t.Substring(0, t.Length - 1), '0', '1'))
            {
                string body = t.Substring(0, t.Length - 1);
                if (!TryParseDigits(body, 2, out v)) Fail(whole, offset);
                return v.ToString(CultureInfo.InvariantCulture);
            }
            if (t.EndsWith("D") && t.Length >= 2 && IsAllDigits(t.Substring(0, t.Length - 1)))
            {
                if (!TryParseDigits(t.Substring(0, t.Length - 1), 10, out v)) Fail(whole, offset);
                return v.ToString(CultureInfo.InvariantCulture);
            }
            if (t.StartsWith("0X"))
            {
                if (!TryParseDigits(t.Substring(2), 16, out v) || t.Length == 2) Fail(whole, offset);
                return v.ToString(CultureInfo.InvariantCulture);
            }
            if (t.StartsWith("0B") && t.Length > 2)
            {
                if (!TryParseDigits(t.Substring(2), 2, out v)) Fail(whole, offset);
                return v.ToString(CultureInfo.InvariantCulture);
            }
            if (t.Length > 1 && t[0] == '0')
            {
                if (!TryParseDigits(t.Substring(1), 8, out v)) Fail(whole, offset);
                return v.ToString(CultureInfo.InvariantCulture);
            }
            if (!TryParseDigits(t, 10, out v)) Fail(whole, offset);
            return v.ToString(CultureInfo.InvariantCulture);
        }

        private static void Fail(string whole, int offset)
        {
            throw new ArgumentException("看不懂的数 '" + Snip(whole, offset) + "'");
        }

        private static string Snip(string whole, int offset)
        {
            int end = offset;
            while (end < whole.Length && !char.IsWhiteSpace(whole[end])) end++;
            return whole.Substring(offset, end - offset);
        }

        private static bool IsAll(string s, char a, char b)
        {
            if (s.Length == 0) return false;
            foreach (char c in s) if (c != a && c != b) return false;
            return true;
        }

        private static bool IsAllDigits(string s)
        {
            if (s.Length == 0) return false;
            foreach (char c in s) if (!char.IsDigit(c)) return false;
            return true;
        }

        private static bool TryParseDigits(string s, int radix, out long value)
        {
            value = 0;
            if (s.Length == 0) return false;
            foreach (char c in s)
            {
                int d = HexVal(c);
                if (d < 0 || d >= radix) return false;
                value = value * radix + d;
                if (value > 0xFFFFF) return false;
            }
            return true;
        }

        private static int HexVal(char c)
        {
            if (c >= '0' && c <= '9') return c - '0';
            if (c >= 'A' && c <= 'F') return c - 'A' + 10;
            return -1;
        }

        private bool EvalExpr(List<Tok> toks, ref int pos, int minPrec, int line, out int value)
        {
            return EvalBinary(toks, ref pos, minPrec, line, out value);
        }

        private static readonly string[] Precedence = { "OR", "AND", "+ -", "* / MOD SHR SHL" };

        private bool EvalBinary(List<Tok> toks, ref int pos, int level, int line, out int value)
        {
            value = 0;
            if (level >= Precedence.Length)
            {
                return EvalUnary(toks, ref pos, line, out value);
            }
            if (!EvalBinary(toks, ref pos, level + 1, line, out value)) return false;
            while (pos < toks.Count)
            {
                Tok t = toks[pos];
                string op = null;
                if (t.Kind == 1 && (t.Text == "+" || t.Text == "-") && level == 2) op = t.Text;
                if (t.Kind == 0 && level == 0 && t.Text == "OR") op = "OR";
                if (t.Kind == 0 && level == 1 && t.Text == "AND") op = "AND";
                if (level == 3 && ((t.Kind == 1 && (t.Text == "*" || t.Text == "/"))
                    || (t.Kind == 0 && (t.Text == "MOD" || t.Text == "SHR" || t.Text == "SHL")))) op = t.Text;
                if (op == null) return true;
                pos++;
                int rhs;
                if (!EvalBinary(toks, ref pos, level + 1, line, out rhs)) return false;
                if (op == "+") value = value + rhs;
                else if (op == "-") value = value - rhs;
                else if (op == "*") value = value * rhs;
                else if (op == "/")
                {
                    if (rhs == 0) { Error(line, "除数不能为 0"); return false; }
                    value = value / rhs;
                }
                else if (op == "MOD")
                {
                    if (rhs == 0) { Error(line, "MOD 的除数不能为 0"); return false; }
                    value = value % rhs;
                }
                else if (op == "SHR") value = Shift(value, -rhs, line);
                else if (op == "SHL") value = Shift(value, rhs, line);
                else if (op == "OR") value = value | rhs;
                else if (op == "AND") value = value & rhs;
            }
            return true;
        }

        private int Shift(int value, int amount, int line)
        {
            if (amount < -16 || amount > 16)
            {
                Error(line, "移位量太大");
                return 0;
            }
            return amount >= 0 ? value << amount : value >> (-amount);
        }

        private bool EvalUnary(List<Tok> toks, ref int pos, int line, out int value)
        {
            value = 0;
            if (pos < toks.Count && toks[pos].Kind == 1 && (toks[pos].Text == "-" || toks[pos].Text == "+"))
            {
                string sign = toks[pos].Text;
                pos++;
                int inner;
                if (!EvalUnary(toks, ref pos, line, out inner)) return false;
                value = sign == "-" ? -inner : inner;
                return true;
            }
            if (pos < toks.Count && toks[pos].Kind == 2 && toks[pos].Text == "(")
            {
                pos++;
                if (!EvalBinary(toks, ref pos, 0, line, out value)) return false;
                if (pos >= toks.Count || toks[pos].Text != ")")
                {
                    Error(line, "缺右括号");
                    return false;
                }
                pos++;
                return true;
            }
            if (pos < toks.Count && toks[pos].Kind == 0)
            {
                string text = toks[pos].Text;
                pos++;
                if (text.StartsWith("#"))
                {
                    value = (int)long.Parse(text.Substring(1), CultureInfo.InvariantCulture);
                    return true;
                }
                int v;
                if (_symbols.TryGetValue(text, out v))
                {
                    value = v;
                    return true;
                }
                Error(line, "未定义的符号 '" + text + "'");
                return false;
            }
            Error(line, "表达式在这里断了");
            return false;
        }
    }
}
