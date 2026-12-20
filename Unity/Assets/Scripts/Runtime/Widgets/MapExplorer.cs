using System;
using System.Collections.Generic;
using Mark8Comic.Runtime.Ui;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Mark8Comic.Runtime.Widgets
{
    public sealed class MapExplorer : MonoBehaviour, IComicWidget
    {
        [Serializable] private sealed class Catalog { public Room[] maps; }
        [Serializable] private sealed class Room
        {
            public string id, title;
            public Stop[] points;
        }
        [Serializable] private sealed class Stop
        {
            public int x, y, w, h, fx, fy;
            public string kind, label, note, prop, target, activity, actor, speaker, effect, offNote, confirm;
        }

        private const float Width = 1920, Height = 1080, Zoom = Width / 504, ArtHeight = 232 * Zoom;
        private static readonly Vector2 TopLeft = Vector2.up;
        private static readonly Color Ink = new Color32(25, 27, 36, 255);
        private static readonly Color Gold = new Color32(241, 191, 116, 255);
        private static readonly Color Paper = new Color32(248, 235, 202, 255);
        private static readonly Color Sage = new Color32(154, 222, 200, 255);

        private readonly RawImage[] layers = new RawImage[3];
        private readonly Dictionary<Stop, CanvasGroup> tags = new Dictionary<Stop, CanvasGroup>();
        private readonly Dictionary<Stop, Image> effects = new Dictionary<Stop, Image>();
        private readonly HashSet<Stop> switchedOn = new HashSet<Stop>();
        private readonly Dictionary<string, StoryStage.Actor> cast = new Dictionary<string, StoryStage.Actor>();
        private readonly HashSet<string> introduced = new HashSet<string>();
        private Catalog catalog;
        private Room room;
        private RectTransform window, stage, objects, routes, dialogue, actors;
        private Text title, status, speaker, message;
        private Image prop;
        private Button hints, action;
        private Stop viewed, hovered;
        private bool showAll;
        private float elapsed, statusTime;
        public bool IsVisible => gameObject.activeSelf;
        public string LocationId => room?.id;
        public event Action Closed;
        public event Action<string, string> ConversationContinued;
        public Func<string, bool> ActivityAvailable { get; set; }
        public Func<string, bool> OpenActivity { get; set; }
        internal bool InDialogue => viewed != null;

        public void Build(Transform parent)
        {
            UiKit.Background(UiKit.Stretch(parent, "Backdrop"), Ink);
            window = UiKit.Anchored(parent, "MapWindow", Vector2.one / 2, Vector2.one / 2,
                new Vector2(Width, Height), Vector2.zero);
            Bar(window, 38, 24, 6, 36, Gold);
            title = Label(window, "Title", "", 63, 0, 640, 82, 35, Paper);
            hints = Key(window, "Hints", "显示提示", 1490, 12, 178, 57, ToggleHints);
            Key(window, "Close", "返回剧情", 1690, 12, 191, 57, () => Closed?.Invoke());
            stage = Place(window, "Scene", 0, 82, Width, ArtHeight);
            stage.gameObject.AddComponent<RectMask2D>();
            for (int i = 0; i < layers.Length; i++)
            {
                var image = UiKit.Stretch(stage, "Plane" + i).gameObject.AddComponent<RawImage>();
                image.raycastTarget = false;
                image.uvRect = new Rect(0, 1 - (i * 256 + 232) / 768f, 504 / 512f, 232 / 768f);
                layers[i] = image;
            }
            routes = Place(window, "Travel", 35, 986, 1080, 72);
            status = Label(window, "Status", "", 1090, 976, 785, 88, 25, Sage, TextAnchor.MiddleRight);
            Bar(window, 0, 82 + ArtHeight, Width, 3, Gold);

            dialogue = UiKit.Stretch(window, "Dialogue");
            UiKit.Background(dialogue, new Color32(14, 16, 28, 146));
            var dismiss = dialogue.gameObject.AddComponent<Button>();
            dismiss.transition = Selectable.Transition.None;
            dismiss.navigation = new Navigation { mode = Navigation.Mode.None };
            dismiss.onClick.AddListener(CloseDialogue);
            actors = Place(dialogue, "Cast", 0, 0, Width, 880);
            actors.gameObject.AddComponent<RectMask2D>();
            prop = Place(dialogue, "Prop", 640, 176, 640, 570).gameObject.AddComponent<Image>();
            prop.preserveAspect = true;
            prop.raycastTarget = false;
            var caption = Place(dialogue, "Caption", 0, 880, Width, 200);
            UiKit.Background(caption, Ink);
            Bar(caption, 0, 0, Width, 3, Gold);
            speaker = Label(caption, "Speaker", "", 85, 24, 1200, 42, 30, Gold);
            message = Label(caption, "Text", "", 85, 82, 1280, 100, 29, Paper, TextAnchor.UpperLeft);
            Key(dialogue, "Back", "收起", 1412, 948, 168, 67, CloseDialogue);
            action = Key(dialogue, "Confirm", "", 1602, 948, 248, 67, Confirm, true);
            Hide();
        }

        public bool Show(string sceneId)
        {
            if (catalog == null)
            {
                var asset = Resources.Load<TextAsset>("StoryMaps/maps");
                if (asset != null) catalog = JsonUtility.FromJson<Catalog>(asset.text);
            }
            if (catalog?.maps == null || catalog.maps.Length == 0) return false;
            gameObject.SetActive(true);
            showAll = false;
            LoadRoom(FindRoom(sceneId) ?? catalog.maps[0]);
            FitWindow();
            return true;
        }

        public void Hide()
        {
            CloseDialogue();
            gameObject.SetActive(false);
        }

        public void ResetWorld() => switchedOn.Clear();

        public void Back()
        {
            if (InDialogue) CloseDialogue();
            else if (showAll) ToggleHints();
            else Closed?.Invoke();
        }

        private Room FindRoom(string id) => Array.Find(catalog.maps, item => item.id == id);

        private void LoadRoom(Room next)
        {
            CloseDialogue();
            room = next;
            title.text = room.title;
            var atlas = Resources.Load<Texture2D>("StoryMaps/" + room.id);
            foreach (var layer in layers) layer.texture = atlas;
            if (objects != null) Remove(objects.gameObject);
            foreach (Transform old in routes) Remove(old.gameObject);
            tags.Clear();
            effects.Clear();
            introduced.Clear();
            hovered = null;
            objects = UiKit.Stretch(stage, "Objects");
            float left = 0;
            foreach (var point in room.points)
            {
                if (point.kind == "door")
                {
                    string label = FindRoom(point.target).title;
                    float width = 83 + 27 * label.Length;
                    Key(routes, point.target, "→  " + label, left, 3, width, 64, () => Activate(point));
                    left += width + 16;
                }
                if (point.kind == "switch") AddEffect(point);
                if (point.w != 0) AddSpot(point);
            }
            statusTime = 0;
            RefreshHints();
            RefreshStatus();
        }

        private void AddEffect(Stop point)
        {
            bool lamp = point.effect == "lamp";
            var size = lamp ? new Vector2(420, 280) : new Vector2(48, 26);
            var image = Place(objects, "Device " + point.label, point.fx * Zoom - size.x / 2,
                point.fy * Zoom - size.y / 2, size.x, size.y).gameObject.AddComponent<Image>();
            image.sprite = Resources.Load<Sprite>("StoryTiles/" + (lamp ? "lamp_glow" : "device_glow"));
            image.raycastTarget = false;
            image.enabled = switchedOn.Contains(point);
            effects.Add(point, image);
        }

        private static void Remove(GameObject item)
        {
            item.SetActive(false);
            Destroy(item);
        }

        private void AddSpot(Stop point)
        {
            float width = point.w * Zoom, height = point.h * Zoom;
            var rect = Place(objects, point.label, point.x * Zoom, point.y * Zoom, width, height);
            var target = UiKit.Background(rect, Color.clear);
            var button = rect.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.targetGraphic = target;
            button.onClick.AddListener(() =>
            {
                UiKit.ReportClick("scene_" + point.kind);
                Activate(point);
            });
            var trigger = rect.gameObject.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            enter.callback.AddListener(_ => { hovered = point; RefreshHints(); });
            exit.callback.AddListener(_ => { if (hovered == point) hovered = null; RefreshHints(); });
            trigger.triggers.Add(enter);
            trigger.triggers.Add(exit);

            var tag = UiKit.Stretch(rect, "Hint");
            var accent = point.kind == "talk" || point.kind == "door" ? Sage : Gold;
            float length = 40 + 26 * point.label.Length;
            float left = Mathf.Clamp((width - length) / 2, 6 - point.x * Zoom, Width - length - 6 - point.x * Zoom);
            float top = LabelOffset(point, point.x * Zoom + left, length);
            var plate = Place(tag, "Plate", left, top, length, 51);
            UiKit.Background(plate, new Color32(22, 24, 32, 246));
            Bar(plate, 0, 0, 5, 51, accent);
            Label(plate, "Label", point.label, 4, 0, length - 5, 50, 25, Paper, TextAnchor.MiddleCenter);
            for (int i = 0; i < 4; i++)
            {
                bool right = i % 2 != 0, low = i > 1;
                Bar(tag, right ? width - 21 : 0, low ? height - 5 : 0, 21, 5, accent);
                Bar(tag, right ? width - 5 : 0, low ? height - 21 : 0, 5, 21, accent);
            }
            tags.Add(point, tag.gameObject.AddComponent<CanvasGroup>());
        }

        private float LabelOffset(Stop owner, float x, float width)
        {
            foreach (float offset in new[] { -50f, owner.h * Zoom - 1 })
            {
                var label = new Rect(x, owner.y * Zoom + offset, width, 51);
                if (label.y < 1 || label.yMax > ArtHeight - 1) continue;
                bool blocked = Array.Exists(room.points, p => p != owner && p.w > 0 &&
                    label.Overlaps(new Rect(p.x * Zoom, p.y * Zoom, p.w * Zoom, p.h * Zoom)));
                if (!blocked) return offset;
            }
            return 8;
        }

        private void ToggleHints()
        {
            showAll = !showAll;
            RefreshHints();
        }

        private void RefreshHints()
        {
            foreach (var item in tags)
            {
                bool visible = !InDialogue && (showAll || hovered == item.Key);
                item.Value.blocksRaycasts = visible;
                item.Value.alpha = visible ? 1 : 0;
            }
            hints.GetComponentInChildren<Text>().text = showAll ? "隐藏提示" : "显示提示";
        }

        private void RefreshStatus()
        {
            var step = Array.Find(room.points, Available);
            switch (step?.activity)
            {
                case "n01a":
                case "n01b": status.text = "翻翻架上的杂志，或到长桌边找雷聊聊。"; break;
                case "n03": status.text = "看看零件柜里装着多少片 1101。"; break;
                case "n05": status.text = "摊上有几种芯片，先核对型号和报价。"; break;
                case "n06": status.text = "给 8008 插座通电前，先把芯片取下。"; break;
                case "n07": status.text = "把串行输出接到电传机。"; break;
                case "n08": status.text = "试着用前面板输入字母 H。"; break;
                case "assembly": status.text = "零件备齐，可以开始装机了。"; break;
                default: status.text = ""; break;
            }
        }

        private bool Available(Stop point) => !string.IsNullOrEmpty(point.activity)
            && ActivityAvailable?.Invoke(point.activity) == true;

        private void Activate(Stop point)
        {
            if (InDialogue || !IsVisible) return;
            if (point.kind == "door")
            {
                LoadRoom(FindRoom(point.target));
                return;
            }
            if (point.kind == "switch")
            {
                bool on = switchedOn.Add(point);
                if (!on) switchedOn.Remove(point);
                effects[point].enabled = on;
                status.text = on ? point.note : point.offNote;
                statusTime = 4f;
                return;
            }
            bool ready = Available(point);
            if (ready && string.IsNullOrEmpty(point.confirm) && OpenActivity?.Invoke(point.activity) == true) return;
            viewed = point;
            hovered = null;
            speaker.text = string.IsNullOrEmpty(point.speaker) ? point.label : point.speaker;
            message.text = point.note;
            prop.sprite = string.IsNullOrEmpty(point.prop) ? null : Resources.Load<Sprite>("StoryProps/" + point.prop);
            prop.enabled = prop.sprite != null;
            action.gameObject.SetActive(ready);
            if (ready) action.GetComponentInChildren<Text>().text = point.confirm;
            dialogue.gameObject.SetActive(true);
            if (!string.IsNullOrEmpty(point.actor))
            {
                elapsed = 0;
                ShowActor("player");
                ShowActor(point.actor);
            }
            RefreshHints();
        }

        private void ShowActor(string id)
        {
            if (!cast.TryGetValue(id, out var actor))
            {
                actor = StoryStage.CreateActor(actors, id, id == "player" ? -1 : 1, id == "dana");
                if (actor == null) return;
                cast.Add(id, actor);
            }
            actor.entering = introduced.Add(id);
            actor.pivot.gameObject.SetActive(true);
            StoryStage.Pose(actor, actors, 555, elapsed);
        }

        private void Update()
        {
            if (statusTime > 0 && (statusTime -= Time.unscaledDeltaTime) <= 0) RefreshStatus();
            if (Input.GetKeyDown(KeyCode.H) && !InDialogue) ToggleHints();
            if (Input.GetMouseButtonDown(1)) Back();
            if (!InDialogue || elapsed >= 1f) return;
            elapsed += Time.unscaledDeltaTime;
            foreach (var actor in cast.Values)
                if (actor.pivot.gameObject.activeSelf) StoryStage.Pose(actor, actors, 555, elapsed);
        }

        private void Confirm()
        {
            if (viewed == null || !Available(viewed)) return;
            if (!string.IsNullOrEmpty(viewed.actor)) ConversationContinued?.Invoke(room.id, viewed.actor);
            OpenActivity?.Invoke(viewed.activity);
        }

        private void CloseDialogue()
        {
            viewed = null;
            foreach (var actor in cast.Values) actor.pivot.gameObject.SetActive(false);
            dialogue.gameObject.SetActive(false);
            RefreshHints();
            if (EventSystem.current != null && IsVisible) EventSystem.current.SetSelectedGameObject(null);
        }

        private static void Bar(Transform parent, float x, float y, float width, float height, Color color)
        {
            UiKit.Background(Place(parent, "Rule", x, y, width, height), color).raycastTarget = false;
        }

        private static Button Key(Transform parent, string name, string label, float x, float y,
            float width, float height, Action handler, bool primary = false)
        {
            var button = UiKit.Button(parent, name, label, "map_" + name, handler, TopLeft, TopLeft,
                new Vector2(width, height), new Vector2(x, -y), 24);
            UiKit.InstrumentKey(button, primary);
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            return button;
        }

        private static Text Label(Transform parent, string name, string value, float x, float y,
            float width, float height, int size, Color color, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var result = UiKit.LabelAnchored(parent, name, value, size, align, TopLeft, TopLeft,
                new Vector2(width, height), new Vector2(x, -y), color);
            result.raycastTarget = false;
            return result;
        }

        private static RectTransform Place(Transform parent, string name, float x, float y, float width, float height)
        {
            return UiKit.Anchored(parent, name, TopLeft, TopLeft, new Vector2(width,height), new Vector2(x,-y));
        }

        private void OnRectTransformDimensionsChange() => FitWindow();

        private void FitWindow()
        {
            if (window == null) return;
            var area = (RectTransform)transform;
            float scale = Mathf.Clamp(Mathf.Min(area.rect.width / Width,area.rect.height / Height),.05f,1);
            window.localScale = Vector3.one * scale;
        }
    }
}
