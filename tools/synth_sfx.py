"""用 numpy 合成 7 种音效，写到 sfx/，并生成 sfx/sfx.json。

用法::

    zcode-python -B -X utf8 tools/synth_sfx.py [--out sfx]

合成的都是 44.1 kHz、16 位、单声道的 wav，每种峰值 -3 dBFS（检查脚本的要求是不超过 -1 dBFS），
时长在 0.1 到 3 秒之间。随机数都定了种子，每次跑出来的字节完全一样。
跑完用 tools/check_sfx.py 自检。

7 种音效和它们订阅的事件（brief.md 第 5 节的事件名）：

    id             事件                      做法
    page_turn      PageTurnStarted           带通滤波的白噪声，60 毫秒扬起后衰减，叠一点 18 Hz 的抖动，像纸被掀起来
    button_click   ButtonClicked             1.2 kHz 掉到 0.9 kHz 的正弦，25 毫秒衰减，开头 5 毫秒一点噪声
    tty_print      TeletypeCharPrinted       低通噪声的闷响加 150 Hz 的阻尼振动，再加一下 2.4 kHz 的敲击
    wrong_answer   FeedbackShown             两声下行的方波（220 Hz 到 165 Hz）
    right_answer   OptionChosen              两声上行的正弦（660 Hz 到 990 Hz）带一点二次谐波
    card_unlock    KnowledgeCardUnlocked     四音琶音 C6 E6 G6 C7，正弦加一点高八度的闪光
    game_clear     FreeModeUnlocked          号角：G4 C5 E5 G5 上行，接一个带颤音的长和弦

right_answer 和 wrong_answer 的接法要注意：答错时 FeedbackShown 会紧跟在 OptionChosen 后面，
AudioService 收到 FeedbackShown 时把刚起头的 right_answer 停掉，答错才不会先听到一声"答对"。
"""
from __future__ import annotations

import argparse
import math
import sys
import wave
from pathlib import Path

import numpy as np

if __package__ in (None, ""):
    sys.path.insert(0, str(Path(__file__).resolve().parent))

from mk8common import ToolError, find_root, out_path, rel, write_json  # noqa: E402

SR = 44100
PEAK = 10 ** (-3.0 / 20)  # -3 dBFS

SOUNDS: list[dict] = [
    {"id": "page_turn", "event": "PageTurnStarted", "volume": 0.8,
     "description": "翻页：带通滤波的白噪声，60 毫秒扬起后衰减，叠一点 18 Hz 的抖动，像纸被掀起来。"},
    {"id": "button_click", "event": "ButtonClicked", "volume": 0.7,
     "description": "按钮点击：1.2 kHz 掉到 0.9 kHz 的正弦，25 毫秒衰减，开头 5 毫秒一点噪声。"},
    {"id": "tty_print", "event": "TeletypeCharPrinted", "volume": 0.6,
     "description": "电传逐字打印：低通噪声的闷响加 150 Hz 的阻尼振动，再加一下 2.4 kHz 的敲击。"},
    {"id": "wrong_answer", "event": "FeedbackShown", "volume": 0.7,
     "description": "答错提示：两声下行的方波，220 Hz 到 165 Hz。"},
    {"id": "right_answer", "event": "OptionChosen", "volume": 0.7,
     "description": "答对提示：两声上行的正弦，660 Hz 到 990 Hz。它订阅 OptionChosen；答错时 FeedbackShown 会紧跟着触发，"
                    "AudioService 收到 FeedbackShown 就停掉这一声。"},
    {"id": "card_unlock", "event": "KnowledgeCardUnlocked", "volume": 0.7,
     "description": "收集知识卡：四音琶音 C6 E6 G6 C7，正弦加一点高八度的闪光。"},
    {"id": "game_clear", "event": "FreeModeUnlocked", "volume": 0.9,
     "description": "通关：号角 G4 C5 E5 G5 上行，接一个带颤音的长和弦。FreeModeUnlocked 只在通关时触发一次。"},
]


# ---------- 小工具 ----------
def time(seconds: float) -> np.ndarray:
    return np.arange(int(round(seconds * SR))) / SR


def lowpass(x: np.ndarray, cutoff: float, order: int = 2) -> np.ndarray:
    """零相位低通，幅频特性照布特沃斯写。用 FFT 做，不用循环。"""
    spectrum = np.fft.rfft(x)
    freqs = np.fft.rfftfreq(len(x), 1 / SR)
    spectrum /= np.sqrt(1 + (freqs / cutoff) ** (2 * order))
    return np.fft.irfft(spectrum, n=len(x))


def highpass(x: np.ndarray, cutoff: float, order: int = 2) -> np.ndarray:
    spectrum = np.fft.rfft(x)
    freqs = np.fft.rfftfreq(len(x), 1 / SR)
    with np.errstate(divide="ignore"):
        ratio = np.where(freqs > 0, cutoff / np.maximum(freqs, 1e-9), np.inf)
    spectrum /= np.sqrt(1 + ratio ** (2 * order))
    return np.fft.irfft(spectrum, n=len(x))


def bandpass(x: np.ndarray, low: float, high: float, order: int = 2) -> np.ndarray:
    return highpass(lowpass(x, high, order), low, order)


def envelope(n: int, attack: float, decay_tau: float) -> np.ndarray:
    """起音线性上升，然后按 tau 指数衰减，最后归零。"""
    t = np.arange(n) / SR
    env = np.where(t < attack, t / max(attack, 1e-6), np.exp(-(t - attack) / decay_tau))
    return env


def adsr(n: int, attack: float, decay: float, sustain: float, release: float) -> np.ndarray:
    t = np.arange(n) / SR
    total = n / SR
    env = np.full(n, sustain, dtype=float)
    env = np.where(t < attack, t / attack, env)
    in_decay = (t >= attack) & (t < attack + decay)
    env = np.where(in_decay, 1 - (1 - sustain) * (t - attack) / decay, env)
    tail = np.clip((total - t) / release, 0, 1)
    return env * tail


def tone(freq: np.ndarray | float, n: int, harmonics: tuple[float, ...] = (1.0,)) -> np.ndarray:
    """相位连续的正弦叠加。freq 可以是随时间变化的数组。"""
    t = np.arange(n) / SR
    if np.isscalar(freq):
        phase = 2 * math.pi * float(freq) * t
    else:
        phase = 2 * math.pi * np.cumsum(freq) / SR
    out = np.zeros(n)
    for index, gain in enumerate(harmonics, start=1):
        out += gain * np.sin(index * phase)
    return out


def fade(x: np.ndarray, seconds_in: float = 0.003, seconds_out: float = 0.02) -> np.ndarray:
    n = len(x)
    a = max(1, int(seconds_in * SR))
    b = max(1, int(seconds_out * SR))
    ramp = np.ones(n)
    ramp[:a] = np.linspace(0, 1, a)
    ramp[-b:] *= np.linspace(1, 0, b)
    return x * ramp


def finalize(x: np.ndarray, peak: float = PEAK) -> np.ndarray:
    """去直流、淡入淡出、归一到指定峰值，转成 16 位整数。"""
    x = np.asarray(x, dtype=float)
    x = x - x.mean()
    top = float(np.max(np.abs(x))) or 1.0
    x = fade(x / top * peak)
    return np.round(np.clip(x, -1, 1) * 32767).astype("<i2")


# ---------- 七种音效 ----------
def page_turn() -> np.ndarray:
    rng = np.random.default_rng(8)
    t = time(0.48)
    noise = rng.standard_normal(len(t))
    paper = bandpass(noise, 700, 4200)
    flutter = 1 + 0.35 * np.sin(2 * math.pi * 17 * t + 0.4) * np.exp(-t * 3)
    first = envelope(len(t), 0.055, 0.11) * flutter
    lift = np.zeros(len(t))
    second = int(0.19 * SR)
    lift[second:] = envelope(len(t) - second, 0.03, 0.09)
    body = paper * (first + 0.55 * lift)
    settle = bandpass(rng.standard_normal(len(t)), 300, 1800) * envelope(len(t), 0.25, 0.07) * 0.6
    return body + settle


def button_click() -> np.ndarray:
    t = time(0.12)  # 检查脚本要求不少于 0.1 秒；尾巴几乎听不见
    freq = 1200 - 300 * np.clip(t / 0.05, 0, 1)
    ping = tone(freq, len(t)) * envelope(len(t), 0.002, 0.022)
    rng = np.random.default_rng(2)
    click = highpass(rng.standard_normal(len(t)), 2500) * envelope(len(t), 0.0005, 0.004) * 0.5
    return ping + click


def tty_print() -> np.ndarray:
    rng = np.random.default_rng(3)
    t = time(0.13)
    thump = lowpass(rng.standard_normal(len(t)), 1800) * envelope(len(t), 0.004, 0.045)
    rattle = tone(150 * (1 - 0.15 * np.clip(t / 0.13, 0, 1)), len(t)) * envelope(len(t), 0.002, 0.04) * 1.2
    hammer = tone(2400, len(t)) * envelope(len(t), 0.0005, 0.004) * 0.6
    return thump * 0.9 + rattle + hammer


def wrong_answer() -> np.ndarray:
    t = time(0.5)
    out = np.zeros(len(t))
    for start, freq in ((0.0, 220.0), (0.21, 165.0)):
        n = len(t) - int(start * SR)
        buzz = tone(freq, n, harmonics=(1.0, 1 / 3, 1 / 5, 1 / 7))
        buzz = lowpass(buzz, 2200)
        out[int(start * SR):] += buzz * adsr(n, 0.01, 0.05, 0.7, 0.08)
    return out


def right_answer() -> np.ndarray:
    t = time(0.36)
    out = np.zeros(len(t))
    for start, freq in ((0.0, 660.0), (0.15, 990.0)):
        n = len(t) - int(start * SR)
        chime = tone(freq, n, harmonics=(1.0, 0.3))
        out[int(start * SR):] += chime * adsr(n, 0.005, 0.06, 0.55, 0.1)
    return out


def card_unlock() -> np.ndarray:
    t = time(0.75)
    out = np.zeros(len(t))
    for index, freq in enumerate((1046.5, 1318.5, 1568.0, 2093.0)):
        start = int(index * 0.11 * SR)
        n = len(t) - start
        bell = tone(freq, n, harmonics=(1.0, 0.25)) + 0.35 * tone(freq * 2, n) * envelope(n, 0.002, 0.08)
        out[start:] += bell * envelope(n, 0.004, 0.2) * (1.0 if index < 3 else 1.3)
    return out


def game_clear() -> np.ndarray:
    horn = (1.0, 0.5, 0.33, 0.25, 0.2, 0.14)
    notes = [(0.0, 0.17, 392.0), (0.16, 0.17, 523.25), (0.32, 0.17, 659.25), (0.48, 0.4, 783.99)]
    total = 2.4
    t = time(total)
    out = np.zeros(len(t))
    for start, length, freq in notes:
        n = int(length * SR)
        begin = int(start * SR)
        out[begin:begin + n] += lowpass(tone(freq, n, horn), 3200) * adsr(n, 0.012, 0.05, 0.75, 0.08)
    chord_start = 0.95
    n = len(t) - int(chord_start * SR)
    vibrato = 1 + 0.006 * np.sin(2 * math.pi * 5.5 * np.arange(n) / SR)
    chord = np.zeros(n)
    for freq in (523.25, 659.25, 783.99, 1046.5):
        chord += tone(freq * vibrato, n, horn) / 4
    out[int(chord_start * SR):] += lowpass(chord, 3400) * adsr(n, 0.03, 0.2, 0.8, 0.5)
    return out


BUILDERS = {
    "page_turn": page_turn, "button_click": button_click, "tty_print": tty_print, "wrong_answer": wrong_answer,
    "right_answer": right_answer, "card_unlock": card_unlock, "game_clear": game_clear,
}


def write_wav(path: Path, samples: np.ndarray) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    with wave.open(str(path), "wb") as handle:
        handle.setnchannels(1)
        handle.setsampwidth(2)
        handle.setframerate(SR)
        handle.writeframes(samples.tobytes())


def synth(out_dir: Path, root: Path) -> list[dict]:
    sounds = []
    for spec in SOUNDS:
        samples = finalize(BUILDERS[spec["id"]]())
        path = out_dir / f"{spec['id']}.wav"
        write_wav(path, samples)
        try:
            relative = path.resolve().relative_to(root.resolve()).as_posix()
        except ValueError:
            relative = path.as_posix()
        sounds.append({"id": spec["id"], "file": relative, "event": spec["event"],
                       "volume": spec["volume"], "description": spec["description"]})
        print(f"{spec['id']:<13} {len(samples) / SR:5.2f} 秒  {spec['event']:<22} {relative}")
    return sounds


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="合成 7 种音效")
    parser.add_argument("--out", default="sfx", help="输出目录，默认 sfx/")
    parser.add_argument("--manifest", default=None, help="sfx.json 的路径，默认在输出目录里")
    args = parser.parse_args(argv)
    root = find_root(args.out, args.manifest)
    out_dir = out_path(args.out, root)
    manifest = out_path(args.manifest, root) if args.manifest else out_dir / "sfx.json"
    try:
        sounds = synth(out_dir, root)
        write_json(manifest, {"schemaVersion": 1, "sounds": sounds})
    except (OSError, ToolError) as exc:
        print(f"问题：合成音效失败：{exc}")
        return 1
    print(f"结论：合成 {len(sounds)} 种音效，写在 {rel(out_dir)}，清单 {rel(manifest)}")
    return 0


if __name__ == "__main__":
    sys.exit(main())
