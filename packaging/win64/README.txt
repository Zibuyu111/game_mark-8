从一本手册到 HELLO WORLD
Mark-8 交互像素故事（Windows 64 位）

【怎么玩】
双击 Mark8Comic.exe。

操作（键盘 + 鼠标，不需要触屏）：
  ← / →              上一段 / 下一段（也可以点对白区两侧的箭头）
  回车 / 空格        前进
  Esc 或右上角“菜单”   打开菜单（继续、章节、知识卡集、自由编写、重新开始、退出）
  1–4                选项出现时按数字键选择，或者用鼠标点
  F5                 在汇编稿纸里运行程序
  F11 / Alt+回车     全屏和窗口之间切换

进度自动保存，下次打开从离开的那一页继续。菜单里“重新开始”会清掉进度。
存档位置：%USERPROFILE%\AppData\LocalLow\Mark8Comic\Mark8Comic\mark8comic\save.json

【流程】
四幕剧情在横向场景里展开。主角和报社老板从屏幕两侧进场。前几幕得到设计手册、收集元件并排查故障。
遇到选择题时选错了会多看几页“岔子页”，然后回到选项，不会卡死。
第三幕搬回电传后，按“下一页”打开装机台。用鼠标拖放 8008、1101 内存和前面板，再把串行输出拖到 TTY 输入。
最后一幕在稿纸上键入 Intel 8008 汇编。电传输出子程序和消息数据已经提供，可以打开“指令提示”或“指令练习”。
点“运行”让模拟器执行。电传打出 HELLO WORLD 并停机后即可继续。装机进度和汇编草稿会自动保存。
通关后解锁“自由编写”：自己写一段 8008 汇编让电传打出来（菜单和结局画面都能进）。
读漫画时收到的知识卡，可以在菜单的“知识卡集”里回看。

【第三方组件】
- UnityBookPageCurl（卷页效果，作者 Dandarawy，LGPL-3.0）
  许可全文：licenses/UnityBookPageCurl-LGPL-3.0.txt
  这个库单独编译成 BookPageCurl.dll，源码一行没改，原样放在完整工程包的
  Unity/Assets/ThirdParty/BookPageCurl/ 里。
- Newtonsoft.Json（Unity 自带包 com.unity.nuget.newtonsoft-json 3.0.2，Unity Companion License）
  许可说明：licenses/Newtonsoft.Json-Unity-Companion-License.md
- 用 Unity 2022.3 制作，启动时显示 Unity 的标志画面。

【给维护者：自检】
  Mark8Comic.exe -mark8-smoke
让游戏走过装机、接线、键入汇编、打印 HELLO WORLD 和自由编写，然后退出。
退出码 0 表示一切正常，3 表示中途出了问题（详情看 -logFile 指定的日志）。
自检不动玩家的存档。玩的时候不需要管它。
