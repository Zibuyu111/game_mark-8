"""打压缩包。

用法：
    zcode-python -B -X utf8 tools/make_zip.py unity     # Unity 工程（不含缓存）→ out/Mark8Comic-unity.zip
    zcode-python -B -X utf8 tools/make_zip.py build     # Windows 可执行版，带玩家说明和第三方许可证 → out/Mark8Comic-win64.zip
    zcode-python -B -X utf8 tools/make_zip.py source    # 完整工程 → out/Mark8Comic-source.zip
    zcode-python -B -X utf8 tools/make_zip.py all       # 三个都打

unity 包不含 Library、Temp、Logs、obj、Build、UserSettings、.vs 这些缓存和产物。
source 包在 unity 包之外还带剧本、画稿、工具、核外测试、文档和打包说明；
不带缓存，不带 research/ 里的参考资料原件（downloads/、work_*/，事实表和笔记照带），也不带 downloads/、unity-probe/、out/。
"""
from __future__ import annotations

import sys
import zipfile
from pathlib import Path

if __package__ in (None, ""):
    sys.path.insert(0, str(Path(__file__).resolve().parent))

from mk8common import find_root, rel  # noqa: E402

# 任何一层里叫这些名字的目录都不进包：缓存和产物
SKIP_DIRS = {"Library", "Temp", "Logs", "obj", "bin", "UserSettings", ".vs", "Build", "__pycache__", ".pytest_cache"}
# 完整工程包里整个不要的顶层目录
SKIP_TOP = {"out", ".zcode", "downloads", "unity-probe"}
SKIP_SUFFIXES = {".pdb", ".csproj", ".sln", ".user", ".pidb", ".pyc"}


def wanted(parts: tuple[str, ...], whole_project: bool) -> bool:
    if any(part in SKIP_DIRS for part in parts):
        return False
    path = "/".join(parts)
    if path.endswith(tuple(SKIP_SUFFIXES)) or Path(path).suffix in SKIP_SUFFIXES:
        return False
    if not whole_project:
        return True
    if parts[0] in SKIP_TOP:
        return False
    # research/ 里的事实表（facts*.json）和笔记（*.md）要带上；参考资料的原件（downloads/、work_*/，一百多 MB）不带
    if parts[0] == "research" and len(parts) > 1 and (parts[1] == "downloads" or parts[1].startswith("work_")):
        return False
    return True


def zip_tree(target: Path, bases: list[tuple[Path, str]], whole_project: bool) -> int:
    count = 0
    with zipfile.ZipFile(target, "w", zipfile.ZIP_DEFLATED) as zf:
        for base, arc_root in bases:
            for path in sorted(base.rglob("*")):
                if path.is_dir() or not path.is_file():
                    continue
                parts = path.relative_to(base).parts
                if not wanted(parts, whole_project):
                    continue
                zf.write(path, f"{arc_root}/{path.relative_to(base).as_posix()}")
                count += 1
    return count


def report(target: Path, count: int) -> None:
    print(f"{rel(target)}：{count} 个文件，{target.stat().st_size / 1048576:.1f} MB")


def main(argv: list[str]) -> int:
    what = argv[0] if argv else "all"
    root = find_root(Path(__file__))
    out = root / "out"
    out.mkdir(exist_ok=True)
    code = 0
    if what in ("unity", "all"):
        target = out / "Mark8Comic-unity.zip"
        report(target, zip_tree(target, [(root / "Unity", "Unity")], False))
    if what in ("build", "all"):
        build = root / "Unity" / "Build" / "Mark8Comic"
        if (build / "Mark8Comic.exe").is_file():
            target = out / "Mark8Comic-win64.zip"
            # 成品 + 玩家说明和第三方许可证（packaging/win64），解压出来都在 Mark8Comic/ 下
            report(target, zip_tree(target, [(build, "Mark8Comic"), (root / "packaging" / "win64", "Mark8Comic")], False))
        else:
            print(f"找不到 {rel(build / 'Mark8Comic.exe')}，可执行版还没打包")
            code = 1
    if what in ("source", "all"):
        target = out / "Mark8Comic-source.zip"
        report(target, zip_tree(target, [(root, "Mark8Comic-source")], True))
    return code


if __name__ == "__main__":
    raise SystemExit(main(sys.argv[1:]))
