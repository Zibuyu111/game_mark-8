using System;
using Mark8Comic.Runtime.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace Mark8Comic.Runtime.Widgets
{
    /// <summary>
    /// 标题画面：游戏标题加“回车或点击开始”。有存档时 ComicApp 直接跳过它。
    /// </summary>
    public sealed class TitlePanel : MonoBehaviour, Ui.IComicWidget
    {
        public event Action StartRequested;

        private Text title;

        public void Build(Transform parent)
        {
            var backdrop = UiKit.Stretch(transform, "Backdrop");
            backdrop.gameObject.AddComponent<Image>().color = new Color(0.08f, 0.06f, 0.05f, 1f);

            title = UiKit.LabelAnchored(backdrop, "Title", string.Empty, 44, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(1600f, 140f), new Vector2(0f, -300f),
                UiKit.PaperColor);

            UiKit.LabelAnchored(backdrop, "Hint", "回车或点击开始", 26, TextAnchor.MiddleCenter,
                new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(800f, 60f), new Vector2(0f, 230f),
                new Color(0.9f, 0.85f, 0.75f, 0.85f));

            UiKit.Button(backdrop, "Start", "开 始", "title_start",
                () => { if (StartRequested != null) StartRequested(); },
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(300f, 92f), new Vector2(0f, -120f), 30);
        gameObject.SetActive(false);
        }

        public void Show(string titleText)
        {
            if (title != null) title.text = titleText ?? string.Empty;
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!gameObject.activeSelf) return;
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
            {
                if (StartRequested != null) StartRequested();
            }
        }
    }
}
