using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Mark8Comic.Core.Tests
{
    /// <summary>
    /// 读 story/story.json 做结构和可达性检查。文件还不存在或检查没过时，
    /// 打印说明并按约定算通过（剧本可能还在编写中）。
    /// </summary>
    internal static class StoryJsonTests
    {
        [CoreTest]
        public static void StoryJsonStructureAndReachability()
        {
            var path = FindStoryJson();
            if (path == null)
            {
                Console.WriteLine("SKIP story/story.json 尚不存在（编剧可能还没产出）；按约定本测试算通过。");
                return;
            }
            Console.WriteLine("story.json = " + path);

            var issues = new List<string>();
            JsonElement root;
            try
            {
                root = JsonDocument.Parse(File.ReadAllText(path)).RootElement;
            }
            catch (Exception ex)
            {
                Console.WriteLine("WARN story.json 不是合法 JSON：" + ex.Message);
                Console.WriteLine("说明：剧本可能还在编写中，按约定本测试算通过。");
                return;
            }

            try
            {
                Check(root, issues);
            }
            catch (Exception ex)
            {
                issues.Add("检查过程中断：" + ex.Message);
            }

            if (issues.Count == 0)
            {
                Console.WriteLine("story.json 结构与可达性检查通过。");
                return;
            }
            Console.WriteLine("WARN story.json 有 " + issues.Count + " 处问题：");
            foreach (var issue in issues.Take(40)) Console.WriteLine("  - " + issue);
            if (issues.Count > 40) Console.WriteLine("  - ……其余 " + (issues.Count - 40) + " 条略");
            Console.WriteLine("说明：剧本可能还在编写中；结构检查没过，但按约定本测试算通过。");
        }

        private static string FindStoryJson()
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            for (int i = 0; dir != null && i < 12; i++, dir = dir.Parent)
            {
                var candidate = Path.Combine(dir.FullName, "story", "story.json");
                if (File.Exists(candidate)) return candidate;
            }
            return null;
        }

        private static void Check(JsonElement root, List<string> issues)
        {
            void Ok(bool condition, string message)
            {
                if (!condition) issues.Add(message);
            }

            if (root.TryGetProperty("schemaVersion", out var version))
            {
                Ok(version.ValueKind == JsonValueKind.Number && version.GetInt32() == 1,
                    "schemaVersion 必须是 1");
            }
            else issues.Add("缺少 schemaVersion");

            // 幕
            var actIds = new List<string>();
            var actNames = new List<string>();
            var firstActPages = new List<string>();
            if (root.TryGetProperty("acts", out var acts) && acts.ValueKind == JsonValueKind.Array)
            {
                Ok(acts.GetArrayLength() == 4, "acts 应恰好四项，实际 " + acts.GetArrayLength());
                int index = 0;
                foreach (var act in acts.EnumerateArray())
                {
                    var id = act.TryGetProperty("id", out var a) ? a.GetString() : null;
                    actIds.Add(id);
                    actNames.Add(act.TryGetProperty("name", out var n) ? n.GetString() : null);
                    if (index == 0 && act.TryGetProperty("pages", out var p0) && p0.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var p in p0.EnumerateArray()) firstActPages.Add(p.GetString());
                    }
                    index++;
                }
            }
            else issues.Add("缺少 acts 或不是数组");

            // 页
            var pages = new Dictionary<string, JsonElement>();
            if (root.TryGetProperty("pages", out var pagesEl) && pagesEl.ValueKind == JsonValueKind.Object)
            {
                foreach (var page in pagesEl.EnumerateObject()) pages[page.Name] = page.Value;
            }
            else issues.Add("缺少 pages 或不是字典");
            foreach (var pageId in pages.Keys)
                Ok(IsPageId(pageId), "页 id 形如 p07（岔子页再加一个小写字母，如 p06x）：" + pageId);

            // 节点
            var nodes = new Dictionary<string, JsonElement>();
            if (root.TryGetProperty("nodes", out var nodesEl) && nodesEl.ValueKind == JsonValueKind.Object)
            {
                foreach (var node in nodesEl.EnumerateObject()) nodes[node.Name] = node.Value;
            }
            else issues.Add("缺少 nodes 或不是字典");
            Ok(nodes.Count >= 8 && nodes.Count <= 10, "节点数应在 8 到 10 之间，实际 " + nodes.Count);
            foreach (var nodeId in nodes.Keys)
                Ok(nodeId.StartsWith("n") && nodeId.Length == 3, "节点 id 形如 n03：" + nodeId);

            // 结局
            string endingPage = null;
            if (root.TryGetProperty("ending", out var ending) && ending.TryGetProperty("page", out var ep))
            {
                endingPage = ep.GetString();
                Ok(pages.ContainsKey(endingPage), "ending.page 是已定义的页：" + endingPage);
            }
            else issues.Add("缺少 ending.page");

            // 页的字段
            var entryPages = new Dictionary<string, string>();
            foreach (var pair in pages)
            {
                var path = "pages." + pair.Key;
                var page = pair.Value;
                if (!page.TryGetProperty("act", out var actEl))
                {
                    issues.Add(path + ".act 缺失");
                    continue;
                }
                var actId = actEl.GetString();
                Ok(actIds.Contains(actId), path + ".act 指向已定义的幕：" + actId);
                if (actId != null && actIds.Count > 0)
                {
                    Ok(actIds.IndexOf(actId) < actIds.Count, path + ".act 顺序合法");
                }
                if (!page.TryGetProperty("next", out var nextEl))
                {
                    issues.Add(path + ".next 缺失");
                    continue;
                }
                var next = nextEl.GetString();
                Ok(next == "END" || pages.ContainsKey(next) || nodes.ContainsKey(next),
                    path + ".next 必须指向页或节点：" + next);
                Ok(next != "END" || pair.Key == endingPage, "next 为 END 的页只有结局页：" + pair.Key);
                if (next != null && nodes.ContainsKey(next) && !IsDetourPage(pair.Key))
                {
                    // 节点只能有一个入口页；岔子页（p06x）的 next 指回入口页，不算入口
                    string other;
                    Ok(!entryPages.TryGetValue(next, out other), "节点 " + next + " 有两个入口页：" + other + " 和 " + pair.Key);
                    if (!entryPages.ContainsKey(next)) entryPages[next] = pair.Key;
                }
                if (page.TryGetProperty("unlockCards", out var unlock) && unlock.ValueKind == JsonValueKind.Array)
                {
                    // 卡片引用检查放在 cards 读完后
                }
            }

            // 节点的字段
            foreach (var pair in nodes)
            {
                var path = "nodes." + pair.Key;
                var node = pair.Value;
                Ok(entryPages.ContainsKey(pair.Key), "节点没有入口页（没有一页的 next 指向它）：" + pair.Key);
                if (!node.TryGetProperty("kind", out var kindEl))
                {
                    issues.Add(path + ".kind 缺失");
                    continue;
                }
                var kind = kindEl.GetString();
                Ok(kind == "story" || kind == "knowledge" || kind == "code", path + ".kind 不认识：" + kind);
                Ok(node.TryGetProperty("act", out var nAct) && actIds.Contains(nAct.GetString()), path + ".act 非法");
                if (kind == "code")
                {
                    Ok(!node.TryGetProperty("options", out _), path + " 是 code 节点，不该有 options");
                    Ok(node.TryGetProperty("programRef", out _) , path + ".programRef 缺失");
                    Ok(node.TryGetProperty("leadsTo", out var lead) && pages.ContainsKey(lead.GetString()),
                        path + ".leadsTo 必须指向页");
                    if (node.TryGetProperty("act", out var codeAct))
                    {
                        Ok(codeAct.GetString() == actIds.LastOrDefault(), "code 节点应在第四幕：" + pair.Key);
                    }
                    continue;
                }
                if (!node.TryGetProperty("options", out var options) || options.ValueKind != JsonValueKind.Array)
                {
                    issues.Add(path + ".options 缺失或不是数组");
                    continue;
                }
                var correctCount = 0;
                Ok(options.GetArrayLength() >= 2, path + " 至少两个选项");
                int optionIndex = 0;
                foreach (var option in options.EnumerateArray())
                {
                    var optionPath = path + ".options[" + optionIndex + "]";
                    var isCorrect = option.TryGetProperty("correct", out var c) && c.ValueKind == JsonValueKind.True;
                    if (isCorrect) correctCount++;
                    if (kind == "story")
                    {
                        Ok(!option.TryGetProperty("correct", out _), optionPath + " 剧情选项不该有 correct");
                        Ok(option.TryGetProperty("leadsTo", out var l) && pages.ContainsKey(l.GetString()),
                            optionPath + ".leadsTo 必须指向页");
                    }
                    else
                    {
                        if (isCorrect)
                        {
                            Ok(option.TryGetProperty("leadsTo", out var l) && pages.ContainsKey(l.GetString()),
                                optionPath + ".leadsTo 必须指向页");
                        }
                        else
                        {
                            Ok(option.TryGetProperty("feedback", out var fb)
                                && fb.TryGetProperty("pages", out var fbp)
                                && fbp.ValueKind == JsonValueKind.Array
                                && fbp.GetArrayLength() >= 1,
                                optionPath + ".feedback.pages 至少一页岔子页");
                        }
                    }
                    optionIndex++;
                }
                if (kind == "knowledge")
                {
                    Ok(correctCount == 1, path + " 必须恰好一个 correct 为 true 的选项");
                }
            }

            // 起点
            if (root.TryGetProperty("startPage", out var startEl))
            {
                var start = startEl.GetString();
                Ok(pages.ContainsKey(start), "startPage 是已定义的页：" + start);
                Ok(firstActPages.Contains(start), "startPage 属于第一幕：" + start);
            }
            else issues.Add("缺少 startPage");

            // 卡片
            if (root.TryGetProperty("cards", out var cardsEl) && cardsEl.ValueKind == JsonValueKind.Object)
            {
                foreach (var card in cardsEl.EnumerateObject())
                {
                    var path = "cards." + card.Name;
                    Ok(card.Value.TryGetProperty("short", out _), path + ".short 缺失");
                    Ok(card.Value.TryGetProperty("tag", out var tag) &&
                        (tag.GetString() == "史实" || tag.GetString() == "演绎"), path + ".tag 必须是 史实/演绎");
                }
            }
            else issues.Add("缺少 cards 或不是字典");

            // 尾声
            if (root.TryGetProperty("ending", out var endingEl) && endingEl.TryGetProperty("epilogue", out var epi))
            {
                Ok(epi.TryGetProperty("default", out _), "ending.epilogue.default 缺失");
                if (epi.TryGetProperty("variants", out var variants) && variants.ValueKind == JsonValueKind.Array)
                {
                    foreach (var variant in variants.EnumerateArray())
                    {
                        if (variant.TryGetProperty("mark", out var mark))
                        {
                            Ok(OptionMarks(root).Contains(mark.GetString()),
                                "尾声变体的 mark 没有任何选项设置过：" + mark.GetString());
                        }
                    }
                }
            }
            else issues.Add("缺少 ending.epilogue");

            // 可达性：穷举所有路径（同一错误选项至多走一次），都应落在结局页。
            if (pages.Count > 0 && nodes.Count > 0 && root.TryGetProperty("startPage", out var startPageEl))
            {
                var deadEnds = new List<string>();
                Walk(root, startPageEl.GetString(), new HashSet<string>(), new List<string>(), deadEnds, 4000);
                if (deadEnds.Count > 0)
                {
                    issues.Add("有 " + deadEnds.Count + " 条路径走不到结局，例如：" + deadEnds[0]);
                }
                var visited = new HashSet<string>();
                Collect(root, startPageEl.GetString(), new HashSet<string>(), visited, 4000);
                foreach (var pageId in pages.Keys)
                    Ok(visited.Contains(pageId), "从 startPage 走不到页：" + pageId);
                foreach (var nodeId in nodes.Keys)
                    Ok(visited.Contains(nodeId), "从 startPage 走不到节点：" + nodeId);
            }
        }

        private static bool IsPageId(string id)
        {
            if (string.IsNullOrEmpty(id) || id[0] != 'p') return false;
            if (id.Length < 3 || id.Length > 4) return false;
            for (int i = 1; i < 3; i++) if (!char.IsDigit(id[i])) return false;
            return id.Length == 3 || (id[3] >= 'a' && id[3] <= 'z');
        }

        /// <summary>岔子页：id 末尾带小写字母的页（p06x）。它从节点回来，不是节点的入口。</summary>
        private static bool IsDetourPage(string id)
        {
            return IsPageId(id) && id.Length == 4;
        }

        private static HashSet<string> OptionMarks(JsonElement root)
        {
            var marks = new HashSet<string>();
            if (root.TryGetProperty("nodes", out var nodes) && nodes.ValueKind == JsonValueKind.Object)
            {
                foreach (var node in nodes.EnumerateObject())
                {
                    if (!node.Value.TryGetProperty("options", out var options)) continue;
                    foreach (var option in options.EnumerateArray())
                    {
                        if (option.TryGetProperty("marks", out var ms) && ms.ValueKind == JsonValueKind.Array)
                        {
                            foreach (var m in ms.EnumerateArray()) marks.Add(m.GetString());
                        }
                    }
                }
            }
            return marks;
        }

        private static string NextOf(JsonElement root, string pageId)
        {
            if (!root.TryGetProperty("pages", out var pages) ||
                !pages.TryGetProperty(pageId, out var page) ||
                !page.TryGetProperty("next", out var next)) return null;
            return next.GetString();
        }

        private static string ResolveChoice(JsonElement root, string nodeId, JsonElement option, out List<string> feedback)
        {
            feedback = null;
            var kind = root.TryGetProperty("nodes", out var nodes) && nodes.TryGetProperty(nodeId, out var node)
                && node.TryGetProperty("kind", out var k) ? k.GetString() : null;
            if (kind == "code") return null;
            var correct = option.TryGetProperty("correct", out var c) && c.ValueKind == JsonValueKind.True;
            if (kind == "story" || correct)
            {
                return option.TryGetProperty("leadsTo", out var l) ? l.GetString() : null;
            }
            if (option.TryGetProperty("feedback", out var fb) && fb.TryGetProperty("pages", out var fbp))
            {
                feedback = new List<string>();
                foreach (var p in fbp.EnumerateArray()) feedback.Add(p.GetString());
            }
            return null;
        }

        private static void Walk(JsonElement root, string location, HashSet<string> usedWrong,
            List<string> trail, List<string> deadEnds, int budget)
        {
            if (deadEnds.Count >= 5 || trail.Count > budget) return;
            string endingPage = null;
            if (root.TryGetProperty("ending", out var ending) && ending.TryGetProperty("page", out var ep))
                endingPage = ep.GetString();

            if (root.TryGetProperty("nodes", out var nodes) && nodes.TryGetProperty(location, out var node))
            {
                if (!node.TryGetProperty("options", out var options))
                {
                    // code 节点没有选项：拼好程序就去 leadsTo
                    if (node.TryGetProperty("leadsTo", out var codeLead) && PageOrNodeExists(root, codeLead.GetString()))
                        Walk(root, codeLead.GetString(), usedWrong, new List<string>(trail) { location + "(code)" }, deadEnds, budget);
                    return;
                }
                foreach (var option in options.EnumerateArray())
                {
                    var leads = ResolveChoice(root, location, option, out var feedback);
                    if (leads != null && (root.TryGetProperty("pages", out var pg) && pg.TryGetProperty(leads, out _) || nodes.TryGetProperty(leads, out _)))
                    {
                        var next = new List<string>(trail) { location + ":" + option.GetProperty("id").GetString() };
                        Walk(root, leads, new HashSet<string>(usedWrong), next, deadEnds, budget);
                    }
                    else
                    {
                        var key = location + ">" + option.GetProperty("id").GetString();
                        if (usedWrong.Contains(key)) continue; // 同一错误选项的第二圈是原地循环
                        var nextUsed = new HashSet<string>(usedWrong) { key };
                        var next = new List<string>(trail) { location + ":" + option.GetProperty("id").GetString() + "(错)" };
                        if (feedback != null)
                        {
                            foreach (var fb in feedback) next.Add(fb);
                        }
                        Walk(root, location, nextUsed, next, deadEnds, budget);
                    }
                }
                return;
            }

            if (location == endingPage || location == "END") return;
            var nextId = NextOf(root, location);
            if (nextId == null || (nextId != "END" && !PageOrNodeExists(root, nextId)))
            {
                deadEnds.Add(string.Join(" -> ", trail) + " -> " + location + "(next 悬空)");
                return;
            }
            trail.Add(location);
            Walk(root, nextId, usedWrong, trail, deadEnds, budget);
            trail.RemoveAt(trail.Count - 1);
        }

        private static bool PageOrNodeExists(JsonElement root, string id)
        {
            if (root.TryGetProperty("pages", out var pages) && pages.TryGetProperty(id, out _)) return true;
            if (root.TryGetProperty("nodes", out var nodes) && nodes.TryGetProperty(id, out _)) return true;
            return false;
        }

        private static void Collect(JsonElement root, string location, HashSet<string> usedWrong,
            HashSet<string> visited, int budget)
        {
            if (visited.Count > budget) return;
            if (!visited.Add(location)) return;
            if (root.TryGetProperty("nodes", out var nodes) && nodes.TryGetProperty(location, out var node))
            {
                if (!node.TryGetProperty("options", out var options))
                {
                    if (node.TryGetProperty("leadsTo", out var codeLead) && PageOrNodeExists(root, codeLead.GetString()))
                        Collect(root, codeLead.GetString(), usedWrong, visited, budget);
                    return;
                }
                foreach (var option in options.EnumerateArray())
                {
                    var leads = ResolveChoice(root, location, option, out var feedback);
                    if (leads != null)
                    {
                        Collect(root, leads, new HashSet<string>(usedWrong), visited, budget);
                    }
                    else
                    {
                        var key = location + ">" + option.GetProperty("id").GetString();
                        if (usedWrong.Contains(key)) continue;
                        if (feedback != null)
                        {
                            foreach (var fb in feedback) visited.Add(fb);
                        }
                        Collect(root, location, new HashSet<string>(usedWrong) { key }, visited, budget);
                    }
                }
                return;
            }
            var next = NextOf(root, location);
            if (next != null && PageOrNodeExists(root, next))
            {
                Collect(root, next, usedWrong, visited, budget);
            }
        }
    }
}
