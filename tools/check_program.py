"""检查 program/program.json，按 docs/json-schemas.md 第 4 节。

用法::

    zcode-python -B -X utf8 tools/check_program.py [program/program.json]

逐条打印问题，有问题退出码 1。检查的内容：
- schemaVersion 是 1；programs 是非空数组；id 不重复。
- target 的七个参数都在、类型对：端口和位是 0 到 7，空闲电平是 0 或 1，内存不超过 16 KB。
- given 的每一段有 id、title、asm（非空的字符串数组）、note。
- slots 非空；id 是 s1、s2……按顺序；每个槽位 2 到 3 个选项，恰好一个 correct: true，
  其余是 correct: false 且带 why；正确选项带 explain；选项 id 是槽位 id 加一个小写字母。
- successOutput 非空；全文件至少有一个程序的成功输出是 HELLO WORLD。

汇编能不能汇编、模拟器打不打得出来，由 core.tests 证明，这里不查。
"""
from __future__ import annotations

import argparse
import re
import sys
from pathlib import Path

if __package__ in (None, ""):
    sys.path.insert(0, str(Path(__file__).resolve().parent))

from mk8common import Report, ToolError, find_root, locate, read_json, rel  # noqa: E402

ID_RE = re.compile(r"^[a-z0-9_]+$")
TARGET_KEYS = ("cpu", "clockHz", "memoryBytes", "ttyBaud", "ttyDataPort", "ttyDataBit", "ttyIdleLevel")


def _is_int(value: object) -> bool:
    return isinstance(value, int) and not isinstance(value, bool)


def _is_number(value: object) -> bool:
    return (isinstance(value, (int, float)) and not isinstance(value, bool))


def _text(value: object) -> bool:
    return isinstance(value, str) and value.strip() != ""


def _asm(report: Report, where: str, asm: object) -> int:
    """asm 是逐行源码的非空字符串数组。返回行数。"""
    if not isinstance(asm, list) or not asm:
        report.error(f"{where} 的 asm 要是非空的字符串数组（逐行源码）")
        return 0
    blanks = [i + 1 for i, line in enumerate(asm) if not isinstance(line, str) or line.strip() == ""]
    if blanks:
        report.error(f"{where} 的 asm 里有空行或不是字符串的行：第 {blanks} 行")
    return len(asm)


def _check_target(target: object, where: str, report: Report) -> None:
    if not isinstance(target, dict):
        report.error(f"{where} 缺 target，或者 target 不是对象")
        return
    for key in TARGET_KEYS:
        if key not in target:
            report.error(f"{where} 的 target 缺 {key}")
    if not _text(target.get("cpu")):
        report.error(f"{where} 的 target.cpu 要是非空字符串，比如 \"intel8008\"")
    for key in ("clockHz", "ttyBaud"):
        value = target.get(key)
        if key in target and not (_is_number(value) and value >= 0):
            report.error(f"{where} 的 target.{key} 要是不小于 0 的数，现在是 {value!r}")
    if "ttyBaud" in target and _is_number(target.get("ttyBaud")) and target.get("ttyBaud") <= 0:
        report.error(f"{where} 的 target.ttyBaud 要大于 0（Mark-8 的电传是 110 波特）")
    memory = target.get("memoryBytes")
    if "memoryBytes" in target and not (_is_int(memory) and 1 <= memory <= 16384):
        report.error(f"{where} 的 target.memoryBytes 要是 1 到 16384 之间的整数（最多 16 KB），现在是 {memory!r}")
    for key in ("ttyDataPort", "ttyDataBit"):
        value = target.get(key)
        if key in target and not (_is_int(value) and 0 <= value <= 7):
            report.error(f"{where} 的 target.{key} 要是 0 到 7 的整数（8008 有 8 个端口、一个字节 8 位），现在是 {value!r}")
    level = target.get("ttyIdleLevel")
    if "ttyIdleLevel" in target and not (_is_int(level) and level in (0, 1)):
        report.error(f"{where} 的 target.ttyIdleLevel 只能是 0 或 1，现在是 {level!r}")


def check(path: Path) -> int:
    report = Report(rel(path))
    if not path.is_file():
        report.error(f"找不到 {path}")
        return report.finish()
    try:
        data = read_json(path, strict=True)
    except ToolError as exc:
        report.error(str(exc))
        return report.finish()
    if not isinstance(data, dict):
        report.error("顶层要是对象")
        return report.finish()
    version = data.get("schemaVersion")
    if version != 1 or isinstance(version, bool):
        report.error(f"schemaVersion 是 {version!r}，检查脚本只认识 1")
    programs = data.get("programs")
    if not isinstance(programs, list) or not programs:
        report.error("programs 要是非空数组")
        return report.finish()

    program_ids: set[str] = set()
    slot_total = 0
    hello = 0
    for position, program in enumerate(programs):
        if not isinstance(program, dict):
            report.error(f"programs 第 {position + 1} 项不是对象")
            continue
        program_id = program.get("id")
        label = f"程序 {program_id!r}" if isinstance(program_id, str) else f"programs 第 {position + 1} 项"
        if not (isinstance(program_id, str) and ID_RE.match(program_id)):
            report.error(f"{label}：id 只能由小写字母、数字、下划线组成，现在是 {program_id!r}")
        elif program_id in program_ids:
            report.error(f"{label}：id 重复")
        else:
            program_ids.add(program_id)
        if not _text(program.get("title")):
            report.error(f"{label}：缺 title")
        _check_target(program.get("target"), label, report)

        given = program.get("given")
        if not isinstance(given, list):
            report.error(f"{label} 的 given 要是数组（已经提供、不由玩家拼的部分）")
            given = []
        given_ids: set[str] = set()
        for number, part in enumerate(given):
            where = f"{label} 的 given 第 {number + 1} 段"
            if not isinstance(part, dict):
                report.error(f"{where}不是对象")
                continue
            part_id = part.get("id")
            if not (isinstance(part_id, str) and ID_RE.match(part_id)):
                report.error(f"{where}的 id 只能由小写字母、数字、下划线组成，现在是 {part_id!r}")
            elif part_id in given_ids:
                report.error(f"{where}的 id {part_id!r} 重复")
            else:
                given_ids.add(part_id)
            if not _text(part.get("title")):
                report.error(f"{where}（{part_id!r}）缺 title")
            _asm(report, f"{where}（{part_id!r}）", part.get("asm"))
            if not _text(part.get("note")):
                report.error(f"{where}（{part_id!r}）缺 note（为什么已经给好）")

        slots = program.get("slots")
        if not isinstance(slots, list) or not slots:
            report.error(f"{label} 的 slots 要是非空数组")
            slots = []
        option_ids: set[str] = set()
        for number, slot in enumerate(slots):
            where = f"{label} 的第 {number + 1} 个槽位"
            if not isinstance(slot, dict):
                report.error(f"{where}不是对象")
                continue
            slot_id = slot.get("id")
            if not (isinstance(slot_id, str) and re.match(r"^s\d+$", slot_id)):
                report.error(f"{where}的 id 要写成 s 加序号（比如 s3），现在是 {slot_id!r}")
                slot_id = None
            else:
                expected = f"s{number + 1}"
                if slot_id != expected:
                    report.error(f"{where}的 id 是 {slot_id!r}，按顺序应该是 {expected!r}")
                where = f"{label} 的槽位 {slot_id!r}"
            slot_total += 1
            if not _text(slot.get("goal")):
                report.error(f"{where}：缺 goal（这一行要做到什么）")
            if "hint" in slot and not _text(slot.get("hint")):
                report.error(f"{where}：hint 要是非空字符串，不写就别写这个键")
            options = slot.get("options")
            if not isinstance(options, list) or not options:
                report.error(f"{where}：options 要是非空数组")
                continue
            if len(options) < 2 or len(options) > 3:
                report.error(f"{where}：要有 1 个正确选项加 1 到 2 个错误选项，也就是 2 到 3 个，现在是 {len(options)} 个")
            correct = 0
            for index, option in enumerate(options):
                owhere = f"{where}的第 {index + 1} 个选项"
                if not isinstance(option, dict):
                    report.error(f"{owhere}不是对象")
                    continue
                option_id = option.get("id")
                letter = chr(ord("a") + index)
                if slot_id is not None:
                    expected_id = slot_id + letter
                    if option_id != expected_id:
                        report.error(f"{owhere}的 id 要写成 {expected_id!r}（槽位 id 加一个小写字母，按顺序），现在是 {option_id!r}")
                        owhere = f"{where}的选项 {option_id!r}"
                    else:
                        owhere = f"选项 {option_id!r}"
                if isinstance(option_id, str):
                    if option_id in option_ids:
                        report.error(f"{owhere}：id 重复")
                    option_ids.add(option_id)
                _asm(report, f"{owhere}", option.get("asm"))
                flag = option.get("correct")
                if flag is True:
                    correct += 1
                    if not _text(option.get("explain")):
                        report.error(f"{owhere}：正确选项要带 explain（选对后的说明）")
                elif flag is False:
                    if not _text(option.get("why")):
                        report.error(f"{owhere}：错误选项要带 why（为什么不对，以及电传上会看到什么）")
                else:
                    report.error(f"{owhere}：correct 只能是 true 或 false，现在是 {flag!r}")
            if correct != 1:
                report.error(f"{where}：恰好要有一个 correct: true 的选项，现在是 {correct} 个")

        output = program.get("successOutput")
        if not _text(output):
            report.error(f"{label}：缺 successOutput")
        elif output == "HELLO WORLD":
            hello += 1
        else:
            report.note(f"{label} 的 successOutput 是 {output!r}，不是 HELLO WORLD")
    if programs and hello == 0:
        report.error("没有一个程序的 successOutput 是 \"HELLO WORLD\"（大写，11 个字符，没有逗号和感叹号）")
    return report.finish(f"{len(programs)} 个程序，{slot_total} 个槽位")


def main(argv: list[str] | None = None) -> int:
    parser = argparse.ArgumentParser(description="检查 program/program.json")
    parser.add_argument("program", nargs="?", default="program/program.json", help="program.json 的路径，默认 program/program.json")
    args = parser.parse_args(argv)
    return check(locate(args.program, find_root(args.program), "program/program.json"))


if __name__ == "__main__":
    sys.exit(main())
