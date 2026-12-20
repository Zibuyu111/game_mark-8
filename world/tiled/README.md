# Mark-8 场景探索

打开 `Mark8.tiled-project`，在项目树里双击任一 TMX。画面左上角为原点，有效画幅为 504 × 232。底部另留了 24 像素放置出口数据，不会出现在原画中。

- `Ground`、`Furniture`、`Foreground` 保留原始像素图层，图层数据使用 CSV。
- `Interactions` 放置互不重叠的矩形，覆盖物件本身。对象名称会显示为悬停提示。
- `inspect` 使用 `note` 描述，`prop` 指向特写素材。带 `activity` 的物件在相应剧情节点打开实操，平时可直接查看。
- `talk` 用 `actor` 指定人物，`speaker` 指定说话人。俱乐部的两条剧情分支通过 `confirm` 明确确认，收起不会选择。
- `switch` 使用 `effect`、`fx` 和 `fy` 定位灯光。开关反馈分别写在 `note` 和 `offNote` 中，开关状态不限制剧情。
- `door` 使用 `target` 指向对面场景的文件名（去掉扩展名）。实景门放在 `Interactions`，其他出口作为点放在 `Exits`。两类出口都出现在底栏，对面也要有回程出口。

在原项目根目录运行 `python tools/build_tiled_world.py`，需要 Python 3.10 或更新版本以及 Pillow。导出器会校验热点边界、重复和重叠、资源引用、场景连通性、往返出口与剧情实操入口。重新构建 Windows 版后生效。
