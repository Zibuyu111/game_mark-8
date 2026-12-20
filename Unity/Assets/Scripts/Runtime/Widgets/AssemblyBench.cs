using System;
using System.Collections.Generic;
using Mark8Comic.Core.Story;
using Mark8Comic.Runtime.Ui;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Mark8Comic.Runtime.Widgets
{
    public sealed class AssemblyBench : MonoBehaviour, IComicWidget
    {
        private const float Width = 1520f;
        private const float Height = 850f;
        private static readonly Vector2 TopLeft = new Vector2(0f, 1f);
        private static readonly Color Board = new Color32(33, 54, 45, 255);
        private static readonly Color Slot = new Color32(27, 44, 40, 255);
        private static readonly Color Gold = new Color32(232, 177, 77, 255);
        private static readonly Color Wired = new Color32(151, 203, 114, 255);
        private static readonly Color Paper = new Color32(245, 230, 190, 255);

        private sealed class Part
        {
            public WorkshopPart Id;
            public RectTransform Tray;
            public RectTransform Socket;
            public Image Installed;
            public Image Well;
            public Text Label;
        }

        private readonly List<Part> parts = new List<Part>();
        private ComicPageManager manager;
        private RectTransform window;
        private Image ghost;
        private Image cable;
        private RectTransform plug;
        private RectTransform ttyPort;
        private Text status;
        private Button next;
        private GameObject manual;
        private Text manualPage;
        private Text manualTitle;
        private Text manualBody;
        private Image manualIllustration;
        private int manualIndex;
        private WorkshopPart? drag;

        public bool IsVisible => gameObject.activeSelf;

        public void Bind(ComicPageManager pageManager) => manager = pageManager;

        public void Build(Transform parent)
        {
            UiKit.Background(UiKit.Stretch(parent, "Backdrop"), UiKit.BackdropColor);
            window = UiKit.Anchored(parent, "Bench", Vector2.one / 2f, Vector2.one / 2f,
                new Vector2(Width, Height), Vector2.zero);
            UiKit.Instrument(window, "bench");
            Caption("Mark-8 装机台", 48, 29, 580, 65, 38, TextAnchor.MiddleLeft, Paper);
            status = Caption(string.Empty, 636, 29, 827, 65, 23, TextAnchor.MiddleRight, Paper);

            Caption("零件托盘", 56, 151, 270, 44, 27, TextAnchor.MiddleLeft, UiKit.InkColor);
            Caption("MARK-8", 414, 152, 575, 52, 32, TextAnchor.MiddleLeft, Paper);
            Caption("TTY · 110 波特", 1090, 153, 340, 52, 29, TextAnchor.MiddleLeft, UiKit.InkColor);

            Picture("teletype", 1109, 235, 329, 298);
            AddPart(WorkshopPart.Cpu, "chip8008", "Intel 8008", 207, 441, 245, 246, 123);
            AddPart(WorkshopPart.Memory, "chip1101", "1101 内存", 367, 731, 245, 246, 123);
            AddPart(WorkshopPart.FrontPanel, "front_panel", "前面板", 527, 441, 412, 536, 133);

            cable = UiKit.Background(Place("Cable", 0, 0, 1, 12), Gold);
            cable.raycastTarget = false;
            plug = Port("SerialPlug", "输出 3:0", 843, 607, Board);
            ttyPort = Port("TtyInput", "TTY 输入", 1109, 607, Slot);
            AttachDrag(plug, WorkshopPart.None);
            ghost = Picture("DragPreview", 0, 0, 1, 1);

            var back = UiKit.Button(window, "Back", "返回剧情", "assembly_back", Hide, TopLeft, TopLeft,
                new Vector2(244, 75), new Vector2(36, -738), 26);
            next = UiKit.Button(window, "Next", "继续剧情", "assembly_next", Continue,
                TopLeft, TopLeft, new Vector2(286, 75), new Vector2(1199, -738), 27);
            UiKit.InstrumentKey(back);
            UiKit.InstrumentKey(next, true);
            BuildManual();
            FitWindow();
            Hide();
        }

        public void Show()
        {
            gameObject.SetActive(true);
            FitWindow();
            Refresh();
        }

        public void Hide()
        {
            drag = null;
            if (manual != null) manual.SetActive(false);
            gameObject.SetActive(false);
        }

        private void BuildManual()
        {
            var open = UiKit.Button(window, "Manual", "查看装机手册", "assembly_manual", () =>
            {
                manualIndex = 0;
                UpdateManual();
                manual.SetActive(true);
                manual.transform.SetAsLastSibling();
            }, TopLeft, TopLeft, new Vector2(250, 75), new Vector2(295, -738), 24);
            UiKit.InstrumentKey(open);

            manual = new GameObject("ManualOverlay", typeof(RectTransform));
            manual.transform.SetParent(window, false);
            var root = manual.GetComponent<RectTransform>();
            root.anchorMin = root.anchorMax = TopLeft;
            root.pivot = TopLeft;
            root.sizeDelta = new Vector2(1390, 720);
            root.anchoredPosition = new Vector2(65, -66);
            UiKit.Box(root, new Color32(239, 224, 184, 255), new Color32(64, 50, 48, 255));
            var bar = PlaceIn(root, "ManualBar", 0, 0, 1390, 78);
            UiKit.Background(bar, new Color32(32, 51, 59, 255));
            manualTitle = TextIn(root, "Title", "", 34, 28, 700, 48, 31, Paper);
            manualPage = TextIn(root, "Page", "", 1150, 28, 190, 48, 22, Gold, TextAnchor.MiddleRight);
            manualBody = TextIn(root, "Body", "", 72, 150, 690, 425, 29, UiKit.InkColor);
            manualIllustration = PlaceIn(root, "Illustration", 830, 155, 460, 360).gameObject.AddComponent<Image>();
            manualIllustration.preserveAspect = true;
            manualIllustration.raycastTarget = false;
            var previous = UiKit.Button(root, "Previous", "上一页", "assembly_manual_previous", () =>
            {
                if (manualIndex > 0) { manualIndex--; UpdateManual(); }
            }, TopLeft, TopLeft, new Vector2(210, 68), new Vector2(72, -625), 24);
            var close = UiKit.Button(root, "Close", "回到装机台", "assembly_manual_close", () => manual.SetActive(false),
                TopLeft, TopLeft, new Vector2(250, 68), new Vector2(570, -625), 24);
            var following = UiKit.Button(root, "Next", "下一页", "assembly_manual_next", () =>
            {
                if (manualIndex < 5) { manualIndex++; UpdateManual(); }
            }, TopLeft, TopLeft, new Vector2(210, 68), new Vector2(1090, -625), 24, new Color32(161, 77, 46, 255));
            UiKit.InstrumentKey(previous);
            UiKit.InstrumentKey(close, true);
            UiKit.InstrumentKey(following, true);
            manual.SetActive(false);
        }

        private void UpdateManual()
        {
            string[] titles =
            {
                "装机手册 · 1  /  顺序",
                "装机手册 · 2  /  8008",
                "装机手册 · 3  /  1101 内存",
                "装机手册 · 4  /  前面板",
                "装机手册 · 5  /  TTY 接线",
                "装机手册 · 6  /  通电检查"
            };
            string[] bodies =
            {
                "先断电。\n\n1  插入 Intel 8008\n2  插入 8 片 1101\n3  接上 Mark-8 前面板\n4  最后连接电传机。",
                "8008 放进 CPU 插槽。\n\n芯片缺口对准插槽左侧的标记，所有引脚都要落在插槽里。不要把它装进内存插槽。",
                "8 片 1101 并排组成 8 位字节。\n\n每片提供一位数据，D0 到 D7 合起来才是一个字节。芯片方向保持一致。",
                "前面板插入主板的长插槽。\n\n拨码开关用于输入测试字节，红色 LED 显示当前数据。边缘触点要完全压入。",
                "接线单写着 OUTPUT 3:0 → TTY。\n\n把串行输出插头接到 TTY 输入。Mark-8 以 20 mA 电流环、110 波特逐位发送。",
                "装错插槽或接错端口不会损坏机器，可以拿回来重试。\n\n确认三个部件都亮起绿色，再连接 TTY。接通后按“继续剧情”。"
            };
            string[] pictures = { "Workshop/pcb", "Workshop/chip8008", "Workshop/chip1101",
                "Workshop/front_panel", "Workshop/teletype", "StoryProps/multimeter" };
            manualTitle.text = titles[manualIndex];
            manualBody.text = bodies[manualIndex];
            manualPage.text = (manualIndex + 1) + " / 6";
            manualIllustration.sprite = Resources.Load<Sprite>(pictures[manualIndex]);
        }

        private static RectTransform PlaceIn(Transform parent, string name, float x, float y, float width, float height)
        {
            return UiKit.Anchored(parent, name, TopLeft, TopLeft, new Vector2(width, height), new Vector2(x, -y));
        }

        private static Text TextIn(Transform parent, string name, string value, float x, float y,
            float width, float height, int size, Color color, TextAnchor align = TextAnchor.UpperLeft)
        {
            var label = UiKit.LabelAnchored(parent, name, value, size, align, TopLeft, TopLeft,
                new Vector2(width, height), new Vector2(x, -y), color);
            label.raycastTarget = false;
            label.resizeTextForBestFit = true;
            label.resizeTextMinSize = 18;
            label.resizeTextMaxSize = size;
            return label;
        }

        private void Continue()
        {
            if (!manager.TtyConnected) return;
            Hide();
            manager.TryAdvance();
        }

        private RectTransform Place(string name, float x, float y, float width, float height)
        {
            return UiKit.Anchored(window, name, TopLeft, TopLeft, new Vector2(width, height), new Vector2(x, -y));
        }

        private Text Caption(string value, float x, float y, float width, float height, int size, TextAnchor align, Color color)
        {
            var label = UiKit.LabelAnchored(window, "Label", value, size, align, TopLeft, TopLeft,
                new Vector2(width, height), new Vector2(x, -y), color);
            label.raycastTarget = false;
            return label;
        }

        private Image Picture(string asset, float x, float y, float width, float height)
        {
            var image = Place(asset, x, y, width, height).gameObject.AddComponent<Image>();
            image.sprite = Resources.Load<Sprite>("Workshop/" + asset);
            image.preserveAspect = true;
            image.raycastTarget = false;
            return image;
        }

        private RectTransform Port(string name, string title, float x, float y, Color color)
        {
            var rect = Place(name, x, y, 149, 68);
            UiKit.Box(rect, color, Gold);
            var label = UiKit.Label(rect, "Name", title, 22, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, Paper);
            label.raycastTarget = false;
            return rect;
        }

        private void AddPart(WorkshopPart id, string asset, string title, float trayY, float x, float y, float w, float h)
        {
            var tray = Place("Piece" + id, 57, trayY, 276, 132);
            UiKit.Instrument(tray, "tray");
            var icon = Picture(asset, 83, trayY + 10, 224, 70);
            icon.transform.SetParent(tray, true);
            icon.rectTransform.anchorMin = icon.rectTransform.anchorMax = TopLeft;
            icon.rectTransform.anchoredPosition = new Vector2(26, -10);
            // These labels are children of the draggable rect, so they move with its visibility.
            var titleText = UiKit.Label(tray, "PartName", title, 22, TextAnchor.LowerCenter,
                Vector2.zero, Vector2.one, new Vector2(0, 15), new Vector2(0, -5));
            titleText.raycastTarget = false;
            AttachDrag(tray, id);
            var socket = Place("Socket" + id, x, y, w, h);
            var well = UiKit.Instrument(socket, "socket");
            var label = Caption(title, x, y, w, h, 21, TextAnchor.MiddleCenter, Paper);
            var installed = Picture(asset, x + 12, y + 7, w - 24, h - 14);
            parts.Add(new Part { Id = id, Tray = tray, Socket = socket, Installed = installed, Well = well, Label = label });
        }

        private void AttachDrag(RectTransform piece, WorkshopPart part)
        {
            var handle = piece.gameObject.AddComponent<BenchDrag>();
            handle.Begin = data => BeginDrag(part, data);
            handle.Move = MoveDrag;
            handle.End = EndDrag;
        }

        private void BeginDrag(WorkshopPart part, PointerEventData data)
        {
            if (drag.HasValue || manager.TtyConnected) return;
            if (part == WorkshopPart.None && manager.InstalledParts != WorkshopPart.All)
            {
                status.text = "先装好三个部件，再接电传。";
                return;
            }
            drag = part;
            if (part != WorkshopPart.None)
            {
                var piece = parts.Find(item => item.Id == part);
                ghost.sprite = piece.Installed.sprite;
                ghost.rectTransform.sizeDelta = new Vector2(208, 92);
                ghost.gameObject.SetActive(true);
                piece.Well.color = new Color32(89, 106, 57, 255);
                status.text = "拖到装机板上的对应位置";
            }
            else cable.gameObject.SetActive(true);
            MoveDrag(data);
        }

        private void MoveDrag(PointerEventData data)
        {
            if (!drag.HasValue || !RectTransformUtility.ScreenPointToLocalPointInRectangle(
                window, data.position, data.pressEventCamera, out var local)) return;
            if (drag.Value == WorkshopPart.None)
                DrawCable(Center(plug), local, Gold);
            else
                ghost.rectTransform.localPosition = new Vector3(local.x - 104, local.y + 46);
        }

        private void EndDrag(PointerEventData data)
        {
            if (!drag.HasValue) return;
            bool accepted = false;
            var partId = drag.Value;
            if (partId == WorkshopPart.None)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(ttyPort, data.position, data.pressEventCamera))
                    accepted = manager.TryConnectTty();
            }
            else
            {
                var target = parts.Find(item => RectTransformUtility.RectangleContainsScreenPoint(
                    item.Socket, data.position, data.pressEventCamera));
                if (target != null) accepted = manager.TryInstallPart(partId, target.Id);
            }
            drag = null;
            Refresh();
            if (accepted)
                manager.ReportButtonClick(partId == WorkshopPart.None ? "assembly_connect" : "assembly_install");
            else
                status.text = partId == WorkshopPart.None ? "线头还没接到 TTY 输入。" : "这里装不下这个部件，请找对应插槽。";
        }

        private void Refresh()
        {
            int count = 0;
            foreach (var part in parts)
            {
                bool installed = (manager.InstalledParts & part.Id) != 0;
                part.Tray.gameObject.SetActive(!installed);
                part.Installed.gameObject.SetActive(installed);
                part.Label.gameObject.SetActive(!installed);
                part.Well.color = installed ? new Color32(60, 89, 60, 255) : Slot;
                if (installed) count++;
            }
            ghost.gameObject.SetActive(false);
            cable.gameObject.SetActive(manager.TtyConnected);
            plug.GetComponent<Image>().color = count == parts.Count ? Slot : Board;
            ttyPort.GetComponent<Image>().color = manager.TtyConnected ? new Color32(60, 89, 60, 255) : Slot;
            if (manager.TtyConnected) DrawCable(Center(plug), Center(ttyPort), Wired);
            next.interactable = manager.TtyConnected;
            status.text = manager.TtyConnected ? "TTY 已接通"
                : count == parts.Count ? "把「输出 3:0」拖到「TTY 输入」"
                : "已安装 " + count + " / " + parts.Count + " · 拖动零件到插槽";
        }

        private Vector2 Center(RectTransform rect) => window.InverseTransformPoint(rect.TransformPoint(rect.rect.center));

        private void DrawCable(Vector2 start, Vector2 end, Color color)
        {
            Vector2 direction = end - start;
            var rect = cable.rectTransform;
            rect.pivot = new Vector2(0f, 0.5f);
            rect.localPosition = start;
            rect.sizeDelta = new Vector2(direction.magnitude, 12f);
            rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
            cable.color = color;
        }

        private void FitWindow()
        {
            if (window == null) return;
            var root = transform as RectTransform;
            float scale = Mathf.Clamp(Mathf.Min((root.rect.width - 44f) / Width, (root.rect.height - 44f) / Height), 0.1f, 1f);
            window.localScale = Vector3.one * scale;
        }

        private void OnRectTransformDimensionsChange() => FitWindow();
    }

    internal sealed class BenchDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public Action<PointerEventData> Begin;
        public Action<PointerEventData> Move;
        public Action<PointerEventData> End;

        public void OnBeginDrag(PointerEventData eventData) => Begin?.Invoke(eventData);
        public void OnDrag(PointerEventData eventData) => Move?.Invoke(eventData);
        public void OnEndDrag(PointerEventData eventData) => End?.Invoke(eventData);
    }
}
