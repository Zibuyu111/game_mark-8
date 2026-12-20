using System;
using System.Collections.Generic;

namespace Mark8Comic.Core.Programs
{
    /// <summary>
    /// 一个 code 节点上玩家的拼装进度：哪些槽位已经选对。只记选对的；选错的不留痕迹，
    /// 玩家接着选，没有死路。不读 JSON、不依赖 Unity。
    /// </summary>
    public sealed class ProgramPuzzle
    {
        private readonly ProgramData program;
        private readonly Dictionary<string, string> picks = new Dictionary<string, string>();
        private readonly HashSet<string> wrongTries = new HashSet<string>();
        private int attempts;

        public ProgramPuzzle(ProgramData program)
        {
            this.program = program ?? throw new ArgumentNullException("program");
        }

        public ProgramData Program
        {
            get { return program; }
        }

        /// <summary>选对的总次数（含重复点已经选对的槽位）。</summary>
        public int Attempts
        {
            get { return attempts; }
        }

        /// <summary>选错的次数。</summary>
        public int WrongCount
        {
            get { return wrongTries.Count; }
        }

        public IDictionary<string, string> Picks
        {
            get { return picks; }
        }

        public bool IsSlotFilled(string slotId)
        {
            return picks.ContainsKey(slotId);
        }

        public string ChoiceFor(string slotId)
        {
            string optionId;
            return picks.TryGetValue(slotId, out optionId) ? optionId : null;
        }

        public int FilledCount
        {
            get
            {
                int n = 0;
                foreach (var slot in program.slots ?? new List<SlotData>())
                {
                    if (slot != null && picks.ContainsKey(slot.id)) n++;
                }
                return n;
            }
        }

        /// <summary>每个槽位都选对了。</summary>
        public bool IsComplete
        {
            get { return FilledCount == (program.slots ?? new List<SlotData>()).Count && FilledCount > 0; }
        }

        /// <summary>按顺序第一个还没选对的槽位；都选完了是 null。</summary>
        public SlotData NextUnfilledSlot
        {
            get
            {
                foreach (var slot in program.slots ?? new List<SlotData>())
                {
                    if (slot != null && !picks.ContainsKey(slot.id)) return slot;
                }
                return null;
            }
        }

        /// <summary>选一个选项。返回 1 选对、0 选错、-1 这个槽位或选项不存在。已经选对的槽位不能再改。</summary>
        public int Choose(string slotId, string optionId)
        {
            var slot = program.FindSlot(slotId);
            if (slot == null) return -1;
            var option = slot.FindOption(optionId);
            if (option == null) return -1;
            attempts++;
            if (option.correct)
            {
                picks[slotId] = optionId;
                return 1;
            }
            wrongTries.Add(slotId + ">" + optionId);
            return 0;
        }

        /// <summary>从存档恢复：只收下“这个槽位里确实有、而且是对的”的选项。</summary>
        public void Restore(IDictionary<string, string> saved)
        {
            if (saved == null) return;
            foreach (var pair in saved)
            {
                var slot = program.FindSlot(pair.Key);
                var option = slot == null ? null : slot.FindOption(pair.Value);
                if (option != null && option.correct) picks[pair.Key] = pair.Value;
            }
        }

        public List<string> ComposeSources()
        {
            return program.ComposeSources(picks);
        }
    }
}
