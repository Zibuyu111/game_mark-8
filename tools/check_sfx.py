"""检查 sfx/sfx.json 和它列的 wav。

用法::

    zcode-python -B -X utf8 tools/check_sfx.py [sfx/sfx.json]

逐条打印问题，有问题退出码 1。检查的内容：
- sfx.json：schemaVersion 是 1；7 种音效都在，id 不重复；event 是 brief 第 5 节的事件名；
  volume 在 0 到 1 之间；description 非空；file 指的文件存在。
- 每个 wav：44.1 kHz、16 位、单声道；时长 0.1 到 3 秒；不是静音（峰值高于 -40 dBFS，有效值高于 -60 dBFS）；
  峰值不超过 -1 dBFS。
"""
from __future__ import annotations

import argparse
import math
import sys
import wave
from pathlib import Path

if __package__ in (None, ""):
    sys.path.insert(0, str(Path(__file__).resolve().parent))

import numpy as np  # noqa: E402

from mk8common import Report, ToolError, find_root, locate, read_json, rel  # noqa: E402

REQUIRED = ("page_turn", "button_click", "tty_print", "wrong_answer", "right_answer", "card_unlock", "game_clear")
EVENTS = {
    "PageTurnStarted", "PageTurnEnded", "ChoicePresented", "OptionChosen", "FeedbackShown",
    "KnowledgeCardUnlocked", "ActStarted", "CodeSlotChosen", "ProgramRunStarted", "TeletypeCharPrinted",
    "ProgramRunFinished", "EndingReached", "FreeModeUnlocked", "SaveCompleted", "LoadCompleted", "ButtonClicked",
}
SAMPLE_RATE = 44100
MIN_SECONDS, MAX_SECONDS = 0.1, 3.0
PEAK_CEILING_DB = -1.0
SILENT_PEAK_DB = -40.0
SILENT_RMS_DB = -60.0


def _dbfs(value: float) -> float:
    return 20 * math.log10(value / 32768.0) if value > 0 else -math.inf


def check(manifest_path: Path) -> int:
    report = Report(rel(manifest_path))
    root = find_root(manifest_path)
    if not manifest_path.is_file():
        report.error(f"找不到 {manifest_path}")
        return report.finish()
    try:
        data = read_json(manifest_path, strict=True)
    except ToolError as exc:
        report.error(str(exc))
        return report.finish()
    if not isinstance(data, dict):
        report.error("顶层要是对象")
        return report.finish()
    version = data.get("schemaVersion")
    if version != 1 or isinstance(version, bool):
        report.error(f"schemaVersion 是 {version!r}，检查脚本只认识 1")
    sounds = data.get("sounds")
    if not isinstance(sounds, list) or not sounds:
        report.error("sounds 要是非空数组")
        return report.finish()

    seen: set[str] = set()
    by_event: dict[str, list[str]] = {}
    listed_files: set[Path] = set()
    for index, sound in enumerate(sounds):
        if not isinstance(sound, dict):
            report.error(f"sounds 第 {index + 1} 项不是对象")
            continue
        sound_id = sound.get("id")
        where = f"音效 {sound_id!r}" if isinstance(sound_id, str) else f"sounds 第 {index + 1} 项"
        if not isinstance(sound_id, str) or not sound_id or not sound_id.replace("_", "a").isalnum() or sound_id != sound_id.lower():
            report.error(f"{where}：id 只能由小写字母、数字、下划线组成")
        elif sound_id in seen:
            report.error(f"{where}：id 重复")
        else:
            seen.add(sound_id)
        event = sound.get("event")
        if event not in EVENTS:
            report.error(f"{where}：event 是 {event!r}，不是 ComicPageManager 的事件名")
        else:
            by_event.setdefault(str(event), []).append(str(sound_id))
        volume = sound.get("volume")
        if isinstance(volume, bool) or not isinstance(volume, (int, float)) or not 0 < volume <= 1:
            report.error(f"{where}：volume 要是 0 到 1 之间的数，现在是 {volume!r}")
        if not (isinstance(sound.get("description"), str) and sound["description"].strip()):
            report.error(f"{where}：缺 description（合成的思路）")
        file = sound.get("file")
        if not isinstance(file, str) or not file:
            report.error(f"{where}：缺 file")
            continue
        path = Path(file)
        if not path.is_absolute():
            path = root / path
        if not path.is_file():
            report.error(f"{where}：文件不存在：{path}")
            continue
        listed_files.add(path.resolve())
        try:
            with wave.open(str(path), "rb") as handle:
                rate, width, channels, frames = handle.getframerate(), handle.getsampwidth(), handle.getnchannels(), handle.getnframes()
                raw = handle.readframes(frames)
        except (wave.Error, OSError) as exc:
            report.error(f"{where}：{rel(path)} 读不了，不是 wav 或者坏了：{exc}")
            continue
        if rate != SAMPLE_RATE:
            report.error(f"{where}：采样率是 {rate} Hz，要 44100 Hz")
        if width != 2:
            report.error(f"{where}：位深是 {width * 8} 位，要 16 位")
        if channels != 1:
            report.error(f"{where}：{channels} 个声道，要单声道")
        seconds = frames / rate if rate else 0
        if not MIN_SECONDS <= seconds <= MAX_SECONDS:
            report.error(f"{where}：时长 {seconds:.3f} 秒，要在 {MIN_SECONDS} 到 {MAX_SECONDS} 秒之间")
        if width == 2 and raw:
            samples = np.frombuffer(raw, dtype="<i2").astype(np.int64)
            if samples.size:
                peak = int(np.max(np.abs(samples)))
                rms = float(np.sqrt(np.mean(samples.astype(float) ** 2)))
                peak_db, rms_db = _dbfs(peak), _dbfs(rms)
                if peak_db > PEAK_CEILING_DB + 1e-9:
                    report.error(f"{where}：峰值 {peak_db:.2f} dBFS，超过 {PEAK_CEILING_DB:.0f} dBFS")
                if peak_db < SILENT_PEAK_DB or rms_db < SILENT_RMS_DB:
                    report.error(f"{where}：是静音（峰值 {peak_db:.1f} dBFS，有效值 {rms_db:.1f} dBFS）")
    for sound_id in REQUIRED:
        if sound_id not in seen:
            report.error(f"缺少音效 {sound_id!r}（7 种：翻页、按钮点击、电传逐字打印、答错提示、答对提示、收集知识卡、通关）")
    for sound_id in sorted(seen - set(REQUIRED)):
        report.note(f"多出一种音效 {sound_id!r}，不在约定的 7 种里")
    for event, ids in sorted(by_event.items()):
        if len(ids) > 1:
            report.note(f"{len(ids)} 种音效都订阅 {event}：{ids}，播放时要分清")
    for stray in sorted((root / "sfx").glob("*.wav")) if (root / "sfx").is_dir() else []:
        if stray.resolve() not in listed_files:
            report.note(f"{rel(stray)} 没有登记在 sfx.json 里")
    return report.finish(f"{len(sounds)} 种音效")


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="检查音效")
    parser.add_argument("manifest", nargs="?", default="sfx/sfx.json", help="sfx.json 的路径，默认 sfx/sfx.json")
    args = parser.parse_args(argv)
    return check(locate(args.manifest, find_root(args.manifest), "sfx/sfx.json"))


if __name__ == "__main__":
    sys.exit(main())
