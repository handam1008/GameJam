import numpy as np
from geo import smooth, pchip

PALETTE = {
    "skin": ((255, 232, 218), (252, 214, 198)), "skinLine": ((226, 150, 132), (226, 150, 132)),
    "cream": ((255, 250, 238), (240, 226, 205)), "sock": ((253, 251, 247), (232, 228, 226)),
    "green": ((104, 168, 122), (62, 122, 96)), "greenDark": ((62, 118, 98), (40, 88, 80)),
    "lining": ((232, 196, 130), (214, 170, 104)), "gold": ((255, 214, 104), (222, 154, 56)),
    "coral": ((255, 142, 122), (226, 88, 88)), "coralDark": ((206, 78, 82), (190, 66, 76)),
    "brown": ((168, 108, 72), (124, 74, 52)), "brownDark": ((96, 60, 48), (74, 46, 40)),
    "leaf": ((150, 206, 104), (92, 158, 82)), "shell": ((255, 226, 178), (240, 156, 118)),
    "snail": ((255, 240, 206), (246, 214, 168)), "lash": ((74, 46, 44), (74, 46, 44)),
    "lashSoft": ((168, 108, 88), (168, 108, 88)), "brow": ((200, 140, 62), (200, 140, 62)),
    "mouth": ((186, 74, 78), (186, 74, 78)), "tongue": ((250, 146, 140), (250, 146, 140)),
    "mouthLine": ((150, 70, 66), (150, 70, 66)), "black": ((58, 42, 48), (58, 42, 48))}
NAMES = list(PALETTE)


def column(name):
    return (NAMES.index(name) + 0.5) / 32


def mix(a, b, t):
    return a + (np.asarray(b, float) - a) * t[..., None]


def atlas():
    img = np.full((256, 512, 3), 255.0)
    g = np.linspace(0, 1, 256)[:, None, None]
    for i, (top, low) in enumerate(PALETTE.values()):
        img[:, i * 16:i * 16 + 16] = np.array(low) + (np.array(top) - np.array(low)) * g
    return img


def face():
    n = 1024
    x, z = np.meshgrid((np.arange(n) + 0.5) / n * 1.2 - 0.6, (np.arange(n) + 0.5) / n * 1.2 - 0.1)
    img = np.broadcast_to(np.array(PALETTE["skin"][0], float), (n, n, 3)).copy()
    ax = np.abs(x)
    img = mix(img, (255, 150, 138), 0.62 * np.exp(-((ax - 0.245) / 0.075) ** 2 - ((z - 0.205) / 0.042) ** 2))
    for k in (-0.022, 0, 0.022):
        d = np.abs((ax - 0.245 - k) - (z - 0.208) * 0.45)
        img = mix(img, (240, 118, 112), 0.55 * smooth(0.0045, 0.002, d) * smooth(0.017, 0.012, np.abs(z - 0.208)))
    img = mix(img, (246, 160, 140), 0.45 * np.exp(-(x / 0.02) ** 2 - ((z - 0.208) / 0.012) ** 2))
    img = mix(img, (248, 196, 176), 0.55 * smooth(0.02, -0.06, z))
    img = mix(img, (246, 190, 168), 0.45 * smooth(0.50, 0.66, z))
    return img


def eyes():
    n = 512
    out = []
    for side in (-1, 1):
        u, v = np.meshgrid((np.arange(n) + 0.5) / n * 2 - 1, (np.arange(n) + 0.5) / n * 2 - 1)
        x, z = u * 0.14, v * 0.14
        img = np.broadcast_to(np.array((255, 251, 249), float), (n, n, 3)).copy()
        img = mix(img, (196, 200, 224), 0.75 * smooth(0.030, 0.095, z))
        x = x + side * 0.004
        z = z - 0.006
        r = np.hypot(x / 0.092, z / 0.114)
        a = smooth(1.015, 0.985, r)
        t = np.clip((z + 0.108) / 0.216, 0, 1)
        iris = np.stack([pchip([0, 0.25, 0.55, 0.8, 1], c, t) for c in
                         ((176, 92, 38, 20, 14), (248, 212, 150, 82, 56), (206, 186, 152, 104, 82))], -1)
        ang = np.arctan2(z / 0.108, x / 0.084)
        rays = 0.5 + 0.5 * np.cos(ang * 26 + 3 * np.sin(ang * 5))
        iris = mix(iris, (214, 255, 226), 0.20 * rays * smooth(0.45, 0.8, r) * smooth(0.55, 0.2, t))
        iris = mix(iris, (12, 48, 66), smooth(0.86, 0.97, r) * 0.85)
        glow = np.hypot(x / 0.055, (z + 0.060) / 0.030)
        iris = mix(iris, (206, 255, 214), 0.55 * smooth(1.0, 0.3, glow))
        p = np.hypot(x / 0.034, (z - 0.004) / 0.048)
        iris = mix(iris, (10, 34, 50), smooth(1.06, 0.92, p))
        img = mix(img, iris, np.ones_like(a)) * a[..., None] + img * (1 - a[..., None])
        for cx, cz, rx, rz, k in ((-0.034, 0.046, 0.025, 0.030, 1), (0.036, -0.044, 0.013, 0.015, 0.95), (0.030, 0.052, 0.008, 0.009, 0.7)):
            h = np.hypot((x - cx) / rx, (z - cz) / rz)
            img = mix(img, (255, 255, 255), k * smooth(1.05, 0.93, h))
        out.append(img)
    return np.concatenate(out, 1)


def hair():
    h, w = 1024, 512
    v, u = np.meshgrid((np.arange(h) + 0.5) / h, (np.arange(w) + 0.5) / w, indexing="ij")
    z = v * 1.6 - 0.4
    img = np.stack([pchip([-0.4, -0.2, 0.15, 0.6, 1.0, 1.2], c, z) for c in
                    ((244, 248, 255, 255, 255, 252), (166, 180, 206, 218, 212, 204), (78, 84, 98, 112, 98, 88))], -1)
    img = mix(img, (220, 144, 66), smooth(0.07, 0.04, v))
    strand = np.zeros_like(u)
    rng = np.random.default_rng(3)
    for c in (0.16, 0.31, 0.47, 0.60, 0.78, 0.88):
        k = c + 0.012 * np.sin(z * 5 + c * 20)
        strand = np.maximum(strand, smooth(0.011, 0.002, np.abs(u - k)) * smooth(0.2, 0.5, np.abs(np.sin(z * 2.2 + c * 40))))
    img = mix(img, (232, 160, 62), 0.38 * strand)
    core = np.abs(u - 0.5) * 2
    low, high = 0.800 + 0.030 * core ** 2 + 0.010 * np.abs(np.sin(u * 19)), 0.868 - 0.024 * core ** 2 - 0.012 * np.abs(np.sin(u * 23 + 1))
    ring = smooth(low - 0.005, low + 0.005, z) * smooth(high + 0.005, high - 0.005, z) * smooth(0.86, 0.80, core)
    img = mix(img, (255, 247, 200), 0.85 * ring)
    img = mix(img, (226, 146, 54), 0.60 * smooth(0.10, 0.0, np.minimum(u - 0.05, 0.95 - u)))
    return img
