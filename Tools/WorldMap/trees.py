import math, os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter
from scipy import ndimage as nd

OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/RYU/Nature')
UP = np.array([0., 1, 0])


def unit(v): return v / (np.linalg.norm(v, axis=-1, keepdims=True) + 1e-9)


def ss(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


class Shape:
    def __init__(self):
        self.p, self.n, self.u, self.c, self.t, self.count = [], [], [], [], [[], [], []], 0

    def add(self, part, p, n, u, c, t):
        self.p.append(p); self.n.append(n); self.u.append(u); self.c.append(c)
        self.t[part].append(np.asarray(t).reshape(-1) + self.count)
        self.count += len(p)

    def tube(self, points, radii, sides, flare=0, lobes=5, shade=1.):
        points, radii = np.asarray(points, float), np.asarray(radii, float)
        along = unit(np.gradient(points, axis=0))
        side = unit(np.cross(along[0], [.3, .1, 1]))
        run = np.r_[0, np.cumsum(np.linalg.norm(np.diff(points, axis=0), axis=1))]
        a = np.linspace(0, 2 * math.pi, sides + 1)
        rows, normals, uvs = [], [], []
        for i, (q, d, r) in enumerate(zip(points, along, radii)):
            side = unit(side - d * (side @ d))
            other = np.cross(d, side)
            ring = np.cos(a)[:, None] * side + np.sin(a)[:, None] * other
            swell = 1 + flare * math.exp(-run[i] / (radii[0] * 1.7)) * (.55 + .45 * np.cos(a * lobes))
            rows.append(q + ring * (r * swell)[:, None]); normals.append(ring)
            uvs.append(np.c_[a / (2 * math.pi) * max(1, round(radii[0] * 5)), np.full(len(a), run[i] * .45)])
        w = sides + 1
        t = [[i * w + j, i * w + j + 1, (i + 1) * w + j, i * w + j + 1, (i + 1) * w + j + 1, (i + 1) * w + j] for i in range(len(points) - 1) for j in range(sides)]
        n = len(points) * w
        dark = np.repeat(ss(-.6, 1.2, run), w) * .35 + .65
        self.add(0, np.concatenate(rows), np.concatenate(normals), np.concatenate(uvs), np.c_[dark * shade, np.zeros(n), np.zeros(n)], t)

    def cards(self, part, centre, normal, face, size, shade, sway, rng, stretch=1.):
        k = len(centre)
        a = unit(np.cross(face, rng.normal(size=(k, 3))))
        b = np.cross(face, a)
        cell = rng.integers(0, 4, k)
        corner = np.array([[-1, -1], [1, -1], [1, 1], [-1, 1]], float)
        p = centre[:, None] + (a[:, None] * corner[None, :, :1] + b[:, None] * corner[None, :, 1:] * stretch) * (size[:, None, None] / 2)
        n = unit(normal[:, None] + unit(p - centre[:, None]) * .35)
        u = (np.stack([cell % 2, cell // 2], 1)[:, None] + (corner[None] + 1) / 2) / 2
        c = np.stack([shade, sway, rng.random(k)], 1)[:, None].repeat(4, 1)
        t = np.arange(k)[:, None] * 4 + np.array([0, 1, 2, 0, 2, 3])
        self.add(part, p.reshape(-1, 3), n.reshape(-1, 3), u.reshape(-1, 2), c.reshape(-1, 3), t)

    def strip(self, part, points, wide, normal, shade, cell, rand, fold=0.):
        points = np.asarray(points, float); k = len(points)
        along = unit(np.gradient(points, axis=0))
        side = unit(np.cross(along, normal)); up = np.cross(side, along)
        v = np.linspace(0, 1, k); wide = np.broadcast_to(np.asarray(wide, float), k)[:, None]
        rows = [points - side * wide / 2 - up * wide * fold, points, points + side * wide / 2 - up * wide * fold]
        p = np.stack(rows, 1).reshape(-1, 3)
        n = unit(np.stack([normal - side * fold, normal + 0 * side, normal + side * fold], 1).reshape(-1, 3))
        u = np.stack([np.stack([v, np.full(k, x)], 1) for x in (0, .5, 1)], 1).reshape(-1, 2)
        u = (u + [cell % 2, cell // 2]) / 2
        c = np.c_[np.repeat(np.broadcast_to(shade, k), 3), np.repeat(v, 3), np.full(k * 3, rand)]
        t = [[i * 3 + j, i * 3 + j + 1, i * 3 + j + 3, i * 3 + j + 1, i * 3 + j + 4, i * 3 + j + 3] for i in range(k - 1) for j in range(2)]
        self.add(part, p, n, u, c, t)

    def save(self, name):
        parts = [np.concatenate(t) for t in self.t if t]
        p, n, u, c = (np.concatenate(x) for x in (self.p, self.n, self.u, self.c))
        with open(f'{OUT}/Trees/{name}.tree', 'wb') as f:
            f.write(np.array([len(p), len(parts)] + [len(t) for t in parts], '<i4').tobytes())
            f.write(p.astype('<f4').tobytes()); f.write(unit(n).astype('<f4').tobytes()); f.write(u.astype('<f4').tobytes()); f.write(c.astype('<f4').tobytes())
            for t in parts: f.write(t.astype('<i4').tobytes())
        print(name, len(p), [len(t) // 3 for t in parts], (p.max(0) - p.min(0)).round(1))


def curve(a, b, bend, rng, n=6):
    t = np.linspace(0, 1, n)[:, None]
    off = rng.normal(size=3) * bend * np.linalg.norm(b - a)
    return a + (b - a) * t + np.sin(t * math.pi) * off * [1, .3, 1]


def crown(shape, blobs, rng, per, size, far, part=1, floor=-.45, middle=None):
    centre = np.array([b[0] for b in blobs]); r = np.array([b[1] for b in blobs])
    middle = np.average(centre, axis=0, weights=r ** 2) if middle is None else middle
    low, high = (centre[:, 1] - r).min(), (centre[:, 1] + r).max()
    reach = np.linalg.norm(centre - middle, axis=1).max() + r.mean()
    for i in range(len(blobs)):
        k = max(4, int(per * r[i] ** 2 * (.2 if far else 1)))
        d = unit(rng.normal(size=(k * 2, 3))); d = d[d[:, 1] > floor][:k]
        flat = np.array([1, .78, 1])
        c = centre[i] + d * flat * r[i] * rng.uniform(.62, 1.02, (len(d), 1))
        inside = np.ones(len(d))
        for j in range(len(blobs)):
            if j != i: inside *= 1 - .6 * ss(1.02, .45, np.linalg.norm((c - centre[j]) / flat, axis=1) / r[j])
        keep = inside > .42
        c, d, inside = c[keep], d[keep], inside[keep]
        h = (c[:, 1] - low) / (high - low)
        shade = np.clip((.5 + .5 * h) * (.45 + .55 * inside) * (.72 + .28 * ss(-.5, .6, d[:, 1])), 0, 1)
        normal = unit(d * .8 + (c - middle) / reach * .8 + UP * .25)
        face = unit(d + rng.normal(size=d.shape) * .45)
        shape.cards(part, c, normal, face, rng.uniform(.8, 1.25, len(d)) * size * (1.9 if far else 1), shade, .3 + .7 * h, rng)


def broad(name, seed, height, spread, radius, limbs, blob, per=95, size=1., lean=.05, crownat=.42, roots=0, topblobs=2):
    for far in (False, True):
        rng = np.random.default_rng(seed); s = Shape()
        fork = np.array([rng.normal() * lean * height, height * crownat, rng.normal() * lean * height])
        trunk = curve(np.array([0., -.35, 0]), fork, .05, rng, 4 if far else 9)
        s.tube(trunk, np.linspace(radius, radius * .62, len(trunk)), 5 if far else 12, flare=.55 if not roots else .9, lobes=5)
        if not far:
            for i in range(roots):
                a = i / roots * math.tau + rng.uniform(-.3, .3); out = np.array([math.cos(a), 0, math.sin(a)]); L = radius * rng.uniform(2.6, 4.2)
                pts = [out * radius * .55 + UP * radius * 1.1, out * radius * 1.2 + UP * radius * .45, out * L * .6 + UP * radius * .12, out * L - UP * radius * .35]
                s.tube(pts, np.array([.42, .36, .24, .08]) * radius, 7)
        blobs = []
        for i in range(limbs):
            a = i / limbs * math.tau + rng.uniform(-.35, .35); up = rng.uniform(.12, .95)
            out = np.array([math.cos(a), 0, math.sin(a)]) * spread * math.sqrt(1 - .55 * up ** 2) * rng.uniform(.75, 1.05)
            tip = fork + out + UP * height * (1 - crownat) * (.12 + .62 * up)
            start = trunk[-1 - (i % 2)] if not far else trunk[-1]
            limb = curve(start, tip, .09, rng, 4 if far else 7); limb[1:-1, 1] -= .05 * height * np.sin(np.linspace(0, math.pi, len(limb)))[1:-1] * .5
            s.tube(limb, np.linspace(radius * .5, radius * .09, len(limb)), 4 if far else 7, shade=.85)
            blobs.append((tip, blob * rng.uniform(.8, 1.15)))
            for side in range(2):
                q = limb[len(limb) // 2 + side] if not far else limb[2]
                tip2 = q + unit(rng.normal(size=3) * [1, .35, 1] + unit(out) * .7 + UP * .45) * blob * rng.uniform(.9, 1.4)
                if not far: s.tube(curve(q, tip2, .1, rng, 4), np.linspace(radius * .22, radius * .05, 4), 5, shade=.8)
                blobs.append((tip2, blob * rng.uniform(.55, .85)))
        for i in range(topblobs): blobs.append((fork + UP * height * (1 - crownat) * (.72 + .12 * i) + rng.normal(size=3) * [.5, .1, .5] * blob, blob * rng.uniform(.85, 1.1)))
        crown(s, blobs, rng, per, size, far)
        s.save(name + ('_Far' if far else ''))


def pine(name, seed, height, reach, radius, tiers, start=.12):
    for far in (False, True):
        rng = np.random.default_rng(seed); s = Shape()
        trunk = curve(np.array([0., -.35, 0]), np.array([rng.normal() * .2, height, rng.normal() * .2]), .008, rng, 4 if far else 10)
        s.tube(trunk, np.linspace(radius, .02, len(trunk)), 5 if far else 10, flare=.5)
        n = tiers // 2 if far else tiers
        for i in range(n):
            k = i / (n - 1); y = height * (start + (1 - start) * k ** .92)
            R = reach * (1 - k) ** .8 * (.86 + .28 * (i % 2)) + .25
            count = max(5, int((8 if far else 19) * (1 - .45 * k)))
            for j in range(count):
                a = (j + rng.uniform(-.25, .25)) / count * math.tau + i * .7; out = np.array([math.cos(a), 0, math.sin(a)]); r = R * rng.uniform(.8, 1.12)
                t = np.linspace(0, 1, 3 if far else 5)[:, None]
                pts = np.array([0, y, 0]) + out * r * t + UP * (.2 * r * np.sin(t * math.pi * .75) - (.5 - .3 * k + rng.uniform(-.1, .1)) * r * t ** 1.6)
                normal = unit(out * .75 + UP * .75)
                shade = (.38 + .62 * t[:, 0]) * (.62 + .38 * k) * rng.uniform(.88, 1.05)
                s.strip(1, pts, r * (.62 if far else .34), normal, np.clip(shade, 0, 1), rng.integers(0, 4), rng.random(), fold=.3)
        s.save(name + ('_Far' if far else ''))


def willow(name, seed, height, spread, radius):
    for far in (False, True):
        rng = np.random.default_rng(seed); s = Shape(); fork = np.array([.5, height * .5, .2])
        trunk = curve(np.array([0., -.35, 0]), fork, .1, rng, 4 if far else 9)
        s.tube(trunk, np.linspace(radius, radius * .6, len(trunk)), 5 if far else 11, flare=.9)
        blobs = []
        for i in range(7):
            a = i / 7 * math.tau + rng.uniform(-.3, .3); out = np.array([math.cos(a), 0, math.sin(a)]); tip = fork + out * spread * rng.uniform(.6, .95) + UP * height * rng.uniform(.22, .42)
            s.tube(curve(fork, tip, .12, rng, 4 if far else 7), np.linspace(radius * .45, .04, 4 if far else 7), 4 if far else 6)
            blobs.append((tip, rng.uniform(1.1, 1.5)))
            for j in range(5 if far else 17):
                b = a + rng.uniform(-.75, .75); q = tip + np.array([math.cos(b), 0, math.sin(b)]) * rng.uniform(.2, 1.4) + UP * rng.uniform(-.2, .7)
                L = min(rng.uniform(1.8, 4.6), q[1] - .5); t = np.linspace(0, 1, 3 if far else 5)[:, None]; o = np.array([math.cos(b), 0, math.sin(b)])
                s.strip(1, q + o * .55 * np.sin(t * 1.5) - UP * L * t ** 1.15, 1.3 if far else .75, unit(o + UP * .35), .95 - .45 * t[:, 0], rng.integers(0, 4), rng.random())
        for i in range(3): blobs.append((fork + UP * height * (.4 + .06 * i) + rng.normal(size=3) * [.7, .1, .7], 1.5))
        crown(s, blobs, rng, 60, 1., far, part=2)
        s.save(name + ('_Far' if far else ''))


def palm(name, seed, height, lean):
    for far in (False, True):
        rng = np.random.default_rng(seed); s = Shape(); t = np.linspace(0, 1, 5 if far else 14)
        trunk = np.c_[lean * t ** 2, height * t - .35, .2 * np.sin(t * 3)]
        s.tube(trunk, (.24 - .1 * t) * (1 + (0 if far else .07) * (np.arange(len(t)) % 2)), 5 if far else 10, flare=.6, lobes=0)
        top = trunk[-1]; n = 11 if far else 19
        for i in range(n):
            a = i * 2.4 + rng.uniform(-.2, .2); lift = 1.05 - 1.5 * i / n; out = np.array([math.cos(a), 0, math.sin(a)]); L = rng.uniform(2.7, 3.5); q = np.linspace(0, 1, 4 if far else 8)[:, None]
            pts = top + out * L * q * (1 - .18 * q) * (1.05 - .2 * abs(lift)) + UP * L * (lift * .62 * q - 1.0 * q ** 2.1 * .75)
            s.strip(1, pts, 1.25 if far else 1.05, unit(out * .35 + UP), np.clip(.55 + .5 * q[:, 0] + .12 * lift, 0, 1), rng.integers(0, 4), rng.random(), fold=.22)
        s.save(name + ('_Far' if far else ''))


def dead(name, seed, height, radius):
    for far in (False, True):
        rng = np.random.default_rng(seed); s = Shape()

        def grow(p, d, length, r, depth):
            n = 3 if far else 6
            end = p + d * length; pts = curve(p, end, .09, rng, n)
            s.tube(pts, np.linspace(r, r * .55, n), max(3, (5 if far else 10) - depth * 2), flare=.8 if depth == 0 else 0)
            if depth >= (2 if far else 4): return
            for i in range(3 if depth < 2 else 2):
                a = rng.uniform(0, math.tau); side = unit(np.cross(d, [math.cos(a), .2, math.sin(a)]))
                grow(pts[-1 - (i > 1)], unit(d * .75 + side * rng.uniform(.5, .95) + UP * .12), length * rng.uniform(.55, .78), r * .55, depth + 1)
        grow(np.array([0., -.35, 0]), unit(np.array([.08, 1, .05])), height * .36, radius, 0)
        s.save(name + ('_Far' if far else ''))


def bush(name, seed, flowers):
    for far in (False, True):
        rng = np.random.default_rng(seed); s = Shape()
        blobs = [(np.array([0, .5, 0]), .72)] + [(np.array([math.cos(a) * .62, rng.uniform(.2, .45), math.sin(a) * .62]), rng.uniform(.4, .6)) for a in np.arange(6) * math.tau / 6 + rng.uniform(0, 1, 6)]
        crown(s, blobs, rng, 170, .5, far, part=0, floor=-.2, middle=np.array([0, .1, 0]))
        if flowers:
            k = 14 if far else 46; d = unit(rng.normal(size=(k, 3)) * [1, .6, 1] + UP * .5); at = np.array([blobs[i][0] + d[n] * blobs[i][1] * 1.04 for n, i in enumerate(rng.integers(0, 7, k))])
            s.cards(1, at, d, unit(d + rng.normal(size=d.shape) * .2), rng.uniform(.2, .32, k) * (1.7 if far else 1), np.ones(k), np.full(k, .5), rng)
        s.save(name + ('_Far' if far else ''))


def bloom(name, seed, count, spread, height, size, bend):
    rng = np.random.default_rng(seed); s = Shape()
    for i in range(count):
        a = i * 2.4; r = spread * math.sqrt((i + .5) / count); base = np.array([math.cos(a) * r, -.04, math.sin(a) * r]); h = height * rng.uniform(.65, 1.1)
        top = base + UP * h + np.array([math.cos(a), 0, math.sin(a)]) * bend * h + rng.normal(size=3) * [.03, 0, .03]
        pts = curve(base, top, .04, rng, 4); out = unit(np.array([math.cos(a), .4, math.sin(a)]))
        s.strip(0, pts, [.03, .026, .022, .02], out, np.linspace(.45, .9, 4), 0, rng.random())
        for k in range(3):
            b = a + k * 2.1; q = base + (top - base) * .06; o = np.array([math.cos(b), 0, math.sin(b)]); L = h * rng.uniform(.4, .62); t = np.linspace(0, 1, 4)[:, None]
            s.strip(0, q + o * L * .55 * t + UP * (L * t - L * .45 * t ** 2.4), [.05, .075, .055, .004], unit(o + UP), np.linspace(.4, 1, 4), 0, rng.random(), fold=.2)
        face = unit(top - pts[-2] + rng.normal(size=3) * .02 + UP * .02)
        s.cards(1, top[None], UP[None], face[None], np.array([size * rng.uniform(.8, 1.2)]), np.ones(1), np.ones(1), rng)
    s.save(name)


def ball(shape, part, centre, radius, shade, rows=6, sides=9):
    a = np.linspace(0, 2 * math.pi, sides + 1); b = np.linspace(0, math.pi, rows + 1); w = sides + 1
    n = np.stack([np.sin(b)[:, None] * np.cos(a), np.repeat(np.cos(b)[:, None], w, 1), np.sin(b)[:, None] * np.sin(a)], 2).reshape(-1, 3)
    t = [[i * w + j, i * w + j + 1, (i + 1) * w + j, i * w + j + 1, (i + 1) * w + j + 1, (i + 1) * w + j] for i in range(rows) for j in range(sides)]
    k = len(n); shape.add(part, centre + n * radius * [1, .92, 1], n, np.zeros((k, 2)), np.full((k, 3), shade), t)


SHRUB_LEAVES = [((.615, .11), (.595, .385), .26), ((.175, .40), (.165, .685), .27), ((.425, .66), (.385, .87), .185), ((.535, .455), (.52, .615), .12)]


def shrubleaf():
    scan = np.array(Image.open(f'{OUT}/Textures/Scan_shrub_03.png').convert('RGB')).astype(float) / 255
    scan += (scan - np.array(Image.fromarray((scan * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(9))) / 255) * 2.5
    N = 512; sheet = np.zeros((N * 2, N * 2, 4)); y, x = np.mgrid[0:N, 0:N] / (N - 1); side = (y - .5) * 2; off = np.abs(side)
    edge = np.interp(x, [0, .04, .12, .3, .5, .7, .88, 1], [0, .4, .74, .92, .8, .54, .22, 0])
    tooth = 1 - .13 * ((x * 15 - off * 1.5) % 1) * ss(.03, .2, x)
    run = x - off * .3; near = np.abs((run * 8.5) % 1 - .5) * 2
    vein = np.maximum(ss(.07, .015, off), ss(.80, 1., near) * ss(.95, .2, off / np.maximum(edge, .01)) * .75) * ss(.98, .8, x)
    puff = np.cos((run * 8.5 % 1 - .5) * math.tau) * .5 + .5
    for c, (base, end, wide) in enumerate(SHRUB_LEAVES):
        base, end = np.array(base), np.array(end); axis = end - base; across = np.array([-axis[1], axis[0]]) / np.linalg.norm(axis) * wide * .42
        at = base + axis * (.08 + x[..., None] * .84) + across * (side * np.maximum(edge, .2))[..., None]
        px = (np.stack([at[..., 0], 1 - at[..., 1]], -1) * 511).clip(0, 511).astype(int)
        tone = scan[px[..., 1], px[..., 0]]; tone = tone.mean(2, keepdims=True) * [1.45, 1.85, 1.15]
        tone = tone * (.78 + .3 * puff[..., None]) * (1 - .22 * ss(.75, 1, off / np.maximum(edge, .01)))[..., None]
        tone = tone + (np.array([.92, 1, .62]) - tone) * vein[..., None] * .55
        u, v = c % 2, c // 2
        sheet[N * (1 - v):N * (2 - v), N * u:N * (u + 1)] = np.dstack([tone[::-1], (off < edge * tooth)[::-1] * 1.])
    Image.fromarray((sheet * 255).clip(0, 255).astype(np.uint8)).save(f'{OUT}/Textures/Leaf_Shrub.png')


def berries(name, seed, stems, spread, height, leafsize, fruit, clusters):
    rng = np.random.default_rng(seed); s = Shape(); spots = []
    for i in range(stems):
        a = i * 2.4 + rng.uniform(-.3, .3); f = math.sqrt((i + .4) / stems); o = np.array([math.cos(a), 0, math.sin(a)])
        root = o * spread * .22 * f - UP * .03; tip = o * spread * f * rng.uniform(.85, 1.05) + UP * height * (1.08 - .5 * f ** 2) * rng.uniform(.85, 1.08)
        pts = curve(root, tip, .1, rng, 7); pts[:, 1] += np.sin(np.linspace(0, math.pi, 7)) * height * .16 * f
        s.tube(pts, np.linspace(.011, .004, 7), 5, shade=.8)
        k = rng.integers(13, 17)
        for j, t in enumerate(np.linspace(.14, 1, k)):
            q = np.array([np.interp(t * 6, np.arange(7), pts[:, c]) for c in range(3)]); b = a + j * 2.4 + rng.uniform(-.4, .4)
            way = unit(np.array([math.cos(b), rng.uniform(.1, .6) + t * .5, math.sin(b)]) + o * .45)
            L = leafsize * rng.uniform(.7, 1.2) * (1.1 - .35 * t); v = np.linspace(0, 1, 6); half = L * rng.uniform(.34, .42); cell = rng.integers(0, 4)
            line = q + way * (L * (v + .12))[:, None] - UP * (L * rng.uniform(.2, .55) * v ** 2)[:, None]
            side = unit(np.cross(unit(np.gradient(line, axis=0)), UP)); up = np.cross(side, unit(np.gradient(line, axis=0)))
            rows = np.stack([line - side * half + up * half * .35, line, line + side * half + up * half * .35], 1).reshape(-1, 3)
            normal = unit(np.repeat(up, 3, 0) * .9 + unit(q * [1, .6, 1] + UP * .25) * .3 + np.stack([side * .35, side * 0, -side * .35], 1).reshape(-1, 3))
            uv = (np.stack([np.stack([v, np.full(6, e)], 1) for e in (0, .5, 1)], 1).reshape(-1, 2) + [cell % 2, cell // 2]) / 2
            deep = np.linalg.norm(line * [1, 1.1, 1], axis=1) / max(spread, height)
            c = np.c_[np.repeat(np.clip(.2 + .8 * deep, .2, 1), 3), np.repeat(.25 + .75 * v, 3) * t, np.full(18, rng.random())]
            s.add(1, rows, normal, uv, c, [[r * 3 + e, r * 3 + e + 1, r * 3 + e + 3, r * 3 + e + 1, r * 3 + e + 4, r * 3 + e + 3] for r in range(5) for e in range(2)])
        spots += [(pts[z] * w + pts[z + 1] * (1 - w), o) for z, w in ((5, .3), (4, .5), (5, .9), (3, .5))]
    for at, o in (spots[i] for i in rng.permutation(len(spots))[:clusters]):
        for j in range(rng.integers(3, 7)):
            a = rng.uniform(0, math.tau); r = fruit * rng.uniform(.75, 1.12)
            hang = at + unit(o + np.array([math.cos(a), rng.uniform(-.5, .3), math.sin(a)]) * .9 + UP * .2) * rng.uniform(.05, .1)
            s.tube(curve(at, hang, .12, rng, 4), np.full(4, .0025), 4, shade=.9)
            ball(s, 2, hang - UP * r * .8, r, rng.uniform(.6, 1)); ball(s, 2, hang - UP * r * 1.62, r * .24, .12, 3, 5)
    s.save(name)


def cactus(name, seed, height, radius, arms, count=1):
    for far in (False, True):
        rng = np.random.default_rng(seed); s = Shape(); tops = []

        def column(points, r):
            points = np.asarray(points); n = 5 if far else 14; at = np.linspace(0, 1, n); q = np.stack([np.interp(at, np.linspace(0, 1, len(points)), points[:, k]) for k in range(3)], 1)
            before = len(s.p); wide = r * np.sqrt(np.clip(1 - np.clip((at - .8) / .2, 0, 1) ** 2, .02, 1)) * (.86 + .14 * np.sin(at * 3))
            s.tube(q, wide, 6 if far else 24, lobes=0)
            if not far:
                ridge = np.cos(np.linspace(0, 2 * math.pi, 25) * 8); mid = np.repeat(q, 25, 0)
                s.p[before] = mid + (s.p[before] - mid) * (1 + .1 * np.tile(ridge, n))[:, None]; s.c[before][:, 0] = .72 + .28 * np.tile(ridge * .5 + .5, n)
            tops.append(q[-1])
        for i in range(count):
            a = i * 2.4; o = np.array([math.cos(a), 0, math.sin(a)]) * radius * 2 * math.sqrt(i); h = height * (1 if i == 0 else rng.uniform(.45, .85))
            column([o - UP * .3, o + UP * h * .5, o + UP * h], radius * (1 if i == 0 else rng.uniform(.6, .9)))
        for i in range(arms):
            a = i / arms * math.tau + rng.uniform(-.5, .5); out = np.array([math.cos(a), 0, math.sin(a)]); y = height * rng.uniform(.3, .55); L = radius * rng.uniform(2.6, 3.4)
            column([UP * y, UP * y + out * L * .8, UP * (y + L * .35) + out * L, UP * (y + height * rng.uniform(.25, .42)) + out * L], radius * .62)
        at = np.array([t + unit(np.array([math.cos(k * 2.1), .5, math.sin(k * 2.1)])) * radius * .35 for t in tops for k in range(3)]); d = np.tile(UP, (len(at), 1))
        s.cards(1, at, d, unit(d + rng.normal(size=at.shape) * .5), np.full(len(at), radius * .75), np.ones(len(at)), np.zeros(len(at)), rng)
        s.save(name + ('_Far' if far else ''))


def tuft(name, seed, count, spread, height, wide, lean, heads=0):
    rng = np.random.default_rng(seed); s = Shape()
    for i in range(count):
        a = i * 2.4; o = np.array([math.cos(a), 0, math.sin(a)]); q = o * spread * math.sqrt(i / count) - UP * .05; h = height * rng.uniform(.6, 1.1); t = np.linspace(0, 1, 5)[:, None]
        s.strip(0, q + UP * h * (t - .18 * lean * t ** 3) + o * h * lean * rng.uniform(.4, 1.1) * t ** 2, wide * np.array([.8, 1, .85, .5, .05]), unit(o + UP * .7), np.linspace(.35, 1, 5), 0, rng.random(), fold=.15)
    for i in range(heads):
        a = i * 2.4 + 1; o = np.array([math.cos(a), 0, math.sin(a)]); q = o * spread * .8 * math.sqrt((i + .3) / heads); h = height * rng.uniform(.95, 1.25); top = q + UP * h + o * h * .1
        s.tube(curve(q, top, .02, rng, 4), [.014, .012, .01, .008], 4)
        s.tube([top - UP * .02, top + UP * .03, top + UP * height * .13, top + UP * height * .17], [.012, .045, .043, .008], 8)
        s.t[1].append(s.t[0].pop())
    s.save(name)


def mushrooms(name, seed, count, spread, height, cap, dome):
    rng = np.random.default_rng(seed); s = Shape()
    for i in range(count):
        a = i * 2.4 + rng.uniform(-.3, .3); k = 1 if i == 0 else rng.uniform(.35, .75); o = np.array([math.cos(a), 0, math.sin(a)]); q = o * spread * math.sqrt(i / count); top = q + UP * height * k + o * height * k * .16; r = cap * k * rng.uniform(.85, 1.1)
        s.tube(curve(q - UP * .05, top + UP * r * dome * .4, .05, rng, 6), np.array([.34, .27, .22, .2, .2, .2]) * cap * k, 10, flare=.3, lobes=0)
        t = np.linspace(0, 1, 9); ring = r * np.sin(t * math.pi * .5) ** .8; y = r * dome * np.cos(t * math.pi * .5)
        ring, y = np.r_[ring, r * .9, r * .25], np.r_[y, -r * .06, r * dome * .28]; a = np.linspace(0, math.tau, 19); tilt = unit(UP + o * .22)
        side = unit(np.cross(tilt, [.3, .1, 1])); other = np.cross(tilt, side); spin = np.cos(a)[:, None] * side + np.sin(a)[:, None] * other
        p = np.concatenate([top + spin * u + tilt * v for u, v in zip(ring, y)]); slope = np.r_[np.linspace(1, 0, 9) * 1.1, -1, -1]
        n = unit(np.concatenate([spin * (1 - abs(v) * .5) + tilt * v for v in slope])); tone = np.repeat(np.r_[np.linspace(1, .62, 9), .3, .15], 19)
        w = 19; grid = [[i2 * w + j, i2 * w + j + 1, (i2 + 1) * w + j, i2 * w + j + 1, (i2 + 1) * w + j + 1, (i2 + 1) * w + j] for i2 in range(10) for j in range(18)]
        s.add(1, p, n, np.zeros((len(p), 2)), np.c_[tone, np.zeros(len(p)), np.full(len(p), .5)], grid)
        for j in range(9):
            b, u = rng.uniform(0, math.tau), rng.uniform(.15, .8); d = math.cos(b) * side + math.sin(b) * other; f = unit(d * u + tilt * (1.1 - u)); at = top + d * r * math.sin(u * math.pi * .5) ** .8 + tilt * r * dome * math.cos(u * math.pi * .5) + f * .004
            s.cards(2, at[None], f[None], f[None], np.array([r * rng.uniform(.12, .24)]), np.ones(1), np.zeros(1), rng)
    s.save(name)


def coral(name, seed, height, radius, spread):
    for far in (False, True):
        rng = np.random.default_rng(seed); s = Shape()

        def grow(p, d, length, r, depth):
            n = 3 if far else 5; pts = curve(p, p + d * length, .1, rng, n)
            s.tube(np.r_[pts, [pts[-1] + d * r * .5]], np.r_[np.linspace(r, r * .72, n), r * .1], 5 if far else 8, shade=.7 + .1 * depth)
            if depth >= (2 if far else 4): return
            for i in range(2 if depth else 5):
                a = rng.uniform(0, math.tau); side = unit(np.cross(d, [math.cos(a), .2, math.sin(a)]))
                grow(pts[-1], unit(d * .7 + side * spread * rng.uniform(.6, 1.1) + UP * .3), length * rng.uniform(.6, .85), r * .74, depth + 1)
        grow(np.array([0., -.2, 0]), UP, height * .3, radius, 0)
        s.save(name + ('_Far' if far else ''))


def lilies(name, seed, count, spread):
    rng = np.random.default_rng(seed); s = Shape(); placed = []
    for i in range(400):
        r = rng.uniform(.28, .62); q = rng.normal(size=2) * spread * .5
        if len(placed) == count or any(np.hypot(*(q - o)) < (r + t) * .92 for o, t in placed): continue
        placed.append((q, r)); turn = rng.uniform(0, math.tau); a = turn + np.linspace(.16, math.tau - .16, 20); k = len(a)
        rows = [np.tile([q[0], .02, q[1]], (k, 1))] + [np.c_[q[0] + np.cos(a) * r * u, np.full(k, .03 + v) + .01 * np.sin(a * 5), q[1] + np.sin(a) * r * u] for u, v in ((.6, 0), (.94, .005), (1, .045))]
        t = [[j * k + m, j * k + m + 1, (j + 1) * k + m, j * k + m + 1, (j + 1) * k + m + 1, (j + 1) * k + m] for j in range(3) for m in range(k - 1)]
        s.add(0, np.concatenate(rows), np.tile(UP, (k * 4, 1)), np.zeros((k * 4, 2)), np.c_[np.repeat([.45, .8, .9, 1], k), np.zeros(k * 4), np.full(k * 4, rng.random())], t)
        if len(placed) % 4 == 1:
            for ring in range(3): s.cards(1, np.array([[q[0], .1 + ring * .05, q[1]]]), UP[None], unit(UP + rng.normal(size=3) * .12)[None], np.array([.42 - ring * .1]), np.ones(1), np.zeros(1), rng)
    s.save(name)


def branch(name, seed, length, radius):
    rng = np.random.default_rng(seed); s = Shape(); d = np.array([1., 0, 0]); pts = curve(-d * length / 2 + UP * radius * .5, d * length / 2 + UP * radius * 1.6, .06, rng, 8); s.tube(pts, np.linspace(radius, radius * .3, 8), 8)
    for i in range(6):
        q = pts[2 + i % 5]; o = unit(np.array([rng.uniform(.2, .9), rng.uniform(.05, .7), rng.choice([-1, 1]) * rng.uniform(.5, 1)])); L = length * rng.uniform(.14, .32)
        s.tube(curve(q, q + o * L, .1, rng, 5), np.linspace(radius * .45, radius * .08, 5), 5)
    s.save(name)


def leaf(draw, x, y, angle, length, wide, tone, tip=1.2, rib=True):
    t = np.linspace(0, 1, 12); w = np.sin(np.pi * t ** (1 / tip)) * wide / 2
    c, s = math.cos(angle), math.sin(angle)
    q = [(x + c * a * length - s * b, y + s * a * length + c * b) for a, b in list(zip(t, w)) + list(zip(t[::-1], -w[::-1]))]
    draw.polygon(q, fill=(int(tone * 255), 255))
    half = [(x + c * a * length - s * b, y + s * a * length + c * b) for a, b in list(zip(t, w)) + list(zip(t[::-1], w[::-1] * 0))]
    draw.polygon(half, fill=(int(min(1, tone * 1.1) * 255), 255))
    if rib: draw.line([(x, y), (x + c * length * .92, y + s * length * .92)], fill=(int(min(1, tone * 1.22) * 255), 255), width=max(1, int(wide * .07)))


def sheet(name, paint, seed):
    rng = np.random.default_rng(seed); N = 1024; out = np.zeros((N, N, 2), np.float32)
    for cell in range(4):
        im = Image.new('LA', (N, N), (0, 0)); paint(ImageDraw.Draw(im), N, rng)
        a = np.asarray(im.resize((N // 2, N // 2), Image.LANCZOS), np.float32) / 255
        y, x = (1 - cell // 2) * N // 2, cell % 2 * N // 2
        out[y:y + N // 2, x:x + N // 2] = a
    solid = out[..., 1] > .5; near = nd.distance_transform_edt(~solid, return_distances=False, return_indices=True)
    tone = out[..., 0][near[0], near[1]]
    Image.fromarray((np.dstack([tone] * 3 + [out[..., 1]]) * 255).clip(0, 255).astype(np.uint8)).save(f'{OUT}/Textures/{name}.png')


def broadleaf(d, N, rng):
    for ring, count, far in ((0, 17, .5), (1, 15, .36), (2, 11, .2), (3, 6, -.1)):
        for i in range(count):
            a = i / count * math.tau + rng.uniform(-.25, .25); r = far * N * rng.uniform(.62, .98) * .62
            leaf(d, N / 2 + math.cos(a) * r, N / 2 + math.sin(a) * r, a + rng.uniform(-.55, .55), N * rng.uniform(.17, .215), N * rng.uniform(.09, .115), rng.uniform(.62, .72) + ring * .075)


def blossom(d, N, rng):
    for ring, count, far in ((0, 13, .46), (1, 10, .3), (2, 6, .12)):
        for i in range(count):
            a = i / count * math.tau + rng.uniform(-.2, .2); r = far * N * rng.uniform(.75, 1); x, y = N / 2 + math.cos(a) * r * .84, N / 2 + math.sin(a) * r * .84; turn = rng.uniform(0, 6); tone = rng.uniform(.74, .82) + ring * .07
            for p in range(5): leaf(d, x, y, turn + p * math.tau / 5, N * .083, N * .078, tone + rng.uniform(-.03, .03), .6, False)
            d.ellipse([x - N * .013, y - N * .013, x + N * .013, y + N * .013], fill=(150, 255))


def flower(d, N, rng):
    turn, n = rng.uniform(0, 6), int(rng.integers(6, 9))
    for ring, L, tone in ((0, .47, .84), (1, .33, .97)):
        for p in range(n): leaf(d, N / 2, N / 2, turn + (p + ring * .5) * math.tau / n, N * L, N * .3 * (1 - ring * .25), tone, .6)
    d.ellipse([N * .43, N * .43, N * .57, N * .57], fill=(110, 255))


def needles(d, N, rng):
    stem = lambda t: (N * (.0 + .97 * t), N * (.5 + .02 * math.sin(t * 5)))
    for layer in range(2):
        for t in np.linspace(.0, .97, 14):
            x, y = stem(t); spread = N * (.46 * (1 - t) ** .55 * (.5 + .5 * min(1, t * 6)) + .05)
            for side in (-1, 1):
                L = spread * rng.uniform(.75, 1.0); a = side * rng.uniform(.75, 1.05); ex, ey = x + math.cos(a) * L, y + math.sin(a) * L; tone = .55 + layer * .2
                for k in np.linspace(0, 1, 10):
                    px, py = x + (ex - x) * k, y + (ey - y) * k; q = N * .062 * rng.uniform(.8, 1.2)
                    for s2 in (-1, 1): leaf(d, px, py, a + s2 * rng.uniform(.35, .7), q, N * .013, min(1, tone + rng.uniform(-.06, .08)), 1.2, False)
    d.line([stem(0), stem(.9)], fill=(90, 255), width=int(N * .012))


def strand(d, N, rng):
    for lane in range(4):
        x0 = N * (.2 + .2 * lane); ph = rng.uniform(0, 6); end = rng.uniform(.72, .98); wave = lambda t: x0 + N * .04 * math.sin(t * 5 + ph)
        for t in np.linspace(0, end, 34):
            for side in (-1, 1): leaf(d, N * t, wave(t), side * rng.uniform(.35, .8), N * rng.uniform(.075, .105) * (1.15 - .5 * t), N * .026, rng.uniform(.62, .95), 1.1)


def frond(d, N, rng):
    for t in np.linspace(.03, .98, 40):
        L = N * .5 * (math.sin(math.pi * min(1, (t + .12)) ** .8) ** .6 * .92 + .06)
        for side in (-1, 1): leaf(d, N * t, N / 2, side * (1.15 - .55 * t + rng.uniform(-.07, .07)), min(L, N * .49), N * .034, rng.uniform(.62, .95), .9)
    d.line([(0, N / 2), (N * .98, N / 2)], fill=(245, 255), width=int(N * .014))


jobs = [lambda: broad('Oak_1', 1, 9.5, 2.9, .36, 6, 1.45), lambda: broad('Oak_2', 12, 8.2, 3.3, .38, 7, 1.35, crownat=.36), lambda: broad('Oak_3', 23, 11, 2.6, .34, 6, 1.4, crownat=.46),
        lambda: broad('Birch_1', 34, 11.5, 1.7, .2, 6, 1.05, crownat=.44, size=.85, per=120, topblobs=3), lambda: broad('Cherry_1', 45, 7.4, 3.3, .32, 7, 1.25, crownat=.34, lean=.09), lambda: broad('Cherry_2', 47, 6.4, 2.7, .27, 6, 1.15, crownat=.36, lean=.12),
        lambda: broad('Giant_1', 56, 17, 6.4, 1.05, 9, 2.6, per=48, size=1.5, roots=8, crownat=.42, topblobs=4), lambda: broad('Giant_2', 67, 15, 5.8, .95, 8, 2.5, per=50, size=1.45, roots=7, crownat=.38, lean=.08, topblobs=3),
        lambda: pine('Pine_1', 3, 13, 2.9, .3, 30), lambda: pine('Pine_2', 8, 10.5, 2.6, .27, 26, .09), lambda: pine('Pine_3', 9, 15.5, 2.7, .31, 36, .16),
        lambda: willow('Willow_1', 5, 9, 3.2, .5), lambda: palm('Palm_1', 6, 7.4, 1.9), lambda: palm('Palm_2', 7, 5.8, -1.1), lambda: dead('Dead_1', 14, 8.5, .36), lambda: dead('Dead_2', 25, 7, .42),
        lambda: bloom('Bloom_1', 3, 13, .55, .52, .2, .15), lambda: bloom('Bloom_2', 4, 9, .4, .72, .26, .1), lambda: bush('Bush_1', 1, False), lambda: bush('Bush_2', 2, True), lambda: berries('BerryShrub_1', 81, 17, .5, .6, .15, .02, 26), lambda: berries('BerryShrub_2', 82, 13, .5, .42, .14, .024, 28), lambda: shrubleaf() or 'Leaf_Shrub',
        lambda: cactus('Cactus_1', 21, 4.2, .34, 3), lambda: cactus('Cactus_2', 22, 1.3, .3, 0, 7), lambda: cactus('Cactus_3', 23, 3, .3, 1),
        lambda: tuft('Tuft_1', 31, 46, .34, .95, .035, .55), lambda: tuft('Tuft_2', 32, 30, .28, .6, .05, .9), lambda: tuft('Reed_1', 33, 30, .5, 1.7, .05, .22, 9), lambda: tuft('Agave_1', 34, 34, .1, .8, .15, 1.2),
        lambda: mushrooms('Mushroom_1', 41, 6, .42, .34, .24, .62), lambda: mushrooms('Mushroom_2', 42, 9, .5, .42, .14, 1.1), lambda: mushrooms('Mushroom_3', 43, 4, .5, .3, .36, .34),
        lambda: coral('Coral_1', 51, 1.6, .11, .9), lambda: coral('Coral_2', 52, 1.2, .17, .6), lambda: lilies('Lily_1', 61, 13, 1.6), lambda: lilies('Lily_2', 62, 7, 1.1), lambda: branch('Branch_1', 71, 1.9, .06), lambda: branch('Branch_2', 72, 3.2, .11),
        lambda: sheet('Leaf_Broad', broadleaf, 1), lambda: sheet('Leaf_Blossom', blossom, 2), lambda: sheet('Leaf_Flower', flower, 3), lambda: sheet('Leaf_Needle', needles, 4), lambda: sheet('Leaf_Strand', strand, 5), lambda: sheet('Leaf_Frond', frond, 6)]
os.makedirs(OUT + '/Trees', exist_ok=True)
wanted = sys.argv[1:]
for job in jobs:
    if not wanted or any(isinstance(c, str) and c.startswith(tuple(wanted)) for c in job.__code__.co_consts): job()
