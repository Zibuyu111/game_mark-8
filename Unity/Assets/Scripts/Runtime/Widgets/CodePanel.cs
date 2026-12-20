using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using Mark8Comic.Core.Programs;
using Mark8Comic.Core.Runtime8008;
using Mark8Comic.Core.Story;
using Mark8Comic.Runtime.Ui;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Mark8Comic.Runtime.Widgets
{
    /// <summary>
    /// 终章编程面板。两种样子：
    /// 剧情模式——左边是方格纸上的程序清单，右边一行一行地选：每一步用白话说要做什么，
    /// 给两三个候选指令。选对就写进程序，选错就讲为什么不对，接着选，没有死路。
    /// 都拼对了按“运行”，源码交给真的 8008 模拟器，电传纸上一个字一个字打出结果。
    /// 自由编写模式（通关后解锁）——左边随便写，右边看电传打什么。
    /// 面板只调 ICodeRunHost 回报，事件由 ComicPageManager 抛。
    /// </summary>
    public sealed class CodePanel : MonoBehaviour, Ui.IComicWidget, ICodePanel
    {
        private const float WinW = 1700f;
        private const float WinH = 1000f;
        private const float LineHeight = 30f;
        private const float LineGap = 2f;
        private const int ListFontSize = 21;

        private static readonly Color GoodColor = new Color(0.20f, 0.42f, 0.18f);
        private static readonly Color BadColor = new Color(0.64f, 0.19f, 0.13f);
        private static readonly Color GoodBack = new Color(0.85f, 0.93f, 0.81f);
        private static readonly Color BadBack = new Color(0.98f, 0.87f, 0.81f);
        private static readonly Color MutedColor = new Color(0.46f, 0.41f, 0.35f);
        private static readonly Color TodoColor = new Color(0.78f, 0.43f, 0.10f);
        private static readonly Color HighlightColor = new Color(0.99f, 0.80f, 0.30f, 0.42f);
        private static readonly Color BarColor = new Color(0.13f, 0.09f, 0.06f, 0.94f);
        private static readonly Color GoldTextColor = new Color(0.95f, 0.80f, 0.45f);
        private const string DefaultFeedback = "每选对一行，它就写进左边的方格纸。选错了会告诉你为什么。";
        private const string DraftTemplate =
            "; 主程序从地址 0 开始，MSG 位于 0123H\n" +
            "; 让 H、L 指向 MSG。\n\n" +
            "; 在 NEXT 处取一个字节到 A，遇到 0 就跳到 DONE。\n\n" +
            "; 调用 TTYOUT，移动指针，再跳回 NEXT。\n";

        private ICodeRunHost host;
        private ProgramSet programs;
        private string nodeId;
        private ProgramPuzzle puzzle;
        private Action onSolved;
        private bool freeMode;
        private bool typingMode;
        private bool typedChapter;
        private bool running;
        private bool solved;
        private string currentSlotId;
        private string hintSlotId;
        private string freeSampleSource = string.Empty;
        private string freeDraft;
        private bool showTypingHints;
        private float flashUntil;
        private int flashIndex = -1;

        // 界面
        private RectTransform window;
        private GameObject storyGroup;
        private GameObject freeGroup;
        private Text titleText;
        private Text stepText;
        private Text goalText;
        private Text feedbackText;
        private Image feedbackImage;
        private RectTransform listingContent;
        private RectTransform listingViewport;
        private ScrollRect listingScroll;
        private int highlightIndex = -1;
        private readonly Button[] optionButtons = new Button[3];
        private readonly Text[] optionLabels = new Text[3];
        private readonly Text[] optionAsms = new Text[3];
        private Button runButton;
        private Text runLabel;
        private Button hintButton;
        private Button collapseButton;
        private Button freeRunButton;
        private Button freeExampleButton;
        private Button freeClearButton;
        private Text freeStatusText;
        private Text editorGuide;
        private Text editorRunLabel;
        private Text editorExampleLabel;
        private Text editorClearLabel;
        private Text editorCloseLabel;
        private Image freeStatusImage;
        private TtyPaper storyPaper;
        private TtyPaper freePaper;
        private InputField editor;

        public bool IsVisible
        {
            get { return gameObject.activeSelf; }
        }

        public bool IsFreeMode
        {
            get { return freeMode; }
        }

        public bool IsTyping => typingMode && IsVisible;
        public Func<bool> KeyboardActive { get; set; } = () => true;

        public bool IsRunning
        {
            get { return running; }
        }

        /// <summary>剧情模式里电传已经打出了要打的话，等玩家点“继续”。</summary>
        public bool Solved
        {
            get { return solved; }
        }

        /// <summary>现在能不能按“运行”（或通关后的“继续”）：拼完了、电传没在打。</summary>
        public bool CanRun
        {
            get { return !running && (typedChapter || solved || puzzle == null || puzzle.IsComplete); }
        }

        public ProgramPuzzle Puzzle
        {
            get { return puzzle; }
        }

        public string StoryPaperText
        {
            get { return typingMode ? FreePaperText : storyPaper != null ? storyPaper.Text : string.Empty; }
        }

        public string FreePaperText
        {
            get { return freePaper != null ? freePaper.Text : string.Empty; }
        }

        public string EditorText
        {
            get { return editor != null ? editor.text : string.Empty; }
            set { if (editor != null) editor.text = value ?? string.Empty; }
        }

        // ---- 接线 ----

        public void BindHost(ICodeRunHost runHost)
        {
            host = runHost;
        }

        /// <summary>装入 program/program.json 的内容。为空时剧情模式只剩一个“继续”按钮。</summary>
        public void SetPrograms(ProgramSet set)
        {
            programs = set;
            freeSampleSource = string.Empty;
            if (set == null || set.programs == null) return;
            foreach (var program in set.programs)
            {
                if (program == null || program.slots == null) continue;
                var picks = new Dictionary<string, string>();
                foreach (var slot in program.slots)
                {
                    var correct = slot != null ? slot.CorrectOption : null;
                    if (correct != null) picks[slot.id] = correct.id;
                }
                var sample = new List<string>();
                foreach (var line in program.ComposeSources(picks))
                {
                    // 整行注释里的出处编号（facts F-123）是给制作组看的，不带给玩家
                    if (line.TrimStart().StartsWith(";", StringComparison.Ordinal) && line.Contains("facts F-")) continue;
                    sample.Add(line);
                }
                freeSampleSource = string.Join("\n", sample.ToArray());
                break;
            }
        }

        // ---- 界面 ----

        public void Build(Transform parent)
        {
            var backdrop = UiKit.Stretch(transform, "Backdrop");
            var backdropImage = backdrop.gameObject.AddComponent<Image>();
            backdropImage.sprite = UiKit.WhiteSprite;
            backdropImage.color = UiKit.BackdropColor;

            window = UiKit.Anchored(transform, "Window",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(WinW, WinH), Vector2.zero);
            UiKit.Instrument(window, "console");

            var bar = Place(window, "TitleBar", 16f, 14f, WinW - 32f, 72f);
            titleText = UiKit.Label(bar, "Title", string.Empty, 30, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, new Vector2(28f, 0f), new Vector2(-460f, 0f), UiKit.PaperColor);
            stepText = UiKit.Label(bar, "Step", string.Empty, 24, TextAnchor.MiddleRight,
                Vector2.zero, Vector2.one, Vector2.zero, new Vector2(-28f, 0f), GoldTextColor);

            BuildStoryMode();
            BuildFreeMode();
            gameObject.SetActive(false);
        }

        private static RectTransform Place(Transform parent, string name, float x, float y, float w, float h)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            return UiKit.Take(rt, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(x, -(y + h)), new Vector2(x + w, -y));
        }

        private static ScrollRect MakeScroll(RectTransform frame, out RectTransform viewport, out RectTransform content)
        {
            var scroll = frame.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 26f;
            viewport = UiKit.Stretch(frame, "Viewport");
            UiKit.Take(viewport, Vector2.zero, Vector2.one, new Vector2(8f, 8f), new Vector2(-8f, -8f));
            viewport.gameObject.AddComponent<RectMask2D>();
            content = new GameObject("Content", typeof(RectTransform)).GetComponent<RectTransform>();
            content.SetParent(viewport, false);
            content.pivot = new Vector2(0.5f, 1f);
            UiKit.Take(content, new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(8f, 0f), new Vector2(-8f, 0f));
            scroll.viewport = viewport;
            scroll.content = content;
            return scroll;
        }

        private void BuildStoryMode()
        {
            storyGroup = Place(window, "StoryGroup", 0f, 100f, WinW, WinH - 100f).gameObject;

            // 程序清单（方格纸）
            var listing = Place(storyGroup.transform, "Listing", 24f, 0f, 816f, 876f);
            UiKit.Box(listing, new Color(1f, 0.995f, 0.975f));
            listingScroll = MakeScroll(listing, out listingViewport, out listingContent);
            var layout = listingContent.gameObject.AddComponent<VerticalLayoutGroup>();
            layout.padding = new RectOffset(10, 10, 8, 8);
            layout.spacing = LineGap;
            layout.childAlignment = TextAnchor.UpperLeft;
            layout.childForceExpandWidth = true;
            layout.childForceExpandHeight = false;
            layout.childControlWidth = true;
            layout.childControlHeight = true;
            var fitter = listingContent.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // 右栏：这一行要做到什么
            var goal = Place(storyGroup.transform, "Goal", 860f, 0f, 816f, 100f);
            UiKit.Background(goal, UiKit.PanelColor, "ui_panel");
            goalText = UiKit.Label(goal, "Text", string.Empty, 26, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, new Vector2(24f, 8f), new Vector2(-24f, -8f), UiKit.PaperColor);

            // 候选指令
            for (int i = 0; i < optionButtons.Length; i++)
            {
                int index = i;
                var button = UiKit.Button(storyGroup.transform, "Option" + (i + 1), string.Empty, "code_option_" + (i + 1),
                    () => PickOption(index),
                    new Vector2(0f, 1f), new Vector2(0f, 1f),
                    new Vector2(816f, 96f), new Vector2(860f, -(112f + i * 108f)), 25);
                var number = UiKit.Label(button.transform, "Number", (i + 1) + ".", 25, TextAnchor.MiddleCenter,
                    new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(16f, 0f), new Vector2(56f, 0f), UiKit.PaperColor);
                number.raycastTarget = false;
                var label = button.GetComponentInChildren<Text>();
                UiKit.Take(label.rectTransform, Vector2.zero, Vector2.one, new Vector2(64f, 34f), new Vector2(-20f, -8f));
                label.alignment = TextAnchor.MiddleLeft;
                optionLabels[i] = label;
                optionButtons[i] = button;
                var asm = UiKit.CodeLabel(button.transform, "Asm", string.Empty, 19, TextAnchor.LowerLeft,
                    Vector2.zero, Vector2.one, new Vector2(64f, 10f), new Vector2(-20f, -44f),
                    new Color(0.25f, 0.16f, 0.06f));
                asm.raycastTarget = false;
                optionAsms[i] = asm;
                button.gameObject.SetActive(false);
            }

            // 讲解：选对为什么对，选错为什么错；提示也显示在这里
            var feedback = Place(storyGroup.transform, "Feedback", 860f, 440f, 816f, 104f);
            feedbackImage = UiKit.Box(feedback, Color.white);
            feedbackText = UiKit.Label(feedback, "Text", string.Empty, 22, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, new Vector2(22f, 8f), new Vector2(-22f, -8f), UiKit.InkColor);

            // 电传纸
            var paperCaption = Place(storyGroup.transform, "PaperCaption", 860f, 552f, 508f, 28f);
            UiKit.Label(paperCaption, "Text", "电传（3 号输出端口的第 0 位，110 波特）", 18, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, new Vector2(2f, 0f), Vector2.zero, MutedColor);
            storyPaper = TtyPaper.Create(storyGroup.transform, "TtyPaper",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(860f, -884f), new Vector2(1368f, -584f), 24);

            runButton = UiKit.Button(storyGroup.transform, "Run", "运行", "code_run", ClickRun,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(288f, 124f), new Vector2(1388f, -584f), 30);
            runLabel = runButton.GetComponentInChildren<Text>();
            hintButton = UiKit.Button(storyGroup.transform, "Hint", "提示", "code_hint", ToggleHint,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(288f, 80f), new Vector2(1388f, -720f), 24);
            collapseButton = UiKit.Button(storyGroup.transform, "Collapse", "返回剧情", "code_collapse", Hide,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(288f, 80f), new Vector2(1388f, -804f), 22);
            UiKit.InstrumentKey(runButton, true);
            UiKit.InstrumentKey(hintButton);
            UiKit.InstrumentKey(collapseButton);
        }

        private void BuildFreeMode()
        {
            freeGroup = Place(window, "FreeGroup", 0f, 100f, WinW, WinH - 100f).gameObject;

            var frame = Place(freeGroup.transform, "Editor", 24f, 0f, 816f, 876f);
            var frameImage = UiKit.Instrument(frame, "editor");
            // 固定大小的文字框。输入框只显示装得下的那几行，光标在哪就滚到哪，不用外面再套滚动条。
            var textRt = UiKit.Stretch(frame, "Text");
            UiKit.Take(textRt, Vector2.zero, Vector2.one, new Vector2(34f, 32f), new Vector2(-34f, -32f));
            var editorText = textRt.gameObject.AddComponent<Text>();
            editorText.font = UiKit.CodeFont;
            editorText.fontSize = 26;
            editorText.color = new Color32(187, 241, 197, 255);
            editorText.alignment = TextAnchor.UpperLeft;
            editorText.horizontalOverflow = HorizontalWrapMode.Wrap;
            editorText.verticalOverflow = VerticalWrapMode.Overflow;
            editorText.supportRichText = false;
            editorText.raycastTarget = false;
            editor = frame.gameObject.AddComponent<InputField>();
            editor.textComponent = editorText;
            editor.targetGraphic = frameImage;
            editor.lineType = InputField.LineType.MultiLineNewline;
            editor.contentType = InputField.ContentType.Standard;
            editor.characterLimit = 8192;
            editor.caretWidth = 2;
            editor.selectionColor = new Color(0.95f, 0.75f, 0.30f, 0.6f);
            editor.onValueChanged.AddListener(value =>
            {
                if (typingMode) host?.SaveProgramDraft(value);
                else if (freeMode) freeDraft = value;
            });

            var paperCaption = Place(freeGroup.transform, "PaperCaption", 860f, 0f, 816f, 32f);
            UiKit.Label(paperCaption, "Text", "TTY · 串行输出 3:0 · 110 波特", 21,
                TextAnchor.MiddleLeft, Vector2.zero, Vector2.one, new Vector2(8f, 0f), Vector2.zero, GoldTextColor);
            var guide = Place(freeGroup.transform, "Guide", 860f, 39f, 816f, 118f);
            UiKit.Box(guide, new Color(0.93f, 0.87f, 0.73f));
            editorGuide = UiKit.Label(guide, "Text", string.Empty, 23, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, new Vector2(20f, 8f), new Vector2(-20f, -8f));
            freePaper = TtyPaper.Create(freeGroup.transform, "FreePaper",
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(860f, -484f), new Vector2(1676f, -170f), 28);

            var status = Place(freeGroup.transform, "Status", 860f, 498f, 816f, 104f);
            freeStatusImage = UiKit.Box(status, Color.white);
            freeStatusText = UiKit.Label(status, "Text", string.Empty, 21, TextAnchor.MiddleLeft,
                Vector2.zero, Vector2.one, new Vector2(22f, 8f), new Vector2(-22f, -8f), UiKit.InkColor);

            freeRunButton = UiKit.Button(freeGroup.transform, "Run", "运行（F5）", "free_run", RunEditor,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(396f, 124f), new Vector2(860f, -636f), 26);
            freeExampleButton = UiKit.Button(freeGroup.transform, "Example", "载入示例", "free_example", ExampleOrPractice,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(396f, 124f), new Vector2(1280f, -636f), 24);
            freeClearButton = UiKit.Button(freeGroup.transform, "Clear", "清空纸", "free_clear", ClearOrShowHints,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(396f, 104f), new Vector2(860f, -766f), 24);
            var close = UiKit.Button(freeGroup.transform, "Close", "关闭", "free_close", Hide,
                new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(396f, 104f), new Vector2(1280f, -766f), 24);
            UiKit.InstrumentKey(freeRunButton, true);
            UiKit.InstrumentKey(freeExampleButton);
            UiKit.InstrumentKey(freeClearButton);
            UiKit.InstrumentKey(close);
            editorRunLabel = freeRunButton.GetComponentInChildren<Text>();
            editorExampleLabel = freeExampleButton.GetComponentInChildren<Text>();
            editorClearLabel = freeClearButton.GetComponentInChildren<Text>();
            editorCloseLabel = close.GetComponentInChildren<Text>();
        }

        // ---- ICodePanel ----

        public void Show(NodeData node, Action solvedCallback)
        {
            if (node == null)
            {
                Hide();
                return;
            }
            onSolved = solvedCallback;
            if (freeMode || nodeId != node.id || puzzle == null)
            {
                nodeId = node.id;
                solved = false;
                ProgramData program = programs != null ? programs.Find(node.programRef) : null;
                puzzle = program != null ? new ProgramPuzzle(program) : null;
                if (puzzle != null && host != null) puzzle.Restore(host.SavedSlotChoices);
                if (storyPaper != null) storyPaper.Clear();
                freePaper.Clear();
                showTypingHints = false;
            }
            freeMode = false;
            typedChapter = node.typeProgram && puzzle != null;
            if (typedChapter)
            {
                ShowTyping();
                return;
            }
            ShowPractice();
        }

        public void ShowPractice()
        {
            typingMode = false;
            hintSlotId = null;
            storyGroup.SetActive(true);
            freeGroup.SetActive(false);
            gameObject.SetActive(true);
            FitWindow();
            SetFeedback(puzzle == null
                ? "终章程序文件（program.json）没有装进来。先点“继续”把故事看完。"
                : DefaultFeedback, null);
            RefreshStory();
        }

        private void ShowTyping()
        {
            typingMode = true;
            storyGroup.SetActive(false);
            freeGroup.SetActive(true);
            gameObject.SetActive(true);
            FitWindow();
            showTypingHints = false;
            titleText.text = "键入程序 · Intel 8008";
            stepText.text = puzzle.Program.successOutput;
            editorExampleLabel.text = "指令练习";
            editorClearLabel.text = "指令提示";
            editorCloseLabel.text = "返回剧情";
            SetEditorText(host?.SavedProgramDraft ?? DraftTemplate, true);
            RefreshTypingGuide();
            SetFreeStatus(solved ? "电传已经打出了目标文字。" : "用左边的稿纸编写主程序。", solved ? (bool?)true : null);
            UpdateButtons();
        }

        public void ShowFreeMode()
        {
            gameObject.SetActive(true);     // 先显示：后面要启动协程，物体藏着时启动不了
            freeMode = true;
            typingMode = false;
            typedChapter = false;
            nodeId = null;
            onSolved = null;
            puzzle = null;
            solved = false;
            titleText.text = "自由编写 · Intel 8008 汇编";
            stepText.text = "写一段程序，让模拟器跑给电传";
            storyGroup.SetActive(false);
            freeGroup.SetActive(true);
            FitWindow();
            editorGuide.text = "电传输入来自 8008 的串行输出。";
            editorExampleLabel.text = "载入示例";
            editorClearLabel.text = "清空纸";
            editorCloseLabel.text = "关闭";
            freePaper.Clear();
            SetEditorText(freeDraft ?? freeSampleSource, true);
            SetFreeStatus("每行一条指令，分号后面是注释。写好了按 F5 或点“运行”。", null);
            UpdateButtons();
        }

        public void Hide()
        {
            if (editor != null && EventSystem.current != null
                && EventSystem.current.currentSelectedGameObject == editor.gameObject)
            {
                editor.DeactivateInputField();
                EventSystem.current.SetSelectedGameObject(null);
            }
            StopAllCoroutines();
            running = false;
            gameObject.SetActive(false);
        }

        public void ResetStory()
        {
            Hide();
            nodeId = null;
            onSolved = null;
        }

        // ---- 剧情模式 ----

        /// <summary>点第 index 个候选指令（从 0 数）。测试也从这里进。</summary>
        public void PickOption(int index)
        {
            if (freeMode || typingMode || running || solved || puzzle == null || currentSlotId == null) return;
            var slot = puzzle.Program.FindSlot(currentSlotId);
            if (slot == null || slot.options == null || index < 0 || index >= slot.options.Count) return;
            var option = slot.options[index];
            int verdict = puzzle.Choose(slot.id, option.id);
            if (verdict < 0) return;
            if (host != null) host.ReportSlotChosen(slot.id, option.id, verdict == 1);
            hintSlotId = null;
            if (verdict == 1)
            {
                SetFeedback(option.explain, true);
            }
            else
            {
                SetFeedback(option.why, false);
                flashUntil = Time.unscaledTime + 0.35f;
                flashIndex = index;
            }
            RefreshStory();
        }

        public void ClickRun()
        {
            if (running) return;
            if (freeMode)
            {
                RunFree();
                return;
            }
            if (typingMode)
            {
                if (solved) FinishStory();
                else StartCoroutine(RunAndPrint(puzzle.Program.WithSuppliedBlocks(EditorLines()),
                    puzzle.Program, freePaper, true));
                return;
            }
            if (typedChapter)
            {
                ShowTyping();
                return;
            }
            if (solved || puzzle == null)
            {
                FinishStory();
                return;
            }
            if (running || !puzzle.IsComplete) return;
            StartCoroutine(RunAndPrint(puzzle.ComposeSources(), puzzle.Program, storyPaper, true));
        }

        private void FinishStory()
        {
            var callback = onSolved;
            onSolved = null;
            nodeId = null;
            Hide();
            if (callback != null) callback();
        }

        /// <summary>提示显示在讲解框里；再点一下收回去。</summary>
        private void ToggleHint()
        {
            if (puzzle == null || currentSlotId == null) return;
            var slot = puzzle.Program.FindSlot(currentSlotId);
            if (slot == null || string.IsNullOrEmpty(slot.hint)) return;
            if (hintSlotId == slot.id)
            {
                hintSlotId = null;
                SetFeedback(DefaultFeedback, null);
            }
            else
            {
                hintSlotId = slot.id;
                SetFeedback("提示：" + slot.hint, null);
            }
        }

        private void RefreshStory()
        {
            if (puzzle == null)
            {
                titleText.text = "拼出程序";
                stepText.text = string.Empty;
                goalText.text = "电传还在等程序。";
                for (int i = 0; i < optionButtons.Length; i++) optionButtons[i].gameObject.SetActive(false);
                hintButton.gameObject.SetActive(false);
                runLabel.text = "继续";
                RebuildListing(new List<ListingLine>());
                UpdateButtons();
                return;
            }
            var program = puzzle.Program;
            titleText.text = "拼出程序 · " + (program.title ?? string.Empty);
            int total = program.slots.Count;
            int filled = puzzle.FilledCount;
            stepText.text = "第 " + Mathf.Min(filled + 1, total) + " / " + total + " 行";
            var slot = puzzle.NextUnfilledSlot;
            currentSlotId = slot != null ? slot.id : null;
            goalText.text = solved
                ? "它打出来了！" + (program.successOutput ?? string.Empty)
                : slot != null
                    ? slot.goal ?? "这一行写什么？"
                    : "都拼好了。拨完最后一个字节，把开关切到 RUN。";
            for (int i = 0; i < optionButtons.Length; i++)
            {
                var option = slot != null && slot.options != null && i < slot.options.Count ? slot.options[i] : null;
                bool shown = option != null && !solved;
                optionButtons[i].gameObject.SetActive(shown);
                if (!shown) continue;
                optionLabels[i].text = option.DisplayLabel ?? string.Empty;
                optionAsms[i].text = string.Join("  ", option.asm.ToArray());
                optionAsms[i].gameObject.SetActive(!string.IsNullOrEmpty(option.label));
            }
            hintButton.gameObject.SetActive(slot != null && !string.IsNullOrEmpty(slot.hint));
            runLabel.text = typedChapter ? "返回键入" : solved ? "继续" : "运行";
            RebuildListing(BuildListingLines());
            UpdateButtons();
        }

        private sealed class ListingLine
        {
            public string Text;
            public Color Color;
            public bool Highlight;
        }

        private List<ListingLine> BuildListingLines()
        {
            var lines = new List<ListingLine>();
            highlightIndex = -1;
            var program = puzzle.Program;
            AppendBlocks(lines, program, false);
            foreach (var slot in program.slots)
            {
                if (slot == null) continue;
                foreach (var pre in slot.pre ?? new List<string>())
                {
                    lines.Add(new ListingLine { Text = pre, Color = UiKit.InkColor });
                }
                var picked = slot.FindOption(puzzle.ChoiceFor(slot.id));
                if (picked != null)
                {
                    foreach (var asm in picked.asm)
                    {
                        lines.Add(new ListingLine { Text = asm, Color = UiKit.InkColor });
                    }
                }
                else
                {
                    bool current = slot.id == currentSlotId && !solved;
                    lines.Add(new ListingLine
                    {
                        Text = current ? "        ???        ← 这一行由你来写" : "        ???        ← 还没写",
                        Color = current ? TodoColor : MutedColor,
                        Highlight = current,
                    });
                    if (current) highlightIndex = lines.Count - 1;
                }
            }
            AppendBlocks(lines, program, true);
            return lines;
        }

        private static void AppendBlocks(List<ListingLine> lines, ProgramData program, bool tail)
        {
            foreach (var block in program.given ?? new List<GivenBlock>())
            {
                if (block == null || block.IsTail != tail) continue;
                if (!string.IsNullOrEmpty(block.title))
                {
                    lines.Add(new ListingLine { Text = "; ===== " + block.title + "（已经给好）=====", Color = MutedColor });
                }
                if (!string.IsNullOrEmpty(block.note))
                {
                    lines.Add(new ListingLine { Text = "; " + block.note, Color = MutedColor });
                }
                foreach (var asm in block.asm ?? new List<string>())
                {
                    // 整行注释里的出处编号（facts F-123）是给制作组看的，清单里不显示这一行
                    bool isComment = asm.TrimStart().StartsWith(";", StringComparison.Ordinal);
                    if (isComment && asm.Contains("facts F-")) continue;
                    lines.Add(new ListingLine { Text = asm, Color = isComment ? MutedColor : UiKit.InkColor });
                }
            }
        }

        /// <summary>一行太长就按宽度折成几行。清单用的是等宽字体：汉字占两个字位、半角字符占一个。</summary>
        public static List<string> WrapLine(string line, int maxUnits)
        {
            var result = new List<string>();
            if (string.IsNullOrEmpty(line))
            {
                result.Add(string.Empty);
                return result;
            }
            int i = 0, start = 0, units = 0;
            while (i < line.Length)
            {
                int w = line[i] >= 0x2E80 ? 2 : 1;      // 中日韩文字和全角标点占两个字位
                if (units + w > maxUnits * 2)
                {
                    result.Add(line.Substring(start, i - start).TrimEnd());
                    start = i;
                    units = 0;
                    continue;
                }
                units += w;
                i++;
            }
            result.Add(line.Substring(start).TrimEnd());
            return result;
        }

        private void RebuildListing(List<ListingLine> lines)
        {
            // 方格纸一行的宽度大约放 36 个汉字
            var flat = new List<ListingLine>();
            int newHighlight = -1;
            foreach (var line in lines)
            {
                if (line.Highlight) newHighlight = flat.Count;
                foreach (var piece in WrapLine(line.Text, 36))
                {
                    flat.Add(new ListingLine { Text = piece, Color = line.Color, Highlight = line.Highlight });
                }
            }
            highlightIndex = newHighlight;
            lines = flat;
            for (int i = listingContent.childCount - 1; i >= 0; i--)
            {
                Destroy(listingContent.GetChild(i).gameObject);
            }
            for (int i = 0; i < lines.Count; i++)
            {
                var line = lines[i];
                var rt = new GameObject("Line", typeof(RectTransform)).GetComponent<RectTransform>();
                rt.SetParent(listingContent, false);
                var element = rt.gameObject.AddComponent<LayoutElement>();
                element.preferredHeight = LineHeight;
                element.minHeight = LineHeight;
                var image = rt.gameObject.AddComponent<Image>();
                image.sprite = UiKit.WhiteSprite;
                image.color = line.Highlight ? HighlightColor : new Color(1f, 1f, 1f, 0f);
                image.raycastTarget = false;
                var text = UiKit.CodeLabel(rt, "Text", line.Text, ListFontSize, TextAnchor.MiddleLeft,
                    Vector2.zero, Vector2.one, new Vector2(6f, 0f), new Vector2(-6f, 0f), line.Color);
                text.horizontalOverflow = HorizontalWrapMode.Overflow;   // 折行由 WrapLine 管，不让文字自己再折
                text.raycastTarget = false;
            }
            if (highlightIndex >= 0) StartCoroutine(ScrollToHighlight());
        }

        private IEnumerator ScrollToHighlight()
        {
            yield return null;
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(listingContent);
            float viewHeight = listingViewport.rect.height;
            float contentHeight = listingContent.rect.height;
            float lineTop = 8f + highlightIndex * (LineHeight + LineGap);
            float span = Mathf.Max(1f, contentHeight - viewHeight);
            listingScroll.verticalNormalizedPosition = Mathf.Clamp01(1f - (lineTop - viewHeight * 0.3f) / span);
        }

        private void SetFeedback(string message, bool? good)
        {
            if (feedbackText == null) return;
            feedbackText.text = message ?? string.Empty;
            feedbackText.color = good == null ? UiKit.InkColor : good.Value ? GoodColor : BadColor;
            if (feedbackImage != null)
            {
                feedbackImage.color = good == null ? Color.white : good.Value ? GoodBack : BadBack;
            }
        }

        // ---- 自由编写模式 ----

        public void RunFree()
        {
            if (!freeMode || running || editor == null) return;
            StartCoroutine(RunAndPrint(EditorLines(), FreeProgram(), freePaper, false));
        }

        public void LoadExample()
        {
            if (!freeMode || editor == null) return;
            freeDraft = freeSampleSource;
            SetEditorText(freeDraft, true);
            SetFreeStatus("示例装进来了。改一改再运行试试：比如把 H 换成别的字母。", null);
        }

        private List<string> EditorLines() =>
            new List<string>(EditorText.Replace("\r", string.Empty).Split('\n'));

        private void RunEditor()
        {
            if (typingMode) ClickRun();
            else RunFree();
        }

        private void ExampleOrPractice()
        {
            if (typingMode) ShowPractice();
            else LoadExample();
        }

        private void ClearOrShowHints()
        {
            if (!typingMode)
            {
                freePaper.Clear();
                return;
            }
            showTypingHints = !showTypingHints;
            RefreshTypingGuide();
        }

        private void RefreshTypingGuide()
        {
            editorGuide.text = showTypingHints
                ? "MVI：把 23H、01H 分别装进 L、H。\nMOV A,M 取字节，ANA A 测零，JZ DONE。\nCALL TTYOUT 输出 A，INR L，JMP NEXT。"
                : "目标是打出 HELLO WORLD 后停机。\nTTYOUT、MSG 和 DONE 已提供。";
        }

        /// <summary>
        /// 换编辑框里的字。输入框只显示它的文字框装得下的那几行：光标放到开头，画面就从第一行显示。
        /// </summary>
        private void SetEditorText(string value, bool caretAtStart)
        {
            editor.SetTextWithoutNotify(value ?? string.Empty);
            if (caretAtStart) editor.MoveTextStart(false);
            else editor.MoveTextEnd(false);
            editor.ForceLabelUpdate();
        }

        /// <summary>窗口比屏幕大（比如 4:3 的窗口）时整体缩小，保证四边都在屏幕里。</summary>
        private void FitWindow()
        {
            if (window == null) return;
            var canvas = GetComponentInParent<Canvas>();
            var rootCanvas = canvas != null ? canvas.rootCanvas : null;
            var canvasRect = rootCanvas != null ? rootCanvas.transform as RectTransform : null;
            if (canvasRect == null) return;
            float scale = Mathf.Min(1f, (canvasRect.rect.width - 48f) / WinW, (canvasRect.rect.height - 48f) / WinH);
            window.localScale = new Vector3(scale, scale, 1f);
        }

        private void OnRectTransformDimensionsChange()
        {
            FitWindow();
        }

        /// <summary>自由编写沿用第一个程序的参数（时钟、电传端口）；没有程序数据时用 Mark-8 的默认值。</summary>
        private ProgramData FreeProgram()
        {
            if (programs != null && programs.programs != null && programs.programs.Count > 0 && programs.programs[0] != null)
            {
                return programs.programs[0];
            }
            return new ProgramData { id = "free", title = "自由编写", target = new ProgramTarget() };
        }

        private void SetFreeStatus(string message, bool? good)
        {
            if (freeStatusText == null) return;
            freeStatusText.text = message ?? string.Empty;
            freeStatusText.color = good == null ? UiKit.InkColor : good.Value ? GoodColor : BadColor;
            if (freeStatusImage != null)
            {
                freeStatusImage.color = good == null ? Color.white : good.Value ? GoodBack : BadBack;
            }
        }

        // ---- 运行 ----

        /// <summary>汇编、交给模拟器，再把电传解出的字符一个一个打出来。story 为 true 是剧情模式，按 successOutput 判成败。</summary>
        private IEnumerator RunAndPrint(List<string> source, ProgramData program, TtyPaper paper, bool story)
        {
            running = true;
            paper.Clear();
            if (host != null) host.ReportRunStarted();
            UpdateButtons();
            RunTarget target = program != null && program.target != null ? program.target.ToRunTarget() : new RunTarget();
            RunResult result;
            try
            {
                result = ProgramRunner.Run(source, target);
            }
            catch (Exception ex)
            {
                result = new RunResult
                {
                    Assembled = false,
                    AsmErrors = new[] { "模拟器出错：" + ex.Message },
                    Output = string.Empty,
                };
            }
            yield return null;

            string output = CleanOutput(result.Output);
            if (!result.Assembled)
            {
                string errors = result.AsmErrors != null && result.AsmErrors.Length > 0
                    ? string.Join("\n", result.AsmErrors)
                    : "汇编器没有通过。";
                if (typingMode) SetFreeStatus("汇编错误 · " + errors.Split('\n')[0], false);
                else if (story) SetFeedback("汇编器说程序有错：\n" + errors, false);
                else SetFreeStatus(errors, false);
                if (host != null) host.ReportRunFinished(string.Empty, false);
                running = false;
                UpdateButtons();
                yield break;
            }

            float interval = Mathf.Clamp(6f / Mathf.Max(1f, (float)output.Length), 0.035f, 0.09f);
            foreach (char c in output)
            {
                paper.Print(c);
                if (host != null) host.ReportCharPrinted(c);
                yield return new WaitForSeconds(interval);
            }

            bool success = story
                ? typingMode ? result.Halted && output == program.successOutput
                    : SameText(output, program != null ? program.successOutput : null)
                : output.Length > 0;
            if (host != null) host.ReportRunFinished(output, success);
            if (typingMode)
            {
                solved = success;
                SetFreeStatus(success ? "电传打出了 " + output + "。程序已停机。"
                    : !result.Halted ? "程序在时限内没有停机，检查跳转和 DONE。"
                    : output.Length == 0 ? "电传没有输出，检查 A 是否取到字符，以及有没有调用 TTYOUT。"
                    : "输出未达到目标 " + program.successOutput + "。", success);
            }
            else if (story)
            {
                if (success)
                {
                    solved = true;
                    SetFeedback(string.IsNullOrEmpty(output)
                        ? "电传一声不吭。"
                        : "它打出来了：" + output.Replace("\n", " ")
                          + (result.Halted ? string.Empty : "（程序最后没有停下来，缺一条停机指令）"), true);
                }
                else
                {
                    SetFeedback("电传打出来的不是 " + (program != null ? program.successOutput : string.Empty)
                        + "。对照手册里的指令表，看看哪一行不对。", false);
                }
            }
            else
            {
                if (output.Length == 0)
                {
                    SetFreeStatus(result.Halted
                        ? "程序跑完了，电传什么也没打出来。检查 OUT 指令的端口号（电传在 3 号端口），还有每个字符前面的起始位和延时。"
                        : "程序一直跑到时间用完，电传什么也没打出来。是不是少了 HLT，或者跳转绕进了死循环？", false);
                }
                else
                {
                    SetFreeStatus("电传打出了 " + paper.CharCount + " 个字符"
                        + (result.Halted ? "，程序停机。" : "，程序没有停机（最后缺 HLT）。"), true);
                }
            }
            running = false;
            UpdateButtons();
            if (story && !typingMode) RefreshStory();
        }

        private void UpdateButtons()
        {
            if (runButton != null) runButton.interactable = CanRun;
            if (collapseButton != null) collapseButton.interactable = !running;
            if (freeRunButton != null) freeRunButton.interactable = !running;
            if (editorRunLabel != null) editorRunLabel.text = typingMode && solved ? "继续剧情" : "运行（F5）";
            if (editor != null) editor.readOnly = running || (typingMode && solved);
            if (freeExampleButton != null) freeExampleButton.interactable = !running && (!typingMode || !solved);
            if (freeClearButton != null) freeClearButton.interactable = !running;
        }

        /// <summary>电传的输出里去掉回车，收掉行尾空白和首尾空白。</summary>
        public static string CleanOutput(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return string.Empty;
            var lines = raw.Replace("\r", string.Empty).Split(new[] { '\n' }, StringSplitOptions.None);
            for (int i = 0; i < lines.Length; i++) lines[i] = lines[i].TrimEnd();
            return string.Join("\n", lines).Trim();
        }

        /// <summary>不看空白地比较：电传多打一个回车换行也算数。</summary>
        public static bool SameText(string a, string b)
        {
            if (a == null || b == null) return false;
            return Strip(a) == Strip(b);
        }

        private static string Strip(string s)
        {
            var sb = new StringBuilder(s.Length);
            foreach (char c in s)
            {
                if (!char.IsWhiteSpace(c)) sb.Append(c);
            }
            return sb.ToString();
        }

        // ---- 键盘 ----

        private void Update()
        {
            if (!gameObject.activeSelf || !KeyboardActive()) return;
            if (flashUntil > 0f)
            {
                bool flashing = Time.unscaledTime < flashUntil;
                var image = flashIndex >= 0 && flashIndex < optionButtons.Length
                    ? optionButtons[flashIndex].GetComponent<Image>()
                    : null;
                if (image != null) image.color = flashing ? new Color(1f, 0.55f, 0.45f) : Color.white;
                if (!flashing)
                {
                    flashUntil = 0f;
                    flashIndex = -1;
                }
            }
            if (freeMode || typingMode)
            {
                if (Input.GetKeyDown(KeyCode.F5)) RunEditor();
                return;
            }
            for (int i = 0; i < optionButtons.Length; i++)
            {
                if (Input.GetKeyDown(KeyCode.Alpha1 + i) || Input.GetKeyDown(KeyCode.Keypad1 + i))
                {
                    PickOption(i);
                    return;
                }
            }
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                ClickRun();
            }
        }
    }
}
