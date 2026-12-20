using System;
using Mark8Comic.Runtime.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace Mark8Comic.Runtime.Widgets
{
    /// <summary>
    /// 尾声面板：结局页本身是一张漫画页，这个面板只叠尾声文字和“重新开始”。
    /// </summary>
    public sealed class EndingPanel : MonoBehaviour, Ui.IComicWidget
    {
        public event Action RestartRequested;
        /// <summary>玩家点了“自由编写”（通关后才有）。</summary>
        public event Action FreeModeRequested;

        private Text epilogue;
        private Button freeButton;

        public void Build(Transform parent)
        {
            var panel = UiKit.Stretch(transform, "Panel");
            UiKit.Take(panel, Vector2.zero, new Vector2(1f, .21f), Vector2.zero, Vector2.zero);
            UiKit.Background(panel, new Color32(26, 27, 33, 255));

            UiKit.Label(panel, "Title", "尾声", 26, TextAnchor.MiddleLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(34f, -58f), new Vector2(-34f, -12f), UiKit.PaperColor);

            // 标题在 16 到 64、按钮在最下面；尾声文字占中间
            epilogue = UiKit.Label(panel, "Epilogue", string.Empty, 24, TextAnchor.UpperLeft,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(34f, -148f), new Vector2(-34f, -67f), UiKit.PaperColor);
            epilogue.resizeTextForBestFit = true;
            epilogue.resizeTextMinSize = 16;
            epilogue.resizeTextMaxSize = 24;

            UiKit.Button(panel, "Restart", "重新开始", "ending_restart",
                () => { if (RestartRequested != null) RestartRequested(); },
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(218f, 58f), new Vector2(-120f, 14f), 24);
            freeButton = UiKit.Button(panel, "FreeMode", "自由编写", "ending_free_mode",
                () => { if (FreeModeRequested != null) FreeModeRequested(); },
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f),
                new Vector2(218f, 58f), new Vector2(120f, 14f), 24);
            freeButton.gameObject.SetActive(false);
        gameObject.SetActive(false);
        }

        /// <summary>叠上尾声文字。</summary>
        public void Show(string closingLine, string text)
        {
            if (epilogue != null) epilogue.text = string.Join("\n", new[] { closingLine, text ?? string.Empty });
            gameObject.SetActive(true);
        }

        /// <summary>通关后自由编写模式解锁，结局面板上才出现这个按钮。</summary>
        public void SetFreeModeAvailable(bool available)
        {
            if (freeButton != null) freeButton.gameObject.SetActive(available);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
