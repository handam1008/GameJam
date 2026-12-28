import numpy as np


def pchip(xk, yk, x):
    xk, yk, x = np.asarray(xk, float), np.asarray(yk, float), np.asarray(x, float)
    h = np.diff(xk)
    d = np.diff(yk) / h
    m = np.zeros_like(yk)
    for i in range(1, len(xk) - 1):
        if d[i - 1] * d[i] > 0:
            a, b = 2 * h[i] + h[i - 1], h[i] + 2 * h[i - 1]
            m[i] = (a + b) / (a / d[i - 1] + b / d[i])
    m[0], m[-1] = d[0], d[-1]
    x = np.clip(x, xk[0], xk[-1])
    i = np.clip(np.searchsorted(xk, x, side="right") - 1, 0, len(h) - 1)
    t = (x - xk[i]) / h[i]
    return ((1 + 2 * t) * (1 - t) ** 2 * yk[i] + t * (1 - t) ** 2 * h[i] * m[i]
            + t * t * (3 - 2 * t) * yk[i + 1] + t * t * (t - 1) * h[i] * m[i + 1])


def smooth(a, b, x):
    t = np.clip((np.asarray(x, float) - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def unit(v):
    v = np.asarray(v, float)
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-12)


def curve(points, n):
    p = np.asarray(points, float)
    k = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p, axis=0), axis=1) ** 0.5)]
    e = np.vstack([2 * p[0] - p[1], p, 2 * p[-1] - p[-2]])
    m = np.gradient(p, k, axis=0) if len(p) > 2 else np.repeat((p[1:] - p[:1]) / k[-1], 2, 0)
    x = np.linspace(0, k[-1], n)
    i = np.clip(np.searchsorted(k, x, side="right") - 1, 0, len(p) - 2)
    h = (k[i + 1] - k[i])[:, None]
    t = ((x - k[i]) / h[:, 0])[:, None]
    return ((1 + 2 * t) * (1 - t) ** 2 * p[i] + t * (1 - t) ** 2 * h * m[i]
            + t * t * (3 - 2 * t) * p[i + 1] + t * t * (t - 1) * h * m[i + 1])


class Part:
    def __init__(self, verts, faces, color="skin", grad=0.5, uv=None, weights=None):
        self.v = np.asarray(verts, float)
        self.f = [tuple(int(i) for i in f) for f in faces]
        self.color = list(color) if isinstance(color, (list, tuple)) else [color] * len(self.f)
        self.g = np.broadcast_to(np.asarray(grad, float), (len(self.v),)).copy()
        self.uv = uv
        self.w = weights or {}
        self.keys = {}
        self.normals = None

    def orient(self):
        c = self.v.mean(0)
        total = 0.0
        for f in self.f:
            a = self.v[f[0]] - c
            for i in range(1, len(f) - 1):
                total += np.dot(a, np.cross(self.v[f[i]] - c, self.v[f[i + 1]] - c))
        if total < 0:
            self.f = [f[::-1] for f in self.f]
        return self

    def bone(self, fn):
        self.w = {fn: np.ones(len(self.v))} if isinstance(fn, str) else fn(self.v)
        return self

    def mirrored(self):
        v = self.v * [-1, 1, 1]
        p = Part(v, [f[::-1] for f in self.f], list(self.color), self.g.copy(), None if self.uv is None else self.uv.copy())
        p.w = {swap(k): w.copy() for k, w in self.w.items()}
        p.keys = {k: s * [-1, 1, 1] for k, s in self.keys.items()}
        return p


def swap(name):
    if name.startswith("Left"):
        return "Right" + name[4:]
    if name.startswith("Right"):
        return "Left" + name[5:]
    return name


def loft(rings, around=True, along=False, caps=True):
    rings = np.asarray(rings, float)
    m, n = rings.shape[:2]
    faces, row = [], []
    for i in range(m if along else m - 1):
        for j in range(n if around else n - 1):
            a, b = i * n + j, i * n + (j + 1) % n
            k = (i + 1) % m
            faces.append((a, b, k * n + (j + 1) % n, k * n + j))
            row.append(i)
    if caps and not along:
        faces.append(tuple(range(n))[::-1])
        row.append(0)
        faces.append(tuple((m - 1) * n + j for j in range(n)))
        row.append(m - 2)
    return rings.reshape(-1, 3), faces, row


def tube(path, ra, rb=None, up=(0, 0, 1), seg=10, color="gold", grad=None, closed=False, ripple=None):
    path = np.asarray(path, float)
    m = len(path)
    if closed:
        tan = unit(np.roll(path, -1, 0) - np.roll(path, 1, 0))
    else:
        tan = unit(np.gradient(path, axis=0))
    up = np.broadcast_to(np.asarray(up, float), (m, 3))
    side = unit(np.cross(tan, up))
    nor = np.cross(side, tan)
    ra = np.broadcast_to(np.asarray(ra, float), (m,))
    rb = ra if rb is None else np.broadcast_to(np.asarray(rb, float), (m,))
    a = np.arange(seg) / seg * 2 * np.pi
    k = np.ones((m, seg)) if ripple is None else ripple(np.linspace(0, 1, m)[:, None], a[None])
    rings = (path[:, None] + side[:, None] * (ra[:, None] * np.cos(a) * k)[..., None]
             + nor[:, None] * (rb[:, None] * np.sin(a) * k)[..., None])
    v, f, row = loft(rings, True, closed)
    g = np.repeat(np.linspace(0, 1, m) if grad is None else np.broadcast_to(grad, (m,)), seg)
    c = [color[min(r, len(color) - 1)] for r in row] if isinstance(color, list) else color
    return Part(v, f, c, g).orient()


def ellipsoid(center, axes, size, e=1.0, nu=16, nv=10, color="gold", grad=None):
    th = np.arange(nu) / nu * 2 * np.pi
    ph = np.linspace(-np.pi / 2, np.pi / 2, nv + 1)
    ph[0] += 0.02
    ph[-1] -= 0.02
    p = lambda x: np.sign(x) * np.abs(x) ** e
    c, s = np.meshgrid(ph, th, indexing="ij")
    q = np.stack([p(np.cos(c)) * p(np.cos(s)) * size[0], p(np.cos(c)) * p(np.sin(s)) * size[1], p(np.sin(c)) * size[2]], -1)
    v, f, _ = loft(q @ np.asarray(axes, float) + np.asarray(center, float))
    g = np.repeat(np.linspace(0, 1, nv + 1), nu) if grad is None else grad
    return Part(v, f, color, g).orient()


def surface_nets(fn, lo, hi, h):
    lo, hi = np.asarray(lo, float), np.asarray(hi, float)
    n = np.ceil((hi - lo) / h).astype(int) + 1
    ax = [lo[i] + np.arange(n[i]) * h for i in range(3)]
    grid = np.stack(np.meshgrid(*ax, indexing="ij"), -1)
    val = fn(grid.reshape(-1, 3)).reshape(n)
    ins = val < 0
    cells = tuple(n - 1)
    acc, cnt = np.zeros(cells + (3,)), np.zeros(cells)
    corner = [(i, j, k) for i in (0, 1) for j in (0, 1) for k in (0, 1)]
    cut = lambda c: tuple(slice(c[a], n[a] - 1 + c[a]) for a in range(3))
    for a in corner:
        for d in range(3):
            if a[d]:
                continue
            b = tuple(a[i] + (i == d) for i in range(3))
            va, vb = val[cut(a)], val[cut(b)]
            hit = ins[cut(a)] != ins[cut(b)]
            t = np.where(hit, va / np.where(hit, va - vb, 1), 0)
            p = grid[cut(a)].copy()
            p[..., d] += t * h
            acc += p * hit[..., None]
            cnt += hit
    live = cnt > 0
    idx = -np.ones(cells, int)
    idx[live] = np.arange(live.sum())
    v = acc[live] / cnt[live][:, None]
    faces = []
    for d in range(3):
        e, g = (d + 1) % 3, (d + 2) % 3
        s0 = [slice(None)] * 3
        s1 = [slice(None)] * 3
        s0[d], s1[d] = slice(0, -1), slice(1, None)
        diff = np.argwhere(ins[tuple(s0)] != ins[tuple(s1)])
        for c in diff:
            if min(c[e], c[g]) < 1 or c[e] >= n[e] - 1 or c[g] >= n[g] - 1:
                continue
            q = []
            for de, dg in ((-1, -1), (0, -1), (0, 0), (-1, 0)):
                o = c.copy()
                o[e] += de
                o[g] += dg
                q.append(idx[tuple(o)])
            faces.append(tuple(q) if ins[tuple(c)] else tuple(q[::-1]))
    eps = h * 0.1
    for _ in range(3):
        d0 = fn(v)
        grad = np.stack([fn(v + eps * np.eye(3)[i]) - fn(v - eps * np.eye(3)[i]) for i in range(3)], -1)
        v = v - unit(grad) * np.clip(d0, -h / 3, h / 3)[:, None]
    return v, faces


def smin(a, b, k):
    h = np.clip(0.5 + 0.5 * (b - a) / k, 0, 1)
    return b * (1 - h) + a * h - k * h * (1 - h)


def capsule(p, a, b, ra, rb=None):
    a, b = np.asarray(a, float), np.asarray(b, float)
    rb = ra if rb is None else rb
    ab = b - a
    t = np.clip((p - a) @ ab / (ab @ ab), 0, 1)
    return np.linalg.norm(p - a - t[:, None] * ab, axis=1) - (ra + (rb - ra) * t)


def blob(p, c, r):
    r = np.asarray(r, float)
    q = (p - np.asarray(c, float)) / r
    k = np.linalg.norm(q, axis=1)
    k2 = np.linalg.norm(q / r, axis=1)
    return k * (k - 1) / np.maximum(k2, 1e-9)
