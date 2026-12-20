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
            public string[] walk;
            public int spawnX, spawnY;
            public Stop[] points;
        }
        [Serializable] internal sealed class Stop
        {
            public int x, y, actorX, actorY;
            public string kind, label, note, prop, target, activity, actor, speaker, effect, offNote, followup, confirm;
            public Vector2 Spot => new Vector2(x, y);
        }
        private sealed class Person
        {
            public RectTransform rect;
            public Image image;
            public Sprite[,] frames;
            public float foot;
        }

        private const int Width = 504, Height = 232, Tile = 64;
        private const float MapWidth = 1680, Zoom = MapWidth / Width, Speed = 92f;
        private const float MapHeight = Height * Zoom, WindowHeight = 846;
        private const float Reach = 23f;
        private static readonly Vector2 TopLeft = Vector2.up;
        private static readonly Color Ink = new Color32(25, 27, 36, 255);
        private static readonly Color Gold = new Color32(239, 185, 112, 255);
        private static readonly Color Paper = new Color32(243, 228, 194, 255);

        private readonly List<RawImage> tiles = new List<RawImage>();
        private readonly List<Person> npcs = new List<Person>();
        private readonly Dictionary<string, Sprite[,]> sprites = new Dictionary<string, Sprite[,]>();
        private readonly Dictionary<Stop, Graphic> effects = new Dictionary<Stop, Graphic>();
        private readonly HashSet<Stop> switchedOn = new HashSet<Stop>();
        private readonly List<Person> depth = new List<Person>();
        private Catalog catalog;
        private Room room;
        private RectTransform window, stage, actors, prompt, dialogue;
        private Text title, promptText, speaker, message;
        private Image portrait;
        private Button action;
        private Stop viewed;
        private Person player;
        private Vector2 position;
        private int direction;
        private float stride;
        public bool IsVisible => gameObject.activeSelf;
        public string LocationId => room?.id;
        public event Action Closed;
        public Func<string, bool> ActivityAvailable { get; set; }
        public Func<string, bool> OpenActivity { get; set; }
        internal Vector2 Position => position;
        internal bool InDialogue => viewed != null;

        public void Build(Transform parent)
        {
            UiKit.Background(UiKit.Stretch(parent, "Backdrop"), Ink);
            window = UiKit.Anchored(parent, "MapWindow", Vector2.one / 2, Vector2.one / 2,
                new Vector2(MapWidth, WindowHeight), Vector2.zero);
            title = Label(window, "Title", "", 19, 8, 650, 57, 31, Paper);
            Key(window, "Close", "返回剧情", 1418, 9, 230, 51, () => Closed?.Invoke());
            stage = Place(window, "Scene", 0, 67, MapWidth, MapHeight);
            stage.gameObject.AddComponent<RectMask2D>();
            AddTiles(0);
            AddTiles(1);
            actors = UiKit.Stretch(stage, "Actors");
            player = BuildPerson("player", "Player");
            AddTiles(2);

            prompt = Place(stage, "Nearby", 0, 0, 280, 43);
            UiKit.Background(prompt, new Color32(33, 32, 42, 245), "ui_panel").raycastTarget = false;
            promptText = Label(prompt, "Action", "", 4, 0, 272, 43, 22, Gold, TextAnchor.MiddleCenter);

            dialogue = Place(window, "Dialogue", 36, WindowHeight - 198, MapWidth - 72, 172);
            UiKit.Background(dialogue, new Color32(31, 30, 39, 254), "ui_panel");
            portrait = Place(dialogue, "Portrait", 17, 15, 148, 143).gameObject.AddComponent<Image>();
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;
            speaker = Label(dialogue, "Speaker", "", 184, 18, 1020, 34, 26, Gold);
            message = Label(dialogue, "Text", "", 184, 55, 1040, 96, 27, Paper, TextAnchor.UpperLeft);
            action = Key(dialogue, "Confirm", "继续", 1300, 90, 275, 55, Confirm);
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
            var start = FindRoom(sceneId) ?? catalog.maps[0];
            gameObject.SetActive(true);
            LoadRoom(start, null);
            FitWindow();
            return true;
        }

        public void Hide()
        {
            CloseDialogue();
            gameObject.SetActive(false);
        }

        public void ResetWorld() => switchedOn.Clear();

        private Room FindRoom(string id) => Array.Find(catalog.maps, item => item.id == id);

        private void LoadRoom(Room next, string from)
        {
            room = next;
            CloseDialogue();
            title.text = room.title;
            var entry = Array.Find(room.points, point => point.target == from && !string.IsNullOrEmpty(from));
            position = entry?.Spot ?? new Vector2(room.spawnX * 4 + 2, room.spawnY * 4 + 2);
            if (!CanStand(position)) position = new Vector2(room.spawnX * 4 + 2, room.spawnY * 4 + 2);
            direction = 0;
            stride = 0;
            var atlas = Resources.Load<Texture2D>("StoryMaps/" + room.id);
            foreach (var tile in tiles) tile.texture = atlas;

            foreach (var npc in npcs) Remove(npc.rect.gameObject);
            npcs.Clear();
            foreach (var effect in effects.Values) Remove(effect.gameObject);
            effects.Clear();
            foreach (var point in room.points)
            {
                if (!string.IsNullOrEmpty(point.actor))
                {
                    var npc = BuildPerson(point.actor, point.speaker);
                    DrawPerson(npc, new Vector2(point.actorX, point.actorY), 0, 0);
                    npcs.Add(npc);
                }
                if (point.kind == "switch") AddEffect(point);
            }
            DrawPerson(player, position, direction, 0);
            RefreshDepth();
            RefreshPrompt();
        }

        private void AddEffect(Stop point)
        {
            var size = point.effect == "lamp" ? new Vector2(158, 113) : new Vector2(34, 19);
            var marker = Place(stage, "Device " + point.label, point.x * Zoom - size.x / 2,
                point.y * Zoom - size.y - 34, size.x, size.y).gameObject.AddComponent<Image>();
            marker.sprite = Resources.Load<Sprite>("StoryTiles/" + (point.effect == "lamp" ? "lamp_glow" : "device_glow"));
            marker.raycastTarget = false;
            marker.enabled = switchedOn.Contains(point);
            marker.transform.SetSiblingIndex(actors.GetSiblingIndex());
            effects.Add(point, marker);
        }

        private static void Remove(GameObject item)
        {
            item.SetActive(false);
            Destroy(item);
        }

        private void AddTiles(int layer)
        {
            const float atlasWidth = 512, atlasHeight = 768;
            for (int y = 0; y < Height; y += Tile)
            for (int x = 0; x < Width; x += Tile)
            {
                int w = Mathf.Min(Tile, Width - x), h = Mathf.Min(Tile, Height - y);
                var rect = Place(stage, "Tile", x * Zoom, y * Zoom, w * Zoom, h * Zoom);
                var image = rect.gameObject.AddComponent<RawImage>();
                image.raycastTarget = false;
                image.uvRect = new Rect(x / atlasWidth, 1 - (layer * 256 + y + h) / atlasHeight,
                    w / atlasWidth, h / atlasHeight);
                tiles.Add(image);
            }
        }

        private Person BuildPerson(string id, string label)
        {
            const int pixelWidth = 36, pixelHeight = 48;
            if (!sprites.TryGetValue(id, out var frames))
            {
                var sheet = Resources.Load<Texture2D>("MapActors/" + id);
                frames = new Sprite[4, 4];
                if (sheet != null)
                {
                    sheet.filterMode = FilterMode.Point;
                    for (int facing = 0; facing < 4; facing++)
                    for (int column = 0; column < 4; column++)
                        frames[facing, column] = Sprite.Create(sheet,
                            new Rect(column * pixelWidth, (3-facing) * pixelHeight, pixelWidth, pixelHeight),
                            new Vector2(.5f, 0), 1, 0, SpriteMeshType.FullRect);
                }
                sprites.Add(id, frames);
            }
            var rect = UiKit.Anchored(actors, label, TopLeft, new Vector2(.5f, 0),
                new Vector2(pixelWidth * Zoom, pixelHeight * Zoom), Vector2.zero);
            var shadow = Place(rect, "Shadow", 13 * Zoom, 44 * Zoom, 13 * Zoom, 5 * Zoom).gameObject.AddComponent<Image>();
            shadow.sprite = Resources.Load<Sprite>("StoryTiles/foot_marker");
            shadow.raycastTarget = false;
            shadow.color = new Color(.14f, .11f, .15f, .68f);
            var image = UiKit.Stretch(rect, "Sprite").gameObject.AddComponent<Image>();
            image.raycastTarget = false;
            image.sprite = frames[0,0];
            image.enabled = image.sprite != null;
            return new Person { rect = rect, frames = frames, image = image };
        }

        private static void DrawPerson(Person person, Vector2 feet, int facing, int frame)
        {
            person.foot = feet.y;
            person.rect.anchoredPosition = new Vector2(Mathf.Round(feet.x) * Zoom, -Mathf.Round(feet.y) * Zoom);
            person.image.sprite = person.frames[facing, frame];
        }

        private void RefreshDepth()
        {
            depth.Clear();
            depth.Add(player);
            depth.AddRange(npcs);
            depth.Sort((a,b) => a.foot.CompareTo(b.foot));
            foreach (var person in depth) person.rect.SetAsLastSibling();
        }

        private void Update()
        {
            if (room == null) return;
            if (Input.GetKeyDown(KeyCode.E)) Interact();
            if (!IsVisible) return;
            int x = (Held(KeyCode.D, KeyCode.RightArrow) ? 1 : 0) - (Held(KeyCode.A, KeyCode.LeftArrow) ? 1 : 0);
            int y = (Held(KeyCode.S, KeyCode.DownArrow) ? 1 : 0) - (Held(KeyCode.W, KeyCode.UpArrow) ? 1 : 0);
            Walk(new Vector2(x,y), Time.unscaledDeltaTime);
        }

        private static bool Held(KeyCode a, KeyCode b) => Input.GetKey(a) || Input.GetKey(b);

        internal void Walk(Vector2 input, float dt)
        {
            if (input.sqrMagnitude < .01f)
            {
                stride = 0;
                DrawPerson(player, position, direction, 0);
                RefreshPrompt();
                return;
            }
            if (viewed != null) CloseDialogue();
            direction = Mathf.Abs(input.x) >= Mathf.Abs(input.y) ? (input.x < 0 ? 1 : 2) : (input.y < 0 ? 3 : 0);
            Vector2 delta = Vector2.ClampMagnitude(input,1) * Speed * Mathf.Clamp(dt,0,.05f);
            int count = Mathf.Max(1, Mathf.CeilToInt(delta.magnitude / 2));
            Vector2 step = delta / count;
            Vector2 start = position;
            for (int i = 0; i < count; i++)
            {
                var horizontal = position + new Vector2(step.x,0);
                if (CanStand(horizontal)) position = horizontal;
                var vertical = position + new Vector2(0,step.y);
                if (CanStand(vertical)) position = vertical;
            }
            float distance = Vector2.Distance(start,position);
            stride = distance > .001f ? stride + distance : 0;
            int frame = (int)(stride / 7) % 4;
            DrawPerson(player, position, direction, frame);
            RefreshDepth();
            RefreshPrompt();
        }

        internal bool CanStand(Vector2 feet)
        {
            int x = Mathf.FloorToInt(feet.x / 4), y = Mathf.FloorToInt(feet.y / 4);
            return y >= 0 && y < room.walk.Length && x >= 0 &&
                x < room.walk[y].Length && room.walk[y][x] == '1';
        }

        internal Stop Nearby()
        {
            Stop closest = null;
            float distance = Reach * Reach;
            foreach (var point in room.points)
            {
                float current = (position-point.Spot).sqrMagnitude;
                if (current >= distance) continue;
                closest = point;
                distance = current;
            }
            return closest;
        }

        internal Vector2? Locate(string label)
        {
            Stop stop = Array.Find(room.points, point => point.label == label || point.activity == label);
            return stop?.Spot;
        }

        private void RefreshPrompt()
        {
            Stop nearby = viewed == null ? Nearby() : null;
            prompt.gameObject.SetActive(nearby != null);
            if (nearby == null) return;
            float x = Mathf.Clamp(position.x * Zoom - 140, 0, MapWidth - 280);
            float y = Mathf.Max(0, (position.y - 62) * Zoom);
            prompt.anchoredPosition = new Vector2(x, -y);
            promptText.text = "E   " + nearby.label;
        }

        internal void Interact()
        {
            if (viewed != null)
            {
                Confirm();
                return;
            }
            var nearby = Nearby();
            if (nearby == null) return;
            if (nearby.kind == "door")
            {
                var next = FindRoom(nearby.target);
                if (next != null) LoadRoom(next, room.id);
                return;
            }
            string text = nearby.note;
            if (nearby.kind == "switch")
            {
                if (!switchedOn.Add(nearby))
                {
                    switchedOn.Remove(nearby);
                    text = nearby.offNote;
                }
                effects[nearby].enabled = switchedOn.Contains(nearby);
            }
            else if (string.IsNullOrEmpty(nearby.confirm) && !string.IsNullOrEmpty(nearby.activity)
                && ActivityAvailable?.Invoke(nearby.activity) == true && OpenActivity?.Invoke(nearby.activity) == true) return;

            viewed = nearby;
            speaker.text = string.IsNullOrEmpty(nearby.speaker) ? nearby.label : nearby.speaker;
            if (!string.IsNullOrEmpty(nearby.followup) && ActivityAvailable?.Invoke(nearby.activity) == true)
                text += "\n" + nearby.followup;
            message.text = text;
            portrait.sprite = !string.IsNullOrEmpty(nearby.actor) ? Resources.Load<Sprite>("StoryActors/" + nearby.actor + "/0")
                : !string.IsNullOrEmpty(nearby.prop) ? Resources.Load<Sprite>("StoryProps/" + nearby.prop) : null;
            portrait.enabled = portrait.sprite != null;
            action.GetComponentInChildren<Text>().text = !string.IsNullOrEmpty(nearby.confirm)
                && ActivityAvailable?.Invoke(nearby.activity) == true ? nearby.confirm : "收起";
            dialogue.gameObject.SetActive(true);
            RefreshPrompt();
        }

        private void Confirm()
        {
            Stop stop = viewed;
            CloseDialogue();
            if (!string.IsNullOrEmpty(stop?.activity) && ActivityAvailable?.Invoke(stop.activity) == true)
                OpenActivity?.Invoke(stop.activity);
        }

        private void CloseDialogue()
        {
            viewed = null;
            if (dialogue != null) dialogue.gameObject.SetActive(false);
            if (EventSystem.current != null && IsVisible) EventSystem.current.SetSelectedGameObject(null);
        }

        private static Button Key(Transform parent, string name, string label, float x, float y,
            float width, float height, Action handler)
        {
            var button = UiKit.Button(parent, name, label, "map_" + name, handler, TopLeft, TopLeft,
                new Vector2(width, height), new Vector2(x, -y), 24);
            UiKit.InstrumentKey(button, false);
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
            float scale = Mathf.Clamp(Mathf.Min(area.rect.width / MapWidth,area.rect.height / WindowHeight),.05f,1);
            window.localScale = Vector3.one * scale;
        }
    }
}
