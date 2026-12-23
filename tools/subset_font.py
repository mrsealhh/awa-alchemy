"""Rebuilds the browser font subset from a Noto Sans SC variable font.

Usage:
    python tools/subset_font.py --source "C:\\Windows\\Fonts\\NotoSansSC-VF.ttf"
"""
from __future__ import annotations

import argparse
import os
import subprocess
import sys
import tempfile

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
EXTRA = (
    "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 "
    "!\"#$%&'()*+,-./:;<=>?@[\\]^_`{|}~·×→←↑↓「」『』（）【】《》、。，；：？！…—–✓✕▶◀●○◆◇★☆"
)


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--source", default=r"C:\Windows\Fonts\NotoSansSC-VF.ttf")
    parser.add_argument("--weight", default="500")
    args = parser.parse_args()
    if not os.path.exists(args.source):
        print(f"source font not found: {args.source}")
        return 1

    chars = set(EXTRA)
    for base in ("src/AwaAlchemy.Core", "src/AwaAlchemy"):
        for folder, _, files in os.walk(os.path.join(ROOT, base)):
            if f"{os.sep}bin" in folder or f"{os.sep}obj" in folder:
                continue
            for name in files:
                if name.endswith((".cs", ".awaui")):
                    with open(os.path.join(folder, name), encoding="utf-8") as f:
                        chars.update(f.read())
    text = "".join(sorted(chars))

    with tempfile.TemporaryDirectory() as tmp:
        chars_path = os.path.join(tmp, "chars.txt")
        with open(chars_path, "w", encoding="utf-8") as f:
            f.write(text)
        static_font = os.path.join(tmp, "NotoSansSC-Medium-static.ttf")
        subprocess.check_call([
            sys.executable, "-m", "fontTools.varLib.instancer", args.source,
            f"wght={args.weight}", "-o", static_font,
        ])
        out = os.path.join(ROOT, "src", "AwaAlchemy.Browser", "wwwroot", "fonts", "NotoSansSC-Medium.ttf")
        os.makedirs(os.path.dirname(out), exist_ok=True)
        subprocess.check_call([
            sys.executable, "-m", "fontTools.subset", static_font,
            f"--text-file={chars_path}", f"--output-file={out}", "--layout-features=*",
        ])
        print(f"wrote {out}: {os.path.getsize(out) / 1024:.1f} KB, {len(chars)} chars")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
