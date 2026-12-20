using System;
using System.Collections.Generic;
using System.Linq;

namespace Mark8Comic.Core.Story
{
    /// <summary>一次选项的结算结果。</summary>
    public sealed class ChoiceResult
    {
        public bool Found;
        public bool Correct;
        /// <summary>选对（或剧情类选项）后进入的页；选错时为 null。</summary>
        public string LeadsTo;
        /// <summary>选错时依次展示的岔子页；看完后回到节点的入口页。</summary>
        public IReadOnlyList<string> FeedbackPages;
        /// <summary>该选项记录的玩家标记。</summary>
        public IReadOnlyList<string> Marks;
        /// <summary>选对后解锁的知识卡（知识节点），可为 null。</summary>
        public string CardToUnlock;
    }

    /// <summary>
    /// 剧本走向的纯逻辑：给定当前页和选项算出去向。不读 JSON、不依赖 Unity。
    /// 页与节点的语义见 docs/json-schemas.md 第 1 节。
    /// </summary>
    public sealed class StoryFlow
    {
        private readonly StoryData story;
        private readonly Dictionary<string, string> entryPageOfNode;

        public StoryFlow(StoryData story)
        {
            this.story = story ?? throw new ArgumentNullException("story");
            entryPageOfNode = new Dictionary<string, string>();
            if (story.pages != null)
            {
                foreach (var pair in story.pages)
                {
                    var next = pair.Value == null ? null : pair.Value.next;
                    if (!string.IsNullOrEmpty(next) && story.nodes != null && story.nodes.ContainsKey(next))
                    {
                        entryPageOfNode[next] = pair.Key;
                    }
                }
            }
        }

        public StoryData Story { get { return story; } }

        public string StartPage { get { return story.startPage; } }

        public string EndingPage { get { return story.ending == null ? null : story.ending.page; } }

        /// <summary>按幕的顺序把所有页排成一列，这是书的页序。</summary>
        public List<string> OrderedPages()
        {
            var ordered = new List<string>();
            if (story.acts != null)
            {
                foreach (var act in story.acts)
                {
                    if (act == null || act.pages == null) continue;
                    foreach (var pageId in act.pages)
                    {
                        if (!ordered.Contains(pageId)) ordered.Add(pageId);
                    }
                }
            }
            return ordered;
        }

        public bool IsPageId(string id)
        {
            return !string.IsNullOrEmpty(id) && story.pages != null && story.pages.ContainsKey(id);
        }

        public bool IsNodeId(string id)
        {
            return !string.IsNullOrEmpty(id) && story.nodes != null && story.nodes.ContainsKey(id);
        }

        public PageData GetPage(string pageId)
        {
            PageData page;
            story.pages.TryGetValue(pageId, out page);
            return page;
        }

        public NodeData GetNode(string nodeId)
        {
            NodeData node;
            story.nodes.TryGetValue(nodeId, out node);
            return node;
        }

        public CardData GetCard(string cardId)
        {
            if (string.IsNullOrEmpty(cardId) || story.cards == null) return null;
            CardData card;
            story.cards.TryGetValue(cardId, out card);
            return card;
        }

        /// <summary>页的 next 字段原样返回；"END" 或无效 id 由调用方判断。</summary>
        public string NextOf(string pageId)
        {
            var page = GetPage(pageId);
            return page == null ? null : page.next;
        }

        /// <summary>若该页的 next 指向节点，返回节点 id；否则 null。</summary>
        public string NodeIdOn(string pageId)
        {
            var next = NextOf(pageId);
            return IsNodeId(next) ? next : null;
        }

        /// <summary>指向某节点的唯一入口页。</summary>
        public string EntryPageOf(string nodeId)
        {
            string entry;
            entryPageOfNode.TryGetValue(nodeId, out entry);
            return entry;
        }

        public string ActOf(string pageId)
        {
            var page = GetPage(pageId);
            return page == null ? null : page.act;
        }

        public string ActNameOf(string actId)
        {
            if (story.acts == null) return actId;
            foreach (var act in story.acts)
            {
                if (act != null && act.id == actId) return act.name;
            }
            return actId;
        }

        /// <summary>一幕的第一个页（章节跳转用）。</summary>
        public string FirstPageOfAct(string actId)
        {
            if (story.acts == null) return null;
            foreach (var act in story.acts)
            {
                if (act != null && act.id == actId && act.pages != null && act.pages.Count > 0)
                {
                    return act.pages[0];
                }
            }
            return null;
        }

        /// <summary>结算一个选项。剧情节点一律 Correct=true；知识节点按 correct 字段；code 节点没有选项。</summary>
        public ChoiceResult ResolveChoice(string nodeId, string optionId)
        {
            var result = new ChoiceResult();
            var node = GetNode(nodeId);
            if (node == null || node.options == null) return result;
            foreach (var option in node.options)
            {
                if (option == null || option.id != optionId) continue;
                result.Found = true;
                result.Marks = option.marks ?? new List<string>();
                if (NodeKinds.Story.Equals(node.kind, StringComparison.Ordinal))
                {
                    result.Correct = true;
                    result.LeadsTo = option.leadsTo;
                }
                else if (NodeKinds.Knowledge.Equals(node.kind, StringComparison.Ordinal))
                {
                    result.Correct = option.correct;
                    if (option.correct)
                    {
                        result.LeadsTo = option.leadsTo;
                        result.CardToUnlock = node.card;
                    }
                    else
                    {
                        result.FeedbackPages = option.feedback == null
                            ? (IReadOnlyList<string>)new List<string>()
                            : (IReadOnlyList<string>)option.feedback.pages;
                    }
                }
                return result;
            }
            return result;
        }

        /// <summary>code 节点通关后进入的页。</summary>
        public string CodeLeadTo(string nodeId)
        {
            var node = GetNode(nodeId);
            return node == null ? null : node.leadsTo;
        }

        /// <summary>按 variants 的顺序取第一个命中的 mark；都不命中用 default。</summary>
        public string EpilogueFor(ICollection<string> marks, out string matchedMark)
        {
            matchedMark = "default";
            if (story.ending == null || story.ending.epilogue == null) return string.Empty;
            var epilogue = story.ending.epilogue;
            if (marks != null && epilogue.variants != null)
            {
                foreach (var variant in epilogue.variants)
                {
                    if (variant == null) continue;
                    if (marks.Contains(variant.mark))
                    {
                        matchedMark = variant.mark;
                        return variant.text;
                    }
                }
            }
            return epilogue.@default;
        }

        /// <summary>某页解锁的知识卡列表（可为空）。</summary>
        public IReadOnlyList<string> UnlockCardsOn(string pageId)
        {
            var page = GetPage(pageId);
            if (page == null || page.unlockCards == null) return new List<string>();
            return page.unlockCards;
        }

        /// <summary>
        /// 穷举从 startPage 出发、每个错误选项至多选一次的所有路径，
        /// 检查每条路的叶子里只有结局页。返回不达结局的路径（用于测试和体检）。
        /// </summary>
        public List<List<string>> FindPathsMissingEnding()
        {
            var deadEnds = new List<List<string>>();
            Walk(StartPage, new HashSet<string>(), new List<string>(), deadEnds);
            return deadEnds;
        }

        private void Walk(string location, HashSet<string> usedWrong, List<string> trail, List<List<string>> deadEnds)
        {
            if (IsNodeId(location))
            {
                var node = GetNode(location);
                if (node == null || node.options == null || node.options.Count == 0)
                {
                    // code 节点没有选项：拼好程序就去 leadsTo
                    if (node != null && NodeKinds.Code.Equals(node.kind, StringComparison.Ordinal) && !string.IsNullOrEmpty(node.leadsTo))
                    {
                        Walk(node.leadsTo, usedWrong, Append(trail, location + "(code)"), deadEnds);
                        return;
                    }
                    deadEnds.Add(new List<string>(trail) { location + "(没有可选的选项)" });
                    return;
                }
                foreach (var option in node.options)
                {
                    if (option == null) continue;
                    var result = ResolveChoice(node.id, option.id);
                    if (result.Correct || result.LeadsTo != null)
                    {
                        Walk(result.LeadsTo, new HashSet<string>(usedWrong),
                            Append(trail, node.id + ":" + option.id), deadEnds);
                    }
                    else
                    {
                        var key = node.id + ">" + option.id;
                        if (usedWrong.Contains(key))
                        {
                            // 同一个错误选项选第二圈只是原地循环，不算一条独立的路径。
                            continue;
                        }
                        var nextUsed = new HashSet<string>(usedWrong) { key };
                        // 岔子页走完回到节点；节点的选项重新出现。
                        Walk(location, nextUsed, Append(trail, node.id + ":" + option.id + "(错)"), deadEnds);
                    }
                }
                return;
            }

            // 页：next 指向页、节点或 END。
            if (location == "END" || location == EndingPage)
            {
                if (location != EndingPage)
                {
                    deadEnds.Add(new List<string>(trail) { "END(不是结局页)" });
                }
                return;
            }
            var next = NextOf(location);
            if (string.IsNullOrEmpty(next))
            {
                deadEnds.Add(new List<string>(trail) { location + "(next 为空)" });
                return;
            }
            trail.Add(location);
            if (IsPageId(next) || IsNodeId(next))
            {
                Walk(next, usedWrong, trail, deadEnds);
            }
            else
            {
                deadEnds.Add(new List<string>(trail) { location + ">(悬空的 next: " + next + ")" });
            }
            trail.RemoveAt(trail.Count - 1);
        }

        private static List<string> Append(List<string> trail, string item)
        {
            var copy = new List<string>(trail) { item };
            return copy;
        }
    }
}
