"""Makes the small fonts of the languages that Liberation Sans cannot write.

Each one keeps only the characters that the texts of the game use, so run this again
after changing a text in one of these languages. A test tells when it was forgotten.

Usage: python ArtSource/make_fonts.py FOLDER
FOLDER holds the original fonts (SIL Open Font License), from
https://github.com/google/fonts/tree/main/ofl : JP.ttf, KR.ttf, SC.ttf, TC.ttf
and Devanagari.ttf, which are the variable versions of Noto Sans.

Needs: pip install fonttools pyyaml
"""
import pathlib
import re
import sys

import yaml
from fontTools import subset
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer

ROOT = pathlib.Path(__file__).resolve().parent.parent / "Assets" / "ScrambledNet"
TABLES = ROOT / "Localization" / "Game"
FONTS = ROOT / "View" / "UI" / "Fonts"

# Language code: original font and the name of the language, shown in the list of languages.
LANGUAGES = {
    "ja": ("JP", "日本語"),
    "ko": ("KR", "한국어"),
    "zh-Hans": ("SC", "简体中文"),
    "zh-Hant": ("TC", "繁體中文"),
    "hi": ("Devanagari", "हिन्दी"),
}


def read_strings(node):
    """Every text inside the table, whatever the format of the file."""
    if isinstance(node, dict):
        for value in node.values():
            yield from read_strings(value)
    elif isinstance(node, list):
        for value in node:
            yield from read_strings(value)
    elif isinstance(node, str):
        yield node


def read_characters(code):
    text = (TABLES / f"Game_{code}.asset").read_text(encoding="utf-8")
    text = re.sub(r"^(%.*|--- .*)$", "", text, flags=re.M)
    return {ord(c) for s in read_strings(yaml.safe_load(text)) for c in s if ord(c) > 0x17F}


def read_countries(code):
    lines = (ROOT / "View" / "Countries.txt").read_text(encoding="utf-8").split("\n")
    line = next(line for line in lines if line.startswith(code + "\t"))
    return {ord(c) for c in line if ord(c) > 0x17F}


def make_font(source, code, characters):
    font = TTFont(source)
    limits = {axis.axisTag: 100 if axis.axisTag == "wdth" else 400 for axis in font["fvar"].axes}
    font = instancer.instantiateVariableFont(font, limits)

    options = subset.Options()
    options.hinting = False
    options.notdef_outline = True
    if code == "hi":
        options.layout_features = ["*"]     # Hindi joins letters, and the rules are in the font.
        characters = characters | {0x200C, 0x200D, 0x25CC}
    else:
        options.layout_features = []
    tool = subset.Subsetter(options)
    tool.populate(unicodes=characters)
    tool.subset(font)

    path = FONTS / f"NotoSans-{code}.ttf"
    font.save(path)
    missing = characters - set(font.getBestCmap())
    print(f"{path.name}: {len(characters)} characters, {path.stat().st_size // 1024} KB, "
          f"missing: {[chr(c) for c in sorted(missing)]}")


folder = pathlib.Path(sys.argv[1])
for language, (name, title) in LANGUAGES.items():
    make_font(folder / f"{name}.ttf", language, read_characters(language) | read_countries(language) | {ord(c) for c in title})
