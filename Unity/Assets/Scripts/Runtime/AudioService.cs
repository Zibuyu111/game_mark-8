using System;
using System.Collections.Generic;
using System.IO;
using Newtonsoft.Json;
using UnityEngine;

namespace Mark8Comic.Runtime
{
    /// <summary>
    /// 音效服务：读 StreamingAssets/sfx.json，按每条的 event 字段订阅 ComicPageManager
    /// 的同名事件（显式映射），播放 Resources.Load&lt;AudioClip&gt;("Sfx/" + id)。
    /// 文件不存在时静默跳过；贴图缺失或事件名不认识也不报错。
    /// </summary>
    public sealed class AudioService : MonoBehaviour
    {
        private sealed class SoundEntry
        {
            public string id;
            public string @event;
            public float volume = 1f;
        }

        private AudioSource source;
        private bool suppressFeedbackSound;
        private readonly Dictionary<string, SoundEntry> byEvent = new Dictionary<string, SoundEntry>();

        /// <summary>按 sfx.json 的 event 字段把每条音效挂到管理器的同名事件上。</summary>
        public void Bind(ComicPageManager manager)
        {
            if (manager == null) return;
            source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;

            LoadTable();

            // 显式映射：sfx.json 的 event 名 -> ComicPageManager 的同名事件。
            manager.PageTurnStarted += (from, to) => Play("PageTurnStarted");
            manager.PageTurnEnded += page => Play("PageTurnEnded");
            manager.ChoicePresented += nodeId => Play("ChoicePresented");
            // 答对答错分开。选错时 OptionChosen 先到、FeedbackShown 紧跟着到，只在前者放一声答错，
            // 后者到来时不再放（不然同一个声音叠两遍）。
            manager.OptionChosen += (nodeId, optionId, correct) =>
            {
                if (correct) Play("OptionChosen");
                else
                {
                    suppressFeedbackSound = true;
                    Play("FeedbackShown");
                }
            };
            manager.FeedbackShown += (nodeId, optionId) =>
            {
                if (suppressFeedbackSound)
                {
                    suppressFeedbackSound = false;
                    return;
                }
                Play("FeedbackShown");
            };
            manager.KnowledgeCardUnlocked += cardId => Play("KnowledgeCardUnlocked");
            manager.ActStarted += actId => Play("ActStarted");
            manager.CodeSlotChosen += (slotId, optionId, correct) => Play(correct ? "OptionChosen" : "FeedbackShown");
            manager.ProgramRunStarted += () => Play("ProgramRunStarted");
            manager.TeletypeCharPrinted += c => Play("TeletypeCharPrinted");
            manager.ProgramRunFinished += (output, success) => Play("ProgramRunFinished");
            manager.EndingReached += (pageId, mark) => Play("EndingReached");
            manager.FreeModeUnlocked += () => Play("FreeModeUnlocked");
            manager.SaveCompleted += path => Play("SaveCompleted");
            manager.LoadCompleted += path => Play("LoadCompleted");
            manager.ButtonClicked += widgetId => Play("ButtonClicked");
        }

        private void LoadTable()
        {
            try
            {
                var path = Path.Combine(Application.streamingAssetsPath, "sfx.json");
                if (!File.Exists(path)) return; // 素材可能还没导出，静默跳过。
                var json = File.ReadAllText(path);
                var table = JsonConvert.DeserializeObject<Table>(json);
                if (table == null || table.sounds == null) return;
                foreach (var s in table.sounds)
                {
                    if (s == null || string.IsNullOrEmpty(s.id) || string.IsNullOrEmpty(s.@event)) continue;
                    byEvent[s.@event] = new SoundEntry { id = s.id, @event = s.@event, volume = s.volume <= 0f ? 1f : s.volume };
                }
            }
            catch (Exception ex)
            {
                Debug.LogWarning("sfx.json 解析失败，音效关闭：" + ex.Message);
                byEvent.Clear();
            }
        }

        private void Play(string eventName)
        {
            SoundEntry entry;
            if (!byEvent.TryGetValue(eventName, out entry)) return;
            if (source == null) return;
            var clip = Resources.Load<AudioClip>("Sfx/" + entry.id);
            if (clip == null) return;
            source.PlayOneShot(clip, entry.volume);
        }

        private sealed class Table
        {
            public int schemaVersion;
            public List<SoundEntry> sounds;
        }
    }
}
