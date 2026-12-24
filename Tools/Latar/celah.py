"""Lelehan lilin di bibir celah Melt: tanda bahwa lilin pernah lewat di sini. Titik gantungnya di atas.

python3 celah.py Assets/World
"""
import sys
from pathlib import Path

import numpy as np

from kuas import write_png

COLORS = [(38, 45, 56), (74, 86, 102), (112, 126, 143)]  # gelap, tengah, terang
LENGTHS = [5, 9, 15, 11, 6, 4, 8, 19, 13, 7, 5, 10, 16, 9, 4]

px = np.zeros((22, 45, 4), np.uint8)
px[0:3, :] = (*COLORS[1], 255)
px[0, :] = (*COLORS[2], 255)
for i, length in enumerate(LENGTHS):
    x = i * 3
    px[2:length, x:x + 2] = (*COLORS[1], 255)
    px[2:length, x] = (*COLORS[2], 255)
    px[length:length + 2, x:x + 2] = (*COLORS[2], 255)  # tetesnya
    px[2:max(3, length - 3), x + 2] = (*COLORS[0], 255)
write_png(Path(sys.argv[1]) / "lelehan_celah.png", px)
