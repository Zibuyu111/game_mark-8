using System;
using System.Collections.Generic;
using System.Globalization;

namespace Mark8Comic.Core.Story
{
    /// <summary>
    /// 存档模型，字段见 docs/json-schemas.md 第 6 节。
    /// 不依赖 UnityEngine；JSON 的读写放在 Runtime 的 SaveService。
    /// </summary>
    public sealed class SaveData
    {
        public int schemaVersion = 1;
        public string currentPageId;
        public List<string> visitedPageIds = new List<string>();
        public List<string> marks = new List<string>();
        public List<string> unlockedCardIds = new List<string>();
        /// <summary>每个节点最终选定的选项，键为节点 id。</summary>
        public Dictionary<string, string> chosenOptionIds = new Dictionary<string, string>();
        /// <summary>终章每个槽位选的选项，键为槽位 id。</summary>
        public Dictionary<string, string> programSlotChoices = new Dictionary<string, string>();
        public WorkshopPart workshopParts;
        public bool ttyConnected;
        public string programDraft;
        public bool freeModeUnlocked;
        public string savedAtUtc;

        public static SaveData CreateFresh()
        {
            return new SaveData
            {
                schemaVersion = 1,
                savedAtUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
            };
        }

        public SaveData Clone()
        {
            return new SaveData
            {
                schemaVersion = schemaVersion,
                currentPageId = currentPageId,
                visitedPageIds = new List<string>(visitedPageIds ?? new List<string>()),
                marks = new List<string>(marks ?? new List<string>()),
                unlockedCardIds = new List<string>(unlockedCardIds ?? new List<string>()),
                chosenOptionIds = chosenOptionIds == null
                    ? new Dictionary<string, string>()
                    : new Dictionary<string, string>(chosenOptionIds),
                programSlotChoices = programSlotChoices == null
                    ? new Dictionary<string, string>()
                    : new Dictionary<string, string>(programSlotChoices),
                workshopParts = workshopParts,
                ttyConnected = ttyConnected,
                programDraft = programDraft,
                freeModeUnlocked = freeModeUnlocked,
                savedAtUtc = savedAtUtc,
            };
        }
    }
}
