# Scrambled Net - Unity port
# Copyright (C) 2026 Bruno Drago
#
# This program is free software; you can redistribute it and/or modify
# it under the terms of the GNU General Public License version 2
# as published by the Free Software Foundation (see LICENSE).
"""Draws the images of the ASCII theme in Assets/ScrambledNet/View/Art/Ascii.

Usage: python make_ascii_art.py <path to chrome or another Chromium browser>
Needs Pillow and numpy.

Each cell of the board is a small screen of text with 5 x 5 characters. The characters are
drawn here, dot by dot, so no font is needed. As in the modern themes, the images are white.
"""
import sys

from make_art import SIZE, save, take_picture
from make_modern_art import SIDES, rect

COLUMNS = 8
GRID = 5                      # Characters in each line and column of a cell.
PITCH = SIZE / GRID
DOT_WIDTH, DOT_HEIGHT = 8.4, 7.2
DOTS_WIDE, DOTS_HIGH = 5, 7
STEPS = {8: (0, -1), 4: (1, 0), 2: (0, 1), 1: (-1, 0)}     # The bits of Direction.
SHINE_FRAMES = 8

GLYPHS = {
    "#": [".#.#.", ".#.#.", "#####", ".#.#.", "#####", ".#.#.", ".#.#."],
    "-": [".....", ".....", ".....", "#####", ".....", ".....", "....."],
    "=": [".....", ".....", "#####", ".....", "#####", ".....", "....."],
    "|": ["..#..", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.."],
    "+": [".....", "..#..", "..#..", "#####", "..#..", "..#..", "....."],
    "*": [".....", "#.#.#", ".###.", "#####", ".###.", "#.#.#", "....."],
    "/": ["....#", "...##", "...#.", "..#..", ".#...", "##...", "#...."],
    "@": [".###.", "#...#", "#.###", "#.#.#", "#.###", "#....", ".####"],
    "x": [".....", "#...#", ".#.#.", "..#..", ".#.#.", "#...#", "....."],
    "S": [".####", "#....", "#....", ".###.", "....#", "....#", "####."],
    "L": ["#....", "#....", "#....", "#....", "#....", "#....", "#####"],
    # The happy face of the first computers of IBM.
    "face": [".....", ".#.#.", ".#.#.", ".....", "#...#", ".###.", "....."],
}


def glyph(name, column, row):
    left = (column + 0.5) * PITCH - DOTS_WIDE * DOT_WIDTH / 2
    top = (row + 0.5) * PITCH - DOTS_HIGH * DOT_HEIGHT / 2
    path = ""
    for y, line in enumerate(GLYPHS[name]):
        for x, dot in enumerate(line):
            if dot == "#":
                path += (f"M{left + x * DOT_WIDTH:.1f} {top + y * DOT_HEIGHT:.1f}"
                         f"h{DOT_WIDTH}v{DOT_HEIGHT}h-{DOT_WIDTH}z")
    return f'<path d="{path}" fill="#fff"/>'


def text(lines, column, row):
    return "".join(glyph(name, column + x, row + y)
                   for y, line in enumerate(lines) for x, name in enumerate(line) if name != " ")


def cable(bits, is_live):
    directions = [bit for bit in SIDES if bits & bit]
    middle = {5: "-", 10: "|"}.get(bits, "+")
    art = glyph("#" if is_live else middle, 2, 2)
    for bit in directions:
        x, y = STEPS[bit]
        name = "#" if is_live else ("-" if y == 0 else "|")
        art += glyph(name, 2 + x, 2 + y) + glyph(name, 2 + 2 * x, 2 + 2 * y)
    return art


# What is behind the text of a computer, so that the cable does not cross it.
def back(lines):
    side = lines * PITCH
    return rect((SIZE - side) / 2, (SIZE - side) / 2, side, side)


def layers():
    last = GRID - 1
    border = [(x, y) for x in range(GRID) for y in range(GRID) if x in (0, last) or y in (0, last)]
    cut = 9      # The missing corners show the color of the lines: a dot between the cells.
    far = SIZE - cut
    items = {
        "tile": f'<path d="M{cut} 0H{far}V{cut}H{SIZE}V{far}H{far}V{SIZE}H{cut}V{far}H0V{cut}H{cut}z" fill="#fff"/>',
        "lock": glyph("L", last, 0),
        "focus": "".join(glyph("*", x, y) for x, y in border),
        "device_back": back(3),
        "terminal_frame": text(["+-+", "| |", "+-+"], 1, 1),
        "terminal_on": glyph("face", 2, 2),
        "terminal_off": glyph("x", 2, 2),
        "server_frame": text(["+=+", "| |", "+=+"], 1, 1),
        "server_letter": glyph("S", 2, 2),
        "data_back": back(1),
        "data": glyph("@", 2, 2),
    }
    for bits in range(1, 16):
        items[f"cable{bits:04b}"] = cable(bits, True)
        items[f"cable{bits:04b}_off"] = cable(bits, False)
    for frame in range(SHINE_FRAMES):
        items[f"shine{frame}"] = "".join(glyph("/", x, y) for x in range(GRID) for y in range(GRID)
                                         if x + y in (frame, frame + 1))
    return items


def main():
    items = layers()
    html = f"<style>*{{margin:0}}body{{width:{COLUMNS * SIZE}px}}svg{{float:left}}</style>"
    html += "".join(f'<svg width="{SIZE}" height="{SIZE}" viewBox="0 0 {SIZE} {SIZE}">{item}</svg>' for item in items.values())
    sheet = take_picture(sys.argv[1], html, COLUMNS * SIZE, -(-len(items) // COLUMNS) * SIZE)
    for i, name in enumerate(items):
        x, y = i % COLUMNS * SIZE, i // COLUMNS * SIZE
        save(sheet.crop((x, y, x + SIZE, y + SIZE)), "Ascii", name)


if __name__ == "__main__":
    main()
