# 界面贴图清单（Unity 的界面小组件用）

全部由 Pillow 画，P 模式，只用 `style/style.json` 的调色板，由脚本生成（`style/src/ui.py`），保存到 `style/ui/`，再由 `tools/export_unity.py` 放大 2 倍复制到 `Unity/Assets/Resources/UI/`。

- 画的时候按表里的尺寸除以 2 来画（像素颗粒是 2 个画布单位），保存前用最近邻放大 2 倍。表里的尺寸是放大后、也就是画布上的尺寸（参考分辨率 1920×1080）。
- 按钮上不画文字，文字由 Unity 用动态字体叠上去。
- 文件名就是贴图名（不含扩展名）。Unity 里按名字加载，缺了就用纯色块顶上。

| 文件名 | 尺寸 | 九宫格边框 | 内容 |
|---|---|---|---|
| ui_panel | 128×128 | 24 | 深棕面板：木纹底色 `wood_sh`，1 颗粒的 `ink` 描边，内侧一圈 `gold` 细线 |
| ui_card | 160×160 | 24 | 米黄纸卡：`paper` 底，`ink` 描边，四角小圆角，内侧 `paper_sh` 细线 |
| btn_normal | 128×64 | 16 | 按钮：`shirt_y` 底，`ink` 描边，下边和右边 `shirt_y_sh` 一条阴影 |
| btn_hover | 128×64 | 16 | 同上，底色 `dusk_or` |
| btn_pressed | 128×64 | 16 | 同上，底色 `shirt_y_sh`，没有阴影 |
| tty_paper | 128×128 | 8 | 电传纸带：`white` 底，每隔 16 单位一条 `paper_sh` 淡线 |
| act_1 … act_4 | 96×48 | 0 | 章节标签：`ink` 圆角块，中间是 `paper` 的字：起、承、转、合（黑体 16 像素点阵） |
| tag_fact | 96×40 | 0 | 小标签：`shirt_gn` 底、`ink` 描边，`paper` 的字“史实”（宋体 12 像素点阵） |
| tag_fiction | 96×40 | 0 | 小标签：`shirt_rd` 底、`ink` 描边，`paper` 的字“演绎” |
| icon_card | 48×48 | 0 | 知识卡图标：一张小卡片加一个角上的星 |
| icon_menu | 48×48 | 0 | 菜单图标：三条横线 |
| arrow_left / arrow_right | 48×48 | 0 | 圆底箭头，`paper` 的箭头、`ink` 的圆底 |
| dot_on / dot_off | 16×16 | 0 | 进度圆点：`dusk_or` / `paper_sh` |
| ui_white | 8×8 | 0 | 纯 `white`，Unity 用它调色当遮罩或底块 |

音效的清单见 `docs/json-schemas.md` 第 5 节，由 `tools/synth_sfx.py` 合成到 `sfx/`。
