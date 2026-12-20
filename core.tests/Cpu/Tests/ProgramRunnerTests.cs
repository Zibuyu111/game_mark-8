using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Mark8Comic.Core.Runtime8008;

namespace Mark8Comic.Core.Tests
{
    // 程序运行器用例：端到端跑一个会打字的小程序，再读 program/program.json
    // 验证"全对打得出 HELLO WORLD、任一槽位选错就打不出"。
    //
    // 源码拼接顺序（与 Unity 面板的约定一致，见 program.json 的 note）：
    //   given 里 where 为 "head" 的块（按数组顺序）
    //   → 各槽位（按数组顺序，先拼槽位的 pre 行，再拼选中选项的 asm 行）
    //   → given 里 where 为 "tail" 的块（按数组顺序）。
    internal static class ProgramRunnerTests
    {
        private static void Assert(bool cond, string what)
        {
            if (!cond) throw new Exception(what);
        }

        private static void AssertEq(double actual, double expected, string what)
        {
            if (Math.Abs(actual - expected) > 0.5) throw new Exception(what + "：期望 " + expected + "，实际 " + actual);
        }

        // 找到仓库根下的 program/program.json（测试的工作目录可能是工程目录）
        private static string FindProgramJson()
        {
            for (string dir = AppContext.BaseDirectory; dir != null; dir = Path.GetDirectoryName(dir))
            {
                string candidate = Path.Combine(dir, "program", "program.json");
                if (File.Exists(candidate)) return candidate;
                string candidate2 = Path.Combine(dir, "program.json");
                if (File.Exists(candidate2) && Path.GetFileName(dir) == "program") return candidate2;
            }
            throw new Exception("找不到 program/program.json（从 " + AppContext.BaseDirectory + " 向上找）");
        }

        // ---------- 端到端：一个自足的小程序 ----------

        [CoreTest]
        public static void EndToEndProgramPrintsTwoChars()
        {
            List<string> source = new List<string>();
            source.Add("        MVI A,'A'");     // 主程序在前
            source.Add("        CALL TTYOUT");
            source.Add("        MVI A,'B'");
            source.Add("        CALL TTYOUT");
            source.Add("        HLT");
            source.AddRange(TtyOutLines());      // 子程序跟在后面

            RunTarget target = new RunTarget();
            RunResult r = ProgramRunner.Run(source, target);
            Assert(r.Assembled, "汇编要成功：" + string.Join("; ", r.AsmErrors));
            Assert(r.Ran, "要跑起来");
            Assert(r.Halted, "要执行到停机");
            Assert(r.Output == "AB", "电传打出 AB，实际 '" + r.Output + "'");
            AssertEq(r.FramingErrors, 0, "无帧错误");
            Assert(r.MeasuredBaud > 100 && r.MeasuredBaud < 120, "实测波特率在 100..120：实际 " + r.MeasuredBaud);
            Assert(r.SimulatedSeconds > 0 && r.SimulatedSeconds < 30, "仿真时间合理：" + r.SimulatedSeconds);
            Assert(r.Instructions > 0, "有指令计数");
            Assert(r.AsmErrors != null && r.AsmErrors.Length == 0, "无汇编错误");
        }

        [CoreTest]
        public static void AssemblyFailureIsReportedNotRun()
        {
            List<string> source = new List<string>();
            source.Add("      JNZ NOWHERE");
            source.AddRange(TtyOutLines());
            source.Add("      HLT");

            RunResult r = ProgramRunner.Run(source, new RunTarget());
            Assert(!r.Assembled, "汇编要失败");
            Assert(r.AsmErrors.Length > 0 && r.AsmErrors[0].Contains("第 1 行"), "错误带行号");
            Assert(!r.Ran, "没有跑起来");
            Assert(r.Output == "", "没有输出");
        }

        [CoreTest]
        public static void UnreachableProgramHitsTheTimeBudget()
        {
            // 0000: JMP 0 死循环，不会停机，预算到了就停
            List<string> source = new List<string> { "      JMP 0" };
            RunTarget target = new RunTarget();
            target.MaxSeconds = 0.02; // 5000 个状态，几条指令的事
            RunResult r = ProgramRunner.Run(source, target);
            Assert(r.Assembled && r.Ran, "跑起来了");
            Assert(!r.Halted, "死循环不会停机");
            Assert(r.Output == "", "没有输出");
            Assert(r.SimulatedSeconds >= 0.02 * 0.9, "仿真时间约等于预算：" + r.SimulatedSeconds);
        }

        // ---------- program/program.json 的用例 ----------

        private sealed class ProgramFile
        {
            public string SuccessOutput;
            public List<string> HeadLines;
            public List<string> TailLines;
            public List<string> SlotIds;
            public List<string> CorrectAsm;                 // 每槽正确选项的行
            public List<List<string[]>> WrongAsmPerSlot;    // 每槽的 [ {asm 行数组}, ... ]
        }

        private static ProgramFile LoadProgramFile()
        {
            string path = FindProgramJson();
            using (JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path)))
            {
                JsonElement prog = doc.RootElement.GetProperty("programs")[0];
                ProgramFile pf = new ProgramFile();
                pf.SuccessOutput = prog.GetProperty("successOutput").GetString();
                pf.HeadLines = new List<string>();
                pf.TailLines = new List<string>();
                foreach (JsonElement g in prog.GetProperty("given").EnumerateArray())
                {
                    string where = g.TryGetProperty("where", out JsonElement w) ? w.GetString() : "head";
                    List<string> sink = where == "tail" ? pf.TailLines : pf.HeadLines;
                    foreach (JsonElement line in g.GetProperty("asm").EnumerateArray()) sink.Add(line.GetString());
                }
                pf.SlotIds = new List<string>();
                pf.CorrectAsm = new List<string>();
                pf.WrongAsmPerSlot = new List<List<string[]>>();
                foreach (JsonElement slot in prog.GetProperty("slots").EnumerateArray())
                {
                    pf.SlotIds.Add(slot.GetProperty("id").GetString());
                    List<string[]> wrong = new List<string[]>();
                    foreach (JsonElement opt in slot.GetProperty("options").EnumerateArray())
                    {
                        List<string> lines = new List<string>();
                        foreach (JsonElement line in opt.GetProperty("asm").EnumerateArray()) lines.Add(line.GetString());
                        if (opt.TryGetProperty("correct", out JsonElement c) && c.GetBoolean())
                        {
                            pf.CorrectAsm.Add(string.Join("\n", lines));
                        }
                        else
                        {
                            wrong.Add(lines.ToArray());
                        }
                    }
                    pf.WrongAsmPerSlot.Add(wrong);
                }
                return pf;
            }
        }

        private static List<string> BuildSource(int? wrongSlot, string[] wrongLines)
        {
            ProgramFile pf = _pf;
            List<string> source = new List<string>();
            source.AddRange(pf.HeadLines);
            for (int i = 0; i < pf.CorrectAsm.Count; i++)
            {
                if (wrongSlot.HasValue && wrongSlot.Value == i)
                {
                    source.AddRange(wrongLines);
                }
                else
                {
                    foreach (string line in pf.CorrectAsm[i].Split('\n')) source.Add(line);
                }
            }
            source.AddRange(pf.TailLines);
            return source;
        }

        private static ProgramFile _pf;

        [CoreTest]
        public static void ProgramJsonAllCorrectSlotsPrintSuccessOutput()
        {
            _pf = LoadProgramFile();
            List<string> source = BuildSource(null, null);
            RunTarget target = new RunTarget();
            RunResult r = ProgramRunner.Run(source, target);
            Assert(r.Assembled, "全对源码要汇编成功：" + string.Join("; ", r.AsmErrors));
            Assert(r.Ran && r.Halted, "跑完并停机");
            Assert(r.Output == _pf.SuccessOutput,
                "全对时电传要打出 '" + _pf.SuccessOutput + "'，实际 '" + r.Output + "'");
            Assert(r.FramingErrors == 0, "无帧错误");
            Assert(r.MeasuredBaud > 100 && r.MeasuredBaud < 120, "实测波特率要在 100..120 之间：实际 " + r.MeasuredBaud);
        }

        [CoreTest]
        public static void ProgramJsonEveryWrongOptionFailsToPrintSuccessOutput()
        {
            _pf = LoadProgramFile();
            for (int slot = 0; slot < _pf.CorrectAsm.Count; slot++)
            {
                foreach (string[] wrongLines in _pf.WrongAsmPerSlot[slot])
                {
                    List<string> source = BuildSource(slot, wrongLines);
                    RunResult r = ProgramRunner.Run(source, new RunTarget());
                    Assert(r.Assembled,
                        "槽位 " + _pf.SlotIds[slot] + " 的错误选项也必须能汇编通过：" +
                        string.Join("; ", r.AsmErrors ?? new string[0]));
                    Assert(r.Output != _pf.SuccessOutput,
                        "槽位 " + _pf.SlotIds[slot] + " 选错时不能打出 HELLO WORLD，实际 '" + r.Output + "'");
                }
            }
        }

        // 端到端小程序用的电传子程序（与 program.json 的 TTYOUT 相同）
        private static string[] TtyOutLines()
        {
            return new string[]
            {
                "TTYOUT: MOV C,A",
                "        ANI 0FEH",
                "        OUT 3",
                "        CALL BITDLY",
                "        MVI E,8",
                "TTYOL:  MOV A,C",
                "        RRC",
                "        MOV C,A",
                "        MVI A,0",
                "        JNC TTYO1",
                "        ORI 1",
                "TTYO1:  OUT 3",
                "        CALL BITDLY",
                "        DCR E",
                "        JNZ TTYOL",
                "        MVI A,1",
                "        OUT 3",
                "        CALL BITDLY",
                "        CALL BITDLY",
                "        RET",
                "BITDLY: MVI D,119",
                "BDL:    INR D",
                "        JNZ BDL",
                "        RET"
            };
        }
    }
}
