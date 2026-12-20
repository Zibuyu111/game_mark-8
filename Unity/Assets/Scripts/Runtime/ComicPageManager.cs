using System;
using System.Collections.Generic;
using System.Linq;
using Mark8Comic.Core.Story;
using UnityEngine;

namespace Mark8Comic.Runtime
{
    /// <summary>
    /// 漫画页面管理器：记着当前幕、当前页，负责上一页、下一页、跳转，
    /// 卷页动画交给 TurnPageBook。brief 第 5 节的全部事件都从这里抛出；
    /// 音效、存档、界面小组件只订阅这些事件，互不直接调用。
    /// </summary>
    public sealed class ComicPageManager : MonoBehaviour, ICodeRunHost
    {
        // ---- brief 第 5 节的事件 ----
        public event Action<int, int> PageTurnStarted;
        public event Action<int> PageTurnEnded;
        public event Action<string> ChoicePresented;
        public event Action<string, string, bool> OptionChosen;
        public event Action<string, string> FeedbackShown;
        public event Action<string> KnowledgeCardUnlocked;
        public event Action<string> ActStarted;
        public event Action<string, string, bool> CodeSlotChosen;
        public event Action ProgramRunStarted;
        public event Action<char> TeletypeCharPrinted;
        public event Action<string, bool> ProgramRunFinished;
        public event Action<string, string> EndingReached;
        public event Action FreeModeUnlocked;
        public event Action<string> SaveCompleted;
        public event Action<string> LoadCompleted;
        public event Action<string> ButtonClicked;
        public event Action AssemblyRequested;
        public event Action<PageData> SceneArrived;

        private StoryFlow flow;
        private readonly List<string> pageOrder = new List<string>();
        private readonly Dictionary<string, int> pageIndex = new Dictionary<string, int>();
        private TurnPageBook book;
        private SaveService saves;

        private string currentPageId;
        private NodeData pendingNode;
        private List<string> feedbackQueue;
        private bool feedbackWalk;
        private bool returningToNode;
        private readonly HashSet<string> marks = new HashSet<string>();
        private readonly HashSet<string> unlockedCards = new HashSet<string>();
        private readonly HashSet<string> visited = new HashSet<string>();
        private readonly Dictionary<string, string> chosenOptionIds = new Dictionary<string, string>();
        private readonly Dictionary<string, string> programSlotChoices = new Dictionary<string, string>();
        private string programDraft;
        public WorkshopPart InstalledParts { get; private set; }
        public bool TtyConnected { get; private set; }
        public bool AssemblyPending => CurrentPage?.activity == "assembly" && !TtyConnected;
        private string currentActId;
        private int reachedActDepth = -1;
        private bool ended;
        private bool freeModeUnlocked;
        private string currentEpilogueText = string.Empty;
        private string currentEpilogueMark = string.Empty;
        private ICodePanel codePanel;

        public string CurrentPageId { get { return currentPageId; } }
        public PageData CurrentPage { get { return flow == null ? null : flow.GetPage(currentPageId); } }
        /// <summary>正在等玩家选的节点 id（没有待选时 null）。</summary>
        public string CurrentPendingNodeId { get { return pendingNode == null ? null : pendingNode.id; } }
        public bool StoryLoaded { get { return flow != null; } }
        public bool Ended { get { return ended; } }
        public bool IsBusy { get { return book != null && book.IsTurning; } }
        public bool HasPendingChoice { get { return pendingNode != null; } }
        public string StoryTitle { get { return flow == null || flow.Story == null ? string.Empty : flow.Story.title; } }
        public string CurrentEpilogueText { get { return currentEpilogueText; } }
        public string CurrentEpilogueMark { get { return currentEpilogueMark; } }
        public IReadOnlyCollection<string> Marks { get { return marks; } }
        /// <summary>自由编写模式是否已经解锁（到达结局页时解锁，随存档保存）。</summary>
        public bool IsFreeModeUnlocked { get { return freeModeUnlocked; } }

        public void RegisterBook(TurnPageBook turnPageBook)
        {
            if (book != null)
            {
                book.TurnStarted -= OnBookTurnStarted;
                book.TurnEnded -= OnBookTurnEnded;
            }
            book = turnPageBook;
            if (book != null)
            {
                book.TurnStarted += OnBookTurnStarted;
                book.TurnEnded += OnBookTurnEnded;
            }
        }

        public void RegisterSaveService(SaveService service)
        {
            if (saves != null)
            {
                saves.SaveCompleted -= OnSaveServiceSaved;
                saves.LoadCompleted -= OnSaveServiceLoaded;
            }
            saves = service;
            if (saves != null)
            {
                saves.SaveCompleted += OnSaveServiceSaved;
                saves.LoadCompleted += OnSaveServiceLoaded;
            }
        }

        public void RegisterCodePanel(ICodePanel panel)
        {
            codePanel = panel;
            if (codePanel != null) codePanel.BindHost(this);
        }

        // ---- ICodeRunHost：终章编程面板的回报，原样变成 brief 第 5 节的事件 ----

        public IDictionary<string, string> SavedSlotChoices
        {
            get { return new Dictionary<string, string>(programSlotChoices); }
        }

        public string SavedProgramDraft => programDraft;

        public void SaveProgramDraft(string source)
        {
            if (pendingNode?.typeProgram != true || programDraft == source) return;
            programDraft = source;
            SnapshotSave();
        }

        public bool TryInstallPart(WorkshopPart part, WorkshopPart socket)
        {
            if (!AssemblyPending || part != socket || (InstalledParts & part) != 0) return false;
            if (part != WorkshopPart.Cpu && part != WorkshopPart.Memory && part != WorkshopPart.FrontPanel) return false;
            InstalledParts |= part;
            SnapshotSave();
            return true;
        }

        public bool TryConnectTty()
        {
            if (!AssemblyPending || InstalledParts != WorkshopPart.All) return false;
            TtyConnected = true;
            SnapshotSave();
            return true;
        }

        public void ReportSlotChosen(string slotId, string optionId, bool correct)
        {
            if (string.IsNullOrEmpty(slotId) || string.IsNullOrEmpty(optionId)) return;
            if (correct) programSlotChoices[slotId] = optionId;   // 存档里只记选对的
            if (CodeSlotChosen != null) CodeSlotChosen(slotId, optionId, correct);
            SnapshotSave();
        }

        public void ReportRunStarted()
        {
            if (ProgramRunStarted != null) ProgramRunStarted();
        }

        public void ReportCharPrinted(char c)
        {
            if (TeletypeCharPrinted != null) TeletypeCharPrinted(c);
        }

        public void ReportRunFinished(string output, bool success)
        {
            if (ProgramRunFinished != null) ProgramRunFinished(output ?? string.Empty, success);
        }

        /// <summary>装入剧本。pageSpriteResolver(页 id) 给出每页的 Sprite（缺图时给纯色页）。</summary>
        public void LoadStory(StoryData story, Func<string, Sprite> pageSpriteResolver, SaveData restore = null)
        {
            flow = new StoryFlow(story);
            pageOrder.Clear();
            pageIndex.Clear();
            foreach (var pageId in flow.OrderedPages())
            {
                if (pageIndex.ContainsKey(pageId)) continue;
                pageIndex[pageId] = pageOrder.Count;
                pageOrder.Add(pageId);
            }

            if (book != null)
            {
                var sprites = new List<Sprite>();
                foreach (var pageId in pageOrder) sprites.Add(pageSpriteResolver != null ? pageSpriteResolver(pageId) : null);
                book.SetPages(sprites);
            }

            marks.Clear();
            unlockedCards.Clear();
            visited.Clear();
            chosenOptionIds.Clear();
            programSlotChoices.Clear();
            InstalledParts = (restore?.workshopParts ?? WorkshopPart.None) & WorkshopPart.All;
            TtyConnected = InstalledParts == WorkshopPart.All && restore?.ttyConnected == true;
            programDraft = restore?.programDraft;
            feedbackQueue = null;
            feedbackWalk = false;
            returningToNode = false;
            pendingNode = null;
            ended = false;
            freeModeUnlocked = false;
            currentActId = null;
            reachedActDepth = -1;
            currentEpilogueText = string.Empty;
            currentEpilogueMark = string.Empty;

            if (restore != null)
            {
                foreach (var m in restore.marks) marks.Add(m);
                foreach (var c in restore.unlockedCardIds) unlockedCards.Add(c);
                foreach (var v in restore.visitedPageIds) visited.Add(v);
                if (restore.chosenOptionIds != null)
                {
                    foreach (var pair in restore.chosenOptionIds) chosenOptionIds[pair.Key] = pair.Value;
                }
                if (restore.programSlotChoices != null)
                {
                    foreach (var pair in restore.programSlotChoices) programSlotChoices[pair.Key] = pair.Value;
                }
                freeModeUnlocked = restore.freeModeUnlocked;
            }

            string target = restore != null && pageIndex.ContainsKey(restore.currentPageId)
                ? restore.currentPageId
                : flow.StartPage;
            ShowPageImmediately(target);
        }

        public bool TryGetNode(string nodeId, out NodeData node)
        {
            node = flow == null ? null : flow.GetNode(nodeId);
            return node != null;
        }

        /// <summary>按 id 查知识卡（弹层展示用；不管解锁与否）。</summary>
        public CardData FindCard(string cardId)
        {
            return flow == null ? null : flow.GetCard(cardId);
        }

        // ---- 玩家操作 ----

        /// <summary>前进：在入口页上按“下一页”会进入节点（出示选项）；其余情况翻到下一页。</summary>
        public bool TryAdvance()
        {
            if (flow == null || IsBusy || ended) return false;
            if (pendingNode != null && !feedbackWalk)
            {
                // 终章面板被收起后，按“下一页”把它再叫出来（进度还在）
                if (NodeKinds.Code.Equals(pendingNode.kind, StringComparison.Ordinal) && codePanel != null && !codePanel.IsVisible)
                {
                    codePanel.Show(pendingNode, OnCodeSolved);
                    return true;
                }
                return false; // 必须先选一个选项
            }

            if (feedbackWalk)
            {
                if (feedbackQueue != null && feedbackQueue.Count > 0)
                {
                    var nextFeedback = feedbackQueue[0];
                    feedbackQueue.RemoveAt(0);
                    return NavigateTo(nextFeedback, true);
                }
                // 岔子页看完，回到节点的入口页重新出示选项。
                feedbackWalk = false;
                returningToNode = true;
                return NavigateTo(EntryPageOf(pendingNode), true);
            }

            var nodeId = flow.NodeIdOn(currentPageId);
            if (AssemblyPending)
            {
                AssemblyRequested?.Invoke();
                return true;
            }
            if (nodeId != null)
            {
                EnterNode(flow.GetNode(nodeId));
                return true;
            }

            var next = flow.NextOf(currentPageId);
            if (next == "END" || next == null)
            {
                if (next == "END") Debug.LogWarning("剧本里非结局页的 next 指向了 END：" + currentPageId);
                return false;
            }
            if (!pageIndex.ContainsKey(next))
            {
                Debug.LogWarning("next 指向未知目标：" + next);
                return false;
            }
            return NavigateTo(next, true);
        }

        public bool TryPrevious()
        {
            if (flow == null || IsBusy || ended || pendingNode != null) return false;
            if (feedbackWalk) return false;
            var idx = pageIndex.TryGetValue(currentPageId, out var i) ? i : 0;
            if (idx - 1 < 0) return false;
            return NavigateTo(pageOrder[idx - 1], true);
        }

        /// <summary>选项面板把选中的选项 id 回传到这里。</summary>
        public void ChooseOption(string optionId)
        {
            if (pendingNode == null || flow == null) return;
            var node = pendingNode;
            var result = flow.ResolveChoice(node.id, optionId);
            if (!result.Found)
            {
                Debug.LogWarning("选项 id 不属于当前节点：" + optionId);
                return;
            }

            if (OptionChosen != null) OptionChosen(node.id, optionId, result.Correct);
            chosenOptionIds[node.id] = optionId;
            if (result.Marks != null)
            {
                foreach (var mark in result.Marks) marks.Add(mark);
            }

            if (!result.Correct && result.FeedbackPages != null && result.FeedbackPages.Count > 0)
            {
                if (FeedbackShown != null) FeedbackShown(node.id, optionId);
                feedbackQueue = new List<string>(result.FeedbackPages);
                feedbackWalk = true;
                returningToNode = false;
                NavigateTo(feedbackQueue[0], true);
                feedbackQueue.RemoveAt(0);
                SnapshotSave();
                return;
            }

            pendingNode = null;
            feedbackQueue = null;
            feedbackWalk = false;
            if (!result.Correct)
            {
                // 没有岔子页的错误选项（不该出现）：直接回到节点入口。
                returningToNode = true;
                NavigateTo(EntryPageOf(node), true);
                SnapshotSave();
                return;
            }

            if (!string.IsNullOrEmpty(result.CardToUnlock)) UnlockCard(result.CardToUnlock);
            if (!string.IsNullOrEmpty(result.LeadsTo)) NavigateTo(result.LeadsTo, true);
            SnapshotSave();
        }

        /// <summary>跳到某页（章节选择、截图、测试用）。不翻页直接换。</summary>
        public void JumpToPage(string pageId)
        {
            if (!pageIndex.ContainsKey(pageId))
            {
                Debug.LogWarning("JumpToPage：未知页 " + pageId);
                return;
            }
            pendingNode = null;
            feedbackQueue = null;
            feedbackWalk = false;
            returningToNode = false;
            ShowPageImmediately(pageId);
        }

        public void JumpToAct(string actId)
        {
            if (flow == null) return;
            var first = flow.FirstPageOfAct(actId);
            if (first == null)
            {
                Debug.LogWarning("JumpToAct：未知幕 " + actId);
                return;
            }
            JumpToPage(first);
        }

        /// <summary>重新开始（不清存档文件；ComicApp 负责删档）。回到第一幕第一页。</summary>
        public void Restart()
        {
            if (flow == null) return;
            marks.Clear();
            unlockedCards.Clear();
            visited.Clear();
            chosenOptionIds.Clear();
            programSlotChoices.Clear();
            InstalledParts = WorkshopPart.None;
            TtyConnected = false;
            programDraft = null;
            ended = false;
            freeModeUnlocked = false;
            currentActId = null;
            reachedActDepth = -1;
            currentEpilogueText = string.Empty;
            currentEpilogueMark = string.Empty;
            codePanel?.Hide();
            JumpToPage(flow.StartPage);
        }

        public void ReportButtonClick(string widgetId)
        {
            if (ButtonClicked != null) ButtonClicked(widgetId);
        }

        // ---- 给界面小组件的状态 ----

        public struct ActEntry
        {
            public string Id;
            public string Name;
            public bool Reached;
            public bool Current;
        }

        public List<ActEntry> GetActs()
        {
            var list = new List<ActEntry>();
            if (flow == null || flow.Story.acts == null) return list;
            for (int i = 0; i < flow.Story.acts.Count; i++)
            {
                var act = flow.Story.acts[i];
                if (act == null) continue;
                list.Add(new ActEntry
                {
                    Id = act.id,
                    Name = act.name,
                    Reached = reachedActDepth >= i,
                    Current = act.id == currentActId,
                });
            }
            return list;
        }

        public List<CardData> GetUnlockedCards()
        {
            var list = new List<CardData>();
            if (flow == null) return list;
            foreach (var cardId in unlockedCards)
            {
                var card = flow.GetCard(cardId);
                if (card != null) list.Add(card);
            }
            return list;
        }

        public SaveData Snapshot()
        {
            var save = SaveData.CreateFresh();
            save.currentPageId = currentPageId;
            save.visitedPageIds = visited.ToList();
            save.marks = marks.ToList();
            save.unlockedCardIds = unlockedCards.ToList();
            save.chosenOptionIds = new Dictionary<string, string>(chosenOptionIds);
            save.programSlotChoices = new Dictionary<string, string>(programSlotChoices);
            save.workshopParts = InstalledParts;
            save.ttyConnected = TtyConnected;
            save.programDraft = programDraft;
            save.freeModeUnlocked = freeModeUnlocked;
            return save;
        }

        // ---- 内部 ----

        private void EnterNode(NodeData node)
        {
            pendingNode = node;
            if (ChoicePresented != null) ChoicePresented(node.id);
            if (node.kind == NodeKinds.Code && codePanel != null)
            {
                codePanel.Show(node, OnCodeSolved);
            }
            SnapshotSave();
        }

        private void OnCodeSolved()
        {
            if (pendingNode == null || flow == null) return;
            var node = pendingNode;
            pendingNode = null;
            var target = flow.CodeLeadTo(node.id);
            if (!string.IsNullOrEmpty(target)) NavigateTo(target, true);
            SnapshotSave();
        }

        private void UnlockCard(string cardId)
        {
            if (string.IsNullOrEmpty(cardId) || !unlockedCards.Add(cardId)) return;
            if (KnowledgeCardUnlocked != null) KnowledgeCardUnlocked(cardId);
        }

        private string EntryPageOf(NodeData node)
        {
            var entry = flow.EntryPageOf(node.id);
            return string.IsNullOrEmpty(entry) ? currentPageId : entry;
        }

        private bool NavigateTo(string pageId, bool animated)
        {
            if (!pageIndex.TryGetValue(pageId, out var target))
            {
                Debug.LogWarning("导航到未知页：" + pageId);
                return false;
            }
            var current = pageIndex.TryGetValue(currentPageId, out var cur) ? cur : -1;
            if (book == null)
            {
                currentPageId = pageId;
                OnPageArrived(pageId);
                return true;
            }
            if (animated && Mathf.Abs(target - current) == 1)
            {
                bool started = target > current ? book.NextPage() : book.PrevPage();
                if (started) return true;
                // 翻页没启动（极少见）：直接换页兜底。
            }
            book.Show(target);
            currentPageId = pageId;
            OnPageArrived(pageId);
            return true;
        }

        private void ShowPageImmediately(string pageId)
        {
            currentPageId = pageId;
            if (book != null && pageIndex.TryGetValue(pageId, out var idx)) book.Show(idx);
            OnPageArrived(pageId);
        }

        private void OnPageArrived(string pageId)
        {
            visited.Add(pageId);
            SceneArrived?.Invoke(CurrentPage);

            var actId = flow.ActOf(pageId);
            if (actId != null && actId != currentActId)
            {
                currentActId = actId;
                reachedActDepth = Mathf.Max(reachedActDepth, ActDepth(actId));
                if (ActStarted != null) ActStarted(actId);
            }

            foreach (var cardId in flow.UnlockCardsOn(pageId)) UnlockCard(cardId);

            if (returningToNode && pendingNode != null && pageId == EntryPageOf(pendingNode))
            {
                // 岔子页看完回到入口页，重新出示选项。
                returningToNode = false;
                if (ChoicePresented != null) ChoicePresented(pendingNode.id);
            }

            if (pageId == flow.EndingPage && !ended)
            {
                ended = true;
                currentEpilogueText = flow.EpilogueFor(marks, out var matchedMark);
                currentEpilogueMark = matchedMark;
                if (EndingReached != null) EndingReached(pageId, matchedMark);
                if (!freeModeUnlocked)
                {
                    freeModeUnlocked = true;
                    if (FreeModeUnlocked != null) FreeModeUnlocked();
                }
            }

            SnapshotSave();
        }

        private int ActDepth(string actId)
        {
            if (flow == null || flow.Story.acts == null) return -1;
            for (int i = 0; i < flow.Story.acts.Count; i++)
            {
                var act = flow.Story.acts[i];
                if (act != null && act.id == actId) return i;
            }
            return -1;
        }

        private void SnapshotSave()
        {
            if (saves != null && flow != null) saves.Save(Snapshot());
        }

        private void OnBookTurnStarted(int from, int to)
        {
            if (PageTurnStarted != null) PageTurnStarted(from, to);
        }

        private void OnBookTurnEnded(int index)
        {
            if (index >= 0 && index < pageOrder.Count)
            {
                currentPageId = pageOrder[index];
                OnPageArrived(currentPageId);
            }
            if (PageTurnEnded != null) PageTurnEnded(index);
        }

        private void OnSaveServiceSaved(string path)
        {
            if (SaveCompleted != null) SaveCompleted(path);
        }

        private void OnSaveServiceLoaded(string path)
        {
            if (LoadCompleted != null) LoadCompleted(path);
        }
    }
}
