using System;
using System.Collections.Generic;
using System.Text;
using Mark8Comic.Runtime.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace Mark8Comic.Runtime.Widgets
{
    /// <summary>
    /// 电传纸：模拟器解出的字符一个一个打上来，满了往上卷（只留最后几行）。
    /// 等宽字体；换行才换行，到了纸的右边缘也折行。控制字符里只认换行。
    /// </summary>
    public sealed class TtyPaper : MonoBehaviour
    {
        private const float PadX = 46f;
        private const float PadY = 34f;

        private Text text;
        private readonly List<string> lines = new List<string>();
        private readonly StringBuilder current = new StringBuilder();
        private int cols = 40;
        private int rows = 10;
        private int fontSize = 22;

        public string Text
        {
            get
            {
                var all = new List<string>(lines) { current.ToString() };
                return string.Join("\n", all.ToArray());
            }
        }

        /// <summary>一共打了几个字符（不含换行）。</summary>
        public int CharCount { get; private set; }

        /// <summary>盖在 parent 的 rect 上。fontSize 是等宽字体的字号。</summary>
        public static TtyPaper Create(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax,
            Vector2 offsetMin, Vector2 offsetMax, int fontSize, string background = "ui_card")
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            UiKit.Take(rt, anchorMin, anchorMax, offsetMin, offsetMax);
            if (!string.IsNullOrEmpty(background)) UiKit.Instrument(rt, "printout");
            var paper = go.AddComponent<TtyPaper>();
            paper.fontSize = fontSize;
            paper.Build();
            paper.Measure();
            return paper;
        }

        private void Build()
        {
            var textRt = UiKit.Stretch(transform, "Text");
            UiKit.Take(textRt, Vector2.zero, Vector2.one, new Vector2(PadX, PadY), new Vector2(-PadX, -PadY));
            text = textRt.gameObject.AddComponent<Text>();
            text.font = UiKit.CodeFont;
            text.fontSize = fontSize;
            text.color = UiKit.InkColor;
            text.alignment = TextAnchor.LowerLeft;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = false;
            text.raycastTarget = false;
        }

        private float measuredWidth = -1f;
        private float measuredHeight = -1f;

        private void Measure()
        {
            var rt = transform as RectTransform;
            if (rt == null) return;
            float w = rt.rect.width - 2 * PadX;
            cols = Mathf.Max(8, Mathf.FloorToInt(w / Mathf.Max(1f, UiKit.MonoWidth(fontSize))));
            rows = Mathf.Max(2, Mathf.FloorToInt((rt.rect.height - 2 * PadY) / (fontSize * 1.4f)));
        }

        /// <summary>纸的大小变了（布局刚排好、窗口缩放）就重新算一行放几个字、一页放几行。</summary>
        private void EnsureMeasured()
        {
            var rt = transform as RectTransform;
            if (rt == null) return;
            if (Mathf.Approximately(rt.rect.width, measuredWidth) && Mathf.Approximately(rt.rect.height, measuredHeight)) return;
            measuredWidth = rt.rect.width;
            measuredHeight = rt.rect.height;
            Measure();
        }

        public void Clear()
        {
            lines.Clear();
            current.Length = 0;
            CharCount = 0;
            Refresh();
        }

        /// <summary>打一个字符：换行、回车按行处理，别的控制字符不打。</summary>
        public void Print(char c)
        {
            if (c == '\n')
            {
                NewLine();
                Refresh();
                return;
            }
            if (c == '\r' || char.IsControl(c)) return;
            current.Append(c);
            CharCount++;
            if (current.Length >= cols) NewLine();
            Refresh();
        }

        public void Print(string s)
        {
            if (string.IsNullOrEmpty(s)) return;
            foreach (char c in s) Print(c);
        }

        private void NewLine()
        {
            lines.Add(current.ToString());
            current.Length = 0;
        }

        private void Refresh()
        {
            if (text == null) return;
            EnsureMeasured();
            while (lines.Count > rows) lines.RemoveAt(0);
            var shown = new List<string>(lines) { current.ToString() + (current.Length == 0 || current.Length >= cols - 1 ? "_" : string.Empty) };
            // 纸的底端对齐：行数不够时上面补空行，字从纸的下沿往上长
            while (shown.Count < rows) shown.Insert(0, string.Empty);
            text.text = string.Join("\n", shown.ToArray());
        }
    }
}
