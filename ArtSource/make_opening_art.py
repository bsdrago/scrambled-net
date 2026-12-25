# Scrambled Net - Unity port
# Copyright (C) 2026 Bruno Drago
#
# This program is free software; you can redistribute it and/or modify
# it under the terms of the GNU General Public License version 2
# as published by the Free Software Foundation (see LICENSE).
"""Draws the letters of the opening scene in Assets/ScrambledNet/Opening/Art.

Usage: python make_opening_art.py <path to chrome or another Chromium browser>
Needs Pillow and numpy.

The XUTI name and logo belong to their owners. Do not use them in your own version of the game.

Each letter is a tile with a cable that comes in from the left and goes out to the right, so the
signal can cross the whole word. The images are white, and the scene paints them.
"""
import sys
from pathlib import Path

from make_art import SIZE, take_picture
from make_modern_art import LETTERS, rounded

FOLDER = Path(__file__).resolve().parent.parent / "Assets/ScrambledNet/Opening/Art"
TOP, BOTTOM = 52, 204     # The two heights where a cable can cross from tile to tile.

# The first line of each one is the way of the signal.
PATHS = {
    "server_end": [[(128, BOTTOM), (256, BOTTOM)]],
    "letter_x": [[(0, BOTTOM), (52, BOTTOM), (204, TOP), (256, TOP)], [(52, TOP), (204, BOTTOM)]],
    "letter_u": [[(0, TOP), (52, TOP), (52, BOTTOM), (204, BOTTOM), (204, TOP), (256, TOP)]],
    "letter_t": [[(0, TOP), (256, TOP)], [(128, TOP), (128, BOTTOM)]],
    "letter_i": [[(0, TOP), (128, TOP), (128, BOTTOM), (256, BOTTOM)],
                 [(128, TOP), (196, TOP)], [(60, BOTTOM), (128, BOTTOM)]],
    "terminal_end": [[(0, BOTTOM), (128, BOTTOM)]],
}
CAPTION = "GAME DEVELOPMENT"
CAPTION_LETTERS = {
    **LETTERS,
    "G": [[(10, 0), (0, 0), (0, 14), (10, 14), (10, 7), (6, 7)]],
    "O": [[(5, 0), (0, 0), (0, 14), (10, 14), (10, 0), (5, 0)]],
    "P": [[(0, 14), (0, 0), (10, 0), (10, 8), (0, 8)]],
    "V": [[(0, 0), (5, 14), (10, 0)]],
}
SHARP = ("letter_i",)     # Its corners are crossings, not bends.


def cable(name, is_live):
    path = "".join(rounded(points, 0.01 if name in SHARP else 40) for points in PATHS[name])
    halo = f'<path d="{path}" stroke-width="54" opacity=".16"/>' if is_live else ""
    return (f'<g fill="none" stroke="#fff" stroke-linejoin="round" stroke-linecap="round">{halo}'
            f'<path d="{path}" stroke-width="30"/></g>')


def caption():
    art = ""
    x = 2
    for name in CAPTION:
        if name != " ":
            path = "".join(rounded(part, 0.6 if name in "NMV" else 2.6) for part in CAPTION_LETTERS[name])
            art += f'<path transform="translate({x} 2)" d="{path}"/>'
        x += 17 if name != " " else 10
    return x - 5, ('<g fill="none" stroke="#fff" stroke-width="2.2" stroke-linejoin="round" '
                   f'stroke-linecap="round">{art}</g>')


def main():
    items = {name + suffix: cable(name, not suffix) for name in PATHS for suffix in ("", "_off")}
    html = f"<style>*{{margin:0}}body{{width:{len(items) * SIZE}px}}svg{{float:left}}</style>"
    html += "".join(f'<svg width="{SIZE}" height="{SIZE}" viewBox="0 0 256 256">{item}</svg>' for item in items.values())
    sheet = take_picture(sys.argv[1], html, len(items) * SIZE, SIZE)
    FOLDER.mkdir(parents=True, exist_ok=True)
    for i, name in enumerate(items):
        sheet.crop((i * SIZE, 0, (i + 1) * SIZE, SIZE)).save(FOLDER / f"{name}.png")

    width, art = caption()
    html = (f'<style>*{{margin:0}}</style><svg width="{width * 4}" height="72" '
            f'viewBox="0 0 {width} 18">{art}</svg>')
    take_picture(sys.argv[1], html, width * 4, 72).save(FOLDER / "caption.png")


if __name__ == "__main__":
    main()
