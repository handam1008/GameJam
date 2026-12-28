import math
import os

import numpy as np
from PIL import Image

OUT = os.environ.get('WAVES') or os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/RYU/Nature/Textures')
N, FRAMES, PATCH, LOOP, G = 256, 64, 32., 8., 9.81

rng = np.random.default_rng(7)
axis = np.fft.fftfreq(N, 1 / N) * 2 * math.pi / PATCH
KX, KZ = np.meshgrid(axis, axis)
K = np.hypot(KX, KZ); K[0, 0] = 1
wind, speed = np.array([.86, .51]), 5.
facing = (KX * wind[0] + KZ * wind[1]) / K
power = np.exp(-1 / (K * speed ** 2 / G) ** 2) / K ** 4 * (facing ** 2 * .8 + .2) * np.where(facing < 0, .12, 1) * np.exp(-(K * .055) ** 2)
power[0, 0] = 0
start = (rng.normal(size=(N, N)) + 1j * rng.normal(size=(N, N))) * np.sqrt(power / 2)
omega = np.maximum(1, np.round(np.sqrt(G * K) * LOOP / (2 * math.pi))) * 2 * math.pi / LOOP
mirror = np.conj(np.roll(start[::-1, ::-1], 1, (0, 1)))


def field(spectrum): return np.real(np.fft.ifft2(spectrum)) * N * N


frames = []
for f in range(FRAMES):
    turn = np.exp(1j * omega * f / FRAMES * LOOP)
    wave = start * turn + mirror * np.conj(turn)
    push = -1j * wave / K
    xx, zz, xz = field(1j * KX * push * KX), field(1j * KZ * push * KZ), field(1j * KX * push * KZ)
    frames.append((field(1j * KX * wave), field(1j * KZ * wave), xx, zz, xz))
slope = np.sqrt(np.mean([a ** 2 + b ** 2 for a, b, *_ in frames])); scale = .16 / slope
sheet = np.zeros((N * 8, N * 8, 3), np.uint8)
for f, (x, z, xx, zz, xz) in enumerate(frames):
    fold = (1 + xx * scale * 1.5) * (1 + zz * scale * 1.5) - (xz * scale * 1.5) ** 2
    tile = np.stack([x * scale + .5, z * scale + .5, (1 - fold) * .8 + .5], -1)
    r, c = divmod(f, 8)
    sheet[r * N:(r + 1) * N, c * N:(c + 1) * N] = np.clip(tile[::-1] * 255 + .5, 0, 255)
Image.fromarray(sheet).save(os.path.join(OUT, 'SeaWaves.png'))

S = 1024
Y, X = np.mgrid[0:S, 0:S].astype(np.float32) / S


def cells(count, seed):
    r = np.random.default_rng(seed); spots = r.random((count, count, 2))
    first, second = np.full((S, S), 9., np.float32), np.full((S, S), 9., np.float32)
    ix, iy = (X * count).astype(int), (Y * count).astype(int)
    for a in (-1, 0, 1):
        for b in (-1, 0, 1):
            p = spots[(iy + a) % count, (ix + b) % count]
            d = np.hypot(ix + b + p[..., 0] - X * count, iy + a + p[..., 1] - Y * count)
            second = np.where(d < first, first, np.minimum(second, d)); first = np.minimum(first, d)
    return second - first


def cloud(power, seed):
    r = np.random.default_rng(seed); f = np.fft.fftfreq(S, 1 / S); k = np.hypot(*np.meshgrid(f, f)); k[0, 0] = 1
    n = np.real(np.fft.ifft2(np.fft.fft2(r.normal(size=(S, S))) * k ** -power * (k > 2)))
    return n / n.std()


bend = cloud(2.2, 1) * 6, cloud(2.2, 2) * 6
web = sum(w * np.clip(1 - cells(c, 10 + c) / t, 0, 1) for c, w, t in ((9, .55, .34), (21, .6, .42), (47, .5, .5)))
at = ((np.arange(S)[:, None] + bend[0]).astype(int) % S, (np.arange(S)[None] + bend[1]).astype(int) % S)
foam = np.clip(web[at] * (.75 + .3 * cloud(1.5, 3)), 0, 1.4) / 1.4
Image.fromarray((np.clip(foam, 0, 1) * 255).astype(np.uint8)).save(os.path.join(OUT, 'SeaFoam.png'))
print('slope', slope, 'foam', foam.mean(), 'crest', np.percentile(sheet[..., 2], [1, 50, 95, 99, 99.9]))
