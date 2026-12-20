using System.Collections.Generic;
using Mark8Comic.Core.Story;
using Mark8Comic.Runtime.Story;
using NUnit.Framework;

namespace Mark8Comic.Tests.EditMode
{
    /// <summary>StoryFlow 穷举样例的全部路径：都到达结局、选错会回到节点。</summary>
    public class StoryFlowTests
    {
        private static StoryFlow MakeFlow()
        {
            return new StoryFlow(StoryLoader.Parse(FallbackStory.Json));
        }

        [Test]
        public void StoryNodeChoiceLeadsWhereTheOptionPoints()
        {
            var flow = MakeFlow();
            var result = flow.ResolveChoice("n01", "n01a");
            Assert.IsTrue(result.Found);
            Assert.IsTrue(result.Correct, "剧情类选项一律算对");
            Assert.AreEqual("p02", result.LeadsTo);
            CollectionAssert.AreEqual(new[] { "market" }, result.Marks);
            Assert.IsNull(result.FeedbackPages);
        }

        [Test]
        public void KnowledgeWrongChoiceWalksFeedbackThenReturnsToTheNode()
        {
            var flow = MakeFlow();
            var wrong = flow.ResolveChoice("n02", "n02b");
            Assert.IsTrue(wrong.Found);
            Assert.IsFalse(wrong.Correct);
            Assert.IsNull(wrong.LeadsTo);
            CollectionAssert.AreEqual(new[] { "p03x" }, wrong.FeedbackPages);

            // 岔子页看完回到节点的入口页，重新出示选项。
            var entry = flow.EntryPageOf("n02");
            Assert.AreEqual("p03", entry);
            Assert.AreEqual("n02", flow.NodeIdOn(entry), "入口页的 next 还指向节点，重新出示选项");

            var right = flow.ResolveChoice("n02", "n02a");
            Assert.IsTrue(right.Correct);
            Assert.AreEqual("p04", right.LeadsTo);
            Assert.AreEqual("k02", right.CardToUnlock);
        }

        [Test]
        public void EveryPathReachesTheEnding()
        {
            var flow = MakeFlow();
            var deadEnds = flow.FindPathsMissingEnding();
            Assert.AreEqual(0, deadEnds.Count,
                "存在走不到结局的路径：\n" + string.Join("\n", deadEnds.ConvertAll(d => string.Join(" -> ", d)).ToArray()));
        }

        [Test]
        public void ExhaustiveWalkVisitsEveryPageAndNode()
        {
            var flow = MakeFlow();
            var seen = new HashSet<string>();
            Walk(flow, flow.StartPage, new HashSet<string>(), seen);
            foreach (var pageId in flow.OrderedPages())
            {
                Assert.IsTrue(seen.Contains(pageId), "穷举没有走到页 " + pageId);
            }
            foreach (var nodeId in flow.Story.nodes.Keys)
            {
                Assert.IsTrue(seen.Contains(nodeId), "穷举没有走到节点 " + nodeId);
            }
        }

        [Test]
        public void EpilogueFollowsMarksInVariantOrder()
        {
            var flow = MakeFlow();
            string mark;
            var text = flow.EpilogueFor(new HashSet<string> { "market" }, out mark);
            Assert.AreEqual("market", mark);
            StringAssert.Contains("零件市场", text);

            text = flow.EpilogueFor(new HashSet<string> { "club" }, out mark);
            Assert.AreEqual("default", mark);
            Assert.AreEqual(flow.Story.ending.epilogue.@default, text);
        }

        [Test]
        public void CodeNodeLeadsToItsLeadTo()
        {
            var flow = MakeFlow();
            Assert.AreEqual("p05", flow.CodeLeadTo("n03"));
            Assert.AreEqual("p05", flow.EndingPage);
            Assert.AreEqual("END", flow.NextOf("p05"));
        }

        private static void Walk(StoryFlow flow, string location, HashSet<string> usedWrong, HashSet<string> seen)
        {
            seen.Add(location);
            if (flow.IsNodeId(location))
            {
                var node = flow.GetNode(location);
                if (node.options == null || node.options.Count == 0)
                {
                    // code 节点没有选项：拼好程序后去 leadsTo
                    var lead = flow.CodeLeadTo(location);
                    if (flow.IsPageId(lead) || flow.IsNodeId(lead)) Walk(flow, lead, usedWrong, seen);
                    return;
                }
                foreach (var option in node.options)
                {
                    var result = flow.ResolveChoice(node.id, option.id);
                    if (result.LeadsTo != null)
                    {
                        Walk(flow, result.LeadsTo, new HashSet<string>(usedWrong), seen);
                    }
                    else
                    {
                        // 岔子页依次看过一遍，然后回到节点重新出示选项。
                        if (result.FeedbackPages != null)
                        {
                            foreach (var feedbackPage in result.FeedbackPages) seen.Add(feedbackPage);
                        }
                        var key = node.id + ">" + option.id;
                        if (usedWrong.Contains(key)) continue; // 同一个错误选项的第二圈是原地循环
                        var next = new HashSet<string>(usedWrong) { key };
                        Walk(flow, location, next, seen);
                    }
                }
                return;
            }
            if (location == flow.EndingPage) return;
            var nextId = flow.NextOf(location);
            if (flow.IsPageId(nextId) || flow.IsNodeId(nextId))
            {
                Walk(flow, nextId, usedWrong, seen);
            }
        }
    }
}
