import numpy as np
import head
import skeleton as sk
from geo import *

TAU = 2 * np.pi
CY = 0.008


def rows(table, z):
    t = np.asarray(table, float)[::-1]
    return pchip(t[:, 0], t[:, 1], z), pchip(t[:, 0], t[:, 2], z)


def ring(rx, ry, phi, z, cy=CY):
    return np.stack(np.broadcast_arrays(rx * np.sin(phi), cy - ry * np.cos(phi), z), -1)


def shell(table, n, m, color, ripple=0, folds=0, scallop=0, scallops=0, thick=0.0025, ease=1.6, bone="Hips"):
    phi = np.arange(n) / n * TAU
    t = np.linspace(0, 1, m)
    z0, z1 = table[0][0], table[-1][0]
    z = z0 + (z1 - z0) * t[:, None] * np.ones(n)
    rx, ry = rows(table, z)
    k = 1 + ripple * t[:, None] ** ease * np.cos(folds * phi)
    if scallops:
        z = z - scallop * t[:, None] ** 6 * np.abs(np.sin(scallops * phi / 2)) ** 0.7
    out = ring(rx * k, ry * k, phi, z)
    inn = ring(rx * k - thick, ry * k - thick, phi, z)
    v, f, r = loft(np.concatenate([out, inn[::-1]], 0), True, True)
    c = [color + "*" if i >= m else color for i in r]
    g = np.repeat(np.r_[1 - t, (1 - t[::-1]) * 0.4], n) + 0.10 * np.tile(np.cos(folds * phi), 2 * m) * np.repeat(np.r_[t, t[::-1]], n)
    part = Part(v, f, c, np.clip(g, 0, 1)).orient().bone(bone)
    part.hem = out[-1]
    return part


BODICE = [(0.842, 0.032, 0.032), (0.832, 0.056, 0.047), (0.815, 0.077, 0.056), (0.790, 0.080, 0.061), (0.750, 0.075, 0.062),
          (0.710, 0.068, 0.058), (0.665, 0.066, 0.056)]
VEST = [(0.758, 0.0785, 0.0655), (0.710, 0.0715, 0.0615), (0.672, 0.0695, 0.0595)]
SKIRT = [(0.690, 0.0700, 0.0605), (0.672, 0.0740, 0.0650), (0.640, 0.0970, 0.0880), (0.595, 0.1220, 0.1120), (0.545, 0.1400, 0.1300), (0.492, 0.1560, 0.1450)]
UNDER = [(0.600, 0.1000, 0.0900), (0.545, 0.1200, 0.1100), (0.500, 0.1360, 0.1250), (0.475, 0.1385, 0.1275), (0.448, 0.1600, 0.1480)]
CAPE = [(0.850, 0.040, 0.038), (0.842, 0.066, 0.054), (0.828, 0.107, 0.074), (0.806, 0.138, 0.090), (0.778, 0.158, 0.102), (0.748, 0.171, 0.112), (0.720, 0.182, 0.120)]


def surface(phi, z, off=0.0):
    phi, z = np.broadcast_arrays(np.asarray(phi, float), np.asarray(z, float))
    a = np.array(rows(BODICE, z))
    b = np.where(z < 0.758, np.array(rows(VEST, z)), 0)
    c = np.where(z < 0.690, np.array(rows(SKIRT, z)) * 1.03, 0)
    rx, ry = np.maximum(np.maximum(a, b), c) + off
    p = ring(rx, ry, phi, z)
    return p, unit(np.stack([np.sin(phi) / rx, -np.cos(phi) / ry, 0 * phi], -1))


def cape():
    m, n = 14, 45
    t = np.linspace(0, 1, m)
    z = 0.850 + (0.720 - 0.850) * t
    gap = np.radians(7 + 24 * smooth(0, 1, t))[:, None]
    phi = gap + (TAU - 2 * gap) * np.linspace(0, 1, n)[None]
    rx, ry = (r[:, None] for r in rows(CAPE, z))
    k = 1 + 0.028 * t[:, None] ** 1.5 * np.cos(9 * phi)
    drop = 0.014 * t[:, None] * np.cos(phi) ** 2 * (np.cos(phi) < 0) + 0.010 * t[:, None] ** 2 * np.sin(phi) ** 2
    zz = z[:, None] + drop
    out = ring(rx * k, ry * k, phi, zz)
    inn = ring(rx * k - 0.003, ry * k - 0.003, phi, zz - 0.001)
    v, f, _ = loft(np.concatenate([out, inn[:, ::-1]], 1))
    g = np.concatenate([np.repeat(1 - t[:, None], n, 1) + 0.10 * np.cos(9 * phi) * t[:, None], np.full((m, n), 0.3)], 1)
    c = ["green" if i % (2 * n) < n - 1 else "lining*" for i in range(len(f))]
    body = Part(v, f, c, np.clip(g, 0, 1).ravel()).orient().bone(sk.cape)
    edge = np.concatenate([out[::1, 0], out[-1, 1:-1], out[::-1, -1]])
    mid = edge - [0, 0, 0.0005]
    trim = tube(mid, 0.0030, 0.0030, (0, -0.3, 1), 6, "gold", 0.6).bone(sk.cape)
    row = 11
    line = tube(out[row] + unit(out[row] * [1, 1, 0]) * 0.0008, 0.0016, 0.0016, (0, 0, 1), 5, "cream", 0.7).bone(sk.cape)
    return [body, trim, line]


def collar():
    out = []
    n, m = 21, 8
    for side in (1, -1):
        a = np.linspace(0, 1, n)[:, None]
        r = np.linspace(0, 1, m)[None]
        phi = side * (np.radians(9 + 10 * r ** 2) + a * np.radians(170 - 9 - 10 * r ** 2))
        edge = 1 - 0.30 * smooth(0.12, 0.0, a) * r ** 2 - 0.15 * smooth(0.92, 1.0, a) * r ** 2
        rx, ry = 0.0325 + 0.047 * r * edge, 0.0325 + 0.031 * r * edge
        z = 0.864 - 0.0175 * (r * edge) ** 1.3 + 0.003 * np.sin(r * np.pi)
        top = ring(rx, ry, phi, z + 0.0015)
        low = ring(rx, ry, phi, z - 0.0020)
        v, f, _ = loft(np.concatenate([top, low[:, ::-1]], 1))
        c = ["cream*" if i % (2 * m) >= m else "cream" for i in range(len(f))]
        out.append(Part(v, f, c, 0.85).orient().bone("Chest"))
        rim = np.concatenate([top[0, 2:], top[1:-1, -1], top[-1, ::-1]])
        out.append(tube(rim - [0, 0, 0.001], 0.0016, None, (0, 0, 1), 5, "green", 0.4).bone("Chest"))
    return out


def bow(center, size, color, dark, tilt=0.0, nor=(0, -1, 0), tails=True, bone="Chest", tail_len=1.0):
    nor = unit(nor)
    right = unit(np.cross([0, 0, 1], -nor))
    up = np.cross(right, nor) * -1
    up = up if up[2] > 0 else -up
    M = np.stack([right, nor, up])
    out = []
    s = np.linspace(0, 1, 13)
    for side in (1, -1):
        c = np.stack([side * (0.10 + 0.98 * s), 0.10 + 0.16 * np.sin(s * np.pi), 0.10 * s + 0.16 * s ** 2], -1) * size
        hh = pchip([0, 0.25, 0.65, 0.88, 1], [0.13, 0.30, 0.52, 0.46, 0.20], s) * size
        tt = pchip([0, 0.3, 0.7, 1], [0.13, 0.22, 0.22, 0.06], s) * size
        a = np.arange(14) / 14 * TAU
        dent = 1 - 0.30 * np.exp(-((np.abs(a - np.pi / 2)) / 0.45) ** 2)[None] * smooth(0.9, 0.2, s)[:, None]
        rings = c[:, None] + np.stack([0 * a[None] * hh[:, None], np.sin(a) * tt[:, None] * dent, np.cos(a) * hh[:, None]], -1)
        v, f, r = loft(rings)
        out.append(Part(v @ M + center, f, color, np.repeat(0.25 + 0.75 * s, 14)).orient())
        if tails:
            p = curve(np.array([(0.05, 0.05, -0.05), (0.30, 0.14, -0.55), (0.42, 0.10, -1.05), (0.62, 0.12, -1.55)]) * [side, 1, tail_len], 12) * size
            out.append(tube(p @ M + center, pchip([0, 1], [0.12, 0.30], np.linspace(0, 1, 12)) * size, 0.05 * size, nor, 8, color,
                            np.linspace(0.6, 0.1, 12)))
    knot = ellipsoid(np.array([0, 0.20, 0.0]) * size @ M + center, M, np.array([0.20, 0.17, 0.22]) * size, 0.8, 12, 8, dark)
    return [p.bone(bone) for p in out + [knot]]


def spiral(center, e1, e2, n, size, color="shell", turns=2.3, wide=0.46, bone="Head", seg=10, steps=46):
    th = np.linspace(0, turns * TAU, steps)
    k = np.exp(-0.115 * th)
    tubeR = size * wide * k
    rad = size * k * 0.62
    e1, e2, n = unit(e1), unit(e2), unit(n)
    p = center + (np.cos(th) * rad)[:, None] * e1 - (np.sin(th) * rad)[:, None] * e2 + ((1 - k) * size * 0.42)[:, None] * n
    r = np.minimum(tubeR, tubeR)
    r[0] *= 0.7
    part = tube(p, r, r, n, seg, color)
    part.g = np.tile(0.05 + 0.95 * np.clip(np.sin(np.arange(seg) / seg * TAU), 0, 1), steps)
    return part.bone(bone)


def hairpin():
    phi, t = np.radians(47), head.at_height(0.73)
    c, n = head.hair_point(phi, t), head.hair_normal(phi, t)
    c, n = np.ravel(c), np.ravel(n)
    e1 = unit(np.cross([0, 0, 1], n))
    e2 = np.cross(n, e1)
    a = 0.22
    e1, e2 = e1 * np.cos(a) + e2 * np.sin(a), e2 * np.cos(a) - e1 * np.sin(a)
    at = lambda x, y, z: c + e1 * x + e2 * y + n * (z + 0.0165)
    path = curve([at(0.036, -0.016, 0.000), at(0.014, -0.017, 0.002), at(-0.014, -0.017, 0.003), at(-0.029, -0.010, 0.004), at(-0.034, 0.003, 0.004)], 20)
    s = np.linspace(0, 1, 20)
    body = tube(path, pchip([0, 0.3, 0.75, 1], [0.0012, 0.0062, 0.0068, 0.0062], s), pchip([0, 0.3, 1], [0.0012, 0.0058, 0.0060], s), n, 10, "snail", 0.35 + 0.65 * s)
    top = ellipsoid(at(-0.0345, 0.005, 0.004), np.stack([e1, n, e2]), (0.0074, 0.0068, 0.0076), 1, 12, 8, "snail", 0.95)
    out = [body, top, spiral(at(0.004, 0.003, 0.002), e1, e2, n, 0.0215)]
    for dx in (-0.0045, 0.0045):
        q = curve([at(-0.0345 + dx * 0.6, 0.010, 0.004), at(-0.0355 + dx * 1.2, 0.017, 0.005), at(-0.036 + dx * 1.8, 0.022, 0.005)], 6)
        out.append(tube(q, 0.0015, None, n, 6, "snail", 0.6))
        out.append(ellipsoid(q[-1], np.stack([e1, n, e2]), (0.0027,) * 3, 1, 8, 6, "black"))
    out.append(ellipsoid(at(-0.0385, 0.0045, 0.0100), np.stack([e1, n, e2]), (0.0014, 0.0010, 0.0017), 1, 8, 6, "black"))
    out.append(ellipsoid(at(-0.0310, 0.0045, 0.0100), np.stack([e1, n, e2]), (0.0014, 0.0010, 0.0017), 1, 8, 6, "black"))
    for side, y in ((0.55, -0.012), (-0.25, -0.020)):
        d = unit(e1 * np.cos(side) - e2 * np.sin(side) * 1.0 - e2 * 0.5)
        s = np.linspace(0, 1, 10)
        q = at(0.016, y - 0.004, -0.004) + d * (s * 0.034)[:, None] + n * (0.005 * np.sin(s * np.pi))[:, None]
        out.append(tube(q, 0.0095 * np.sin(np.pi * np.clip(s, 0.03, 0.985) ** 0.75), 0.0022 * np.sin(np.pi * np.clip(s, 0.05, 0.98)), n, 8, "leaf", 1 - 0.7 * s))
    return [p.bone("Head") for p in out]


def sleeve():
    n = 26
    s = np.linspace(0, 1, n)
    path = curve([sk.S - sk.A * 0.030, sk.S + sk.A * 0.05, sk.E, sk.W - sk.HA * 0.004], n)
    r = pchip([0, 0.12, 0.30, 0.55, 0.76, 0.90, 0.97, 1.0], [0.012, 0.0270, 0.0345, 0.0400, 0.0480, 0.0445, 0.0300, 0.0235], s)
    wave = lambda t, a: 1 + (0.055 * np.exp(-((t - 0.90) / 0.09) ** 2) + 0.03 * np.exp(-((t - 0.45) / 0.2) ** 2)) * np.cos(8 * a)
    main = tube(path, r, r * 0.96, (0, -1, 0), 32, "cream", 1 - 0.75 * s ** 2, ripple=wave).bone(sk.arm)
    c = np.linspace(-0.013, 0.006, 6)
    cuff = tube(sk.W + sk.HA * c[:, None], [0.0215, 0.0245, 0.0250, 0.0250, 0.0245, 0.0215], None, (0, -1, 0), 20, "greenDark", 0.75).bone("LeftLowerArm")
    band = tube(sk.W + sk.HA * np.array([-0.0050, -0.0045, -0.0025, -0.0020])[:, None], [0.0245, 0.0262, 0.0262, 0.0245], None, (0, -1, 0), 20, "gold", 0.7).bone("LeftLowerArm")
    f = np.linspace(0, 1, 5)
    frill = tube(sk.W + sk.HA * (0.004 + 0.012 * f)[:, None], 0.0200 + 0.0065 * f, None, (0, -1, 0), 32, "cream", 0.8 - 0.4 * f,
                 ripple=lambda t, a: 1 + 0.10 * t * np.cos(10 * a)).bone("LeftHand")
    return [main, cuff, band, frill]


def hand():
    def fn(p):
        q = p - sk.W
        q = np.stack([q @ sk.HA, q @ sk.HB, q @ sk.HC], 1)
        d = np.linalg.norm(np.maximum(np.abs(q - [0.0175, 0.0002, 0.0005]) - [0.0130, 0.0105, 0.0015], 0), axis=1) - 0.0068
        d = smin(d, capsule(q, (-0.02, 0, 0), (0.004, 0, 0), 0.0125, 0.0115), 0.008)
        d = smin(d, capsule(q, (0.010, 0.006, -0.003), (0.020, 0.013, -0.005), 0.0075, 0.0060), 0.006)
        for name, pts in sk.FINGERS.items():
            r = 0.0051 if name == "Thumb" else 0.0040 if name == "Little" else 0.0045
            f = np.minimum(capsule(q, pts[0], pts[1], r, r * 0.95), capsule(q, pts[1], pts[2], r * 0.95, r * 0.80))
            d = smin(d, f, 0.0030)
        return d
    v, f = surface_nets(fn, sk.W - [0.045, 0.045, 0.065], sk.W + [0.065, 0.045, 0.030], 0.0021)
    s = (v - sk.W) @ sk.HA
    return [Part(v, f, "skin", np.clip(0.95 - 6 * np.maximum(s - 0.035, 0), 0, 1)).orient().bone(sk.palm)]


def leg():
    z = np.r_[np.linspace(0.600, 0.262, 22), 0.2585, 0.2580, np.linspace(0.256, 0.110, 12)]
    r = pchip(-np.array([0.60, 0.54, 0.46, 0.38, 0.325, 0.285, 0.225, 0.17, 0.11]), [0.050, 0.0475, 0.0430, 0.0372, 0.0338, 0.0325, 0.0342, 0.0310, 0.0265], -z)
    y = pchip(-np.array([0.60, 0.325, 0.23, 0.11]), [0.008, 0.002, 0.009, 0.010], -z)
    x = pchip(-np.array([0.60, 0.325, 0.11]), [0.047, 0.045, 0.046], -z)
    r = r + np.where(z < 0.2583, 0.0022, 0)
    a = np.arange(24) / 24 * TAU
    rings = np.stack(np.broadcast_arrays(x[:, None] + r[:, None] * np.sin(a), y[:, None] - r[:, None] * np.cos(a), z[:, None]), -1)
    v, f, row = loft(rings)
    c = ["skin" if i < 22 else "sock" for i in row]
    g = np.repeat(np.where(z > 0.2583, smooth(0.42, 0.34, z) * 0.75 + 0.2 * smooth(0.60, 0.50, z), smooth(0.10, 0.25, z)), 24)
    out = [Part(v, f, c, g).orient().bone(sk.leg)]
    for h, w, col in ((0.2475, 0.0030, "green"), (0.2385, 0.0016, "green"), (0.2570, 0.0032, "sock")):
        i = np.argmin(np.abs(z - h))
        p = np.stack([x[i] + (r[i] + 0.0002) * np.sin(a), y[i] - (r[i] + 0.0002) * np.cos(a), 0 * a + h], -1)
        out.append(tube(p, 0.0014, w, (0, 0, 1), 6, col, 0.8, True).bone(sk.leg))
    return out


def boot():
    x0, c, s = 0.046, np.cos(0.12), np.sin(0.12)

    def local(p):
        x, y = p[:, 0] - x0, p[:, 1]
        return np.stack([x * c + y * s, y * c - x * s, p[:, 2]], 1)

    def glob(p):
        return np.stack([x0 + p[..., 0] * c - p[..., 1] * s, p[..., 1] * c + p[..., 0] * s, p[..., 2]], -1)

    def fn(p):
        q = local(p)
        d = capsule(q, (0, 0.010, 0.175), (0, 0.010, 0.050), 0.0375, 0.0330)
        d = smin(d, capsule(q, (0, 0.012, 0.030), (0, -0.040, 0.029), 0.0315, 0.0330), 0.018)
        d = smin(d, blob(q, (0, -0.058, 0.028), (0.0350, 0.0340, 0.0310)), 0.012)
        return np.maximum(np.maximum(d, 0.009 - q[:, 2]), q[:, 2] - 0.152)
    v, f = surface_nets(fn, (x0 - 0.055, -0.115, -0.004), (x0 + 0.060, 0.060, 0.166), 0.0056)
    q = local(v)
    main = Part(v, f, "brown", np.clip(q[:, 2] / 0.15, 0, 1)).orient().bone(sk.boot)
    a = np.arange(36) / 36 * TAU
    foot = np.stack([(0.0355 - 0.0025 * np.cos(a)) * np.sin(a), -0.0215 - 0.0730 * np.cos(a) * (1 + 0.0 * a)], -1)
    foot[:, 0] = np.sign(np.sin(a)) * np.abs(np.sin(a)) ** 0.72 * (0.0350 + 0.0020 * np.cos(a))
    lay = [np.c_[foot * k + [0, -0.0215 * (1 - k)], np.full(36, z)] for z, k in ((0.0, 0.95), (0.002, 0.985), (0.012, 0.985), (0.014, 0.95))]
    vs, fs, _ = loft(glob(np.array(lay)))
    sole = Part(vs, fs, "brownDark", 0.2).orient().bone(sk.boot)
    circ = lambda r, z, wob=0: glob(np.stack([r * (1 + wob * np.cos(9 * a)) * np.sin(a), 0.010 - r * (1 + wob * np.cos(9 * a)) * np.cos(a), 0 * a + z], -1))
    cuff = tube(circ(0.0385, 0.148), 0.0055, 0.0115, (0, 0, 1), 10, "cream", 0.75, True).bone("LeftLowerLeg")
    strap = tube(circ(0.0368, 0.098), 0.0022, 0.0060, (0, 0, 1), 8, "brownDark", 0.8, True).bone("LeftLowerLeg")
    d = np.array([np.sin(1.1), -np.cos(1.1), 0])
    btn = ellipsoid(glob(np.array([0, 0.010, 0.098]) + d * 0.0395), np.stack([np.cross(d, [0, 0, 1]), d, [0, 0, 1]]), (0.0062, 0.0028, 0.0062), 1, 12, 6, "gold", 0.8).bone("LeftLowerLeg")
    return [main, sole, cuff, strap, btn]


def shorts():
    def fn(p):
        q = p * [np.sign(1), 1, 1]
        q = np.stack([np.abs(p[:, 0]), p[:, 1], p[:, 2]], 1)
        d = blob(p, (0, 0.008, 0.605), (0.095, 0.080, 0.062))
        d = smin(d, capsule(q, (0.047, 0.008, 0.59), (0.050, 0.008, 0.475), 0.053, 0.057), 0.012)
        return np.maximum(d, 0.462 - p[:, 2])
    v, f = surface_nets(fn, (-0.125, -0.09, 0.45), (0.125, 0.105, 0.68), 0.0120)
    return [Part(v, f, "cream", 0.35).orient().bone(sk.skirt)]


def bag():
    phi = np.radians(82)
    p, n = surface(phi, 0.560, 0.0)
    n = unit(n * [1, 1, 0])
    side = np.cross([0, 0, 1], n)
    M = np.stack([side, n, [0, 0, 1]])
    at = lambda x, y, z: p + side * x + n * y + np.array([0, 0, z])
    w = "Hips"
    out = [ellipsoid(at(0, 0.022, -0.012), M, (0.039, 0.0185, 0.031), 0.45, 24, 12, "brown"),
           ellipsoid(at(0, 0.0235, 0.004), M, (0.0415, 0.0205, 0.0205), 0.45, 24, 10, "brownDark", 0.95),
           spiral(at(0, 0.0445, -0.0080), side, [0, 0, 1], n, 0.0135, "gold", 2.0)]
    out = [q.bone(w) for q in out]
    for a in (-1, 1):
        out.append(ellipsoid(at(a * 0.036, 0.020, 0.024), M, (0.0050, 0.0050, 0.0075), 0.7, 10, 6, "gold").bone(w))
    for k in (1, -1):
        s = np.linspace(0, 1, 26)
        ang = pchip([0, 0.4, 0.75, 1], np.radians([-36, 2, 40, 82 - 13]), s)
        z = pchip([0, 0.4, 0.75, 1], [0.806, 0.738, 0.678, 0.583], s)
        if k < 0:
            ang = np.pi - pchip([0, 0.4, 0.75, 1], np.radians([-36, 2, 44, 98 - 13]), s)
        q, nn = surface(ang, z, 0.0050 + 0.014 * smooth(0.70, 1.0, s))
        out.append(tube(q, 0.0068, 0.0018, nn, 8, "brown", 0.7).bone(sk.torso))
    return out


def motif(c, e1, e2, a):
    th = np.linspace(0, 1.9 * TAU, 34)
    r = 0.0145 * np.exp(-0.14 * th)
    dx, dz = np.r_[np.cos(th) * r, []], np.r_[np.sin(th) * r, []]
    flip = np.sign(e1 @ [np.cos(a), np.sin(a), 0])
    tail = np.linspace(1, 0, 8)[:-1]
    dx = np.r_[0.0145 - 0.034 * tail, dx]
    dz = np.r_[-0.0150 * np.sin(tail * np.pi / 2) ** 0.8, dz]
    q, n = surface(a + flip * dx / 0.135, 0.551 + dz, -0.0010)
    return tube(q, 0.0014, 0.0010, n, 5, "cream", 0.85)


def parts():
    neck = tube([(0, 0.013, 0.815), (0, 0.013, 0.845), (0, 0.011, 0.870), (0, 0.004, 0.900), (0, 0.000, 0.925)], [0.033, 0.0270, 0.0245, 0.0245, 0.028],
                None, (0, -1, 0), 24, "skin", [0.9, 0.7, 0.35, 0.1, 0.1]).bone(sk.torso)
    skirt = shell(SKIRT, 96, 16, "green", 0.045, 12, 0.012, 12, bone=sk.skirt)
    under = shell(UNDER, 100, 9, "cream", 0.032, 20, 0.007, 20, thick=0.007, bone=sk.skirt)
    trim = tube(skirt.hem, 0.0024, 0.0030, (0, 0, 1), 6, "gold", 0.6, True).bone(sk.skirt)
    phi = np.arange(96) / 96 * TAU
    t = 0.80
    z = 0.690 + (0.492 - 0.690) * t
    rx, ry = rows(SKIRT, z)
    k = 1 + 0.045 * t ** 1.6 * np.cos(12 * phi)
    line = tube(ring((rx + 0.0008) * k, (ry + 0.0008) * k, phi, z), 0.0012, 0.0022, (0, 0, 1), 5, "cream", 0.8, True).bone(sk.skirt)
    belt = tube(ring(0.0725, 0.0630, phi[::2], 0.683), 0.0028, 0.0085, (0, 0, 1), 8, "brownDark", 0.8, True).bone(sk.torso)
    out = [neck, shell(BODICE, 48, 14, "cream", bone=sk.torso), shell(VEST, 48, 8, "green", bone=sk.torso), skirt, under, trim, line, belt]
    for zb in (0.742, 0.715):
        p, n = surface(0.0, zb, 0.001)
        out.append(ellipsoid(p, np.stack([[1, 0, 0], n, [0, 0, 1]]), (0.0050, 0.0024, 0.0050), 1, 12, 6, "gold", 0.8).bone(sk.torso))
    out += cape() + collar() + shorts() + bag() + hairpin()
    neckline = np.array([0, -0.0465, 0.843])
    out += bow(neckline, 0.034, "coral", "coralDark", nor=(0, -1, 0.35))
    out.append(spiral(neckline + np.array([0, -0.0125, 0.004]), (1, 0, 0), (0, 0.33, 0.94), (0, -1, 0.35), 0.0085, "gold", 1.9, bone="Chest", steps=30))
    out += bow(np.array([0, 0.072, 0.683]), 0.042, "cream", "green", nor=(0, 1, 0.1), bone=sk.torso, tail_len=1.25)
    for i in range(6):
        a = np.radians(30 + 60 * i)
        c, n = surface(a, 0.554, -0.0012)
        e1 = np.array([np.cos(a), np.sin(a), 0]) * (1 if i % 2 else -1)
        e2 = unit(np.cross(n, [np.cos(a), np.sin(a), 0]))
        out.append(motif(c, e1, e2 * np.sign(e2[2]) + [0, 0, 0], a).bone(sk.skirt))
    side = sleeve() + hand() + leg() + boot()
    return out + side + [p.mirrored() for p in side]
