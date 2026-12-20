using System;
using System.Collections.Generic;

namespace Mark8Comic.Core.Programs
{
    /// <summary>program/program.json 的顶层。字段与 docs/json-schemas.md 第 4 节一一对应。</summary>
    public sealed class ProgramSet
    {
        public int schemaVersion;
        public List<ProgramData> programs = new List<ProgramData>();

        public ProgramData Find(string id)
        {
            if (string.IsNullOrEmpty(id) || programs == null) return null;
            foreach (var program in programs)
            {
                if (program != null && program.id == id) return program;
            }
            return null;
        }
    }

    /// <summary>模拟器和电传的目标参数：Mark-8 的 500 kHz 时钟、8008、110 波特电传。</summary>
    public sealed class ProgramTarget
    {
        public string cpu;
        public double clockHz = 500000;
        public int clocksPerState = 2;
        public int memoryBytes = 4096;
        public int ttyBaud = 110;
        public int ttyDataPort = 3;
        public int ttyDataBit = 0;
        public int ttyIdleLevel = 1;
        public double maxRunSeconds = 30;

        public Runtime8008.RunTarget ToRunTarget()
        {
            return new Runtime8008.RunTarget
            {
                ClockHz = clockHz,
                ClocksPerState = clocksPerState,
                MemoryBytes = memoryBytes,
                TtyBaud = ttyBaud,
                TtyOutPort = ttyDataPort,
                TtyOutBit = ttyDataBit,
                TtyIdleLevel = ttyIdleLevel,
                MaxSeconds = maxRunSeconds,
            };
        }
    }

    /// <summary>已经给好、不由玩家拼的一段源码。where 是 "head"（排在槽位前面）或 "tail"（排在后面）。</summary>
    public sealed class GivenBlock
    {
        public string id;
        public string title;
        public List<string> asm = new List<string>();
        public string note;
        public string where = "head";

        public bool IsTail
        {
            get { return string.Equals(where, "tail", StringComparison.OrdinalIgnoreCase); }
        }
    }

    public sealed class SlotOption
    {
        public string id;
        public List<string> asm = new List<string>();
        public bool correct;
        /// <summary>按钮上的白话说明（可选）。没有就只显示 asm。</summary>
        public string label;
        /// <summary>选对后的说明。</summary>
        public string explain;
        /// <summary>为什么不对，以及电传上会看到什么。</summary>
        public string why;

        public string DisplayLabel
        {
            get { return string.IsNullOrEmpty(label) ? string.Join(" ", asm.ToArray()) : label; }
        }
    }

    /// <summary>一个待拼的行：goal 是这一行要做到什么，pre 是它前面固定不变的行。</summary>
    public sealed class SlotData
    {
        public string id;
        public string goal;
        public string hint;
        public List<string> pre = new List<string>();
        public List<SlotOption> options = new List<SlotOption>();

        public SlotOption FindOption(string optionId)
        {
            if (string.IsNullOrEmpty(optionId) || options == null) return null;
            foreach (var option in options)
            {
                if (option != null && option.id == optionId) return option;
            }
            return null;
        }

        public SlotOption CorrectOption
        {
            get
            {
                foreach (var option in options ?? new List<SlotOption>())
                {
                    if (option != null && option.correct) return option;
                }
                return null;
            }
        }
    }

    public sealed class ProgramData
    {
        public string id;
        public string title;
        public ProgramTarget target;
        public List<GivenBlock> given = new List<GivenBlock>();
        public List<SlotData> slots = new List<SlotData>();
        public string successOutput;

        public ProgramData()
        {
            target = new ProgramTarget();
        }

        public SlotData FindSlot(string slotId)
        {
            if (string.IsNullOrEmpty(slotId) || slots == null) return null;
            foreach (var slot in slots)
            {
                if (slot != null && slot.id == slotId) return slot;
            }
            return null;
        }

        /// <summary>
        /// 按约定的行序拼出交给汇编器的完整源码：head 块 → 各槽位（pre 行 + 选中的 asm 行）→ tail 块。
        /// picks 是 槽位 id → 选项 id；没选的槽位什么都不出。
        /// </summary>
        public List<string> ComposeSources(IDictionary<string, string> picks)
        {
            var lines = new List<string>();
            AppendBlocks(lines, false);
            foreach (var slot in slots ?? new List<SlotData>())
            {
                if (slot == null) continue;
                if (slot.pre != null) lines.AddRange(slot.pre);
                SlotOption option = null;
                string optionId;
                if (picks != null && picks.TryGetValue(slot.id, out optionId)) option = slot.FindOption(optionId);
                if (option != null && option.asm != null) lines.AddRange(option.asm);
            }
            AppendBlocks(lines, true);
            return lines;
        }

        public List<string> WithSuppliedBlocks(IEnumerable<string> mainProgram)
        {
            var lines = new List<string>();
            AppendBlocks(lines, false, skipComments: true);
            lines.AddRange(mainProgram);
            AppendBlocks(lines, true);
            return lines;
        }

        private void AppendBlocks(List<string> lines, bool tail, bool skipComments = false)
        {
            foreach (var block in given ?? new List<GivenBlock>())
            {
                if (block == null || block.IsTail != tail) continue;
                if (block.asm == null) continue;
                foreach (var line in block.asm)
                {
                    if (skipComments && (string.IsNullOrWhiteSpace(line) || line.TrimStart().StartsWith(";", StringComparison.Ordinal))) continue;
                    lines.Add(line);
                }
            }
        }

        /// <summary>检查这份程序数据能不能用：每个槽位恰好一个正确选项、选项各带源码等。返回问题的列表，空的就是没问题。</summary>
        public List<string> Validate()
        {
            var problems = new List<string>();
            if (target == null) problems.Add("programs[" + id + "].target 缺失");
            if (string.IsNullOrEmpty(successOutput)) problems.Add("programs[" + id + "].successOutput 缺失");
            if (slots == null || slots.Count == 0)
            {
                problems.Add("programs[" + id + "].slots 缺失");
                return problems;
            }
            var slotIds = new HashSet<string>();
            foreach (var slot in slots)
            {
                if (slot == null || string.IsNullOrEmpty(slot.id))
                {
                    problems.Add("programs[" + id + "] 有没有 id 的槽位");
                    continue;
                }
                if (!slotIds.Add(slot.id)) problems.Add("槽位 id 重复：" + slot.id);
                int correct = 0;
                var optionIds = new HashSet<string>();
                foreach (var option in slot.options ?? new List<SlotOption>())
                {
                    if (option == null || string.IsNullOrEmpty(option.id))
                    {
                        problems.Add("槽位 " + slot.id + " 有没有 id 的选项");
                        continue;
                    }
                    if (!optionIds.Add(option.id)) problems.Add("槽位 " + slot.id + " 的选项 id 重复：" + option.id);
                    if (option.asm == null || option.asm.Count == 0)
                        problems.Add("选项 " + slot.id + "/" + option.id + " 没有 asm");
                    if (option.correct) correct++;
                }
                if (optionIds.Count < 2) problems.Add("槽位 " + slot.id + " 至少要两个选项");
                if (correct != 1) problems.Add("槽位 " + slot.id + " 必须恰好一个 correct 为 true 的选项，实际 " + correct);
            }
            foreach (var block in given ?? new List<GivenBlock>())
            {
                if (block != null && block.asm == null) problems.Add("given 块 " + block.id + " 没有 asm");
            }
            return problems;
        }
    }
}
