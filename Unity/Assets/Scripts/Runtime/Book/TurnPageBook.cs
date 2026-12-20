using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Mark8Comic.Runtime
{
    /// <summary>
    /// 单页模式的卷页适配层：漫画页始终是书本（LGPL 的 Book 组件）的右页，
    /// 左半边由外层的 RectMask2D 视口裁掉。书本自己的页码固定在锚点 A 上，
    /// 每次翻页前把前后几页的贴图换入窗口（映射照抄 unity-probe 的 TurnPageBookProbe.cs），
    /// 翻页结束（Book.OnFlip）后按方向加减序号再重新套用映射。
    /// 库代码一行不改；书本自身的鼠标拖动被关掉，翻页只由 NextPage/PrevPage 触发。
    /// </summary>
    public sealed class TurnPageBook : MonoBehaviour
    {
        public const int Anchor = 2;
        public const float FlipSeconds = 0.5f;
        public const int FlipFrames = 30;

        private Book book;
        private AutoFlip flip;
        private Sprite paperBack;
        private Func<int, Sprite> pageAt = i => null;
        private int pageCount;
        private int index;
        private bool turning;
        private bool pendingApply;

        public int CurrentIndex { get { return index; } }
        public bool IsTurning { get { return turning; } }
        public int PageCount { get { return pageCount; } }
        public Book BoundBook { get { return book; } }

        /// <summary>翻页动画开始（from → to 是页序号）。开始事件由适配层自己抛。</summary>
        public event Action<int, int> TurnStarted;
        /// <summary>翻页动画结束，新页已显示。</summary>
        public event Action<int> TurnEnded;

        /// <summary>绑定书本对象。实例化后同一帧不要触发翻页：Book.Start() 到下一帧才初始化卷页几何量。</summary>
        public void Initialize(Book target, Sprite backSprite)
        {
            book = target;
            paperBack = backSprite;
            book.interactable = false;
            book.bookPages = new Sprite[Anchor + 3];
            for (int i = 0; i < book.bookPages.Length; i++) book.bookPages[i] = paperBack;
            flip = book.GetComponent<AutoFlip>();
            if (flip == null) flip = book.gameObject.AddComponent<AutoFlip>();
            flip.ControledBook = book;
            flip.AutoStartFlip = false;
            flip.PageFlipTime = FlipSeconds;
            flip.AnimationFramesCount = FlipFrames;
            book.OnFlip.RemoveListener(OnBookFlipped);
            book.OnFlip.AddListener(OnBookFlipped);
        }

        /// <summary>装入整部漫画的页。装入后停在当前序号（越界会被夹住）。</summary>
        public void SetPages(IReadOnlyList<Sprite> pages)
        {
            var list = pages;
            int n = list == null ? 0 : list.Count;
            pageAt = i => list[i];
            pageCount = n;
            if (index >= n) index = Mathf.Max(0, n - 1);
            RequestApply();
        }

        /// <summary>不翻页直接换到某一页（跳转用）。</summary>
        public void Show(int pageIndex)
        {
            index = Mathf.Clamp(pageIndex, 0, Mathf.Max(0, pageCount - 1));
            RequestApply();
        }

        /// <summary>向后翻一页；正在翻或已在最后一页时返回 false。</summary>
        public bool NextPage()
        {
            if (!CanStartTurn() || index + 1 >= pageCount) return false;
            turning = true;
            if (TurnStarted != null) TurnStarted(index, index + 1);
            flip.FlipRightPage();
            return true;
        }

        /// <summary>向前翻一页；正在翻或已在第一页时返回 false。</summary>
        public bool PrevPage()
        {
            if (!CanStartTurn() || index - 1 < 0) return false;
            turning = true;
            if (TurnStarted != null) TurnStarted(index, index - 1);
            flip.FlipLeftPage();
            return true;
        }

        private bool CanStartTurn()
        {
            if (turning || book == null) return false;
            // Book.Start() 在下一帧才算出卷页的几何量；没就绪时翻页会除零。
            return book.EndBottomRight != Vector3.zero && book.EndBottomLeft != Vector3.zero;
        }

        private void RequestApply()
        {
            pendingApply = true;
            if (book != null && CanStartTurn()) Apply();
            // 几何量还没就绪（实例化后的第一帧）时，推迟到 Update 里再套用，
            // 以免被 Book.Start() 的 UpdateSprites 覆盖后又停在该帧的结果上。
        }

        private void Update()
        {
            if (pendingApply && CanStartTurn()) Apply();
        }

        /// <summary>把当前序号附近几页换入书本的窗口（探针验证过的映射）。</summary>
        private void Apply()
        {
            var slots = book.bookPages;
            slots[Anchor] = PageAt(index);
            slots[Anchor + 1] = paperBack;
            slots[Anchor + 2] = index + 1 < pageCount ? PageAt(index + 1) : book.background;
            slots[Anchor - 1] = paperBack;
            slots[Anchor - 2] = index - 1 >= 0 ? PageAt(index - 1) : book.background;
            book.currentPage = Anchor;
            book.RightNext.sprite = slots[Anchor];
            book.LeftNext.sprite = slots[Anchor - 1];
            pendingApply = false;
        }

        private Sprite PageAt(int i)
        {
            if (i < 0 || i >= pageCount) return book != null ? book.background : null;
            var sprite = pageAt(i);
            return sprite != null ? sprite : (book != null ? book.background : null);
        }

        private void OnBookFlipped()
        {
            if (!turning) return;
            // Book.Flip() 刚把自己的页码移了两位，符号就是方向。
            int moved = book.currentPage;
            index += moved > Anchor ? 1 : -1;
            index = Mathf.Clamp(index, 0, Mathf.Max(0, pageCount - 1));
            RequestApply();
            turning = false;
            if (TurnEnded != null) TurnEnded(index);
        }
    }
}
