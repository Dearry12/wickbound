"""Batu di dalam tanah: tiga baris bawah lantai.png tanpa es di atasnya, supaya tanah tebal tidak bergaris.

python3 tanah.py Assets/World
"""
import struct
import sys
import zlib
from pathlib import Path

import numpy as np

from kuas import write_png

DST = Path(sys.argv[1])


def read(path):
    data, i, body = path.read_bytes(), 8, b""
    while i < len(data):
        size = struct.unpack(">I", data[i:i + 4])[0]
        kind = data[i + 4:i + 8]
        if kind == b"IHDR":
            w, h, _, color = struct.unpack(">IIBB", data[i + 8:i + 18])
        if kind == b"IDAT":
            body += data[i + 8:i + 8 + size]
        i += 12 + size
    n = {2: 3, 6: 4}[color]
    rows = np.frombuffer(zlib.decompress(body), np.uint8).reshape(h, w * n + 1)
    out = np.zeros((h, w * n), np.int32)
    for y in range(h):  # membuka saringan PNG
        f, line = rows[y, 0], rows[y, 1:].astype(np.int32)
        up = out[y - 1] if y else np.zeros(w * n, np.int32)
        for x in range(w * n):
            a = out[y, x - n] if x >= n else 0
            c = up[x - n] if x >= n else 0
            p = a + up[x] - c
            paeth = min((abs(p - a), 0, a), (abs(p - up[x]), 1, up[x]), (abs(p - c), 2, c))[2]
            out[y, x] = (line[x] + (0, a, up[x], (a + up[x]) // 2, paeth)[f]) & 255
    out = out.reshape(h, w, n).astype(np.uint8)
    return out if n == 4 else np.dstack([out, np.full((h, w), 255, np.uint8)])


rows = read(DST / "lantai.png")[40:]
write_png(DST / "tanah.png", np.concatenate([rows, np.roll(rows, 140, axis=1)]))
