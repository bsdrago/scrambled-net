# Scrambled Net - Unity port
# Copyright (C) 2026 Bruno Drago
#
# This program is free software; you can redistribute it and/or modify
# it under the terms of the GNU General Public License version 2
# as published by the Free Software Foundation (see LICENSE).
"""Draws the images of the modern themes, the spark and the logo in Assets/ScrambledNet/View/Art.

Usage: python make_modern_art.py <path to chrome or another Chromium browser>
Needs Pillow and numpy.

The images of the board are white, one for each color, because the game paints them with
the color of the SpriteRenderer. So a new theme is only a list of colors.
"""
import math
import sys

from make_art import SIZE, save, take_picture

COLUMNS = 8
MIDDLE = SIZE // 2
LETTER_TURNS = {1: -5, 3: 4, 5: -3, 7: 5}   # Degrees of each loose letter of the logo.
SIDES = {8: (MIDDLE, 0), 4: (SIZE, MIDDLE), 2: (MIDDLE, SIZE), 1: (0, MIDDLE)}   # The bits of Direction.

# The logo has its own colors, for the dark screens of the game.
DARK = dict(tile="#212a3b", tile_edge="#2b364a", letters="#dbe4f3", net="#3ddc84", live="#3ddc84",
            frame="#e6ecf5", screen_on="#1f7bf2", rack="#3a4963", rack_line="#e6ecf5")
WHITE = dict(live="#fff", dead="#fff", halo=0.16)


def cable(t, bits, is_live):
    ends = [SIDES[bit] for bit in SIDES if bits & bit]
    if len(ends) == 1:
        path = f"M{ends[0][0]} {ends[0][1]}L128 128"
    elif len(ends) == 2 and bits not in (5, 10):
        (ax, ay), (bx, by) = ends
        near = lambda x, y: (128 + (x - 128) * 0.42, 128 + (y - 128) * 0.42)
        (cx, cy), (dx, dy) = near(ax, ay), near(bx, by)
        path = f"M{ax} {ay}L{cx} {cy}Q128 128 {dx} {dy}L{bx} {by}"
    else:
        path = "".join(f"M{x} {y}L128 128" for x, y in ends)
    color = t["live"] if is_live else t["dead"]
    art = ""
    if is_live:
        art += f'<path d="{path}" fill="none" stroke="{color}" stroke-width="58" stroke-linejoin="round" opacity="{t["halo"]}"/>'
    art += f'<path d="{path}" fill="none" stroke="{color}" stroke-width="30" stroke-linejoin="round"/>'
    if len(ends) > 2:
        art += f'<circle cx="128" cy="128" r="27" fill="{color}"/>'
    return art


def terminal(t):
    return (f'<path d="M110 180h36v24h-36z" fill="{t["frame"]}"/>'
            f'<rect x="82" y="200" width="92" height="16" rx="8" fill="{t["frame"]}"/>'
            f'<rect x="36" y="44" width="184" height="142" rx="20" fill="{t["frame"]}"/>'
            f'<rect x="50" y="58" width="156" height="114" rx="9" fill="{t["screen_on"]}"/>' + bars())


# Bars of signal: the state does not depend only on the color.
def bars():
    return "".join(rect(82 + i * 34, 140 - h, 24, h, 5) for i, h in enumerate((22, 42, 62)))


def server(t):
    art = f'<rect x="44" y="30" width="168" height="196" rx="22" fill="{t["rack_line"]}"/>'
    for i in range(3):
        y = 44 + i * 58
        art += (f'<rect x="58" y="{y}" width="140" height="52" rx="10" fill="{t["rack"]}"/>'
                f'<rect x="74" y="{y + 21}" width="62" height="10" rx="5" fill="{t["rack_line"]}" opacity=".55"/>'
                f'<circle cx="172" cy="{y + 26}" r="11" fill="{t["live"]}"/>')
    return art


# ---------------------------------------------------------------- logo
# The letters are pieces of cable, on a grid of 10 x 14.
LETTERS = {
    "S": [[(10, 0), (0, 0), (0, 7), (10, 7), (10, 14), (0, 14)]],
    "C": [[(10, 0), (0, 0), (0, 14), (10, 14)]],
    "R": [[(0, 14), (0, 0), (10, 0), (10, 7), (0, 7)], [(5, 7), (10, 14)]],
    "A": [[(0, 14), (0, 0), (10, 0), (10, 14)], [(0, 8), (10, 8)]],
    "M": [[(0, 14), (0, 0), (5, 7), (10, 0), (10, 14)]],
    "B": [[(0, 7), (0, 0), (9, 0), (9, 7), (0, 7)], [(0, 6), (0, 14), (10, 14), (10, 7), (6, 7)]],
    "L": [[(0, 0), (0, 14), (10, 14)]],
    "E": [[(10, 0), (0, 0), (0, 14), (10, 14)], [(0, 7), (8, 7)]],
    "D": [[(0, 7), (0, 0), (6, 0), (10, 4), (10, 10), (6, 14), (0, 14), (0, 6)]],
    "N": [[(0, 14), (0, 0), (10, 14), (10, 0)]],
    "T": [[(0, 0), (10, 0)], [(5, 0), (5, 14)]],
}


def rounded(points, radius):
    path = f"M{points[0][0]:.2f} {points[0][1]:.2f}"
    for a, b, c in zip(points, points[1:], points[2:]):
        def toward(p):
            length = math.dist(b, p)
            part = min(radius, length / 2) / length
            return b[0] + (p[0] - b[0]) * part, b[1] + (p[1] - b[1]) * part
        (px, py), (qx, qy) = toward(a), toward(c)
        path += f"L{px:.2f} {py:.2f}Q{b[0]:.2f} {b[1]:.2f} {qx:.2f} {qy:.2f}"
    return path + f"L{points[-1][0]:.2f} {points[-1][1]:.2f}"


def letter(name, x, y, scale, color, width):
    path = "".join(rounded(part, 0.9 if name in "NM" else 2.6) for part in LETTERS[name])
    return (f'<path transform="translate({x} {y}) scale({scale})" d="{path}" fill="none" stroke="{color}" '
            f'stroke-width="{width}" stroke-linecap="round" stroke-linejoin="round"/>')


def logo(t):
    """SCRAMBLED: loose tiles, some of them slightly turned. NET: the same cable, connected."""
    side, gap = 100, 6
    art = ""
    for i, name in enumerate("SCRAMBLED"):
        x = 20 + i * (side + gap)
        color = t["letters"]
        art += (f'<g transform="rotate({LETTER_TURNS.get(i, 0)} {x + 50} 74)"><rect x="{x}" y="24" width="{side}" height="{side}" rx="14" '
                f'fill="{t["tile"]}" stroke="{t["tile_edge"]}" stroke-width="3"/>'
                f'{letter(name, x + 28, 43, 4.4, color, 2.9)}</g>')
    base = 294
    line = (f'<path d="M190 {base}H330M414 {base}H466M536 {base}H623M623 {base}H790" fill="none" stroke="{t["net"]}" '
            'stroke-width="24" stroke-linecap="round"/>')
    art += line
    for i, name in enumerate("NET"):
        art += letter(name, (330, 466, 581)[i], base - 8.4 * 14, 8.4, t["net"], 24 / 8.4)
    art += f'<g transform="translate(112 215) scale(.62)">{server(t)}</g>'
    art += f'<g transform="translate(742 223) scale(.62)">{terminal(t)}</g>'
    art += f'<circle cx="716" cy="{base}" r="8" fill="#fff"/>'
    return art


def rect(x, y, width, height, radius=0):
    return f'<rect x="{x}" y="{y}" width="{width}" height="{height}" rx="{radius}" fill="#fff"/>'


def layers():
    items = {
        "square": rect(0, 0, 256, 256),
        "face": rect(3, 3, 250, 250, 14),
        "padlock": '<g transform="translate(219 14) scale(.8)"><path d="M7 16V11a8 8 0 0 1 16 0v5" fill="none" '
                   'stroke="#fff" stroke-width="5"/><rect y="15" width="30" height="23" rx="5" fill="#fff"/></g>',
        "terminal_frame": '<path d="M110 180h36v24h-36z" fill="#fff"/>' + rect(82, 200, 92, 16, 8) + rect(36, 44, 184, 142, 20),
        "terminal_screen": rect(50, 58, 156, 114, 9),
        "terminal_bars": bars(),
        "server_frame": rect(44, 30, 168, 196, 22),
        "server_rack": "".join(rect(58, 44 + i * 58, 140, 52, 10) for i in range(3)),
        "server_lines": "".join(rect(74, 65 + i * 58, 62, 10, 5) for i in range(3)),
        "server_led_on": '<circle cx="172" cy="70" r="11" fill="#fff"/>',
        "server_led_wait": '<circle cx="172" cy="128" r="11" fill="#fff"/><circle cx="172" cy="186" r="11" fill="#fff"/>',
        "pulse_ring": '<circle cx="128" cy="128" r="24" fill="#fff"/>',
        "glow": '<defs><radialGradient id="glow"><stop offset="0" stop-color="#fff"/><stop offset=".3" stop-color="#fff" '
                'stop-opacity=".6"/><stop offset="1" stop-color="#fff" stop-opacity="0"/></radialGradient></defs>'
                '<circle cx="128" cy="128" r="112" fill="url(#glow)"/>',
        "focus": '<rect x="9" y="9" width="238" height="238" rx="16" fill="none" stroke="#fff" stroke-width="18"/>',
        "pulse_core": '<circle cx="128" cy="128" r="18" fill="#fff"/>',
    }
    for bits in range(1, 16):
        items[f"cable{bits:04b}"] = cable(WHITE, bits, True)
        items[f"cable{bits:04b}_off"] = cable(WHITE, bits, False)
        items[f"cable{bits:04b}_thin"] = (cable(WHITE, bits, False).replace('stroke-width="30"', 'stroke-width="12"')
                                          .replace('r="27"', 'r="13"'))
    return items


def main():
    browser = sys.argv[1]
    items = layers()
    html = f"<style>*{{margin:0}}body{{width:{COLUMNS * SIZE}px}}svg{{float:left}}</style>"
    html += "".join(f'<svg width="{SIZE}" height="{SIZE}" viewBox="0 0 256 256">{item}</svg>' for item in items.values())
    sheet = take_picture(browser, html, COLUMNS * SIZE, -(-len(items) // COLUMNS) * SIZE)
    for i, name in enumerate(items):
        x, y = i % COLUMNS * SIZE, i // COLUMNS * SIZE
        save(sheet.crop((x, y, x + SIZE, y + SIZE)), "Modern", name)

    html = f'<style>*{{margin:0}}</style><svg width="1400" height="523" viewBox="0 0 990 370">{logo(DARK)}</svg>'
    picture = take_picture(browser, html, 1400, 523)
    save(picture.crop(picture.getbbox()), "Logo", "logo")


if __name__ == "__main__":
    main()
