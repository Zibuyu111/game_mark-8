using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace Mark8Comic.Runtime.Ui
{
    /// <summary>
    /// UGUI 的小工厂：动态字体、贴图加载（缺了就用纯色块顶上）、面板/文字/按钮。
    /// 素材没导出时代码不能因此报错。
    /// </summary>
    public static class UiKit
    {
        public static readonly Color InkColor = new Color(0.16f, 0.12f, 0.08f, 1f);
        public static readonly Color PaperColor = new Color(0.95f, 0.90f, 0.79f, 1f);
        public static readonly Color PanelColor = new Color(0.13f, 0.09f, 0.06f, 0.90f);
        public static readonly Color ButtonColor = new Color(0.72f, 0.55f, 0.25f, 1f);
        public static readonly Color FactColor = new Color(0.35f, 0.52f, 0.30f, 1f);
        public static readonly Color FictionColor = new Color(0.66f, 0.30f, 0.22f, 1f);
        public static readonly Color BackdropColor = new Color(0.08f, 0.06f, 0.05f, 0.55f);

        /// <summary>任意按钮被点击（ButtonClicked 事件的上游）。ComicApp 负责接走。</summary>
        public static event Action<string> ButtonClicked;

        /// <summary>自己拼的按钮点下后调一下，点击音效和 ButtonClicked 事件就不会漏。</summary>
        public static void ReportClick(string widgetId)
        {
            var handler = ButtonClicked;
            if (handler != null) handler(widgetId);
        }

        private static Font bodyFont;
        private static Sprite whiteSprite;
        private static readonly Dictionary<string, Sprite> spriteCache = new Dictionary<string, Sprite>();

        // ---- 字体 ----

        public static Font BodyFont
        {
            get
            {
                if (bodyFont != null) return bodyFont;
                try
                {
                    var installed = Font.GetOSInstalledFontNames();
                    foreach (var name in new[] { "Microsoft YaHei", "SimSun" })
                    {
                        bool found = false;
                        if (installed != null)
                        {
                            foreach (var candidate in installed)
                            {
                                if (string.Equals(candidate, name, StringComparison.OrdinalIgnoreCase))
                                {
                                    found = true;
                                    break;
                                }
                            }
                        }
                        if (found)
                        {
                            bodyFont = Font.CreateDynamicFontFromOSFont(name, 24);
                            if (bodyFont != null) return bodyFont;
                        }
                    }
                }
                catch (Exception)
                {
                    // 找不到系统字体就走内置字体。
                }
                try
                {
                    bodyFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                }
                catch (Exception)
                {
                    bodyFont = null;
                }
                if (bodyFont == null)
                {
                    try
                    {
                        bodyFont = Resources.GetBuiltinResource<Font>("Arial.ttf");
                    }
                    catch (Exception)
                    {
                        bodyFont = null;
                    }
                }
                return bodyFont;
            }
        }

        // ---- 贴图 ----

        /// <summary>按名字加载 UI 贴图（Resources/UI/名字）。缺了返回 null，调用方用纯色块顶上。</summary>
        public static Sprite LoadUiSprite(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            Sprite sprite;
            if (spriteCache.TryGetValue(name, out sprite)) return sprite;
            sprite = Resources.Load<Sprite>("UI/" + name);
            if (sprite != null) spriteCache[name] = sprite;
            return sprite;
        }

        /// <summary>纯白小块（8×8），靠 Image.color 调色当遮罩或底块。</summary>
        public static Sprite WhiteSprite
        {
            get
            {
                if (whiteSprite != null) return whiteSprite;
                var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
                var pixels = new Color32[64];
                for (int i = 0; i < pixels.Length; i++) pixels[i] = new Color32(255, 255, 255, 255);
                tex.SetPixels32(pixels);
                tex.wrapMode = TextureWrapMode.Clamp;
                tex.filterMode = FilterMode.Point;
                tex.Apply();
                whiteSprite = Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 8f);
                return whiteSprite;
            }
        }

        /// <summary>贴图缺了就用纯色块顶上。</summary>
        public static Sprite SpriteOrSolid(string name, Color fallbackColor)
        {
            var sprite = LoadUiSprite(name);
            return sprite != null ? sprite : WhiteSprite;
        }

        // ---- 布局 ----

        public static RectTransform Take(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.offsetMin = offsetMin;
            rt.offsetMax = offsetMax;
            return rt;
        }

        public static RectTransform Anchored(Transform parent, string name,
            Vector2 anchor, Vector2 pivot, Vector2 size, Vector2 position)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = anchor;
            rt.anchorMax = anchor;
            rt.pivot = pivot;
            rt.sizeDelta = size;
            rt.anchoredPosition = position;
            return rt;
        }

        public static RectTransform Stretch(Transform parent, string name)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Instrument(RectTransform rect, string name)
        {
            var image = rect.GetComponent<Image>() ?? rect.gameObject.AddComponent<Image>();
            image.sprite = Resources.Load<Sprite>("Workshop/" + name);
            image.type = Image.Type.Simple;
            image.color = Color.white;
            return image;
        }

        public static void InstrumentKey(Button button, bool action = false)
        {
            Instrument(button.GetComponent<RectTransform>(), action ? "action" : "key");
            button.transition = Selectable.Transition.ColorTint;
            var colors = ColorBlock.defaultColorBlock;
            colors.pressedColor = new Color32(182, 197, 205, 255);
            colors.disabledColor = new Color32(145, 151, 158, 210);
            button.colors = colors;
            button.GetComponentInChildren<Text>().color = PaperColor;
        }

        public static Image Background(RectTransform rt, Color color, string spriteName = null)
        {
            var image = rt.gameObject.AddComponent<Image>();
            var sprite = string.IsNullOrEmpty(spriteName) ? null : LoadUiSprite(spriteName);
            image.sprite = sprite != null ? sprite : WhiteSprite;
            if (sprite == null) image.color = color;
            if (sprite != null && sprite.border != Vector4.zero) image.type = Image.Type.Sliced;
            return image;
        }

        /// <summary>平底的框：纯色填充加一圈细线，不贴图。面板里再套的小块用它，省得满屏都是粗边框。</summary>
        public static Image Box(RectTransform rt, Color fill, Color? border = null)
        {
            var image = rt.gameObject.AddComponent<Image>();
            image.sprite = WhiteSprite;
            image.color = fill;
            var outline = rt.gameObject.AddComponent<Outline>();
            outline.effectColor = border ?? new Color(0.14f, 0.10f, 0.07f, 1f);
            outline.effectDistance = new Vector2(1.5f, -1.5f);
            return image;
        }

        // ---- 文字 ----

        public static Text Label(Transform parent, string name, string content, int size,
            TextAnchor anchor, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax,
            Color? color = null)
        {
            var rt = Take(new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>(),
                anchorMin, anchorMax, offsetMin, offsetMax);
            rt.SetParent(parent, false);
            var text = rt.gameObject.AddComponent<Text>();
            text.font = BodyFont;
            text.fontSize = size;
            text.alignment = anchor;
            text.color = color ?? InkColor;
            text.supportRichText = true;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Truncate;
            text.text = content ?? string.Empty;
            return text;
        }

        public static Text LabelAnchored(Transform parent, string name, string content, int size,
            TextAnchor align, Vector2 anchor, Vector2 pivot, Vector2 sizeDelta, Vector2 position,
            Color? color = null)
        {
            var rt = Anchored(parent, name, anchor, pivot, sizeDelta, position);
            var text = rt.gameObject.AddComponent<Text>();
            text.font = BodyFont;
            text.fontSize = size;
            text.alignment = align;
            text.color = color ?? InkColor;
            text.text = content ?? string.Empty;
            return text;
        }

        // ---- 代码字体：等宽，电传纸和程序清单用 ----

        private static Font codeFont;

        /// <summary>等宽字体：NSimSun（宋体的等宽版，半角字符正好半个汉字宽），没有就依次退到宋体、Consolas、正文、内置字体。</summary>
        public static Font CodeFont
        {
            get
            {
                if (codeFont != null) return codeFont;
                try
                {
                    var installed = Font.GetOSInstalledFontNames();
                    foreach (var name in new[] { "NSimSun", "SimSun", "Consolas" })
                    {
                        bool found = installed != null && Array.Exists(installed,
                            candidate => string.Equals(candidate, name, StringComparison.OrdinalIgnoreCase));
                        if (found)
                        {
                            codeFont = Font.CreateDynamicFontFromOSFont(name, 24);
                            if (codeFont != null) return codeFont;
                        }
                    }
                }
                catch (Exception)
                {
                    // 找不到系统字体就用正文用的那个
                }
                codeFont = BodyFont;
                return codeFont;
            }
        }

        /// <summary>等宽字体下一个半角字符的宽度（像素）。</summary>
        public static float MonoWidth(int fontSize)
        {
            var font = CodeFont;
            if (font == null) return fontSize * 0.5f;
            CharacterInfo info;
            if (font.GetCharacterInfo('M', out info, fontSize)) return info.advance;
            return fontSize * 0.5f;
        }

        public static Text CodeLabel(Transform parent, string name, string content, int size,
            TextAnchor anchor, Vector2 anchorMin, Vector2 anchorMax, Vector2 offsetMin, Vector2 offsetMax,
            Color? color = null)
        {
            var text = Label(parent, name, content, size, anchor, anchorMin, anchorMax, offsetMin, offsetMax, color);
            text.font = CodeFont;
            text.supportRichText = false;
            return text;
        }

        // ---- 按钮 ----

        public static Button Button(Transform parent, string name, string labelText, string widgetId,
            Action onClick, Vector2 anchor, Vector2 pivot, Vector2 size, Vector2 position,
            int fontSize = 24, Color? fallbackColor = null)
        {
            var rt = Anchored(parent, name, anchor, pivot, size, position);
            var image = Background(rt, fallbackColor ?? ButtonColor, "btn_normal");
            var button = rt.gameObject.AddComponent<Button>();
            button.targetGraphic = image;

            var hover = LoadUiSprite("btn_hover");
            var pressed = LoadUiSprite("btn_pressed");
            if (hover != null || pressed != null)
            {
                var state = button.spriteState;
                if (hover != null) state.highlightedSprite = hover;
                if (pressed != null) state.pressedSprite = pressed;
                button.spriteState = state;
            }

            var text = Label(rt, "Label", labelText, fontSize, TextAnchor.MiddleCenter,
                Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero, PaperColor);
            text.raycastTarget = false;

            button.onClick.AddListener(() =>
            {
                ReportClick(widgetId);
                if (onClick != null) onClick();
            });
            return button;
        }

        /// <summary>纯色页：素材没导出时代码生成的页图。同一页 id 颜色固定。</summary>
        public static Sprite SolidPageSprite(string pageId)
        {
            uint hash = 2166136261u;
            foreach (var ch in pageId ?? "p00")
            {
                hash ^= ch;
                hash *= 16777619u;
            }
            byte r = (byte)(150 + (hash % 90));
            byte g = (byte)(140 + ((hash >> 8) % 90));
            byte b = (byte)(110 + ((hash >> 16) % 90));
            var color = new Color32(r, g, b, 255);
            var tex = new Texture2D(8, 8, TextureFormat.RGBA32, false);
            var pixels = new Color32[64];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
            tex.SetPixels32(pixels);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, 8, 8), new Vector2(0.5f, 0.5f), 8f);
        }
    }
}
