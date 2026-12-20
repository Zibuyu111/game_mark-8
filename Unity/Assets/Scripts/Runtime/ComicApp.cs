using System;
using System.IO;
using Mark8Comic.Core.Programs;
using Mark8Comic.Core.Story;
using Mark8Comic.Runtime.Story;
using Mark8Comic.Runtime.Ui;
using Mark8Comic.Runtime.Widgets;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Mark8Comic.Runtime
{
    /// <summary>
    /// 组装根：Awake 里用代码创建全部界面（场景里只有这一个物体）。
    /// 相机、画布、卷页书、小组件、页面管理器、存档、音效、输入都在这里接线。
    /// </summary>
    public sealed class ComicApp : MonoBehaviour
    {
        public const float ReferenceWidth = 1920f;
        public const float ReferenceHeight = 1080f;
        public const float PageWidth = 720f;
        public const float PageHeight = 960f;
        public const float BookWidth = 1440f;

        public Camera UiCamera { get; private set; }
        public ComicPageManager Manager { get; private set; }
        public SaveService Saves { get; private set; }
        public StoryStage Stage { get; private set; }
        /// <summary>终章编程面板（测试和截图从这里进）。</summary>
        public CodePanel CodePanel
        {
            get { return codePanel; }
        }

        private ChoicePanel choicePanel;
        private KnowledgeCardPopup cardPopup;
        private ChapterSelect chapterSelect;
        private KnowledgeCollection collection;
        private MenuPanel menuPanel;
        private EndingPanel endingPanel;
        private TitlePanel titlePanel;
        private CodePanel codePanel;
        private AssemblyBench assemblyBench;
        private StoryActivity storyActivity;
        private MapExplorer mapExplorer;
        private bool reviewing;
        private NavBar navBar;
        private InputController input;
        private bool titleOpen;
        private bool menuOpen;
        private bool closingAll;

        private void Awake()
        {
            BuildCamera();
            var canvas = BuildCanvas();

            var viewport = UiKit.Stretch(canvas.transform, "Viewport");
            Stage = viewport.gameObject.AddComponent<StoryStage>();
            Stage.Build();
            // 鼠标翻页的箭头和菜单按钮压在最底下，被后来的面板盖住
            navBar = CreateWidget<NavBar>(canvas.transform, 1);

            Manager = gameObject.AddComponent<ComicPageManager>();
            Saves = gameObject.AddComponent<SaveService>();
            Manager.RegisterSaveService(Saves);

            endingPanel = CreateWidget<EndingPanel>(canvas.transform, 1);
            choicePanel = CreateWidget<ChoicePanel>(canvas.transform, 2);
            cardPopup = CreateWidget<KnowledgeCardPopup>(canvas.transform, 3);
            codePanel = CreateWidget<CodePanel>(canvas.transform, 4);
            assemblyBench = CreateWidget<AssemblyBench>(canvas.transform, 5);
            storyActivity = CreateWidget<StoryActivity>(canvas.transform, 6);
            mapExplorer = CreateWidget<MapExplorer>(canvas.transform, 7);
            chapterSelect = CreateWidget<ChapterSelect>(canvas.transform, 8);
            collection = CreateWidget<KnowledgeCollection>(canvas.transform, 9);
            menuPanel = CreateWidget<MenuPanel>(canvas.transform, 10);
            titlePanel = CreateWidget<TitlePanel>(canvas.transform, 11);

            WireWidgets();

            // 绘制顺序：页面显示区垫底，翻页箭头和菜单按钮在它上面，各个面板再往上。
            // 面板是按序号往画布里插的，会把原来的页面显示区一路挤到最后，所以这里把它挪回最底下。
            viewport.SetSiblingIndex(0);
            navBar.transform.SetSiblingIndex(1);
        }

        private void BuildCamera()
        {
            var cameraObject = new GameObject("UiCamera", typeof(Camera), typeof(AudioListener));
            cameraObject.transform.SetParent(transform, false);
            UiCamera = cameraObject.GetComponent<Camera>();
            UiCamera.orthographic = true;
            UiCamera.orthographicSize = ReferenceHeight / 2f;
            UiCamera.clearFlags = CameraClearFlags.SolidColor;
            UiCamera.backgroundColor = new Color(0.08f, 0.06f, 0.05f, 1f);
            UiCamera.cullingMask = ~0;
        }

        private Canvas BuildCanvas()
        {
            var canvasObject = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = UiCamera;
            canvas.planeDistance = 10f;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(ReferenceWidth, ReferenceHeight);
            // 按窗口高度缩放：漫画页是竖的，不管窗口是 4:3、16:10 还是 21:9，页面都正好占满窗口高度，
            // 不会用不满（偏高的窗口）也不会超出上下边（偏宽的窗口）。比设计尺寸窄的窗口由各面板自己的 FitWindow 收缩。
            scaler.matchWidthOrHeight = 1f;

            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            eventSystem.transform.SetParent(canvasObject.transform, false);
            return canvas;
        }

        private T CreateWidget<T>(Transform canvasTransform, int sibling) where T : Component, IComicWidget
        {
            var root = UiKit.Stretch(canvasTransform, typeof(T).Name);
            root.SetSiblingIndex(Mathf.Min(sibling, canvasTransform.childCount));
            var widget = root.gameObject.AddComponent<T>();
            widget.Build(root);
            return widget;
        }

        private void WireWidgets()
        {
            UiKit.ButtonClicked += id => Manager.ReportButtonClick(id);
            Manager.RegisterCodePanel(codePanel);
            assemblyBench.Bind(Manager);
            Manager.AssemblyRequested += assemblyBench.Show;
            storyActivity.Completed += Manager.ChooseOption;
            storyActivity.MenuRequested += ToggleMenu;
            mapExplorer.Closed += CloseMap;
            mapExplorer.ConversationContinued += Stage.RememberConversation;
            mapExplorer.ActivityAvailable = CanUseMapActivity;
            mapExplorer.OpenActivity = UseMapActivity;
            codePanel.KeyboardActive = () => !menuOpen && !chapterSelect.gameObject.activeSelf
                && !collection.gameObject.activeSelf && !cardPopup.gameObject.activeSelf && !mapExplorer.IsVisible;
            choicePanel.KeyboardActive = codePanel.KeyboardActive;
            navBar.PreviousRequested += () => Previous();
            navBar.NextRequested += () => Advance();
            navBar.MenuRequested += ToggleMenu;
            Manager.SceneArrived += page =>
            {
                cardPopup.Hide();
                choicePanel.Hide();
                storyActivity.Hide();
                mapExplorer.Hide();
                Stage.Show(page, !titleOpen && !reviewing);
                reviewing = false;
            };

            choicePanel.OptionSelected += Manager.ChooseOption;
            Manager.ChoicePresented += nodeId =>
            {
                NodeData node;
                if (Manager.TryGetNode(nodeId, out node) && node.kind == NodeKinds.Code) return; // 终章交给 ICodePanel
                if (OpenNodeMap(nodeId)) return;
                if (storyActivity.TryShow(nodeId)) return;
                choicePanel.Show(node);
            };
            Manager.OptionChosen += (nodeId, optionId, correct) =>
            {
                choicePanel.Hide();
                storyActivity.Hide();
            };
            Manager.FeedbackShown += (nodeId, optionId) => choicePanel.Hide();
            Manager.PageTurnStarted += (from, to) =>
            {
                cardPopup.Hide();
                choicePanel.Hide();
                navBar.SetTurning(true);
            };
            Manager.PageTurnEnded += page => navBar.SetTurning(false);
            Manager.KnowledgeCardUnlocked += cardId =>
            {
                cardPopup.Show(Manager.FindCard(cardId));
                collection.SetCards(Manager.GetUnlockedCards());
                if (titleOpen) cardPopup.Hide(); // 标题画面后面不弹卡
            };
            Manager.ActStarted += actId => chapterSelect.SetActs(Manager.GetActs());
            Manager.FreeModeUnlocked += () => SetFreeModeAvailable(true);

            Manager.EndingReached += (pageId, mark) =>
            {
                CloseAllPanels();
                endingPanel.Show(Stage.Dialogue, Manager.CurrentEpilogueText);
            };

            // 自由编写：通关后从结局画面或菜单进
            endingPanel.FreeModeRequested += () => codePanel.ShowFreeMode();
            menuPanel.FreeModeRequested += () =>
            {
                CloseMenu();
                codePanel.ShowFreeMode();
            };

            cardPopup.Closed += () => { };
            collection.CardSelected += card => cardPopup.Show(card);
            chapterSelect.ActSelected += actId =>
            {
                chapterSelect.Hide();
                assemblyBench.Hide();
                codePanel.ResetStory();
                Manager.JumpToAct(actId);
            };
            // 从菜单点进来的两个列表，关掉就回到菜单；一次关掉全部面板时不回头开菜单
            chapterSelect.Closed += () => { if (!closingAll && !titleOpen) OpenMenu(); };
            collection.Closed += () => { if (!closingAll && !titleOpen) OpenMenu(); };

            titlePanel.StartRequested += ConfirmTitle;
            menuPanel.Resumed += CloseMenu;
            menuPanel.ChapterSelectRequested += OpenChapterSelect;
            menuPanel.CollectionRequested += OpenCollection;
            menuPanel.MapRequested += OpenMap;
            menuPanel.RestartRequested += StartNewGame;
            menuPanel.QuitRequested += () => Application.Quit();

            endingPanel.RestartRequested += StartNewGame;

            input = gameObject.AddComponent<InputController>();
            input.gate = () => !titleOpen && !menuOpen && !chapterSelect.gameObject.activeSelf
                && !collection.gameObject.activeSelf && !assemblyBench.IsVisible && !codePanel.IsVisible
                && !storyActivity.IsVisible && !mapExplorer.IsVisible;
            input.PreviousRequested += () => Previous();
            input.NextRequested += () => Advance();
            input.AdvanceRequested += () => Advance();
            input.MenuToggled += ToggleMenu;

            gameObject.AddComponent<AudioService>().Bind(Manager);
        }

        // FindCard 由 ComicPageManager 提供；弹层直接用 Manager.FindCard(cardId)。

        // ---- 启动流程 ----

        private void Start()
        {
            var story = LoadStoryData();
            SaveData save = null;
            if (Saves.Exists())
            {
                save = Saves.TryLoadExisting();
            }
            codePanel.SetPrograms(LoadProgramSet());
            titleOpen = save == null || SaveService.IsUntouched(save);
            Manager.LoadStory(story, PageSpriteFor, save);
            SetFreeModeAvailable(Manager.IsFreeModeUnlocked);
            // 没有存档、或者存档里还没有任何进度（只在标题画面看了看就退出了）：显示标题画面
            if (save == null || SaveService.IsUntouched(save))
            {
                ShowTitle();
            }
            // 成品自检（Mark8Comic.exe -mark8-smoke）：自己走完全程后退出。平时不带这个参数，什么都不发生。
            if (SmokeRun.Requested) StartCoroutine(SmokeRun.Run(this));
        }

        /// <summary>终章程序：StreamingAssets/program.json。缺了或坏了返回 null，面板退回只剩“继续”，不卡住流程。</summary>
        public ProgramSet LoadProgramSet()
        {
            try
            {
                var path = Path.Combine(Application.streamingAssetsPath, "program.json");
                if (File.Exists(path)) return ProgramLoader.ParseFile(path);
                Debug.LogWarning("program.json 不在 StreamingAssets 里，终章面板只剩“继续”。");
            }
            catch (Exception ex)
            {
                Debug.LogWarning("program.json 读取失败，终章面板只剩“继续”：" + ex.Message);
            }
            return null;
        }

        private void SetFreeModeAvailable(bool available)
        {
            endingPanel.SetFreeModeAvailable(available);
            menuPanel.SetFreeModeAvailable(available);
        }

        /// <summary>优先 StreamingAssets/story.json，缺了或解析不了就用内置样例。</summary>
        public StoryData LoadStoryData()
        {
            try
            {
                var path = Path.Combine(Application.streamingAssetsPath, "story.json");
                if (File.Exists(path)) return StoryLoader.ParseFile(path);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("story.json 读取失败，改用内置样例：" + ex.Message);
            }
            return StoryLoader.Parse(FallbackStory.Json);
        }

        /// <summary>页图按 id 加载；素材缺了就用代码生成的纯色页。</summary>
        public Sprite PageSpriteFor(string pageId)
        {
            var sprite = Resources.Load<Sprite>("Pages/" + pageId);
            return sprite != null ? sprite : UiKit.SolidPageSprite(pageId);
        }

        // ---- 界面动作（测试也从这里进）----

        public void ShowTitle()
        {
            titleOpen = true;
            titlePanel.Show(Manager.StoryTitle);
        }

        public void ConfirmTitle()
        {
            titleOpen = false;
            titlePanel.Hide();
            Stage.ReplayEntrance();
        }

        public bool Advance()
        {
            if (titleOpen || menuOpen || cardPopup.gameObject.activeSelf || assemblyBench.IsVisible || storyActivity.IsVisible
                || mapExplorer.IsVisible
                || codePanel.IsVisible || chapterSelect.gameObject.activeSelf || collection.gameObject.activeSelf
                || Manager.Ended) return false;
            return (!Manager.HasPendingChoice && Stage.Advance()) ||
                (Manager.HasPendingChoice && OpenNodeMap(Manager.CurrentPendingNodeId)) || Manager.TryAdvance();
        }

        public bool Previous()
        {
            if (AnyPanelOpen || Manager.HasPendingChoice || Manager.Ended) return false;
            if (Stage.Previous()) return true;
            reviewing = true;
            if (Manager.TryPrevious()) return true;
            reviewing = false;
            return false;
        }

        /// <summary>重新开始：删档、回到第一幕第一页。</summary>
        public void StartNewGame()
        {
            Saves.Reset();
            CloseAllPanels();
            codePanel.ResetStory();
            mapExplorer.ResetWorld();
            Stage.ResetScene();
            Manager.Restart();
            SetFreeModeAvailable(false);
        }

        public void ToggleMenu()
        {
            if (titleOpen) return;
            if (mapExplorer.IsVisible)
            {
                mapExplorer.Back();
                return;
            }
            if (menuOpen)
            {
                CloseMenu();
            }
            else
            {
                OpenMenu();
            }
        }

        public void OpenMenu()
        {
            if (titleOpen) return;
            menuOpen = true;
            if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
            chapterSelect.Hide();
            collection.Hide();
            menuPanel.Show();
        }

        public void CloseMenu()
        {
            menuOpen = false;
            menuPanel.Hide();
        }

        /// <summary>菜单现在开着。</summary>
        public bool MenuOpen
        {
            get { return menuOpen; }
        }

        /// <summary>收起章节列表（它的“×”按钮）。从菜单进来的话，关掉回到菜单。</summary>
        public void CloseChapterSelect()
        {
            chapterSelect.Hide();
        }

        /// <summary>章节选择（从菜单进）。只列出已经走到过的幕。</summary>
        public void OpenChapterSelect()
        {
            if (titleOpen) return;
            menuPanel.Hide();
            menuOpen = false;
            chapterSelect.SetActs(Manager.GetActs());
            chapterSelect.Show();
        }

        /// <summary>知识卡集（从菜单进）。只列出已经解锁的卡。</summary>
        public void OpenCollection()
        {
            if (titleOpen) return;
            menuPanel.Hide();
            menuOpen = false;
            collection.SetCards(Manager.GetUnlockedCards());
            collection.Show();
        }

        public void OpenMap()
        {
            if (titleOpen) return;
            menuPanel.Hide();
            menuOpen = false;
            mapExplorer.Show(Stage.CurrentScene);
        }

        private void CloseMap()
        {
            mapExplorer.Hide();
        }

        private bool OpenNodeMap(string node)
        {
            switch (node)
            {
                case "n01": return mapExplorer.Show("club_room");
                case "n03": return mapExplorer.Show("surplus_shop");
                case "n05": return mapExplorer.Show("parts_market");
                case "n06": return mapExplorer.Show("workbench");
                case "n07":
                case "n08": return mapExplorer.Show("desk_wall");
                default: return false;
            }
        }

        private bool CanUseMapActivity(string activity)
        {
            if (activity == "assembly") return Manager.AssemblyPending && !Stage.HasNext;
            if (activity == "n01a" || activity == "n01b") return Manager.CurrentPendingNodeId == "n01";
            return Manager.CurrentPendingNodeId == activity;
        }

        private bool UseMapActivity(string activity)
        {
            if (!CanUseMapActivity(activity)) return false;
            CloseMap();
            if (activity == "assembly")
            {
                assemblyBench.Show();
                return true;
            }
            if (activity == "n01a" || activity == "n01b") Manager.ChooseOption(activity);
            else storyActivity.TryShow(activity);
            return true;
        }

        public void CloseAllPanels()
        {
            closingAll = true;
            try
            {
                titleOpen = false;
                menuOpen = false;
                titlePanel.Hide();
                menuPanel.Hide();
                chapterSelect.Hide();
                collection.Hide();
                cardPopup.Hide();
                choicePanel.Hide();
                codePanel.Hide();
                assemblyBench.Hide();
                storyActivity.Hide();
                mapExplorer.Hide();
                endingPanel.Hide();
            }
            finally
            {
                closingAll = false;
            }
        }

        public bool AnyPanelOpen
        {
            get
            {
                return titleOpen || menuOpen || chapterSelect.gameObject.activeSelf
                    || collection.gameObject.activeSelf || cardPopup.gameObject.activeSelf
                    || endingPanel.gameObject.activeSelf || titlePanel.gameObject.activeSelf
                    || codePanel.gameObject.activeSelf || assemblyBench.IsVisible || storyActivity.IsVisible
                    || mapExplorer.IsVisible;
            }
        }
    }
}
