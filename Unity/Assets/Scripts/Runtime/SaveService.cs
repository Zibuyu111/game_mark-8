using System;
using System.IO;
using Mark8Comic.Core.Story;
using Mark8Comic.Runtime.Story;
using UnityEngine;

namespace Mark8Comic.Runtime
{
    /// <summary>
    /// 存档读写：JSON 写到 Application.persistentDataPath/mark8comic/save.json。
    /// 启动时由 ComicApp 调 TryLoadExisting 续读；菜单里的“重新开始”走 Reset。
    /// 读写失败只记日志，不让游戏崩。
    /// </summary>
    public sealed class SaveService : MonoBehaviour
    {
        public const string FolderName = "mark8comic";
        public const string FileName = "save.json";

        private string path;

        /// <summary>存档写盘完成（参数是文件路径）。</summary>
        public event Action<string> SaveCompleted;
        /// <summary>读档完成（参数是文件路径）。</summary>
        public event Action<string> LoadCompleted;

        public string Path { get { return path; } }

        /// <summary>
        /// 这份存档里没有任何进度：停在读都没读过的第一页，什么都没解锁。
        /// 游戏一启动（和每次“重新开始”）就会写一份这样的存档，所以启动时它等同于没有存档，照样显示标题画面。
        /// </summary>
        public static bool IsUntouched(SaveData save)
        {
            return save == null
                || (!save.freeModeUnlocked
                    && (save.marks == null || save.marks.Count == 0)
                    && (save.unlockedCardIds == null || save.unlockedCardIds.Count == 0)
                    && (save.visitedPageIds == null || save.visitedPageIds.Count <= 1));
        }

        private void Awake()
        {
            path = System.IO.Path.Combine(Application.persistentDataPath, FolderName, FileName);
        }

        public bool Exists()
        {
            return File.Exists(path);
        }

        /// <summary>启动续读。文件不存在或解析失败返回 null（失败会打日志）。</summary>
        public SaveData TryLoadExisting()
        {
            try
            {
                if (!File.Exists(path)) return null;
                var save = StoryLoader.SaveFromJson(File.ReadAllText(path));
                if (LoadCompleted != null) LoadCompleted(path);
                return save;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("读存档失败，按新档处理：" + ex.Message);
                return null;
            }
        }

        public void Save(SaveData data)
        {
            try
            {
                Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));
                data.savedAtUtc = DateTime.UtcNow.ToString("o");
                File.WriteAllText(path, StoryLoader.SaveToJson(data));
                if (SaveCompleted != null) SaveCompleted(path);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("写存档失败：" + ex.Message);
            }
        }

        /// <summary>重置进度：删掉存档文件。菜单里的“重新开始”用。</summary>
        public void Reset()
        {
            try
            {
                if (File.Exists(path)) File.Delete(path);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("删存档失败：" + ex.Message);
            }
        }
    }
}
