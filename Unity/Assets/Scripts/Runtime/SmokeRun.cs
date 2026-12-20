using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using Mark8Comic.Core.Story;
using Mark8Comic.Runtime.Story;
using Mark8Comic.Runtime.Widgets;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Mark8Comic.Runtime
{
    /// <summary>
    /// 成品自检：启动参数带 -mark8-smoke 时，游戏从头走到结局，完成组装、接线、键入和运行。
    /// 再进自由编写把示例跑一遍，把结果写进日志后退出（退出码 0 = 通过，3 = 失败）。
    /// 再带 -mark8-shots &lt;目录&gt; 的话，沿途在九个时机各截一张图（标题、第一页、翻页翻到一半……），用来看成品里画得对不对。
    /// 编辑器里的测试覆盖不到“打出来的包”（场景、StreamingAssets、第三方库、着色器有没有进包），这一段专管这个。
    /// 平时双击玩不带这些开关，这里什么都不做。
    /// </summary>
    public static class SmokeRun
    {
        public const string Switch = "-mark8-smoke";
        public const string ShotSwitch = "-mark8-shots";
        public const string Ok = "MARK8_SMOKE_OK";
        public const string Fail = "MARK8_SMOKE_FAIL";
        public const int FailExitCode = 3;

        /// <summary>走到这里该截一张图。Delay 是截图前先等几秒（比如等翻页翻到一半）。</summary>
        public sealed class ShotRequest
        {
            public readonly string Name;
            public readonly float Delay;

            public ShotRequest(string name, float delay = 0f)
            {
                Name = name;
                Delay = delay;
            }
        }

        public static bool Requested
        {
            get { return Array.IndexOf(Environment.GetCommandLineArgs(), Switch) >= 0; }
        }

        /// <summary>截图目录（-mark8-shots 后面那个参数）。没带这个开关、或者目录建不出来，返回 null。</summary>
        public static string ShotDirectory()
        {
            try
            {
                var args = Environment.GetCommandLineArgs();
                int at = Array.IndexOf(args, ShotSwitch);
                if (at < 0 || at + 1 >= args.Length) return null;
                Directory.CreateDirectory(args[at + 1]);
                return args[at + 1];
            }
            catch (Exception)
            {
                return null;
            }
        }

        /// <summary>成品入口：跑完写日志、退出。自检前备份存档，跑完还原，不动玩家的进度。</summary>
        public static IEnumerator Run(ComicApp app)
        {
            // 窗口在后台也要照常跑，不然自检会停住
            Application.runInBackground = true;
            string step = "startup", summary = "", failure = null;
            byte[] backup = null;
            try
            {
                if (app.Saves.Exists()) backup = File.ReadAllBytes(app.Saves.Path);
            }
            catch (Exception)
            {
                backup = null;
            }

            string shots = ShotDirectory();
            if (shots != null)
            {
                Debug.Log("自检截图目录：" + shots);
                yield return null;
                yield return Capture(app.UiCamera, shots, new ShotRequest("01-start"));
            }

            var walk = Walk(app, s => step = s, s => summary = s);
            while (true)
            {
                bool moved;
                try
                {
                    moved = walk.MoveNext();
                }
                catch (Exception ex)
                {
                    failure = step + "：" + ex.Message;
                    break;
                }
                if (!moved) break;
                var request = walk.Current as ShotRequest;
                if (request != null)
                {
                    if (shots != null) yield return Capture(app.UiCamera, shots, request);
                    else yield return null;
                    continue;
                }
                yield return walk.Current;
            }

            try
            {
                app.Saves.Reset();
                // 自检开始前如果只有一份崭新的存档（游戏一启动就会写一份），就不必还原：有没有它，下次都从标题画面开始
                if (backup != null && !SaveService.IsUntouched(StoryLoader.SaveFromJson(Encoding.UTF8.GetString(backup))))
                {
                    File.WriteAllBytes(app.Saves.Path, backup);
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("自检还原存档失败：" + ex.Message);
            }

            if (failure == null)
            {
                Debug.Log(Ok + " " + summary);
                Application.Quit(0);
            }
            else
            {
                Debug.LogError(Fail + " " + failure);
                Application.Quit(FailExitCode);
            }
        }

        /// <summary>
        /// 走一遍：先点清包里的素材（页图、卷页书、音效），再从第一页走到结局，最后进自由编写。
        /// 哪一步不对就抛异常（消息是“怎么了”），走完把小结交给 summary。
        /// 沿途会交出几个 ShotRequest，由外面决定截不截图。
        /// </summary>
        public static IEnumerator Walk(ComicApp app, Action<string> step, Action<string> summary)
        {
            var manager = app.Manager;
            var panel = app.CodePanel;

            step("素材");
            var story = app.LoadStoryData();
            var flow = new StoryFlow(story);
            var pageIds = flow.OrderedPages();
            Require(manager.StoryLoaded, "漫画没有装进页面管理器");
            Require(manager.StoryTitle == story.title, "装进去的不是 story.json（标题对不上）");
            foreach (string pageId in pageIds)
            {
                var sprite = Resources.Load<Sprite>("Pages/" + pageId);
                Require(sprite != null, "页图不在包里：" + pageId);
                Require(sprite.rect.width >= ComicApp.PageWidth && sprite.rect.height >= ComicApp.PageHeight,
                    "页图尺寸不对：" + pageId + " " + sprite.rect.width + "×" + sprite.rect.height);
            }
            foreach (var actor in new[] { "player", "sal" })
                for (int frame = 0; frame < 8; frame++)
                    Require(Resources.Load<Sprite>($"StoryActors/{actor}/{frame}") != null, "缺少角色进场帧：" + actor);
            foreach (var page in story.pages.Values)
                foreach (var beat in page.panels)
                {
                    foreach (string suffix in new[] { "", "_mid", "_near" })
                        Require(Resources.Load<Sprite>("StorySets/" + beat.scene + suffix) != null, "缺少场景图层：" + beat.scene + suffix);
                    if (beat.props != null)
                        foreach (string prop in beat.props)
                            Require(Resources.Load<Sprite>("StoryProps/" + prop) != null, "缺少道具：" + prop);
                }

            var sfxPath = Path.Combine(Application.streamingAssetsPath, "sfx.json");
            Require(File.Exists(sfxPath), "sfx.json 不在包里");
            var sounds = JObject.Parse(File.ReadAllText(sfxPath))["sounds"] as JArray;
            Require(sounds != null && sounds.Count > 0, "sfx.json 里没有音效");
            foreach (JToken entry in sounds)
            {
                string id = (string)entry["id"];
                if (string.IsNullOrEmpty(id)) continue;
                Require(Resources.Load<AudioClip>("Sfx/" + id) != null, "音效不在包里：" + id);
            }

            step("重新开始");
            var programs = app.LoadProgramSet();
            Require(programs != null && programs.Find("hello_world") != null, "program.json 不在包里");
            app.StartNewGame();
            yield return null;
            yield return null;
            Require(manager.CurrentPageId == flow.StartPage, "新游戏没有从第一页开始：" + manager.CurrentPageId);
            Require(!app.AnyPanelOpen && app.Stage.IsEntering, "新游戏没有播放角色进场");
            yield return new ShotRequest("01-entrance", 0.28f);
            while (app.Stage.IsEntering) yield return null;
            bool cardArrived = false;   // 刚到的这一页解锁了知识卡（弹层正开着）
            manager.KnowledgeCardUnlocked += cardId => cardArrived = true;
            int nodes = 0;
            yield return new ShotRequest("02-page");

            bool firstNode = true, cardShotTaken = false;
            bool workshopChecked = false;
            int guard = 0;
            while (!manager.Ended && guard++ < 200)
            {
                string nodeId = flow.NodeIdOn(manager.CurrentPageId);
                if (manager.AssemblyPending)
                {
                    step("装机与连接 TTY");
                    Require(manager.TryAdvance(), "装机台没有打开");
                    yield return null;
                    yield return new ShotRequest("10-workshop");
                    var assemblyRoot = app.GetComponentInChildren<AssemblyBench>().transform.Find("Bench");
                    var handbookButton = assemblyRoot.Find("Manual").GetComponent<Button>();
                    handbookButton.onClick.Invoke();
                    Require(assemblyRoot.Find("ManualOverlay").gameObject.activeSelf, "装机手册没有打开");
                    assemblyRoot.Find("ManualOverlay/Next").GetComponent<Button>().onClick.Invoke();
                    assemblyRoot.Find("ManualOverlay/Next").GetComponent<Button>().onClick.Invoke();
                    yield return new ShotRequest("15-manual");
                    assemblyRoot.Find("ManualOverlay/Close").GetComponent<Button>().onClick.Invoke();
                    Require(!assemblyRoot.Find("ManualOverlay").gameObject.activeSelf, "装机手册没有关闭");
                    DragWorkshop(app, "SerialPlug", "TtyInput");
                    Require(!manager.TtyConnected, "零件没装齐却接通了 TTY");
                    DragWorkshop(app, "PieceCpu", "SocketMemory");
                    Require(manager.InstalledParts == WorkshopPart.None, "CPU 可以装进内存插槽");
                    DragWorkshop(app, "PieceCpu", "SocketCpu");
                    DragWorkshop(app, "PieceMemory", "SocketMemory");
                    DragWorkshop(app, "PieceFrontPanel", "SocketFrontPanel");
                    Require(manager.InstalledParts == WorkshopPart.All, "三个部件未能安装");
                    DragWorkshop(app, "SerialPlug", "TtyInput");
                    Require(manager.TtyConnected, "串行线接不上 TTY");
                    yield return new ShotRequest("11-workshop-connected");
                    var next = app.GetComponentInChildren<AssemblyBench>().transform.Find("Bench/Next");
                    next.GetComponent<Button>().onClick.Invoke();
                    yield return Settle(app);
                    Require(manager.CurrentPageId != "p20", "接通后不能继续");
                    workshopChecked = true;
                    cardArrived = false;
                    continue;
                }
                if (nodeId == null)
                {
                    step("翻页 " + manager.CurrentPageId);
                    Require(manager.TryAdvance(), "在 " + manager.CurrentPageId + " 上翻不动");
                    yield return Settle(app);
                    if (cardArrived && !cardShotTaken)
                    {
                        cardShotTaken = true;
                        yield return new ShotRequest("04-card");
                    }
                    cardArrived = false;
                    continue;
                }
                var node = flow.GetNode(nodeId);
                step("节点 " + nodeId);
                nodes++;
                Require(manager.TryAdvance(), "在 " + manager.CurrentPageId + " 上进不了节点 " + nodeId);
                Require(nodeId == manager.CurrentPendingNodeId, "节点没有出示：" + nodeId);
                if (node.kind == NodeKinds.Code)
                {
                    var program = programs.Find(node.programRef);
                    Require(program != null, "终章程序不在包里：" + node.programRef);
                    Require(panel.IsVisible && !panel.IsFreeMode, "终章编程面板没有打开");
                    Require(panel.IsTyping && panel.CanRun, "终章没有进入可编辑的汇编稿纸");
                    panel.EditorText = string.Join("\n", program.slots.SelectMany(slot => slot.CorrectOption.asm));
                    yield return new ShotRequest("06-code");
                    panel.ClickRun();
                    Require(panel.IsRunning, "模拟器没有跑起来");
                    yield return Settle(app);
                    Require(panel.Solved, "电传没有打出 HELLO WORLD：" + panel.StoryPaperText);
                    yield return new ShotRequest("07-printed");
                    panel.ClickRun(); // 按钮现在是“继续”
                    yield return Settle(app);
                    cardArrived = false;
                    continue;
                }
                if (firstNode)
                {
                    firstNode = false;
                    yield return new ShotRequest("05-choice");
                }
                var option = node.options.Find(o => node.kind == NodeKinds.Story || o.correct);
                Require(option != null, "节点没有可走的选项：" + nodeId);
                if (nodeId == "n03" || nodeId == "n05" || nodeId == "n06" || nodeId == "n07" || nodeId == "n08")
                {
                    var explorer = app.GetComponentInChildren<MapExplorer>();
                    Require(explorer != null && explorer.IsVisible, "剧情没有进入地图：" + nodeId);
                    yield return null;
                    ClickSpot(app, explorer, nodeId);
                    Require(!explorer.IsVisible, "地图物件没有打开实操：" + nodeId);
                }
                if (nodeId == "n07")
                {
                    yield return null;
                    var station = app.GetComponentInChildren<StoryActivity>();
                    Require(station != null, "串行接线工作区未打开");
                    var controls = station.transform.Find("Station/Activity");
                    var next = station.transform.Find("Station/Continue").GetComponent<Button>();
                    DragControl(app, controls, "Plug", "Port1");
                    Require(!next.interactable, "接到错误端口也能继续");
                    DragControl(app, controls, "Plug", "Port3");
                    Require(next.interactable, "接到 3 号端口后无法继续");
                    yield return new ShotRequest("16-serial");
                    next.onClick.Invoke();
                }
                else if (nodeId == "n06")
                {
                    yield return null;
                    var controls = ActivityControls(app, out var next);
                    DragControl(app, controls, "Probe", "Pin3");
                    DragControl(app, controls, "Probe", "Pin1");
                    Require(!controls.Find("Bridge").gameObject.activeSelf && !next.interactable,
                        "只检查正常引脚就可以继续");
                    DragControl(app, controls, "Probe", "Pin2");
                    ClickControl(controls, "Bridge");
                    Require(next.interactable, "找出焊桥后无法继续");
                    yield return new ShotRequest("17-meter");
                    next.onClick.Invoke();
                }
                else if (nodeId == "n03")
                {
                    yield return null;
                    var controls = ActivityControls(app, out var next);
                    ClickControl(controls, "Chip0");
                    ClickControl(controls, "Chip0");
                    Require(controls.Find("Count").GetComponent<Text>().text == "1 / 8", "已点过的芯片被重复计数");
                    for (int chip = 1; chip < 8; chip++) ClickControl(controls, "Chip" + chip);
                    Require(next.interactable, "内存板的 8 片芯片检查完成后无法继续");
                    yield return new ShotRequest("13-memory");
                    next.onClick.Invoke();
                }
                else if (nodeId == "n05")
                {
                    yield return null;
                    var controls = ActivityControls(app, out var next);
                    ClickControl(controls, "Box2");
                    ClickControl(controls, "Buy");
                    Require(!next.interactable, "1101 被当成 8008 买下了");
                    ClickControl(controls, "Box1");
                    ClickControl(controls, "Buy");
                    Require(!next.interactable, "只看了一家报价就能购买");
                    ClickControl(controls, "Box0");
                    ClickControl(controls, "Buy");
                    Require(!next.interactable, "选择最高价也能继续");
                    ClickControl(controls, "Box1");
                    ClickControl(controls, "Buy");
                    Require(next.interactable, "比价后无法购买 8008");
                    yield return new ShotRequest("14-market");
                    next.onClick.Invoke();
                }
                else if (nodeId == "n08")
                {
                    yield return null;
                    var controls = ActivityControls(app, out var next);
                    ClickControl(controls, "Bit3");
                    ClickControl(controls, "Latch");
                    Require(!next.interactable, "错误字节也被装入 A");
                    ClickControl(controls, "Bit6");
                    ClickControl(controls, "Latch");
                    Require(next.interactable && controls.Find("Byte").GetComponent<Text>().text.StartsWith("01001000"),
                        "前面板无法为 H 装入字节 48H");
                    yield return new ShotRequest("18-switches");
                    next.onClick.Invoke();
                }
                else if (nodeId == "n01")
                {
                    var explorer = app.GetComponentInChildren<MapExplorer>();
                    Require(explorer != null && explorer.LocationId == "club_room", "俱乐部地图没有打开");
                    var room = explorer.transform.Find("MapWindow");
                    ClickSpot(app, explorer, "n01a");
                    Require(explorer.InDialogue && room.Find("Dialogue/Prop").GetComponent<Image>().sprite != null, "杂志特写没有打开");
                    yield return new ShotRequest("12-magazine");
                    ClickControl(room, "Dialogue/Back");
                    Require(manager.CurrentPendingNodeId == "n01", "收起杂志误选分支");
                    ClickSpot(app, explorer, "n01b");
                    Require(explorer.InDialogue && room.Find("Dialogue/Cast/ray").gameObject.activeInHierarchy, "雷没有进场");
                    yield return new ShotRequest("12-club", 1.05f);
                    ClickControl(room, "Dialogue/Confirm");
                    Require(manager.CurrentPageId == "p04", "雷的对话没有通向剧情");
                    yield return new ShotRequest("19-ray", 1.05f);
                }
                else if (nodeId == "n04")
                {
                    manager.ChooseOption("n04b");
                    Require(manager.CurrentPageId == "p12", "机房分支没有进入黛娜的剧情");
                    yield return new ShotRequest("20-dana", 1.05f);
                }
                else manager.ChooseOption(option.id);
                yield return Settle(app);
                if (cardArrived && !cardShotTaken)
                {
                    cardShotTaken = true;
                    yield return new ShotRequest("04-card");
                }
                cardArrived = false;
            }

            step("结局");
            Require(manager.Ended, "没有走到结局，停在：" + manager.CurrentPageId);
            Require(workshopChecked && manager.TtyConnected, "没有完成装机与接线");
            Require(manager.CurrentPageId == flow.EndingPage, "结局页不对：" + manager.CurrentPageId);
            Require(manager.IsFreeModeUnlocked, "通关没有解锁自由编写");
            Require(app.Saves.Exists(), "存档没有写盘");
            while (app.Stage.IsEntering) yield return null;
            yield return new ShotRequest("08-ending");

            step("自由编写");
            panel.ShowFreeMode();
            Require(panel.IsVisible && panel.IsFreeMode, "自由编写面板没有打开");
            panel.RunFree();
            Require(panel.IsRunning, "自由编写的模拟器没有跑起来");
            yield return Settle(app);
            Require(CodePanel.SameText(panel.FreePaperText, "HELLO WORLD"), "自由编写的电传打出：" + panel.FreePaperText);
            yield return new ShotRequest("09-free");
            panel.Hide();

            step("菜单");
            app.OpenMenu();
            Require(app.MenuOpen, "菜单没有打开");
            var mapButton = app.GetComponentInChildren<MenuPanel>().transform
                .Find("Panel/Menu_menu_map").GetComponent<Button>();
            mapButton.onClick.Invoke();
            yield return null;
            var map = app.GetComponentInChildren<MapExplorer>();
            Require(map != null && map.IsVisible, "地图探索没有打开");
            var view = map.transform.Find("MapWindow");
            Require(view.Find("Scene/Actors") == null, "调查场景不应出现行走角色");
            map.Show("newsstand_dusk");
            yield return null;
            ClickSpot(app, map, "报社老板");
            Require(map.InDialogue, "报摊无法交谈");
            yield return new ShotRequest("21-street-map", 1.05f);
            app.ToggleMenu();
            Require(map.IsVisible && !map.InDialogue, "返回没有收起特写");
            ClickControl(view, "Travel/club_room");
            yield return null;
            Require(map.LocationId == "club_room", "无法进入俱乐部");
            ClickSpot(app, map, "无线电台");
            var radio = view.Find("Scene/Objects/Device 无线电台").GetComponent<Image>();
            Require(radio.enabled, "电台指示灯没有亮");
            ClickSpot(app, map, "无线电台");
            Require(!radio.enabled, "电台无法关闭");
            ClickControl(view, "Hints");
            yield return new ShotRequest("22-club-map");
            ClickSpot(app, map, "出门到街角");
            Require(map.LocationId == "newsstand_dusk", "无法点击门返回街角");
            int spotCount = 0;
            var rooms = (JArray)JObject.Parse(Resources.Load<TextAsset>("StoryMaps/maps").text)["maps"];
            foreach (var scene in rooms)
            {
                map.Show((string)scene["id"]);
                yield return null;
                ClickControl(view, "Hints");
                yield return null;
                foreach (var point in scene["points"])
                {
                    if (point["w"] == null) continue;
                    var target = (string)point["label"];
                    var hit = HitSpot(app, map, target);
                    Require(hit.Find("Hint").GetComponent<CanvasGroup>().alpha > 0, "主动提示未显示：" + target);
                    CheckHit(app, (RectTransform)hit.Find("Hint/Plate"), hit);
                    spotCount++;
                }
                yield return new ShotRequest("scene-" + map.LocationId);
            }
            map.transform.Find("MapWindow/Close").GetComponent<Button>().onClick.Invoke();
            Require(!map.IsVisible && !app.MenuOpen && manager.Ended, "返回地图后改变了剧情进度");
            app.OpenChapterSelect();
            Require(!app.MenuOpen, "打开章节列表后菜单没有收起");
            app.CloseAllPanels();
            Require(!app.AnyPanelOpen, "关闭全部面板之后还有面板开着");

            summary("pages=" + pageIds.Count + " nodes=" + nodes + " cards=" + manager.GetUnlockedCards().Count
                + " hotspots=" + spotCount + " entrance=1 sounds=" + sounds.Count + " workshop=1 typed=1 freeMode=1");
        }

        private static RectTransform HitSpot(ComicApp app, MapExplorer map, string label)
        {
            Canvas.ForceUpdateCanvases();
            var rect = map.transform.Find("MapWindow/Scene/Objects/" + label) as RectTransform;
            Require(rect != null && rect.gameObject.activeInHierarchy, "没有交互区：" + label);
            CheckHit(app, rect, rect);
            return rect;
        }

        private static void CheckHit(ComicApp app, RectTransform rect, RectTransform owner)
        {
            Canvas.ForceUpdateCanvases();
            var pointer = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(app.UiCamera, rect.TransformPoint(rect.rect.center))
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, hits);
            Require(hits.Count > 0 && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hits[0].gameObject)
                == owner.gameObject, "交互被遮挡：" + owner.name + " / " + rect.name +
                "，实际命中 " + (hits.Count == 0 ? "空白" : hits[0].gameObject.name));
        }

        private static void ClickSpot(ComicApp app, MapExplorer map, string key)
        {
            var rooms = JObject.Parse(Resources.Load<TextAsset>("StoryMaps/maps").text)["maps"];
            var scene = rooms.First(r => (string)r["id"] == map.LocationId);
            string label = (string)scene["points"].First(p => (string)p["label"] == key || (string)p["activity"] == key)["label"];
            var hit = HitSpot(app, map, label);
            var pointer = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
            ExecuteEvents.Execute(hit.gameObject, pointer, ExecuteEvents.pointerEnterHandler);
            Require(hit.Find("Hint").GetComponent<CanvasGroup>().alpha > 0, "悬停未显示名称：" + label);
            var plate = (RectTransform)hit.Find("Hint/Plate");
            CheckHit(app, plate, hit);
            ExecuteEvents.ExecuteHierarchy(plate.gameObject, pointer, ExecuteEvents.pointerClickHandler);
            ExecuteEvents.Execute(hit.gameObject, pointer, ExecuteEvents.pointerExitHandler);
        }

        private static Transform ActivityControls(ComicApp app, out Button next)
        {
            var station = app.GetComponentInChildren<StoryActivity>();
            Require(station != null, "实操面板未打开");
            next = station.transform.Find("Station/Continue").GetComponent<Button>();
            return station.transform.Find("Station/Activity");
        }

        private static void ClickControl(Transform parent, string name)
        {
            var button = parent.Find(name)?.GetComponent<Button>();
            Require(button != null && button.isActiveAndEnabled && button.interactable, "控件无法点击：" + name);
            button.onClick.Invoke();
        }

        private static void DragWorkshop(ComicApp app, string piece, string target)
        {
            var bench = app.GetComponentInChildren<AssemblyBench>();
            Require(bench != null && bench.IsVisible, "找不到装机台");
            DragControl(app, bench.transform.Find("Bench"), piece, target);
        }

        private static void DragControl(ComicApp app, Transform parent, string piece, string target)
        {
            var source = parent.Find(piece) as RectTransform;
            var destination = parent.Find(target) as RectTransform;
            Require(source != null && destination != null, "找不到拖拽控件：" + piece + " → " + target);
            Canvas.ForceUpdateCanvases();
            var data = new PointerEventData(EventSystem.current)
            {
                position = RectTransformUtility.WorldToScreenPoint(app.UiCamera, source.TransformPoint(source.rect.center)),
                button = PointerEventData.InputButton.Left,
            };
            var hits = new List<RaycastResult>();
            EventSystem.current.RaycastAll(data, hits);
            Require(hits.Count > 0 && hits[0].gameObject == source.gameObject,
                "拖拽控件未命中：" + piece + "，命中 " + (hits.Count > 0 ? hits[0].gameObject.name : "空白"));
            data.pointerPressRaycast = hits[0];
            data.pressPosition = data.position;
            ExecuteEvents.Execute(source.gameObject, data, ExecuteEvents.beginDragHandler);
            data.position = RectTransformUtility.WorldToScreenPoint(app.UiCamera, destination.TransformPoint(destination.rect.center));
            ExecuteEvents.Execute(source.gameObject, data, ExecuteEvents.dragHandler);
            ExecuteEvents.Execute(source.gameObject, data, ExecuteEvents.endDragHandler);
        }

        /// <summary>
        /// 截一张图：先等够 Delay，等这一帧画完，把界面相机画到一张和屏幕同尺寸的贴图上存成 PNG，再等一帧。
        /// 工程没带截图模块，所以照编辑器截图测试的办法自己画、自己读像素。
        /// </summary>
        private static IEnumerator Capture(Camera camera, string dir, ShotRequest request)
        {
            if (request.Delay > 0f) yield return new WaitForSeconds(request.Delay);
            yield return new WaitForEndOfFrame();
            int width = Screen.width, height = Screen.height;
            var target = new RenderTexture(width, height, 24);
            camera.targetTexture = target;
            Canvas.ForceUpdateCanvases();
            camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = target;
            var image = new Texture2D(width, height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            RenderTexture.active = previous;
            camera.targetTexture = null;
            File.WriteAllBytes(Path.Combine(dir, request.Name + ".png"), image.EncodeToPNG());
            UnityEngine.Object.Destroy(image);
            target.Release();
            UnityEngine.Object.Destroy(target);
            Debug.Log("MARK8_SHOT " + request.Name + " " + width + "x" + height);
            yield return null;
        }

        /// <summary>等翻页动画和电传打印都停下来。</summary>
        private static IEnumerator Settle(ComicApp app)
        {
            float waited = 0f;
            while ((app.Manager.IsBusy || app.CodePanel.IsRunning) && waited < 30f)
            {
                waited += Time.unscaledDeltaTime;
                yield return null;
            }
            Require(!app.Manager.IsBusy, "翻页动画没有停下来");
            Require(!app.CodePanel.IsRunning, "电传没有打完");
            yield return null;
            yield return null;
        }

        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }
    }
}
