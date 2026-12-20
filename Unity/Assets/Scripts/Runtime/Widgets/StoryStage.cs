using System.Collections.Generic;
using System.Text;
using Mark8Comic.Core.Story;
using Mark8Comic.Runtime.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace Mark8Comic.Runtime.Widgets
{
    public sealed class StoryStage : MonoBehaviour
    {
        private static readonly Color Ink = new Color32(26, 27, 33, 255);
        private static readonly Color Gold = new Color32(229, 181, 110, 255);
        private static readonly Dictionary<string, string> Names = new Dictionary<string, string>
        {
            { "player", "你" }, { "sal", "报社老板" }, { "ray", "雷" }, { "dana", "黛娜" },
        };

        internal sealed class Actor
        {
            public RectTransform pivot;
            public Image image;
            public Sprite[] frames;
            public float side;
            public bool entering;
            public bool onStage;
        }

        private readonly Dictionary<string, Actor> actors = new Dictionary<string, Actor>();
        private readonly List<Image> props = new List<Image>();
        private RectTransform view;
        private RectTransform propRoot;
        private readonly Image[] planes = new Image[3];
        private Image shade;
        private float panTime;
        private bool insert;
        private const float PanDuration = .68f;
        private Text location;
        private Text dialogue;
        private CanvasGroup dialogueGroup;
        private PageData page;
        private int beat;
        private string scene;
        private float elapsed;
        private const float EntryTime = 0.88f;
        public bool IsEntering { get; private set; }
        public int Beat => beat;
        public bool HasNext => page?.panels != null && beat + 1 < page.panels.Count;
        public string Dialogue => dialogue.text;
        public string CurrentScene => scene;

        public void Build()
        {
            UiKit.Background((RectTransform)transform, Ink).raycastTarget = false;
            view = UiKit.Stretch(transform, "Scene");
            UiKit.Take(view, new Vector2(0f, .21f), new Vector2(1f, 1f), Vector2.zero, Vector2.zero);
            view.gameObject.AddComponent<RectMask2D>();
            for (int i = 0; i < planes.Length; i++)
            {
                var plane = UiKit.Anchored(view, "Plane" + i, Vector2.one * .5f,
                    Vector2.one * .5f, Vector2.zero, Vector2.zero);
                planes[i] = plane.gameObject.AddComponent<Image>();
                planes[i].raycastTarget = false;
            }
            shade = UiKit.Background(UiKit.Stretch(view, "Shade"), Color.clear);
            shade.raycastTarget = false;

            propRoot = UiKit.Stretch(view, "Props");
            AddActor("player", -.85f);
            AddActor("sal", .85f);
            AddActor("ray", .85f);
            AddActor("dana", .85f, true);

            var textBox = UiKit.Stretch(transform, "DialogueBox");
            UiKit.Take(textBox, new Vector2(0, 0), new Vector2(1, .21f), Vector2.zero, Vector2.zero);
            UiKit.Background(textBox, Ink).raycastTarget = false;
            var edge = UiKit.Stretch(textBox, "TopRule");
            UiKit.Take(edge, Vector2.up, Vector2.one, new Vector2(0, -3), Vector2.zero);
            UiKit.Background(edge, Gold).raycastTarget = false;
            location = UiKit.Label(textBox, "Location", string.Empty, 21, TextAnchor.MiddleLeft,
                new Vector2(.13f, .68f), new Vector2(.87f, .94f), Vector2.zero, Vector2.zero, Gold);
            location.raycastTarget = false;
            dialogue = UiKit.Label(textBox, "Dialogue", string.Empty, 27, TextAnchor.UpperLeft,
                new Vector2(.13f, .05f), new Vector2(.87f, .68f), Vector2.zero, Vector2.zero, UiKit.PaperColor);
            dialogue.supportRichText = false;
            dialogue.resizeTextForBestFit = true;
            dialogue.resizeTextMinSize = 16;
            dialogue.resizeTextMaxSize = 27;
            dialogue.raycastTarget = false;
            dialogueGroup = dialogue.gameObject.AddComponent<CanvasGroup>();
        }

        private void AddActor(string id, float side, bool faceLeft = false)
        {
            var actor = CreateActor(view, id, side, faceLeft);
            if (actor != null) actors.Add(id, actor);
        }

        internal static Actor CreateActor(RectTransform view, string id, float side, bool faceLeft = false)
        {
            var frames = new Sprite[8];
            for (int i = 0; i < frames.Length; i++)
                frames[i] = Resources.Load<Sprite>($"StoryActors/{id}/{i}");
            if (frames[0] == null) return null;
            var root = UiKit.Anchored(view, id, Vector2.zero, new Vector2(.5f, 0),
                Vector2.zero, Vector2.zero);
            var image = root.gameObject.AddComponent<Image>();
            image.sprite = frames[0];
            image.raycastTarget = false;
            if (faceLeft) root.localScale = new Vector3(-1, 1, 1);
            root.gameObject.SetActive(false);
            return new Actor { image = image, pivot = root, frames = frames, side = side };
        }

        // Carry an in-person conversation across the transition back to the same room.
        internal void RememberConversation(string room, string speaker)
        {
            if (Location(scene) != Location(room)) return;
            foreach (var pair in actors)
                if (pair.Key == "player" || pair.Key == speaker) pair.Value.onStage = true;
        }

        public void Show(PageData next, bool playEntrance)
        {
            page = next;
            beat = 0;
            ShowBeat(playEntrance);
        }

        public void ResetScene()
        {
            scene = null;
        }

        public void ReplayEntrance()
        {
            ResetScene();
            ShowBeat(true);
        }

        public bool Advance()
        {
            if (IsEntering)
            {
                FinishEntrance();
                return true;
            }
            if (!HasNext) return false;
            beat++;
            ShowBeat(true);
            return true;
        }

        public bool Previous()
        {
            if (beat <= 0) return false;
            beat--;
            ShowBeat(false);
            return true;
        }

        public void FinishEntrance()
        {
            elapsed = EntryTime + .1f;
            panTime = PanDuration;
            IsEntering = false;
            dialogueGroup.alpha = 1;
            PlaceActors();
        }

        private void ShowBeat(bool animate)
        {
            var panel = page?.panels != null && beat < page.panels.Count ? page.panels[beat] : null;
            if (panel == null)
            {
                FinishEntrance();
                return;
            }
            bool moved = Location(scene) != Location(panel.scene);
            insert = panel.shot == "insert";
            if (scene != panel.scene)
            {
                scene = panel.scene;
                var path = "StorySets/" + scene;
                planes[0].sprite = Resources.Load<Sprite>(path);
                planes[1].sprite = Resources.Load<Sprite>(path + "_mid");
                planes[2].sprite = Resources.Load<Sprite>(path + "_near");
                foreach (var plane in planes) plane.enabled = plane.sprite != null;
                panTime = animate ? 0 : PanDuration;
            }
            shade.color = new Color(.06f, .06f, .12f, insert ? .63f : .13f);
            foreach (var pair in actors)
            {
                var actor = pair.Value;
                if (moved) actor.onStage = false;
                bool present = !insert && panel.cast != null && panel.cast.Exists(member => member?.who == pair.Key);
                actor.entering = present && animate && !actor.onStage;
                actor.onStage |= present;
                actor.image.gameObject.SetActive(actor.onStage && !insert);
            }
            IsEntering = System.Linq.Enumerable.Any(actors.Values, actor => actor.entering);
            elapsed = IsEntering ? 0 : EntryTime + .1f;
            ShowProps(panel);
            location.text = SceneName(panel.scene);
            var text = new StringBuilder();
            if (panel.texts != null)
            {
                foreach (var line in panel.texts)
                {
                    if (line == null || string.IsNullOrWhiteSpace(line.text)) continue;
                    if (text.Length > 0) text.AppendLine();
                    if (line.kind == "dialogue" && line.who != null && Names.TryGetValue(line.who, out var name))
                        text.Append(name).Append('：');
                    text.Append(line.text);
                }
            }
            dialogue.text = text.ToString();
            dialogueGroup.alpha = IsEntering ? 0 : 1;
            PlaceActors();
        }

        private void ShowProps(PanelData panel)
        {
            int count = panel.props?.Count ?? 0;
            while (props.Count < count)
            {
                var rect = UiKit.Anchored(propRoot, "Prop", Vector2.zero, new Vector2(.5f, 0),
                    Vector2.zero, Vector2.zero);
                var image = rect.gameObject.AddComponent<Image>();
                image.preserveAspect = true;
                image.raycastTarget = false;
                props.Add(image);
            }
            for (int i = 0; i < props.Count; i++)
            {
                var image = props[i];
                // The dawn set already contains the machine and the front panel.
                bool show = i < count && (panel.id != "p24a" || panel.props[i] == "typed_sheet");
                image.sprite = show ? Resources.Load<Sprite>("StoryProps/" + panel.props[i]) : null;
                image.gameObject.SetActive(image.sprite != null);
                if (image.sprite == null) continue;
                float slot = .5f + (i - (count - 1) / 2f) * (insert ? .27f : .146f);
                float baseY = insert ? .29f : .035f;
                if (panel.id == "p24a")
                {
                    slot = .52f;
                    baseY = .038f;
                }
                image.rectTransform.anchorMin = image.rectTransform.anchorMax = new Vector2(slot, baseY);
                float size = insert ? 425f : panel.id == "p24a" ? 300f : count > 1 ? 218f : 253f;
                float aspect = image.sprite.rect.width / image.sprite.rect.height;
                image.rectTransform.sizeDelta = new Vector2(size * Mathf.Min(aspect, 1), size / Mathf.Max(aspect, 1));
            }
            // Show foreground props over the bottom of the portraits.
            propRoot.SetAsLastSibling();
        }

        private void Update()
        {
            if (view == null) return;
            panTime = Mathf.Min(PanDuration, panTime + Time.unscaledDeltaTime);
            if (IsEntering)
            {
                elapsed += Time.unscaledDeltaTime;
                if (elapsed >= EntryTime + .08f) FinishEntrance();
            }
            PlaceActors();
        }

        private void PlaceActors()
        {
            if (view == null) return;
            float shift = 1 - Mathf.SmoothStep(0, 1, panTime / PanDuration);
            float scale = Mathf.Max(view.rect.width / 482f, view.rect.height / 225f);
            for (int i = 0; i < planes.Length; i++)
            {
                var rt = planes[i].rectTransform;
                rt.sizeDelta = new Vector2(Mathf.Ceil(scale * 504), Mathf.Ceil(scale * 232));
                rt.anchoredPosition = new Vector2(Mathf.Round(shift * scale * (1 + i * 4)), 0);
            }
            float height = Mathf.Min(view.rect.height * .72f, view.rect.width * .289f);
            foreach (var actor in actors.Values)
            {
                if (!actor.image.gameObject.activeSelf) continue;
                Pose(actor, view, height, elapsed);
            }
        }

        internal static void Pose(Actor actor, RectTransform view, float height, float elapsed)
        {
            float width = Mathf.Round(height * 148f / 126f);
            float t = actor.entering ? Mathf.Clamp01((elapsed - (actor.side > 0 ? .08f : 0)) / EntryTime) : 1;
            float end = actor.side < 0 ? .17f : .83f;
            float from = actor.side < 0 ? -width / 2f : view.rect.width + width / 2f;
            actor.pivot.sizeDelta = new Vector2(width, Mathf.Round(height));
            actor.pivot.anchoredPosition = new Vector2(Mathf.Round(Mathf.Lerp(from, end * view.rect.width,
                Mathf.SmoothStep(0, 1, t))), 0);
            int frame = t < 1f ? Mathf.FloorToInt(t * 10) % actor.frames.Length : 0;
            actor.image.sprite = actor.frames[frame] ?? actor.frames[0];
        }

        private static string Location(string id)
        {
            switch (id)
            {
                case "bedroom_night":
                case "bedroom_dawn":
                case "desk_wall":
                case "workbench": return "bedroom";
                default: return id;
            }
        }

        private static string SceneName(string id)
        {
            switch (id)
            {
                case "newsstand_dusk": return "街角报摊";
                case "kitchen_day": return "家中";
                case "club_room": return "无线电俱乐部";
                case "bedroom_night": return "卧室 · 夜";
                case "mailbox_day": return "街角邮筒";
                case "surplus_shop": return "旧货店";
                case "yard_sale": return "车库旧货摊";
                case "campus_lab": return "大学机房";
                case "parts_market": return "零件市场";
                case "workbench": return "工作台";
                case "desk_wall": return "书桌";
                case "bedroom_dawn": return "卧室 · 清晨";
                default: return string.Empty;
            }
        }
    }
}
