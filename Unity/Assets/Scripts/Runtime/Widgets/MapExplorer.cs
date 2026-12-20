using System;
using System.Collections.Generic;
using Mark8Comic.Runtime.Ui;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Mark8Comic.Runtime.Widgets
{
    public sealed class MapExplorer : MonoBehaviour, IComicWidget, IPointerClickHandler
    {
        [Serializable] private sealed class Catalog { public Room[] maps; }
        [Serializable] private sealed class Room
        {
            public string id, title;
            public bool outdoor;
            public string[] walk;
            public int spawnX, spawnY;
            public Stop[] points;
        }
        [Serializable] private sealed class Stop
        {
            public int x, y;
            public string label, note, prop, target, activity;
            public Vector2Int Cell => new Vector2Int(x / 4, y / 4);
        }

        private const int Width = 504;
        private const int Height = 232;
        private const int Tile = 64;
        private const float MapWidth = 1680f;
        private const float Zoom = MapWidth / Width;
        private const float MapHeight = Height * Zoom;
        private const float WindowHeight = 1006;
        private const float SecondsPerStep = .045f;
        private static readonly Color Ink = new Color32(25, 27, 36, 255);
        private static readonly Color Gold = new Color32(239, 185, 112, 255);
        private static readonly Color Paper = new Color32(243, 228, 194, 255);
        private static readonly Vector2 TopLeft = Vector2.up;
        private static readonly Vector2Int[] Directions =
        {
            Vector2Int.up, Vector2Int.down, Vector2Int.left, Vector2Int.right
        };

        private readonly List<RawImage> tiles = new List<RawImage>();
        private readonly List<GameObject> hotspots = new List<GameObject>();
        private readonly Queue<Vector2Int> steps = new Queue<Vector2Int>();
        private readonly List<Sprite> actorFrames = new List<Sprite>();
        private Catalog catalog;
        private Room room;
        private RectTransform window, stage, markers, token;
        private Text title, region, selected, detail;
        private Image portrait, prop;
        private Button action;
        private Vector2Int position;
        private Vector2 rendered;
        private Stop destination, viewed;
        private float moveTimer;
        private bool moving;
        public bool IsVisible => gameObject.activeSelf;
        public string LocationId => room?.id;
        public event Action Closed;
        public Func<string, bool> ActivityAvailable { get; set; }
        public Func<string, bool> OpenActivity { get; set; }

        public void Build(Transform parent)
        {
            UiKit.Background(UiKit.Stretch(parent, "Backdrop"), Ink);
            window = UiKit.Anchored(parent, "MapWindow", Vector2.one / 2, Vector2.one / 2,
                new Vector2(MapWidth, WindowHeight), Vector2.zero);
            title = Label(window, "Title", "", 26, 6, 890, 57, 34, Paper);
            region = Label(window, "Region", "", 990, 7, 390, 55, 22, Gold, TextAnchor.MiddleRight);
            Key(window, "Close", "返回剧情", 1418, 9, 235, 52, () => Closed?.Invoke(), false);
            stage = Place(window, "Scene", 0, 67, MapWidth, MapHeight);
            UiKit.Background(stage, Ink);
            AddTiles(0);
            AddTiles(1);
            BuildToken();
            AddTiles(2);
            markers = UiKit.Stretch(stage, "Hotspots");

            var footer = Place(window, "Footer", 0, 67 + MapHeight, MapWidth, WindowHeight - 67 - MapHeight);
            UiKit.Background(footer, Ink);
            UiKit.Background(Place(footer, "Rule", 0, 0, MapWidth, 3), Gold).raycastTarget = false;
            prop = Place(footer, "Object", 27, 22, 177, 108).gameObject.AddComponent<Image>();
            prop.preserveAspect = true;
            prop.raycastTarget = false;
            selected = Label(footer, "ObjectName", "", 230, 19, 1015, 39, 27, Gold);
            detail = Label(footer, "Detail", "", 230, 59, 1100, 72, 23, Paper);
            action = Key(footer, "Action", "进入", 1380, 56, 268, 66, UseViewedActivity, true);
            Hide();
        }

        public void Show(string sceneId)
        {
            if (catalog == null)
            {
                var asset = Resources.Load<TextAsset>("StoryMaps/maps");
                if (asset != null) catalog = JsonUtility.FromJson<Catalog>(asset.text);
            }
            if (catalog?.maps == null || catalog.maps.Length == 0) return;
            var start = FindRoom(sceneId) ?? catalog.maps[0];
            gameObject.SetActive(true);
            LoadRoom(start, null);
            FitWindow();
        }

        public void Hide()
        {
            destination = viewed = null;
            steps.Clear();
            gameObject.SetActive(false);
        }

        private Room FindRoom(string id) => Array.Find(catalog.maps, item => item.id == id);

        private void LoadRoom(Room next, string from)
        {
            room = next;
            viewed = destination = null;
            steps.Clear();
            moving = false;
            moveTimer = 0;
            var entry = Array.Find(room.points, point => point.target == from && !string.IsNullOrEmpty(from));
            position = entry?.Cell ?? new Vector2Int(room.spawnX, room.spawnY);
            rendered = position;
            title.text = room.title;
            region.text = room.outdoor ? "街区 · 室外" : "建筑 · 室内";
            var atlas = Resources.Load<Texture2D>("StoryMaps/" + room.id);
            foreach (var tile in tiles) tile.texture = atlas;
            foreach (var hotspot in hotspots)
            {
                hotspot.SetActive(false);
                Destroy(hotspot);
            }
            hotspots.Clear();
            foreach (var point in room.points)
            {
                Color color = string.IsNullOrEmpty(point.target)
                    ? new Color32(207, 227, 221, 255) : new Color32(248, 214, 160, 255);
                float x = point.x * Zoom, y = point.y * Zoom;
                var line = UiKit.Background(Place(markers, "Stem", x - 1, y - 49, 2, 40), color);
                line.raycastTarget = false;
                hotspots.Add(line.gameObject);
                float labelX = Mathf.Clamp(x - 93, 4, MapWidth - 190);
                var hotspot = Key(markers, point.label, point.label, labelX,
                    y - 91, 186, 43, () => Select(point), false, 21);
                hotspot.targetGraphic.color = color;
                hotspots.Add(hotspot.gameObject);
            }
            SetDescription("", "");
            DrawPosition();
        }

        private void AddTiles(int layer)
        {
            const float atlasWidth = 512, atlasHeight = 768;
            for (int y = 0; y < Height; y += Tile)
            {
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
        }

        private void BuildToken()
        {
            token = UiKit.Anchored(stage, "Player", TopLeft, new Vector2(.5f, 0), new Vector2(64, 66), Vector2.zero);
            var shadow = Place(token, "Shadow", 13, 54, 38, 12).gameObject.AddComponent<Image>();
            shadow.sprite = Resources.Load<Sprite>("StoryTiles/foot_marker");
            shadow.raycastTarget = false;
            portrait = Place(token, "Portrait", 3, 3, 58, 56).gameObject.AddComponent<Image>();
            portrait.preserveAspect = true;
            portrait.raycastTarget = false;
            for (int frame = 0; frame < 8; frame++)
            {
                var sprite = Resources.Load<Sprite>("StoryActors/player/" + frame);
                if (sprite != null) actorFrames.Add(sprite);
            }
            if (actorFrames.Count > 0) portrait.sprite = actorFrames[0];
        }

        private void Update()
        {
            if (room == null) return;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.E))
            {
                if (action.gameObject.activeSelf) UseViewedActivity();
                else
                {
                    Stop nearby = NearestStop();
                    if (nearby != null) Select(nearby);
                }
            }
            moveTimer -= Time.unscaledDeltaTime;
            Vector2Int direction = ReadDirection();
            if (direction != Vector2Int.zero)
            {
                destination = null;
                steps.Clear();
                if (moveTimer <= 0 && IsWalkable(position + direction)) MoveTo(position + direction);
            }
            else if (moveTimer <= 0)
            {
                if (steps.Count > 0) MoveTo(steps.Dequeue());
                else if (destination != null)
                {
                    var point = destination;
                    destination = null;
                    Arrive(point);
                }
                else moving = false;
            }
            rendered = Vector2.MoveTowards(rendered, position, Time.unscaledDeltaTime / SecondsPerStep);
            DrawPosition();
        }

        private static Vector2Int ReadDirection()
        {
            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) return Vector2Int.left;
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) return Vector2Int.right;
            if (Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W)) return Vector2Int.down;
            if (Input.GetKey(KeyCode.DownArrow) || Input.GetKey(KeyCode.S)) return Vector2Int.up;
            return Vector2Int.zero;
        }

        private void MoveTo(Vector2Int cell)
        {
            if (cell.x != position.x) portrait.rectTransform.localScale = new Vector3(cell.x < position.x ? -1 : 1, 1, 1);
            if (viewed != null) SetDescription("", "");
            position = cell;
            moveTimer = SecondsPerStep;
            moving = true;
        }

        private void DrawPosition()
        {
            token.anchoredPosition = new Vector2((rendered.x * 4 + 2) * Zoom, -(rendered.y * 4 + 2) * Zoom);
            if (actorFrames.Count > 0)
            {
                int frame = moving ? Mathf.FloorToInt(Time.unscaledTime * 10) % actorFrames.Count : 0;
                portrait.sprite = actorFrames[frame];
            }
        }

        private Stop NearestStop()
        {
            Stop closest = null;
            float distance = 4;
            foreach (var point in room.points)
            {
                float magnitude = Vector2.Distance(position, point.Cell);
                if (magnitude >= distance) continue;
                closest = point;
                distance = magnitude;
            }
            return closest;
        }

        public void OnPointerClick(PointerEventData data)
        {
            if (room == null || data.button != PointerEventData.InputButton.Left) return;
            if (!RectTransformUtility.RectangleContainsScreenPoint(stage, data.position, data.pressEventCamera)) return;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(stage, data.position, data.pressEventCamera,
                out var point)) return;
            QueuePath(new Vector2Int(Mathf.FloorToInt(point.x / (4 * Zoom)), Mathf.FloorToInt(-point.y / (4 * Zoom))));
        }

        private void Select(Stop point)
        {
            if (QueuePath(point.Cell)) destination = point;
        }

        private bool QueuePath(Vector2Int goal)
        {
            if (!IsWalkable(goal)) return false;
            var frontier = new Queue<Vector2Int>();
            var previous = new Dictionary<Vector2Int, Vector2Int> { { position, position } };
            frontier.Enqueue(position);
            while (frontier.Count > 0 && !previous.ContainsKey(goal))
            {
                Vector2Int current = frontier.Dequeue();
                foreach (var direction in Directions)
                {
                    Vector2Int next = current + direction;
                    if (!IsWalkable(next) || previous.ContainsKey(next)) continue;
                    previous.Add(next, current);
                    frontier.Enqueue(next);
                }
            }
            if (!previous.ContainsKey(goal)) return false;
            var reversed = new Stack<Vector2Int>();
            for (var cell = goal; cell != position; cell = previous[cell]) reversed.Push(cell);
            steps.Clear();
            foreach (var cell in reversed) steps.Enqueue(cell);
            destination = null;
            return true;
        }

        private bool IsWalkable(Vector2Int point)
        {
            return point.y >= 0 && point.y < room.walk.Length && point.x >= 0 &&
                point.x < room.walk[point.y].Length && room.walk[point.y][point.x] == '1';
        }

        private void Arrive(Stop point)
        {
            if (!string.IsNullOrEmpty(point.target))
            {
                Room next = FindRoom(point.target);
                if (next != null) LoadRoom(next, room.id);
                return;
            }
            SetDescription(point.label, point.note, point);
        }

        private void SetDescription(string name, string text, Stop point = null)
        {
            viewed = point;
            selected.text = name;
            detail.text = text;
            prop.sprite = string.IsNullOrEmpty(point?.prop) ? null : Resources.Load<Sprite>("StoryProps/" + point.prop);
            prop.enabled = prop.sprite != null;
            action.gameObject.SetActive(!string.IsNullOrEmpty(point?.activity) && ActivityAvailable?.Invoke(point.activity) == true);
            action.GetComponentInChildren<Text>().text = point?.activity == "assembly" ? "打开装机台" : "进行操作";
        }

        private void UseViewedActivity()
        {
            if (viewed != null) OpenActivity?.Invoke(viewed.activity);
        }

        private static Button Key(Transform parent, string name, string label, float x, float y,
            float width, float height, Action handler, bool primary, int size = 24)
        {
            var button = UiKit.Button(parent, name, label, "map_" + name, handler, TopLeft, TopLeft,
                new Vector2(width, height), new Vector2(x, -y), size);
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
            return UiKit.Anchored(parent, name, TopLeft, TopLeft, new Vector2(width, height), new Vector2(x, -y));
        }

        private void OnRectTransformDimensionsChange() => FitWindow();

        private void FitWindow()
        {
            if (window == null) return;
            var area = ((RectTransform)transform).rect;
            float scale = Mathf.Clamp(Mathf.Min(area.width / MapWidth, area.height / WindowHeight), .05f, 1);
            window.localScale = Vector3.one * scale;
        }
    }
}
