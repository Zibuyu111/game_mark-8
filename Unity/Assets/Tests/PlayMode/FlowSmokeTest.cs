using System;
using System.Collections;
using System.Collections.Generic;
using Mark8Comic.Core.Story;
using Mark8Comic.Runtime;
using Mark8Comic.Runtime.Story;
using Mark8Comic.Runtime.Ui;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Mark8Comic.Tests.PlayMode
{
    /// <summary>
    /// 流程冒烟：不依赖画面。从首页走到节点、选错、看完岔子页回到节点、
    /// 选对、走到结局，断言关键事件各触发到位。
    /// </summary>
    public class FlowSmokeTest
    {
        private sealed class StubCodePanel : ICodePanel
        {
            public NodeData Shown;
            public Action OnSolved;
            public int ShowCount;
            public ICodeRunHost Host;
            public int FreeModeCount;

            public void BindHost(ICodeRunHost host)
            {
                Host = host;
            }

            public bool IsVisible { get; private set; }

            public void Show(NodeData node, Action onSolved)
            {
                Shown = node;
                OnSolved = onSolved;
                ShowCount++;
                IsVisible = true;
            }

            public void ShowFreeMode()
            {
                FreeModeCount++;
                IsVisible = true;
            }

            public void Hide()
            {
                OnSolved = null;
                IsVisible = false;
            }

            public void SimulateDone()
            {
                var callback = OnSolved;
                OnSolved = null;
                if (callback != null) callback();
            }
        }

        private GameObject root;
        private ComicPageManager manager;
        private StubCodePanel codePanel;
        private readonly Dictionary<string, int> fired = new Dictionary<string, int>();

        private IEnumerator SetUp()
        {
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

            var holder = new GameObject("Manager");
            manager = holder.AddComponent<ComicPageManager>();
            codePanel = new StubCodePanel();
            manager.RegisterBook(adapter);
            manager.RegisterCodePanel(codePanel);
            manager.CodeSlotChosen += (slotId, optionId, correct) => Hit(correct ? "SlotCorrect" : "SlotWrong");
            manager.ProgramRunStarted += () => Hit("RunStarted");
            manager.TeletypeCharPrinted += c => Hit("CharPrinted");
            manager.ProgramRunFinished += (output, success) => Hit(success ? "RunSuccess" : "RunFail");
            manager.PageTurnStarted += (from, to) => Hit("PageTurnStarted");
            manager.PageTurnEnded += i => Hit("PageTurnEnded");
            manager.ChoicePresented += id => Hit("ChoicePresented:" + id);
            manager.OptionChosen += (nodeId, optionId, correct) =>
            {
                Hit("OptionChosen");
                Hit(correct ? "OptionCorrect" : "OptionWrong");
                Hit("OptionChosen:" + optionId);
            };
            manager.FeedbackShown += (nodeId, optionId) => Hit("FeedbackShown");
            manager.KnowledgeCardUnlocked += cardId => Hit("CardUnlocked:" + cardId);
            manager.ActStarted += actId => Hit("ActStarted:" + actId);
            manager.EndingReached += (pageId, mark) => Hit("EndingReached");
            manager.FreeModeUnlocked += () => Hit("FreeModeUnlocked");

            var story = StoryLoader.Parse(FallbackStory.Json);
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

        private void Hit(string key)
        {
            if (!fired.ContainsKey(key)) fired[key] = 0;
            fired[key]++;
        }

        private int Times(string key)
        {
            return fired.TryGetValue(key, out var n) ? n : 0;
        }

        private IEnumerator Settle()
        {
            float waited = 0f;
            while (manager.IsBusy && waited < 8f)
            {
                waited += Time.deltaTime;
                yield return null;
            }
            Assert.IsFalse(manager.IsBusy, "翻页没有结束");
            yield return null;
        }

        [UnityTest]
        public IEnumerator WalkFromFirstPageToTheEnding()
        {
            yield return SetUp();

            // 首页：进第一幕，解锁 k01。
            Assert.AreEqual("p01", manager.CurrentPageId);
            Assert.AreEqual(1, Times("ActStarted:act1"));
            Assert.AreEqual(1, Times("CardUnlocked:k01"));

            // 首页下一格是剧情节点。
            Assert.IsTrue(manager.TryAdvance());
            Assert.AreEqual(1, Times("ChoicePresented:n01"));
            Assert.IsTrue(manager.HasPendingChoice);

            // 剧情节点选一个选项：一律算对，走到汇合页。
            manager.ChooseOption("n01b");
            Assert.AreEqual(1, Times("OptionChosen:n01b"));
            Assert.AreEqual(1, Times("OptionCorrect"));
            yield return Settle();
            Assert.AreEqual("p02", manager.CurrentPageId);

            // 翻到知识节点的入口页，进入节点。
            Assert.IsTrue(manager.TryAdvance());
            yield return Settle();
            Assert.AreEqual("p03", manager.CurrentPageId);
            Assert.IsTrue(manager.TryAdvance());
            Assert.AreEqual(1, Times("ChoicePresented:n02"));

            // 选错：FeedbackShown，看岔子页。
            manager.ChooseOption("n02b");
            Assert.AreEqual(1, Times("FeedbackShown"));
            Assert.AreEqual(1, Times("OptionWrong"));
            yield return Settle();
            Assert.AreEqual("p03x", manager.CurrentPageId, "岔子页");
            Assert.IsFalse(manager.TryPrevious(), "岔子页链上不许往回翻");

            // 岔子页看完回到入口页，节点重新出示。
            Assert.IsTrue(manager.TryAdvance());
            yield return Settle();
            Assert.AreEqual("p03", manager.CurrentPageId, "回到入口页");
            Assert.AreEqual(2, Times("ChoicePresented:n02"), "重新出示选项");
            Assert.IsTrue(manager.HasPendingChoice);

            // 选对：解锁 k02，走到 p04。
            manager.ChooseOption("n02a");
            Assert.AreEqual(1, Times("CardUnlocked:k02"));
            yield return Settle();
            Assert.AreEqual("p04", manager.CurrentPageId);

            // code 节点：交给 ICodePanel，占位面板点“完成”后走向结局。
            Assert.IsTrue(manager.TryAdvance());
            Assert.AreEqual(1, Times("ChoicePresented:n03"));
            Assert.AreEqual(1, codePanel.ShowCount);
            Assert.AreEqual(NodeKinds.Code, codePanel.Shown.kind);
            // 面板收起后在入口页按“下一页”，面板被再叫出来，进度（host）还是同一个。
            codePanel.Hide();
            Assert.IsFalse(codePanel.IsVisible);
            Assert.IsTrue(manager.TryAdvance());
            Assert.AreEqual(2, codePanel.ShowCount, "收起的终章面板被重新叫出来");
            Assert.IsNotNull(codePanel.Host, "面板拿到了回报通道");
            codePanel.Host.ReportSlotChosen("s1", "s1a", true);
            Assert.AreEqual(1, Times("SlotCorrect"));
            codePanel.Host.ReportRunStarted();
            codePanel.Host.ReportCharPrinted('H');
            codePanel.Host.ReportRunFinished("HELLO WORLD", true);
            Assert.AreEqual(1, Times("RunStarted"));
            Assert.AreEqual(1, Times("CharPrinted"));
            Assert.AreEqual(1, Times("RunSuccess"));
            Assert.AreEqual("s1a", manager.Snapshot().programSlotChoices["s1"], "选对的槽位进了存档");
            codePanel.SimulateDone();
            yield return Settle();
            Assert.AreEqual("p05", manager.CurrentPageId);

            Assert.AreEqual(1, Times("EndingReached"), "到达结局一次");
            Assert.AreEqual(1, Times("FreeModeUnlocked"));
            Assert.IsTrue(manager.Ended);
            Assert.IsFalse(manager.TryAdvance(), "结局后不再翻页");

            // 翻页事件和走的页数一致：p01→p02、p02→p03、p03→p03x、p03x→p03、p04→p05，五次相邻翻页；
            // p03→p04 中间隔着岔子页 p03x，按设计是直接换页（Show），不算翻页动画。
            Assert.AreEqual(5, Times("PageTurnStarted"));
            Assert.AreEqual(5, Times("PageTurnEnded"));

            // 存档模型对得上。
            var snapshot = manager.Snapshot();
            Assert.AreEqual("p05", snapshot.currentPageId);
            Assert.IsTrue(snapshot.freeModeUnlocked);
            CollectionAssert.AreEquivalent(new[] { "k01", "k02" }, snapshot.unlockedCardIds);
            Assert.AreEqual(1, snapshot.marks.Count);
            Assert.AreEqual("club", snapshot.marks[0]);
            Assert.AreEqual("n01b", snapshot.chosenOptionIds["n01"]);
            Assert.AreEqual("n02a", snapshot.chosenOptionIds["n02"]);
            Assert.AreEqual(1, Times("ActStarted:act1"));
            Assert.AreEqual(1, Times("ActStarted:act2"), "结局页属于第二幕，到达时进入");
        }
    }
}
