using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Mark8Comic.Core.Programs;
using Mark8Comic.Core.Story;
using Mark8Comic.Runtime;
using Mark8Comic.Runtime.Story;
using Mark8Comic.Runtime.Ui;
using Mark8Comic.Runtime.Widgets;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Mark8Comic.Tests.PlayMode
{
    /// <summary>
    /// 用正式的 story.json 和 program.json 把整部漫画走一遍：每个节点的每个选项各走一遍；
    /// 再完整走一条路线到终章，知识节点先选错、看完岔子页回到节点、再选对，
    /// 终章用真的编程面板拼完、交给真的模拟器跑出 HELLO WORLD。不看画面，只断言页、事件和存档。
    /// </summary>
    public class RealStoryWalkTest
    {
        private const int PageCount = 30;
        private const int NodeCount = 9;
        private const int CardCount = 9;

        private GameObject root;
        private ComicPageManager manager;
        private CodePanel panel;
        private readonly List<string> log = new List<string>();
        private StoryData story;
        private ProgramSet programs;
        private int endings;
        private int freeUnlocked;

        private static string StreamingPath(string name)
        {
            return Path.Combine(Application.dataPath, "StreamingAssets", name);
        }

        private IEnumerator SetUp()
        {
            story = StoryLoader.ParseFile(StreamingPath("story.json"));
            programs = ProgramLoader.ParseFile(StreamingPath("program.json"));
            Assert.IsNotNull(programs.Find("hello_world"), "正式程序里要有 hello_world");

            var canvasObject = new GameObject("Canvas", typeof(Canvas));
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            root = canvasObject;

            var viewport = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            viewport.transform.SetParent(canvasObject.transform, false);
            var prefab = Resources.Load<GameObject>("Book");
            Assert.IsNotNull(prefab, "Book.prefab 不在 Resources 里");
            var bookObject = UnityEngine.Object.Instantiate(prefab, viewport.transform, false);
            var rect = bookObject.GetComponent<RectTransform>();
            rect.sizeDelta = new Vector2(1440f, 960f);
            rect.anchoredPosition = new Vector2(-360f, 0f);
            var adapter = bookObject.AddComponent<TurnPageBook>();
            adapter.Initialize(bookObject.GetComponent<Book>(), UiKit.SolidPageSprite("page_back"));

            manager = new GameObject("Manager").AddComponent<ComicPageManager>();
            manager.RegisterBook(adapter);
            manager.EndingReached += (pageId, mark) => endings++;
            manager.FreeModeUnlocked += () => freeUnlocked++;
            manager.CodeSlotChosen += (slotId, optionId, correct) => log.Add("slot:" + slotId + ":" + optionId + ":" + correct);
            manager.ProgramRunStarted += () => log.Add("run");
            manager.TeletypeCharPrinted += c => log.Add("char:" + c);
            manager.ProgramRunFinished += (output, success) => log.Add("finished:" + output + ":" + success);

            var panelObject = new GameObject("CodePanel", typeof(RectTransform));
            panelObject.transform.SetParent(canvasObject.transform, false);
            panel = panelObject.AddComponent<CodePanel>();
            panel.Build(panelObject.transform);
            panel.SetPrograms(programs);
            manager.RegisterCodePanel(panel);

            manager.LoadStory(story, pageId => UiKit.SolidPageSprite(pageId), null);
            yield return null;
            yield return null;
        }

        [TearDown]
        public void TearDown()
        {
            if (root) UnityEngine.Object.Destroy(root);
            if (manager) UnityEngine.Object.Destroy(manager.gameObject);
        }

        /// <summary>等翻页动画和电传打印都停下来。</summary>
        private IEnumerator Settle()
        {
            float waited = 0f;
            while ((manager.IsBusy || panel.IsRunning) && waited < 12f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.IsFalse(manager.IsBusy, "翻页没有结束");
            Assert.IsFalse(panel.IsRunning, "电传没有打完");
            yield return null;
            yield return null;
        }

        /// <summary>在入口页上进入节点、选一个选项；选错的走完岔子页回到入口页。返回停在哪一页。</summary>
        private IEnumerator Choose(Core.Story.NodeData node, string optionId)
        {
            Assert.AreEqual(node.id, manager.CurrentPendingNodeId, "在 " + manager.CurrentPageId + " 上出示节点");
            var flow = new StoryFlow(story);
            var result = flow.ResolveChoice(node.id, optionId);
            manager.ChooseOption(optionId);
            yield return Settle();
            if (result.FeedbackPages == null || result.FeedbackPages.Count == 0) yield break;

            foreach (var feedbackPage in result.FeedbackPages)
            {
                Assert.AreEqual(feedbackPage, manager.CurrentPageId, "走到岔子页");
                Assert.IsFalse(manager.TryPrevious(), "岔子页上不能往回翻");
                Assert.IsTrue(manager.TryAdvance(), "岔子页上前进");
                yield return Settle();
            }
            Assert.AreEqual(flow.EntryPageOf(node.id), manager.CurrentPageId, "岔子页看完回到入口页");
            Assert.AreEqual(node.id, manager.CurrentPendingNodeId, "回到入口页后重新出示选项");
            foreach (var mark in result.Marks) Assert.IsTrue(manager.Marks.Contains(mark), "记下标记 " + mark);
        }

        [UnityTest]
        public IEnumerator EveryOptionOfEveryNodeLandsWhereTheScriptSays()
        {
            yield return SetUp();
            var flow = new StoryFlow(story);
            Assert.AreEqual(PageCount, flow.OrderedPages().Count);
            Assert.AreEqual(NodeCount, story.nodes.Count);
            Assert.AreEqual(CardCount, story.cards.Count);

            foreach (var pair in story.nodes)
            {
                var node = pair.Value;
                foreach (var option in node.options)
                {
                    manager.Restart();
                    yield return null;
                    manager.JumpToPage(flow.EntryPageOf(node.id));
                    yield return null;
                    Assert.IsTrue(manager.TryAdvance(), "在入口页上进入节点 " + node.id);
                    Assert.AreEqual(node.id, manager.CurrentPendingNodeId, "进入节点");
                    yield return Choose(node, option.id);

                    var result = flow.ResolveChoice(node.id, option.id);
                    if (result.FeedbackPages == null || result.FeedbackPages.Count == 0)
                    {
                        Assert.AreEqual(result.LeadsTo, manager.CurrentPageId,
                            node.id + ":" + option.id + " 应该走到 " + result.LeadsTo);
                        Assert.IsNull(manager.CurrentPendingNodeId, "选对后节点收起");
                        foreach (var mark in result.Marks) Assert.IsTrue(manager.Marks.Contains(mark), "标记 " + mark);
                    }
                }
            }
        }

        [UnityTest]
        public IEnumerator FullWalkReachesTheEndingAndTheTeletypePrintsHelloWorld()
        {
            yield return SetUp();
            var flow = new StoryFlow(story);
            Assert.AreEqual("p01", manager.CurrentPageId);
            var trail = new List<string>();

            int guard = 0;
            while (!manager.Ended && guard++ < 200)
            {
                string nodeId = flow.NodeIdOn(manager.CurrentPageId);
                if (nodeId == null)
                {
                    if (manager.AssemblyPending)
                    {
                        Assert.IsFalse(manager.TryConnectTty());
                        Assert.IsFalse(manager.TryInstallPart(WorkshopPart.Cpu, WorkshopPart.Memory));
                        Assert.IsTrue(manager.TryInstallPart(WorkshopPart.Cpu, WorkshopPart.Cpu));
                        var partial = StoryLoader.SaveFromJson(StoryLoader.SaveToJson(manager.Snapshot()));
                        manager.LoadStory(story, pageId => UiKit.SolidPageSprite(pageId), partial);
                        Assert.AreEqual(WorkshopPart.Cpu, manager.InstalledParts);
                        Assert.IsFalse(manager.TtyConnected);
                        Assert.IsTrue(manager.TryInstallPart(WorkshopPart.Memory, WorkshopPart.Memory));
                        Assert.IsTrue(manager.TryInstallPart(WorkshopPart.FrontPanel, WorkshopPart.FrontPanel));
                        Assert.IsTrue(manager.TryConnectTty());
                    }
                    Assert.IsTrue(manager.TryAdvance(), "在 " + manager.CurrentPageId + " 上前进");
                    yield return Settle();
                    continue;
                }
                var node = flow.GetNode(nodeId);
                Assert.IsTrue(manager.TryAdvance(), "在 " + manager.CurrentPageId + " 上进入节点 " + nodeId);
                Assert.AreEqual(nodeId, manager.CurrentPendingNodeId);

                if (node.kind == NodeKinds.Code)
                {
                    yield return SolveCodeNode();
                    trail.Add(node.id + "(code)");
                    continue;
                }
                var wrong = node.options.Find(o => node.kind == NodeKinds.Knowledge && !o.correct);
                if (wrong != null) yield return Choose(node, wrong.id);
                var right = node.options.Find(o => node.kind == NodeKinds.Story || o.correct);
                yield return Choose(node, right.id);
                trail.Add(node.id + ":" + right.id);
            }

            Assert.AreEqual(story.ending.page, manager.CurrentPageId, "走到结局页");
            Assert.IsTrue(manager.Ended);
            Assert.AreEqual(1, endings, "结局只到达一次");
            Assert.AreEqual(1, freeUnlocked, "通关解锁自由编写");
            Assert.IsTrue(manager.IsFreeModeUnlocked);
            Assert.IsFalse(manager.TryAdvance(), "结局后不再翻页");
            Assert.AreEqual(CardCount, manager.GetUnlockedCards().Count,
                "九张知识卡全部解锁，已有：" + string.Join(",", manager.GetUnlockedCards().ConvertAll(c => c.title).ToArray()));
            Assert.AreEqual(NodeCount, trail.Count, "九个节点各过一次：" + string.Join(" ", trail.ToArray()));
            Assert.IsTrue(manager.Marks.Contains("ads") && manager.Marks.Contains("yard"), "这条路线翻了广告、去了车库甩卖");
            Assert.AreEqual("ads", manager.CurrentEpilogueMark, "尾声按路线变化");
            Assert.AreEqual(story.ending.epilogue.variants[0].text, manager.CurrentEpilogueText);

            // 自由编写：示例程序照样能打出 HELLO WORLD
            panel.ShowFreeMode();
            Assert.IsTrue(panel.IsFreeMode && panel.IsVisible);
            StringAssert.Contains("TTYOUT", panel.EditorText, "自由编写装进了示例");
            panel.RunFree();
            Assert.IsTrue(panel.IsRunning);
            yield return Settle();
            Assert.IsTrue(CodePanel.SameText(panel.FreePaperText, "HELLO WORLD"),
                "自由编写的电传打出：" + panel.FreePaperText);
            panel.Hide();
            Assert.IsFalse(panel.IsVisible);

            // 存档恢复：页、知识卡、标记、自由编写都在
            var restored = StoryLoader.SaveFromJson(StoryLoader.SaveToJson(manager.Snapshot()));
            manager.LoadStory(story, pageId => UiKit.SolidPageSprite(pageId), restored);
            yield return null;
            Assert.AreEqual(story.ending.page, manager.CurrentPageId);
            Assert.IsTrue(manager.Ended);
            Assert.IsTrue(manager.IsFreeModeUnlocked);
            Assert.AreEqual(CardCount, manager.GetUnlockedCards().Count);
            Assert.AreEqual("ads", manager.CurrentEpilogueMark);
            Assert.IsTrue(manager.TtyConnected);
        }

        /// <summary>指令练习后键入主程序，先验证出错时仍能编辑，再通过真实模拟器运行。</summary>
        private IEnumerator SolveCodeNode()
        {
            Assert.IsTrue(panel.IsVisible, "终章编程面板打开");
            Assert.IsFalse(panel.IsFreeMode);
            Assert.IsTrue(panel.IsTyping);
            panel.ShowPractice();
            var program = programs.Find(story.nodes["n09"].programRef);
            Assert.AreEqual(8, program.slots.Count);

            foreach (var slot in program.slots)
            {
                var wrong = slot.options.Find(o => !o.correct);
                int filled = panel.Puzzle.FilledCount;
                int before = log.Count;
                panel.PickOption(slot.options.IndexOf(wrong));
                Assert.AreEqual(filled, panel.Puzzle.FilledCount, "选错不填：" + slot.id);
                Assert.AreEqual("slot:" + slot.id + ":" + wrong.id + ":False", log[log.Count - 1]);
                Assert.IsFalse(panel.Puzzle.IsComplete);
                Assert.AreEqual(before + 1, log.Count, "选错只回报一次 CodeSlotChosen");

                var right = slot.CorrectOption;
                panel.PickOption(slot.options.IndexOf(right));
                Assert.AreEqual(filled + 1, panel.Puzzle.FilledCount, "选对就填上：" + slot.id);
                Assert.AreEqual("slot:" + slot.id + ":" + right.id + ":True", log[log.Count - 1]);
            }
            Assert.IsTrue(panel.Puzzle.IsComplete);
            Assert.AreEqual(8, manager.Snapshot().programSlotChoices.Count, "选对的八个槽位进了存档");

            panel.ClickRun();
            Assert.IsTrue(panel.IsTyping, "从练习返回键入稿纸");
            panel.EditorText = "NOT_AN_8008_INSTRUCTION";
            panel.ClickRun();
            yield return Settle();
            Assert.IsFalse(panel.Solved);
            Assert.AreEqual("finished::False", log[log.Count - 1]);
            string draft = string.Join("\n", program.slots.SelectMany(slot => slot.CorrectOption.asm));
            panel.EditorText = draft;
            var saved = StoryLoader.SaveFromJson(StoryLoader.SaveToJson(manager.Snapshot()));
            Assert.AreEqual(draft, saved.programDraft);
            panel.Hide();
            manager.LoadStory(story, pageId => UiKit.SolidPageSprite(pageId), saved);
            Assert.IsTrue(manager.TryAdvance());
            Assert.AreEqual(draft, panel.EditorText);

            int logStart = log.Count;
            panel.ClickRun();
            Assert.IsTrue(panel.IsRunning, "模拟器在跑、电传在打");
            yield return Settle();
            Assert.IsTrue(panel.Solved, "电传打出了 HELLO WORLD：" + panel.StoryPaperText);
            Assert.IsTrue(CodePanel.SameText(panel.StoryPaperText, program.successOutput));
            var run = log.GetRange(logStart, log.Count - logStart);
            Assert.AreEqual("run", run[0], "先报 ProgramRunStarted");
            Assert.AreEqual("finished:HELLO WORLD:True", run[run.Count - 1], "最后报 ProgramRunFinished");
            Assert.AreEqual("HELLO WORLD".Length, run.FindAll(l => l.StartsWith("char:")).Count, "逐字回报 11 次 TeletypeCharPrinted");
            Assert.IsTrue(panel.CanRun, "通关后按钮变成“继续”");

            panel.ClickRun();
            Assert.IsFalse(panel.IsVisible, "点“继续”收起面板");
            yield return Settle();
            Assert.AreEqual("p23", manager.CurrentPageId, "翻到打出 HELLO WORLD 的那一页");
            Assert.IsNull(manager.CurrentPendingNodeId, "节点收起");

            // 收起面板后回到入口页按“下一页”，面板带着进度再出来
            manager.JumpToPage("p22");
            Assert.IsTrue(manager.TryAdvance());
            Assert.IsTrue(panel.IsVisible);
            Assert.AreEqual(8, panel.Puzzle.FilledCount, "进度还在");
            panel.Hide();
            Assert.IsTrue(manager.TryAdvance(), "收起后再按下一页");
            Assert.IsTrue(panel.IsVisible, "面板重新打开");
            Assert.AreEqual(draft, panel.EditorText);
            panel.ClickRun();
            yield return Settle();
            Assert.IsTrue(panel.Solved);
            panel.ClickRun();
            yield return Settle();
            Assert.AreEqual("p23", manager.CurrentPageId);
        }
    }
}
