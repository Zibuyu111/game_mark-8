using UnityEngine;

namespace Mark8Comic.Runtime.Ui
{
    /// <summary>界面小组件的统一建造入口：ComicApp 负责调用。</summary>
    public interface IComicWidget
    {
        void Build(Transform parent);
    }
}
