# Scrambled Net - Unity port
# Copyright (C) 2026 Bruno Drago
#
# This program is free software; you can redistribute it and/or modify
# it under the terms of the GNU General Public License version 2
# as published by the Free Software Foundation (see LICENSE).
"""Creates the 256 x 256 images and the icon of the game in Assets/ScrambledNet/View/Art.

Usage: python make_art.py <path to chrome or another Chromium browser>
Needs Pillow and numpy.

The cables and devices are rendered from the original SVG files. The tiles and the
pulses existed only as 64 x 64 images, so they are drawn again here, in the same style.
"""
import pathlib
import subprocess
import sys
import tempfile

import numpy as np
from PIL import Image, ImageDraw, ImageFilter

SIZE = 256
COLUMNS = 5
HERE = pathlib.Path(__file__).resolve().parent
OUTPUT = HERE.parent / "Assets/ScrambledNet/View/Art"


def save(image, folder, name):
    path = OUTPUT / folder
    path.mkdir(parents=True, exist_ok=True)
    image.save(path / (name + ".png"))


def take_picture(browser, html, width, height):
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as folder:
        page = pathlib.Path(folder, "sheet.html")
        picture = pathlib.Path(folder, "sheet.png")
        page.write_text(html)
        subprocess.run([browser, "--headless=new", "--disable-gpu", "--hide-scrollbars",
                        "--force-device-scale-factor=1", "--default-background-color=00000000",
                        f"--user-data-dir={folder}/profile", f"--window-size={width},{height}",
                        f"--screenshot={picture}", page.as_uri()],
                       check=True, capture_output=True, timeout=60)
        return Image.open(picture).convert("RGBA")


def render_svgs(browser):
    files = sorted((HERE / "svg").glob("*.svg"))
    rows = -(-len(files) // COLUMNS)
    images = "".join(f'<img src="{file.as_uri()}">' for file in files)
    style = f"*{{margin:0}}body{{width:{COLUMNS * SIZE}px}}img{{width:{SIZE}px;height:{SIZE}px;float:left}}"
    sheet = take_picture(browser, f"<style>{style}</style>{images}", COLUMNS * SIZE, rows * SIZE)
    for i, file in enumerate(files):
        x, y = i % COLUMNS * SIZE, i // COLUMNS * SIZE
        folder = "Cables" if file.stem.startswith("cable") else "Devices"
        save(sheet.crop((x, y, x + SIZE, y + SIZE)), folder, file.stem)


def make_icons(browser):
    """A terminal that receives the signal. Android cuts the borders, so it asks for layers.

    The third one is a silhouette, for the phones that paint every icon with one color.
    """
    big = 1024
    paper = make_paper((214, 216, 241), 26).crop((10, 10, SIZE - 10, SIZE - 10))
    background = paper.resize((big, big), Image.LANCZOS).convert("RGBA")
    save(background.resize((432, 432), Image.LANCZOS), "Icon", "icon_background")
    for name, part, computer in (("icon", 0.86, "computer2"), ("icon_foreground", 0.6, "computer2"),
                                 ("icon_monochrome", 0.6, "computer1")):
        size = round(big * part)
        start = (big - size) // 2
        html = "<style>*{margin:0}img{position:absolute}</style>"
        for file, row in (("cable0010", 0), ("cable1010", 1), (computer, 0)):
            html += (f'<img src="{(HERE / "svg" / (file + ".svg")).as_uri()}" '
                     f'style="left:{start}px;top:{start + row * size}px;width:{size}px;height:{size}px">')
        picture = take_picture(browser, html, big, big)
        if name == "icon":
            save(Image.alpha_composite(background, picture), "Icon", name)
            continue
        if name == "icon_monochrome":
            picture = make_silhouette(picture)
        save(picture.resize((432, 432), Image.LANCZOS), "Icon", name)


def make_silhouette(picture):
    """White where the computer is light and along the cable. Its dark screen becomes a hole."""
    pixels = np.asarray(picture).astype(float)
    is_light = pixels[..., :3].max(axis=2) > 100
    rows = np.arange(len(pixels))[:, None]
    base = np.nonzero(is_light.sum(axis=1) > len(pixels) * 0.15)[0].max()
    alpha = np.where(is_light | (rows > base + 24), pixels[..., 3], 0)
    return Image.fromarray(np.dstack([np.full(pixels.shape[:2] + (3,), 255), alpha]).astype(np.uint8), "RGBA")


def smooth_noise(random, radius):
    noise = Image.fromarray(random.integers(0, 256, (SIZE, SIZE), dtype=np.uint8))
    values = np.asarray(noise.filter(ImageFilter.GaussianBlur(radius)), dtype=float)
    return (values - values.mean()) / max(values.std(), 0.01)


def add_bevel(pixels, light, dark, width=8):
    """Light on the top and left borders, shadow on the bottom and right ones."""
    y, x = np.mgrid[0:SIZE, 0:SIZE]
    near = np.minimum(x, y)
    far = np.minimum(SIZE - 1 - x, SIZE - 1 - y)
    border = np.minimum(near, far) < width
    pixels[border & (near <= far)] += light
    pixels[border & (near > far)] -= dark
    return pixels


def make_paper(color, fiber_strength):
    """Paper with light fibers. The same seed keeps the fibers when a cell is locked."""
    random = np.random.default_rng(11)
    pixels = np.ones((SIZE, SIZE, 3)) * color
    pixels += (smooth_noise(random, 1.2) * 3 + smooth_noise(random, 14) * 4)[..., None]

    fibers = Image.new("L", (SIZE * 2, SIZE * 2))
    draw = ImageDraw.Draw(fibers)
    for _ in range(26):
        point = random.uniform(0, SIZE * 2, 2)
        angle = random.uniform(0, 2 * np.pi)
        line = []
        for _ in range(40):
            line.append(tuple(point))
            angle += random.normal(0, 0.09)
            point = point + 9 * np.array([np.cos(angle), np.sin(angle)])
        draw.line(line, fill=int(random.integers(90, 230)), width=int(random.integers(2, 5)))
    fibers = fibers.filter(ImageFilter.GaussianBlur(1.2)).resize((SIZE, SIZE), Image.LANCZOS)
    pixels += np.asarray(fibers, dtype=float)[..., None] / 255 * fiber_strength
    return to_image(add_bevel(pixels, 26, 30))


def make_metal(color):
    """Brushed metal, with diagonal streaks."""
    random = np.random.default_rng(5)
    y, x = np.mgrid[0:SIZE, 0:SIZE]
    streaks = np.interp(np.arange(SIZE * 2), np.arange(0, SIZE * 2, 5),
                        random.normal(0, 1, len(range(0, SIZE * 2, 5))))
    pixels = np.ones((SIZE, SIZE, 3)) * color
    pixels += (streaks[np.clip((x + (SIZE - y) * 0.55).astype(int), 0, SIZE * 2 - 1)] * 5
               + smooth_noise(random, 26) * 7)[..., None]
    return to_image(add_bevel(pixels, 45, 50))


def to_image(pixels):
    return Image.fromarray(np.clip(pixels, 0, 255).astype(np.uint8))


def distance_to_center():
    y, x = np.mgrid[0:SIZE, 0:SIZE] - (SIZE - 1) / 2
    return np.hypot(x, y), np.arctan2(y, x)


def make_ball(center_color, edge_color, radius):
    distance, _ = distance_to_center()
    blend = np.clip(distance / radius, 0, 1)[..., None]
    color = np.array(center_color) * (1 - blend) + np.array(edge_color) * blend
    alpha = np.clip(radius - distance + 0.5, 0, 1) * 255
    return Image.fromarray(np.dstack([color, alpha]).astype(np.uint8), "RGBA")


def make_glow():
    """A burst of colored rays, for the data that arrives at a terminal."""
    random = np.random.default_rng(8)
    distance, angle = distance_to_center()
    turn = (angle / (2 * np.pi)) % 1
    knots = np.arange(97) / 96
    rays = []
    for _ in range(4):
        values = random.uniform(0, 1, 97)
        values[-1] = values[0]
        rays.append(np.interp(turn, knots, values))
    core = np.exp(-(distance / 13) ** 2)
    fade = np.clip(1 - distance / 112, 0, 1) ** 1.6
    color = np.dstack([150 + 105 * ray for ray in rays[:3]])
    color = color * (1 - core[..., None]) + 255 * core[..., None]
    alpha = np.clip(core + fade * (0.25 + 0.75 * rays[3]), 0, 1) * 255
    return Image.fromarray(np.dstack([color, alpha]).astype(np.uint8), "RGBA")


def make_frame():
    """The red frame that shows the cell chosen with the keyboard."""
    y, x = np.mgrid[0:SIZE, 0:SIZE]
    border = np.minimum(np.minimum(x, y), SIZE - 1 - np.maximum(x, y)) < 20
    alpha = np.where(border, 190, 0)
    red = np.ones((SIZE, SIZE, 3)) * (230, 30, 30)
    return Image.fromarray(np.dstack([red, alpha]).astype(np.uint8), "RGBA")


def make_shine(progress):
    """One frame of the band of light that crosses a cell from corner to corner."""
    y, x = np.mgrid[0:SIZE, 0:SIZE]
    distance = np.abs(x + y - progress * 2 * SIZE) / np.sqrt(2)
    alpha = np.clip(1 - distance / 34, 0, 1) ** 0.7 * 235
    white = np.ones((SIZE, SIZE, 3)) * 255
    return Image.fromarray(np.dstack([white, alpha]).astype(np.uint8), "RGBA")


def main():
    render_svgs(sys.argv[1])
    make_icons(sys.argv[1])
    save(make_paper((214, 216, 241), 26), "Tiles", "tile")
    save(make_paper((186, 192, 232), 34), "Tiles", "tile_locked")
    save(make_metal((158, 158, 158)), "Tiles", "tile_empty")
    save(make_frame(), "Tiles", "focus")
    save(make_ball((74, 216, 81), (74, 216, 81), 20), "Pulses", "pulse")
    save(make_ball((150, 150, 150), (56, 56, 56), 20), "Pulses", "pulse_grey")
    save(make_glow(), "Pulses", "glow")
    for i in range(8):
        save(make_shine((i + 0.5) / 8), "Shine", f"shine{i}")


if __name__ == "__main__":
    main()
