using System;
using Mark8Comic.Runtime.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace Mark8Comic.Runtime.Widgets
{
    public sealed partial class StoryActivity : MonoBehaviour, IComicWidget
    {
        private static readonly Color Ink = new Color32(25, 34, 41, 255);
        private static readonly Color Steel = new Color32(63, 83, 88, 255);
        private static readonly Color Gold = new Color32(242, 192, 116, 255);
        private static readonly Color Green = new Color32(155, 214, 146, 255);
        private static readonly Color Paper = new Color32(242, 226, 190, 255);
        private static readonly Vector2 TopLeft = Vector2.up;
        private const float Width = 1520;
        private const float Height = 900;

        private RectTransform window;
        private RectTransform content;
        private Text title;
        private Text location;
        private Text status;
        private Button next;
        private string option;
        private string nodeId;

        public bool IsVisible => gameObject.activeSelf;
        public event Action<string> Completed;
        public event Action MenuRequested;

        public void Build(Transform parent)
        {
            UiKit.Background(UiKit.Stretch(parent, "Backdrop"), UiKit.BackdropColor);
            window = UiKit.Anchored(parent, "Station", Vector2.one / 2, Vector2.one / 2,
                new Vector2(Width, Height), Vector2.zero);
            UiKit.Instrument(window, "console");
            title = Label(window, "Title", "", 345, 26, 725, 51, 33);
            location = Label(window, "Location", "", 50, 29, 300, 45, 24, Gold);
            Key(window, "Menu", "菜单", 1325, 22, 145, 56, () => MenuRequested?.Invoke());
            var footer = Place(window, "StatusBar", 43, 758, 1434, 104);
            UiKit.Background(footer, Ink);
            status = Label(window, "Status", "", 67, 770, 1115, 75, 25, Paper);
            next = Key(window, "Continue", "继续", 1243, 775, 207, 68, () =>
            {
                if (option != null) Completed?.Invoke(option);
            }, true);
            Hide();
        }

        public bool TryShow(string id)
        {
            Action build;
            switch (id)
            {
                case "n07": build = BuildSerial; break;
                case "n06": build = BuildMeter; break;
                case "n03": build = BuildMemory; break;
                case "n05": build = BuildMarket; break;
                case "n08": build = BuildFrontPanel; break;
                case "n01": build = BuildClub; break;
                default: return false;
            }
            if (IsVisible && nodeId == id) return true;
            if (content != null)
            {
                content.gameObject.SetActive(false);
                Destroy(content.gameObject);
            }
            content = Place(window, "Activity", 45, 111, 1430, 614);
            content.SetSiblingIndex(1);
            option = null;
            nodeId = id;
            next.interactable = false;
            next.GetComponentInChildren<Text>().text = id == "n01" ? "先选择目标" : "继续";
            build();
            gameObject.SetActive(true);
            FitWindow();
            return true;
        }

        public void Hide()
        {
            nodeId = null;
            option = null;
            gameObject.SetActive(false);
        }

        private bool Solved => option != null;

        private void Describe(string place, string name, string instruction)
        {
            location.text = place;
            title.text = name;
            Feedback(instruction);
        }

        private void Feedback(string message, bool success = false)
        {
            status.text = message;
            status.color = success ? Green : Paper;
        }

        private void Solve(string result, string message)
        {
            if (Solved) return;
            option = result;
            next.interactable = true;
            Feedback(message, true);
        }

        private static RectTransform Place(Transform parent, string name, float x, float y, float w, float h)
        {
            return UiKit.Anchored(parent, name, TopLeft, TopLeft, new Vector2(w, h), new Vector2(x, -y));
        }

        private static Text Label(Transform parent, string name, string value, float x, float y,
            float w, float h, int fontSize, Color? color = null, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var label = UiKit.LabelAnchored(parent, name, value, fontSize, align, TopLeft, TopLeft,
                new Vector2(w, h), new Vector2(x, -y), color ?? Paper);
            label.raycastTarget = false;
            return label;
        }

        private static Image Picture(Transform parent, string name, string path, float x, float y,
            float w, float h, bool preserveAspect = true)
        {
            var image = Place(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            image.sprite = Resources.Load<Sprite>(path);
            image.preserveAspect = preserveAspect;
            image.raycastTarget = false;
            return image;
        }

        private static Image Plate(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var image = UiKit.Box(Place(parent, name, x, y, w, h), color, Steel);
            image.raycastTarget = false;
            return image;
        }

        private static Button Key(Transform parent, string name, string label, float x, float y,
            float w, float h, Action action, bool primary = false, int fontSize = 25)
        {
            var button = UiKit.Button(parent, name, label, "activity_" + name, action, TopLeft, TopLeft,
                new Vector2(w, h), new Vector2(x, -y), fontSize);
            UiKit.InstrumentKey(button, primary);
            return button;
        }

        private static void DrawLine(RectTransform line, Vector2 start, Vector2 end, float thickness)
        {
            Vector2 direction = end - start;
            line.pivot = new Vector2(0, .5f);
            line.localPosition = start;
            line.sizeDelta = new Vector2(direction.magnitude, thickness);
            line.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
        }

        private Vector2 Center(RectTransform rect) => content.InverseTransformPoint(rect.TransformPoint(rect.rect.center));

        private void OnRectTransformDimensionsChange() => FitWindow();

        private void FitWindow()
        {
            if (window == null) return;
            var rect = ((RectTransform)transform).rect;
            float scale = Mathf.Clamp(Mathf.Min((rect.width - 36) / Width, (rect.height - 36) / Height), .05f, 1);
            window.localScale = Vector3.one * scale;
        }
    }
}
