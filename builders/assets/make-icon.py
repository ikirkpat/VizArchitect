#!/usr/bin/env python3

# ====================================
# Makes the app icons from the logo (vizarchitect-logo.png in the repo root):
# builders/assets/vizarchitect.png for Linux, builders/assets/vizarchitect.ico
# for Windows and builders/assets/vizarchitect.icns for macOS. Rerun it whenever the logo changes, then commit the new icons;
# the package builders only copy them.
#
# The logo is not square, so it is centered on a square of its own background
# color, shrunk to the icon size, and given rounded, transparent corners.
#
# Needs Pillow: sudo apt install python3-pil
#
# Example usage
#   ./builders/assets/make-icon.py
# ====================================

import sys
from pathlib import Path

try:
  from PIL import Image, ImageDraw
except ImportError:
  sys.exit("make-icon.py needs Pillow: sudo apt install python3-pil")

ASSETS_DIR = Path(__file__).resolve().parent
REPO_ROOT = ASSETS_DIR.parent.parent
LOGO_PATH = REPO_ROOT / "vizarchitect-logo.png"
ICON_PATH = ASSETS_DIR / "vizarchitect.png"
WINDOWS_ICON_PATH = ASSETS_DIR / "vizarchitect.ico"
MAC_ICON_PATH = ASSETS_DIR / "vizarchitect.icns"

ICON_SIZE = 512

# Windows picks the closest size for each place it shows the icon; 256 is the
# largest an .ico holds.
WINDOWS_ICON_SIZES = [(16, 16), (24, 24), (32, 32), (48, 48), (64, 64), (128, 128), (256, 256)]
CORNER_RADIUS = 92

# The corner mask is drawn this many times larger, then shrunk, so the curves
# come out smooth instead of jagged.
MASK_SUPERSAMPLE = 4

# A pixel near the corner that holds the logo's background color.
BACKGROUND_SAMPLE_POINT = (2, 2)


def square_on_background(logo):
  """Centers the logo on a square canvas filled with the logo's background color."""
  background = logo.getpixel(BACKGROUND_SAMPLE_POINT)
  side = max(logo.size)
  left = (side - logo.width) // 2
  top = (side - logo.height) // 2

  square = Image.new("RGBA", (side, side), background)
  square.paste(logo, (left, top), logo)
  return square


def rounded_corner_mask():
  """An ICON_SIZE mask: opaque inside a rounded square, transparent at the corners."""
  large_size = ICON_SIZE * MASK_SUPERSAMPLE
  large_radius = CORNER_RADIUS * MASK_SUPERSAMPLE
  bounds = (0, 0, large_size - 1, large_size - 1)

  mask = Image.new("L", (large_size, large_size), 0)
  ImageDraw.Draw(mask).rounded_rectangle(bounds, radius=large_radius, fill=255)
  return mask.resize((ICON_SIZE, ICON_SIZE), Image.LANCZOS)


def main():
  if not LOGO_PATH.is_file():
    sys.exit(f"Logo not found: {LOGO_PATH}")

  logo = Image.open(LOGO_PATH).convert("RGBA")
  square = square_on_background(logo)

  icon = square.resize((ICON_SIZE, ICON_SIZE), Image.LANCZOS)
  icon.putalpha(rounded_corner_mask())
  icon.save(ICON_PATH, optimize=True)
  icon.save(WINDOWS_ICON_PATH, sizes=WINDOWS_ICON_SIZES)
  icon.save(MAC_ICON_PATH)


if __name__ == "__main__":
  main()
