# Mark-8 Tiled 世界

用 Tiled 打开 `world/tiled/Mark8.tiled-project`。

每张 `.tmx` 有三层场景图，场景图来自当前 2.5D 原图的三层合成。对象层包含以下约定。

- `Walkable` 是可行走多边形和路径
- `Interactions` 放门、NPC、查看点和开关
- 对象属性 `target` 连接另一个地图
- 对象属性 `activity` 连接现有实操节点
- 对象属性 `actor`、`speaker` 和 `note` 定义 NPC 交互

运行 `python tools/build_tiled_world.py` 会从 TMX 重新导出运行时碰撞、交互数据和场景图集。
