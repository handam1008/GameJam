import numpy as np
from geo import *

H, Z0 = 0.245, 0.885
rng = np.random.default_rng(7)

TABLE = np.array([
    [0.000, 0.275, 0.275, 0.275, 0.000],
    [0.010, 0.335, 0.250, 0.180, 0.060],
    [0.038, 0.364, 0.190, 0.050, 0.140],
    [0.090, 0.380, 0.110, -0.110, 0.232],
    [0.160, 0.392, 0.045, -0.250, 0.314],
    [0.250, 0.405, 0.000, -0.355, 0.382],
    [0.350, 0.416, -0.020, -0.425, 0.426],
    [0.450, 0.428, -0.030, -0.465, 0.450],
    [0.550, 0.440, -0.030, -0.485, 0.458],
    [0.650, 0.442, -0.030, -0.485, 0.452],
    [0.750, 0.420, -0.030, -0.462, 0.425],
    [0.850, 0.358, -0.030, -0.402, 0.365],
    [0.930, 0.258, -0.030, -0.302, 0.265],
    [0.980, 0.138, -0.030, -0.180, 0.145],
    [1.000, -0.030, -0.030, -0.030, 0.000]])
_k = np.r_[0, np.cumsum(np.linalg.norm(np.diff(TABLE[:, [0, 1, 4]], axis=0), axis=1))]
_t = np.linspace(0, _k[-1], 600)
DENSE = np.stack([pchip(_k, TABLE[:, i], _t) for i in range(5)], -1)


def features(x, z):
    ax = np.abs(x)
    g = lambda cx, cz, sx, sz: np.exp(-((ax - cx) / sx) ** 2 - ((z - cz) / sz) ** 2)
    nose = 0.034 * np.exp(-(x / 0.030) ** 2 - ((z - 0.232) / np.where(z > 0.232, 0.055, 0.024)) ** 2)
    return (nose - 0.022 * g(0.20, 0.375, 0.105, 0.095) + 0.012 * g(0.21, 0.19, 0.10, 0.08)
            + 0.008 * g(0, 0.125, 0.07, 0.05) - 0.008 * g(0, 0.075, 0.05, 0.02) - 0.010 * g(0, 0.42, 0.10, 0.10))


def face_f(x, z):
    x, z = np.broadcast_arrays(np.asarray(x, float), np.asarray(z, float))
    yf, m, w = (np.interp(z, DENSE[:, 0], DENSE[:, i]) for i in (1, 2, 4))
    q = np.clip(1 - np.clip(np.abs(x) / w, 0, 1) ** 2.3, 0, 1) ** (1 / 2.3)
    return m + (yf - m) * q + features(x, z)


def world(x, f, z):
    return np.stack(np.broadcast_arrays(np.asarray(x) * H, -np.asarray(f) * H, Z0 + np.asarray(z) * H), -1)


def on_face(x, z, off=0.0):
    p = world(x, face_f(x, z), z)
    return p + face_normal(x, z) * off * H


def face_normal(x, z):
    e = 0.01
    dx = world(np.add(x, e), face_f(np.add(x, e), z), z) - world(np.subtract(x, e), face_f(np.subtract(x, e), z), z)
    dz = world(x, face_f(x, np.add(z, e)), np.add(z, e)) - world(x, face_f(x, np.subtract(z, e)), np.subtract(z, e))
    return unit(np.cross(dx, dz))


def head():
    rows, cols = 46, 64
    s = np.linspace(0, _t[-1], rows)
    s = np.r_[s[0], s[0] + 0.012, s[1:-1], s[-1] - 0.02, s[-1]]
    tab = np.stack([np.interp(s, _t, DENSE[:, i]) for i in range(5)], -1)
    a = np.arange(cols) / cols * 2 * np.pi
    a = a - 0.35 * np.sin(a)
    front = np.cos(a) > 0
    n = np.where(front, 2.3, 2.1)
    sx = np.sign(np.sin(a)) * np.abs(np.sin(a)) ** (2 / n)
    cy = np.abs(np.cos(a)) ** (2 / n)
    z, yf, m, bk, w = (tab[:, i:i + 1] for i in range(5))
    x = w * sx
    base = np.where(front, m + (yf - m) * cy, m + (bk - m) * cy)
    f = base + np.where(front, features(x, z), 0) * smooth(0, 0.3, np.cos(a))
    eye = np.abs(np.abs(x) - 0.2) / 0.085, np.abs(z - 0.372) / 0.085
    f = f - np.where(front, 0.03 * smooth(1, 0.6, np.hypot(*eye)), 0)
    rings, plain = world(x, f, z), world(x, base, z)
    v, faces, _ = loft(rings[1:-1])
    part = Part(v, faces, "face", 0.5).orient()
    part.uv = np.stack([(v[:, 0] / H + 0.6) / 1.2, ((v[:, 2] - Z0) / H + 0.1) / 1.2], -1)
    q = plain[1:-1]
    du = np.roll(q, -1, 1) - np.roll(q, 1, 1)
    dv = np.gradient(q, axis=0)
    nor = unit(np.cross(du, dv)).reshape(-1, 3)
    c = np.array([0, 0.005, Z0 + 0.5 * H])
    nor *= np.sign(np.sum(nor * (v - c), 1).mean())
    part.normals = nor
    return part.bone("Head")


ES = [0, 0.12, 0.3, 0.5, 0.7, 0.88, 1]
EX = [0.090, 0.106, 0.146, 0.196, 0.246, 0.290, 0.316]
EU = [0.366, 0.412, 0.460, 0.482, 0.480, 0.448, 0.392]
EL = [0.340, 0.302, 0.275, 0.266, 0.269, 0.294, 0.352]


def lids(s, shut=0.0):
    x, up, lo = (pchip(ES, k, s) for k in (EX, EU, EL))
    line = lo * 0.86 + up * 0.14
    return x, up + (line - up) * shut, lo + (line - lo) * shut


def eye():
    s, v = np.meshgrid(np.linspace(0, 1, 21), np.linspace(0, 1, 13), indexing="ij")

    def place(shut):
        x, up, lo = lids(s.ravel(), shut)
        z = lo + (up - lo) * v.ravel()
        return x, z, on_face(x, z, 0.007 - 0.004 * shut)
    x, z, p = place(0)
    _, faces, _ = loft(p.reshape(21, 13, 3), around=False, caps=False)
    part = Part(p, faces, "eye")
    c = p.mean(0)
    f0 = faces[len(faces) // 2]
    if np.cross(p[f0[1]] - p[f0[0]], p[f0[2]] - p[f0[1]])[1] > 0:
        part.f = [f[::-1] for f in part.f]
    part.uv = np.stack([0.75 + (x - 0.2) / 0.14 * 0.25, 0.5 + (z - 0.375) / 0.14 * 0.5], -1)
    part.keys["Blink"] = place(1)[2]
    return part.bone("Head")


def stroke(x, z, width, color, off=0.012, depth=0.005, seg=6, key=None):
    def make(px, pz):
        n = face_normal(px, pz)
        return tube(on_face(px, pz, off), np.asarray(width) * H / 2, np.minimum(np.asarray(width) / 2, depth) * H, n, seg, color, 0.5)
    part = make(x, z)
    if key is not None:
        part.keys["Blink"] = make(*key).v
    return part.bone("Head")


def eye_lines():
    s = np.linspace(0, 1, 22)
    k = np.r_[s, 1.04, 1.08]

    def upper(shut):
        x, up, _ = lids(s, shut)
        tip = np.array([[0.334, 0.386], [0.350, 0.392]]) - [0, 0.05 * shut]
        return np.r_[x, tip[:, 0]], np.r_[up + 0.004, tip[:, 1]]
    width = pchip([0, 0.15, 0.5, 0.85, 1.0, 1.08], [0.003, 0.014, 0.030, 0.035, 0.024, 0.002], k)
    out = [stroke(*upper(0), width, "lash", key=upper(1), seg=8)]
    for a, dx, dz in ((0.90, 0.040, 0.030), (0.80, 0.030, 0.040)):
        def spike(shut):
            x, up, _ = lids(np.array([a]), shut)
            t = np.linspace(0, 1, 5)
            return x + dx * t, up + 0.008 + dz * (t ** 1.4) * (1 - 1.5 * shut)
        out.append(stroke(*spike(0), np.linspace(0.018, 0.002, 5), "lash", key=spike(1)))
    t = np.linspace(0.52, 0.99, 10)
    low = lambda shut: (lids(t, shut)[0], lids(t, shut)[2] - 0.003)
    out.append(stroke(*low(0), 0.009 * np.sin(np.linspace(0.25, 2.9, 10)), "lashSoft", key=low(1)))
    t = np.linspace(0.2, 0.92, 12)
    fold = lambda shut: (lids(t, 0)[0], lids(t, 0)[1] + 0.036 - 0.03 * shut)
    out.append(stroke(*fold(0), 0.007 * np.sin(np.linspace(0.15, 3.0, 12)), "skinLine", 0.004, 0.003, key=fold(1)))
    p = curve([(0.105, 0.598), (0.175, 0.626), (0.250, 0.620), (0.318, 0.578)], 14)
    out.append(stroke(p[:, 0], p[:, 1], pchip([0, 0.3, 1], [0.012, 0.019, 0.003], np.linspace(0, 1, 14)), "brow", 0.006))
    return out


def mouth():
    s = np.linspace(-1, 1, 15)
    top = lambda s: 0.128 + 0.013 * s * s
    x = s * 0.040
    v = np.linspace(0, 1, 6)
    zz = top(s)[:, None] - v[None] * 0.034 * (1 - s[:, None] ** 2) ** 0.6
    p = on_face(np.repeat(x[:, None], 6, 1), zz, 0.005)
    _, faces, _ = loft(p, around=False, caps=False)
    fill = Part(p.reshape(-1, 3), faces, ["tongue" if i % 5 >= 3 and 4 <= i // 5 <= 9 else "mouth" for i in range(len(faces))])
    f0 = fill.f[30]
    if np.cross(fill.v[f0[1]] - fill.v[f0[0]], fill.v[f0[2]] - fill.v[f0[1]])[1] > 0:
        fill.f = [f[::-1] for f in fill.f]
    line = stroke(x * 1.06, top(s) + 0.001, 0.010 * (1 - 0.6 * np.abs(s)), "mouthLine", 0.007, 0.004)
    under = stroke(x, zz[:, -1], 0.005 * (1.1 - np.abs(s)), "mouthLine", 0.006, 0.003)
    return [fill.bone("Head"), line, under]


PROFILE = np.array([[0.000, 1.085], [0.120, 1.074], [0.240, 1.034], [0.350, 0.956], [0.440, 0.838], [0.497, 0.690], [0.524, 0.530],
                    [0.530, 0.370], [0.524, 0.210], [0.508, 0.060], [0.480, -0.070], [0.425, -0.180], [0.335, -0.255]])
_pk = np.r_[0, np.cumsum(np.linalg.norm(np.diff(PROFILE, axis=0), axis=1))]
_pt = np.linspace(0, _pk[-1], 400)
PR, PZ = pchip(_pk, PROFILE[:, 0], _pt), pchip(_pk, PROFILE[:, 1], _pt)
_pt = _pt / _pt[-1]


def at_height(z):
    return np.interp(-np.asarray(z, float), -PZ, _pt)


def hair_point(phi, t):
    phi, t = np.broadcast_arrays(np.asarray(phi, float), np.asarray(t, float))
    r, z = np.interp(t, _pt, PR), np.interp(t, _pt, PZ)
    c = np.cos(phi)
    f = r * c * np.where(c > 0, 0.94, 0.99) - 0.06 * smooth(0.65, 1.08, z) - 0.015
    return world(r * np.sin(phi), f, z)


def hair_normal(phi, t):
    e = 0.004
    t = np.clip(t, 0.02, 0.995)
    a = hair_point(np.add(phi, e * 4), t) - hair_point(np.subtract(phi, e * 4), t)
    b = hair_point(phi, t + e) - hair_point(phi, t - e)
    n = unit(np.cross(b, a))
    out = hair_point(phi, t) - np.array([0, 0.004, Z0 + 0.45 * H])
    return n * np.sign(np.sum(n * out, -1, keepdims=True))


def lock(phi, z_end, width, t0=0.04, off=0.0, thick=0.035, turn=0.0, taper=0.55, lift=None, nt=17, nu=7, root=0.8, sway=0.0):
    phi, turn, width = np.radians([phi, turn, width])
    t = np.linspace(0, 1, nt)
    end = at_height(z_end)
    T = t0 + (end - t0) * t
    q = np.clip((t - taper) / (1 - taper), 0, 1)
    w = width / 2 * (root + (1 - root) * smooth(0, 0.35, t)) * ((1 - q ** 1.7) * 0.99 + 0.01)
    th = thick * smooth(-0.15, 0.25, t) * (1 - q ** 2.2 * 0.85)
    c = phi + turn * smooth(0.1, 1, t) + sway * np.sin(t * np.pi * 2)
    o = off + (0 if lift is None else pchip(np.linspace(0, 1, len(lift)), lift, t))
    u = np.linspace(-1, 1, nu)
    P = hair_point(c[:, None] + w[:, None] * u, T[:, None])
    N = hair_normal(c[:, None] + w[:, None] * u, T[:, None])
    dome = np.sqrt(np.clip(1 - np.abs(u) ** 2.4, 0, 1))
    o = np.broadcast_to(o, (nt,))
    top = P + N * ((o[:, None] + th[:, None] * dome) * H)[..., None]
    low = P + N * ((o[:, None] - 0.35 * th[:, None] * dome) * H)[..., None]
    rings = np.concatenate([top, low[:, -2:0:-1]], 1)
    v, f, _ = loft(rings)
    part = Part(v, f, "hair").orient()
    uu = np.r_[u, u[-2:0:-1]] * 0.5 + 0.5
    part.uv = np.stack([np.tile(uu, nt) * 0.9 + 0.05, ((v[:, 2] - Z0) / H + 0.4) / 1.6], -1)
    return part.bone("Head")


def hair_shell():
    n, m = 64, 26
    phi = np.arange(n) / n * 2 * np.pi
    a = np.degrees(np.abs((phi + np.pi) % (2 * np.pi) - np.pi))
    z = 0.74 + (-0.20 - 0.74) * smooth(48, 78, a)
    s = np.linspace(0.015, 1, m)
    T = s[:, None] * at_height(z)[None]
    P, N = hair_point(phi[None], T), hair_normal(phi[None], T)
    outer, inner = P - N * 0.054 * H, P - N * 0.070 * H
    v, f, _ = loft(np.concatenate([outer, inner[::-1]], 0))
    part = Part(v, f, "hair").orient()
    part.uv = np.stack([np.full(len(v), 0.02), np.full(len(v), 0.02)], -1)
    return part.bone("Head")


def hair():
    out = [hair_shell()]
    j = lambda s: rng.uniform(-s, s)
    for i, a in enumerate(np.linspace(90, 270, 10)):
        out.append(lock(a, (-0.215, -0.185)[i % 2] + j(0.012), (27, 23)[i % 2], 0.03, (-0.006, 0.014)[i % 2], 0.055, j(5), 0.60,
                        (0, 0, 0, 0.015, 0.0), root=0.9))
    for i, a in enumerate(np.linspace(98, 262, 9)):
        out.append(lock(a, -0.248 + j(0.010), 24, 0.30, -0.035, 0.034, j(6), 0.70))
    for side in (1, -1):
        out.append(lock(side * 72, -0.205, 25, 0.04, 0.004, 0.055, side * 2, 0.58, (0, 0, 0.004, 0.012, 0.0)))
        out.append(lock(side * 55, -0.110, 16, 0.05, 0.022, 0.048, side * 5, 0.45, (0, 0, -0.005, -0.012, -0.035)))
        out.append(lock(side * 63, 0.130, 10, 0.08, 0.040, 0.034, side * 5, 0.35, (0, 0, 0, 0.0, -0.02)))
    for a in (-36, -16, 2, 20, 38):
        out.append(lock(a, 0.590, 27, 0.05, -0.014, 0.024, 0, 0.75, root=1.0))
    for side in (1, -1):
        for a, z, w, o, tip in ((88, 0.02, 9, 0.030, 0.0), (104, -0.150, 11, 0.030, 0.055), (128, 0.10, 9, 0.034, 0.0),
                                (143, -0.165, 12, 0.030, 0.060), (166, 0.00, 10, 0.034, 0.0)):
            out.append(lock(side * a, z, w, 0.05, o, 0.046, side * j(6), 0.45, (0, 0, 0, 0.0, tip), 15))
    fringe = [(-42, 0.385, 19, -8), (-25, 0.490, 20, -7), (-8, 0.450, 21, -6), (9, 0.500, 19, 4), (24, 0.455, 20, 7), (40, 0.400, 18, 9)]
    for i, (a, z, w, turn) in enumerate(fringe):
        out.append(lock(a, z, w, 0.05, 0.004 + 0.014 * (i % 2), 0.046, turn, 0.50, (0, 0.006, 0.006, -0.002, -0.03), 18, root=1.1))
    for a, z, w, turn in ((-17, 0.555, 8, -10), (16, 0.575, 8, 9), (33, 0.530, 8, 9)):
        out.append(lock(a, z, w, 0.12, 0.034, 0.028, turn, 0.4, (0, 0.004, 0.004, 0, -0.02), 14))
    p = curve([(0.0, 0.02, 1.07), (0.02, 0.06, 1.17), (0.085, 0.09, 1.225), (0.165, 0.10, 1.185), (0.185, 0.105, 1.13)], 16)
    s = np.linspace(0, 1, 16)
    ah = tube(world(p[:, 0], p[:, 1], p[:, 2]), pchip([0, 0.4, 1], [0.022, 0.030, 0.002], s) * H,
              pchip([0, 0.4, 1], [0.014, 0.014, 0.002], s) * H, (0, -1, 0.2), 8, "hair")
    ah.uv = np.stack([np.full(len(ah.v), 0.5), 0.75 - 0.35 * ah.g], -1)
    out.append(ah.bone("Head"))
    return out
