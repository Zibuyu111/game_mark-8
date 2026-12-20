using System;
using System.Collections.Generic;
using Mark8Comic.Runtime.Ui;
using UnityEngine;
using UnityEngine.UI;

namespace Mark8Comic.Runtime.Widgets
{
    /// <summary>
    /// 菜单：继续、章节、知识卡集、自由编写（通关后才有）、重新开始、退出。只抛事件，做什么由外面接。
    /// </summary>
    public sealed class MenuPanel : MonoBehaviour, Ui.IComicWidget
    {
        public event Action Resumed;
        public event Action ChapterSelectRequested;
        public event Action CollectionRequested;
        public event Action RestartRequested;
        public event Action QuitRequested;
        /// <summary>玩家点了“自由编写”（通关后才有）。</summary>
        public event Action FreeModeRequested;
        public event Action MapRequested;

        private readonly List<RectTransform> items = new List<RectTransform>();
        private RectTransform freeItem;
        private bool freeAvailable;

        private const float RowHeight = 84f;
        private const float RowGap = 16f;
        private const float FirstRowTop = 150f;

        public bool FreeModeAvailable
        {
            get { return freeAvailable; }
        }

        public void Build(Transform parent)
        {
            UiKit.Stretch(transform, "Backdrop").gameObject.AddComponent<Image>().color = UiKit.BackdropColor;

            var panel = UiKit.Anchored(transform, "Panel",
                new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
                new Vector2(440f, 860f), Vector2.zero);
            UiKit.Background(panel, UiKit.PanelColor, "ui_panel");

            UiKit.Label(panel, "Title", "菜单", 32, TextAnchor.MiddleCenter,
                new Vector2(0f, 1f), new Vector2(1f, 1f),
                new Vector2(0f, -100f), new Vector2(0f, -16f), UiKit.PaperColor);

            AddItem(panel, "继续", "menu_resume", () => { if (Resumed != null) Resumed(); });
            AddItem(panel, "章节", "menu_chapters", () => { if (ChapterSelectRequested != null) ChapterSelectRequested(); });
            AddItem(panel, "知识卡集", "menu_collection", () => { if (CollectionRequested != null) CollectionRequested(); });
            AddItem(panel, "场景探索", "menu_map", () => { if (MapRequested != null) MapRequested(); });
            freeItem = AddItem(panel, "自由编写", "menu_free_mode", () => { if (FreeModeRequested != null) FreeModeRequested(); });
            AddItem(panel, "重新开始", "menu_restart", () => { if (RestartRequested != null) RestartRequested(); });
            AddItem(panel, "退出", "menu_quit", () => { if (QuitRequested != null) QuitRequested(); });
            LayoutItems();
            gameObject.SetActive(false);
        }

        private RectTransform AddItem(Transform panel, string labelText, string widgetId, Action handler)
        {
            var button = UiKit.Button(panel, "Menu_" + widgetId, labelText, widgetId, handler,
                new Vector2(0.5f, 1f), new Vector2(0.5f, 1f),
                new Vector2(340f, RowHeight), Vector2.zero, 26);
            var rt = button.GetComponent<RectTransform>();
            items.Add(rt);
            return rt;
        }

        /// <summary>通关后自由编写模式解锁，菜单里才出现这一项。</summary>
        public void SetFreeModeAvailable(bool available)
        {
            freeAvailable = available;
            if (freeItem != null) freeItem.gameObject.SetActive(available);
            LayoutItems();
        }

        private void LayoutItems()
        {
            int row = 0;
            foreach (var item in items)
            {
                if (item == freeItem && !freeAvailable) continue;
                item.anchoredPosition = new Vector2(0f, -(FirstRowTop + row * (RowHeight + RowGap)));
                row++;
            }
        }

        public void Show()
        {
            gameObject.SetActive(true);
        }

        public void Hide()
        {
            gameObject.SetActive(false);
        }
    }
}
