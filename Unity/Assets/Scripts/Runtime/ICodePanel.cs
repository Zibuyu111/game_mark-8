using System;
using System.Collections.Generic;
using Mark8Comic.Core.Story;

namespace Mark8Comic.Runtime
{
    /// <summary>
    /// 终章编程面板向页面管理器回报动作的通道。面板只调这里，brief 第 5 节的事件
    /// （CodeSlotChosen、ProgramRunStarted、TeletypeCharPrinted、ProgramRunFinished）由管理器抛出。
    /// </summary>
    public interface ICodeRunHost
    {
        void ReportSlotChosen(string slotId, string optionId, bool correct);
        void ReportRunStarted();
        void ReportCharPrinted(char c);
        void ReportRunFinished(string output, bool success);

        /// <summary>存档里记着的“槽位 → 选项”（每次给一份拷贝）。面板重新打开时用它恢复进度。</summary>
        IDictionary<string, string> SavedSlotChoices { get; }
        string SavedProgramDraft { get; }
        void SaveProgramDraft(string source);
    }

    /// <summary>
    /// 终章编程面板的接入点。剧情模式按 code 节点一行一行拼程序；自由编写模式通关后解锁，
    /// 随便写一段 8008 汇编让模拟器跑。
    /// </summary>
    public interface ICodePanel
    {
        /// <summary>登记回报通道。ComicPageManager.RegisterCodePanel 里调用。</summary>
        void BindHost(ICodeRunHost host);

        bool IsVisible { get; }

        /// <summary>展示一个 code 节点；拼好程序、电传打出结果后调用 onSolved。</summary>
        void Show(NodeData node, Action onSolved);

        /// <summary>自由编写模式。</summary>
        void ShowFreeMode();

        void Hide();
    }
}
