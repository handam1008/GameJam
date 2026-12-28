import math, os, struct, sys
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage as nd
from scipy.spatial import cKDTree
from layout import *

OUT = os.environ.get('OUT') or os.path.join(os.path.dirname(os.path.abspath(__file__)), '../../Assets/RYU')
S = float(os.environ.get('PIXELS', '3.2'))
CELL = 2 / SCALE
ROAD = 1.4
HABITAT = 1.5
W, H = SIZE
w, h = int(W * S), int(H * S)
rng = np.random.default_rng(5)
yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
X, Y = xx / S, yy / S


def up(a): return np.asarray(Image.fromarray(a.astype(np.float32)).resize((w, h), Image.BILINEAR))


def noise(scale, seed):
    g = np.random.default_rng(seed).random((int(H / scale) + 5, int(W / scale) + 5)).astype(np.float32)
    return up(nd.map_coordinates(g, [Y[::2, ::2] / scale + 1, X[::2, ::2] / scale + 1], order=3, mode='reflect') * 2 - 1)


def fbm(scale, seed, octaves=4):
    a, t, n = 1, 0, 0
    for i in range(octaves):
        t, n, a = t + a * noise(scale / 2 ** i, seed + i * 17), n + a, a * .5
    return t / n


def reach(m): return up(nd.distance_transform_edt(~m[::4, ::4])) * 4 / S


def ss(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def rgb(c): return np.array([int(c[i:i + 2], 16) for i in (0, 2, 4)], np.float32)


def spline(p, n=14):
    p, o = [p[0]] + list(p) + [p[-1]], []
    for i in range(1, len(p) - 2):
        a, b, c, d = map(np.array, p[i - 1:i + 3])
        for t in np.linspace(0, 1, n, endpoint=False):
            o.append(.5 * ((2 * b) + (c - a) * t + (2 * a - 5 * b + 4 * c - d) * t * t + (3 * b - a - 3 * c + d) * t ** 3))
    return np.array(o + [np.array(p[-1], float)])


def dist(lines):
    im = Image.new('L', (w // 2, h // 2), 255)
    d = ImageDraw.Draw(im)
    for l in lines: d.line([(float(x * S / 2), float(y * S / 2)) for x, y in l], fill=0, width=1)
    return up(nd.distance_transform_edt(np.array(im) > 0)) * 2 / S


def blur(a, m):
    small = nd.gaussian_filter(np.asarray(a, np.float32)[::4, ::4], m * S / 4)
    return up(small)


n1, n2 = fbm(110, 1), fbm(110, 2)
f1, f2, f3 = fbm(60, 3, 5), fbm(26, 4, 3), fbm(9, 9, 2)
del xx, yy


# Warp a closed outline just enough to soften the shoreline without losing the horns.
outline = Image.new('L', (w, h))
coast = spline(COAST[-1:] + COAST + COAST[:2])[14:-14]
ImageDraw.Draw(outline).polygon([tuple(p * S) for p in coast], fill=1)
main = nd.map_coordinates(np.asarray(outline), [(Y + 9*n2 + 4*f2)*S, (X + 9*n1 + 4*f3)*S], order=0) > 0


def islet(cx, cy, rx, ry):
    return ((X + 4*f2 - cx)/rx)**2 + ((Y + 4*f3 - cy)/ry)**2 < 1


islands = np.logical_or.reduce([islet(*e) for e in ISLANDS])
bay = np.logical_or.reduce([islet(*e) for e in BAY])
for e in BAY_ISLANDS: bay &= ~islet(*e)
face = np.logical_or.reduce([((X - x)/rx)**2 + ((Y - y)/ry)**2 < 1 for x, y, rx, ry in FACE])
land = (main | islands) & ~bay & ~face
ids = list(REGIONS)
u, v = X + 18*n2 + 9*f1, Y + 18*n1 + 9*f2
D = [np.hypot(u - cx, v - cy) / weight for _, cx, cy, weight in REGIONS.values()]
region = np.argmin(D, 0)
del D, u, v
region[islands & (X > 1000)] = ids.index('coral')
region[islands & (X < 380) & (Y < 300)] = ids.index('fire')
region[(X < 295) & (Y < 625)] = ids.index('desert')
region[islands & (Y > 800)] = ids.index('earth')
R = {k: region == i for i, k in enumerate(ids)}
soft = {k: blur(R[k], 14) for k in ids}

roads = [spline(p) for p in ROADS]
spiral = dist(roads[:1])
spiral *= ROAD
dr = np.minimum(dist(roads[1:]) * ROAD, spiral - 3)
dv = np.full((h, w), 999, np.float32)
inlet_lines = []
for p, width in INLETS:
    q = spline(p)
    q = q + np.c_[np.sin(np.arange(len(q)) * .55) * 5, np.cos(np.arange(len(q)) * .47) * 4]
    inlet_lines.append(q)
    d = dist([q])
    dv = np.minimum(dv, d - width * (.5 + .18 * f2 + .13 * n1))

gorge_line = spline(GORGE)
dg = dist([gorge_line])
mx, my = MOUNTAIN
rr = np.hypot(X - mx, Y - my) * SCALE
turn = (np.arctan2(Y - my, X - mx) - math.pi / 2) % (2 * math.pi) / (2 * math.pi)
# Keep beaches around landmarks and spawn grounds as the bays widen.
for x, y, _, *_ in POIS:
    dv = np.maximum(dv, 14 - np.hypot(X - x, Y - y))
for x, y, radius in WILD:
    dv = np.maximum(dv, radius * HABITAT * .8 / SCALE - np.hypot(X - x, Y - y))
inlet = land & (dv < 0) & (rr > RIM_START)
land &= ~inlet
dl, dsea = nd.distance_transform_edt(land) / S, nd.distance_transform_edt(~land) / S
swamp_poi = dist([[q[:2], q[:2]] for q in POIS])
pool = R['swamp'] & (fbm(34, 31, 2) > .17) & (swamp_poi > 17) & (dr > 7) & (dl > 14) & land

vr = np.hypot(X - VOLCANO[0], Y - VOLCANO[1]) * (1 + .07 * f2 + .05 * f1)
lava_d = dist([spline(p) for p in LAVA])
lava = (lava_d < 3.6 + 1.2 * f2) & (vr > 10) & land | (vr < 17)
for e in LAVA_POOLS: lava |= islet(*e) & land
lava &= dr > 9

# Broad rolling terrain keeps slopes continuous across biome boundaries.
g = 1.8 + 2.8*n1 + 1.3*f1 + 4*soft['wind'] + 2.6*soft['fire'] + 1.5*soft['earth']
g *= 1 - .85*soft['swamp']
for p, wd, am in RIDGES:
    g += am * 26 * np.exp(-(dist([spline(p)]) / wd) ** 2) * (1 + .2*f2 + .1*np.abs(f3))
for x, y, rx, ry, rise in HILLS:
    r = ((X - x)/rx)**2 + ((Y - y)/ry)**2
    g += rise * np.maximum(1 - r, 0)**2
g += 3.5 * np.exp(-((dg - 25) / 21)**2)
g *= 1.3
g *= ss(3, 36, dl)
g *= ss(7, 35, dv)
g += 2.3 * ss(34, 7, spiral) * ss(8, 27, dl) * ss(6, 28, dv)
level = blur(g, 12)
g += (level - g) * ss(23, 6, dr)
for x, y, radius in WILD:
    g += (level - g) * ss(radius * HABITAT * 1.2 / SCALE, radius * HABITAT * .7 / SCALE, np.hypot(X - x, Y - y)) * .8
g = np.maximum(g, 21 * ss(78, 18, vr) - ss(20, 10, vr) * 4)
for x, y, clear, kind, _ in POIS:
    if kind in ('gate', 'volcano'): continue
    pad = max(clear * .58, 12 if kind == 'guard' else 9)
    k = ss(pad + 16, pad, np.hypot(X - x, Y - y))
    g += (g[int(y*S), int(x*S)] - g) * k
g *= ss(32, 75, np.hypot(X - ORIGIN[0], Y - ORIGIN[1]))
g *= ss(RIM_START + 2, RIM_START + 18, rr)
g = np.maximum(g, 0) * ss(-1, 9, dl) + ss(9, 0, dl) * -.55
near_pool = ss(5, 0, nd.distance_transform_edt(~pool) / S)
g = g * (1 - near_pool) - .95 * near_pool
gk = ss(15, 3, dg) * land
g = g * (1 - gk) - .3 * gk
near_lava = ss(4, 0, nd.distance_transform_edt(~lava) / S) * (vr > 26)
g = g - .35 * near_lava

floor = -1.15 - 3.5 * ss(3, 14, dsea)
g = np.where(land, g, np.maximum(-.55 - .6 * ss(0, 6, dsea), -1.15) + (floor + 1.15))

# Raised stone paths link the offshore islands above sea level.
causeway = dist(CAUSEWAYS)
g = np.maximum(g, -4.65 + 5.1 * ss(7, 3.7, causeway))
g[face] = -2.8

rim = RIM_START - (RIM_START - RIM_END) * turn
climb = LEDGE_START + (SUMMIT_HEIGHT - LEDGE_START) * np.clip((turn - .06) / .86, 0, 1)
ledge = ss(rim + 1.6, rim - .6, rr)
g = np.where(rr < rim + 1.6, g * (1 - ledge) + climb * ledge, g)
wall = np.where(turn > .92, 1, ss(SUMMIT_RADIUS + 1.6, SUMMIT_RADIUS - .6, rr))
g = np.where(rr < SUMMIT_RADIUS + 1.6, climb + (SUMMIT_HEIGHT - climb) * wall, g)
ramp_z = (Y - my) * SCALE
ramp = np.clip((RIM_START - 1 - ramp_z) / 18, 0, 1) * LEDGE_START
in_ramp = (np.abs(X - GATE_X) * SCALE < 5.4) & (ramp_z > RIM_START - 19) & (ramp_z < RIM_START + 3)
g = np.where(in_ramp, ramp, g)
edge_distance = np.minimum(np.minimum(X, W - X), np.minimum(Y, H - Y))
g = np.minimum(g, 8 * ss(10, 24, edge_distance) - 4.6 + 40 * (edge_distance > 24))
# The routes along the two banks meet the bridges on dry ground.
g = np.maximum(g, -4.65 + 5.05 * ss(9, 4, dr) * (rr > RIM_START + 4) * ss(19, 6, dl))
height = nd.gaussian_filter(g.astype(np.float32), 1.1 * S)
del g, level, near_pool, near_lava, gk, floor, ledge, wall, climb, ramp, ramp_z, edge_distance, k, r, swamp_poi, lava_d

C = {'plain': ('6a8a4e', '7f9a58'), 'lake': ('668f68', '78a074'), 'fire': ('4c4350', '61535a'), 'desert': ('cfa973', 'd9b985'), 'wind': ('66936a', '7da476'),
     'swamp': ('587950', '6c8c5e'), 'earth': ('666f42', '7c7a48'), 'coral': ('d3bd92', '86a874'), 'mount': ('83879a', '9a9dad'), 'pen': ('60916a', '7ba674')}
img = np.zeros((h, w, 3), np.float32)
for i, k in enumerate(ids):
    a, b = map(rgb, C[k])
    m = region == i
    img[m] = np.where((f1 * .7 + f2 * .5 > .05)[..., None], b, a)[m]


def paint(m, c, a=1.):
    img[m] = img[m] * (1 - a) + rgb(c) * a


paint(R['desert'] & (np.sin((Y + 9 * f1 * 2 + X * .25) * .75) > .72), 'd9ab69', .55)
paint(R['wind'] & (np.sin((Y - X * .35 + 22 * f1) * .42) > .93), 'a3bb86', .25)
for k, c, limit in (('plain', '5b8044', .42), ('lake', '5a875e', .45), ('earth', '8a6238', .36), ('pen', '54845e', .42), ('swamp', '486849', .38)):
    paint(R[k] & (f3 > limit), c, .6)
seeds = np.random.default_rng(8).random((420, 2)) * [W * .45, H * .5]
fy, fx = np.where(R['fire'] & land)
dd, _ = cKDTree(seeds).query(np.c_[fx / S + 3 * f2[fy, fx], fy / S + 3 * f1[fy, fx]], k=2, workers=-1)
crack = np.zeros((h, w), bool)
crack[fy, fx] = dd[:, 1] - dd[:, 0] < 1.0
hot = ss(150, 70, np.hypot(X - VOLCANO[0] - 20, Y - VOLCANO[1] - 20) + 40 * f1) > .45
paint(crack & ~hot, '43385a', .8)
glow = crack & hot
paint(glow, 'ff8240', .95)
paint((height > 13) & R['mount'] & (rr > RIM_START + 3) & (f2 > -.35), 'f4f0fa', .85)
shell = rr < rim + 2
stripe = ((turn * 34 + rr * .12) % 2 < 1)
paint(shell & stripe, 'f2dfc4')
paint(shell & ~stripe, 'dfb6c0')
track = np.abs(rr - (rim + SUMMIT_RADIUS) / 2 - 1)
on_shell = shell & (rr > SUMMIT_RADIUS + 1)
paint(on_shell & (track < 2.7), '7a5a68', .7)
paint(on_shell & (track < 2.2), 'fff0cf')
summit = rr < SUMMIT_RADIUS
paint(summit, '8f86a8')
paint(rr < 26.5, 'aba3c0')
paint((np.abs(rr - 18) < .3) | (np.abs(rr - 26.5) < .4), '5d5478')
beach = land & (dl < 6 + 2 * f2)
paint(beach & ~R['fire'], 'd2bb8f', .9)
paint(beach & R['fire'], '4a3f5c', .9)
paint(~land, 'cdb98f')
paint(~land & (dsea > 14), 'b9c9a8')
paint(causeway < 6, 'b69e81')
paint(causeway < 4, 'cfbb94')
paint(pool, '4a6b5c')
paint((dg < 11) & land, '8a5a48')
paint((dg < 5) & land, '6b4540')
paint((dg < 11) & (np.sin(dg * 2.2 + f2 * 3) > .7) & land, 'a87257', .7)
rim_lava = nd.binary_dilation(lava, iterations=int(2.4 * S)) & ~lava & land
paint(rim_lava, '382c4a', .9)
paint(lava, 'ff6b3d')
inner = nd.distance_transform_edt(lava) / S
paint(inner > 1.7, 'ffb347')
paint(inner > 5, 'ffe07a')
bridge_wet = inlet | (dg < 9)
road = (dr < 4.8 + .6 * f2) & ~bridge_wet & (~on_shell | in_ramp) & land & ~summit
edge = (dr < 6.2 + .6 * f2) & ~road & ~bridge_wet & (~on_shell | in_ramp) & land & ~summit
paint(edge, '9a7a5c', .75)
paint(road, 'c9ab7d')
paint(road & (f3 > .45), 'b4966a', .8)
for k, c in (('fire', '6e5a52'), ('mount', '9c948c'), ('swamp', '7f6e50'), ('earth', '98754a'), ('pen', '957a5c')):
    paint(road & R[k], c, .85)
    paint(edge & R[k], c, .5)
# Dark stone inlay makes the long spiral legible from the map and on foot.
path = road & (spiral < 7.7)
paint(path, 'ab906c')
paint(path & (spiral < 6.6), '6b6468')
paint(path & (spiral < 5.6), '938b8c')
paint(path & (spiral < 5.6) & (f3 > .24), 'a59d9b')
paint(face, '25334c')
paint(np.hypot(X - 600, Y - 470) < 23 + 2 * f2, 'cfb387')
emission = nd.gaussian_filter((lava | glow).astype(np.float32), .6) * 255

def world(x, y): return (x - ORIGIN[0]) * SCALE, (ORIGIN[1] - y) * SCALE


def ground(x, y): return float(height[min(h - 1, max(0, int(y * S))), min(w - 1, max(0, int(x * S)))])


bridges = []
natural = height.copy()
underpass = np.zeros_like(height, bool)
wet_lines = inlet_lines + [gorge_line]
for q in roads:
    seg = np.concatenate([np.linspace(q[i], q[i + 1], 6, endpoint=False) for i in range(len(q) - 1)])
    for n, line in enumerate(wet_lines):
        dd, _ = cKDTree(np.concatenate([np.linspace(line[i], line[i + 1], 6, endpoint=False) for i in range(len(line) - 1)])).query(seg)
        i = int(dd.argmin())
        if dd[i] > 2 or i < 4 or i > len(seg) - 5: continue
        along = seg[min(len(seg) - 1, i + 6)] - seg[max(0, i - 6)]
        along = along / np.hypot(*along)
        half = 17 if n == len(wet_lines) - 1 else 15
        a, b = seg[i] - along * half, seg[i] + along * half
        (ax, az), (bx, bz) = world(*a), world(*b)
        if any(math.hypot((ax + bx) / 2 - (o[0] + o[3]) / 2, (az + bz) / 2 - (o[2] + o[5]) / 2) < 6 for o in bridges): continue
        ay, by = max(ground(*a), .65), max(ground(*b), .65)
        bridges.append((ax, ay, az, bx, by, bz))
        length = 2 * half * SCALE
        t = ((X - seg[i][0]) * along[0] + (Y - seg[i][1]) * along[1]) * SCALE + length / 2
        side = np.abs((X - seg[i][0]) * along[1] - (Y - seg[i][1]) * along[0]) * SCALE
        deck = ay + (by - ay) * np.clip(t / length, 0, 1)
        beyond = np.maximum(1 - t, t - length + 1)
        end = ss(6, 1.2, beyond) * (beyond > 0) * ss(5.5, 3, side)
        height = height * (1 - end) + deck * end
        under = (beyond <= 0) & (side < 3.2)
        height = np.where(under, deck - .25, height)
        underpass |= under & (bridge_wet | (natural < -.6))

GRADE = .36


def profile(q):
    seg = np.concatenate([np.linspace(q[i], q[i + 1], 6, endpoint=False) for i in range(len(q) - 1)] + [q[-1:]])
    at = np.c_[(seg[:, 0] - ORIGIN[0]) * SCALE, (ORIGIN[1] - seg[:, 1]) * SCALE]
    level = np.array([ground(*c) for c in seg])
    fixed = np.hypot(seg[:, 0] - mx, seg[:, 1] - my) * SCALE < RIM_START + 3
    for ax, ay, az, bx, by, bz in bridges:
        d, length = np.array([bx - ax, bz - az]), math.hypot(bx - ax, bz - az)
        d = d / length
        t = (at - (ax, az)) @ d
        on = (t >= 0) & (t <= length) & (np.abs((at - (ax, az)) @ (-d[1], d[0])) < 1.5)
        level[on] = ay + (by - ay) * t[on] / length
        fixed |= on
    run = np.r_[0, np.cumsum(np.hypot(*np.diff(at, axis=0).T))]
    return seg, level, fixed, run


# Only samples near a road can be affected by grading. Reuse their nearest points.
corridors = []
for q in roads:
    seg, _, fixed, _ = profile(q)
    candidates = np.flatnonzero(dist([q]) < 16 + 4 / S)
    away, near = cKDTree(seg).query(np.c_[X.ravel()[candidates], Y.ravel()[candidates]], workers=-1)
    hit = (away < 16) & ~fixed[near]
    corridors.append((candidates[hit], near[hit], ss(16, 6, away[hit])))
for _ in range(3):
    for q, (hit, near, k) in zip(roads, corridors):
        _, level, _, run = profile(q)
        smooth = np.minimum(np.minimum.accumulate(level - GRADE * run) + GRADE * run,
                            np.minimum.accumulate((level + GRADE * run)[::-1])[::-1] - GRADE * run)
        flat = height.ravel()
        flat[hit] += (np.minimum(flat[hit], smooth[near]) - flat[hit]) * k
for n, q in enumerate(roads):
    seg, level, fixed, run = profile(q)
    far = np.searchsorted(run, run + 2)
    ok = far < len(run)
    grade = np.abs(level[far[ok]] - level[ok]) / (run[far[ok]] - run[ok])
    print('길', n, '최대 경사', round(math.degrees(math.atan(grade[~fixed[ok]].max())), 1))


walk = height
wet = ((height < -.6) | underpass) & ~pool
away = nd.distance_transform_edt(wet) / S * SCALE
height = np.where(wet, -.6 - np.minimum(away * .6, np.maximum(-.6 - height, 2.2)), height).astype(np.float32)

DENSITY = {'plain': .74, 'lake': .72, 'fire': .7, 'desert': .66, 'wind': .64, 'swamp': .86, 'earth': 1.0, 'coral': .76, 'mount': .88, 'pen': .95}
cluster = fbm(75, 55, 2)
gh, gw = np.gradient(nd.zoom(height, .25, order=1), 4 * SCALE / S)
gentle = up(np.hypot(gh, gw))
dry = land & (height > -.25) & (dv > 6) & ~pool & (rr > RIM_START + 5) & (vr > 50) & (dg > 16) & (reach(lava) > 5)
free = (gentle < .8) & dry & (dl > 7) & (dr > 8.5)
plants, names, cells = [], [], {}


def plant(name, x, y, size, turn=None):
    if name not in names: names.append(name)
    plants.append((*world(x, y), names.index(name), size, float(rng.uniform(0, 360)) if turn is None else turn))


def crowded(x, y, gap):
    cx, cy = int(x / 14), int(y / 14)
    return any((x - a) ** 2 + (y - b) ** 2 < max(gap, c) ** 2 for u in (-1, 0, 1) for v in (-1, 0, 1) for a, b, c in cells.get((cx + u, cy + v), []))


for x, y in rng.random((230000, 2)) * [W, H]:
    j, i = int(y * S), int(x * S)
    if not free[j, i]: continue
    if 85 < x < 260 and 535 < y < 610 and rng.random() < .8: continue
    k = ids[region[j, i]]
    gap, kinds = BIG[k]
    if cluster[j, i] < (1 - DENSITY[k]) * .75 - .42 and rng.random() < .97: continue
    if any((x - q[0]) ** 2 + (y - q[1]) ** 2 < (q[2] - 2) ** 2 for q in POIS): continue
    if any((x - a) ** 2 + (y - b) ** 2 < (c * HABITAT * .72 / SCALE) ** 2 and rng.random() < .93 for a, b, c in WILD): continue
    if math.hypot(x - 600, y - 470) < 34: continue
    if crowded(x, y, gap): continue
    weights = np.array([q[1] for q in kinds], float)
    name, _, low, high = kinds[rng.choice(len(kinds), p=weights / weights.sum())]
    wide = 12 if name.startswith('Giant') else 10 if name.startswith('Crag') else gap
    if wide > gap and crowded(x, y, wide): continue
    cells.setdefault((int(x / 14), int(y / 14)), []).append((x, y, wide))
    plant(name, x, y, float(rng.uniform(low, high)))
for x, y, _, kind, _ in POIS:
    if kind == 'garden': plant('Cherry_1/Pink', x, y, 1.35)

steep, fall = up(nd.zoom(np.hypot(gh, gw), 1)), up(np.degrees(np.arctan2(gw, -gh)))
outside = land & (rr > RIM_START + 9) & (vr > 60) & (dr > 15) & (dg > 14) & (dl > 5) & (dv > 6) & ~pool & (reach(lava) > 5)
for x, y in rng.random((60000, 2)) * [W, H]:
    j, i = int(y * S), int(x * S)
    shoal = not land[j, i] and 5 < dsea[j, i] < 26 and causeway[j, i] > 16 and dv[j, i] > 4 and rng.random() < .05
    if not shoal and (not outside[j, i] or steep[j, i] < .42 or rng.random() > steep[j, i] * .9): continue
    if any((x - q[0]) ** 2 + (y - q[1]) ** 2 < (q[2] + 4) ** 2 for q in POIS): continue
    if any((x - a) ** 2 + (y - b) ** 2 < (c * HABITAT / SCALE + 3) ** 2 for a, b, c in WILD): continue
    if crowded(x, y, 13): continue
    look = CLIFF[ids[region[j, i]]]
    name, low, high = (('Boulder_1', 2, 4.5), ('Boulder_3', 1.4, 3), ('Crag_2', 1.6, 3))[rng.integers(3)] if shoal else (('Crag_1', 1.1, 2), ('Crag_2', 1.5, 2.8), ('Cliff_1', .55, .95), ('Boulder_1', 1.6, 3))[rng.integers(4)]
    cells.setdefault((int(x / 14), int(y / 14)), []).append((x, y, 13))
    plant(f'{name}/{look}', x, y, float(rng.uniform(low, high)), float(fall[j, i] + rng.uniform(-18, 18)))
big = len(plants)

for wx, wz, kind, size, _ in plants[:]:
    x, y = wx / SCALE + ORIGIN[0], ORIGIN[1] - wz / SCALE
    if names[kind].startswith(('Fern', 'Shrub', 'Agave', 'Mushroom', 'Coral')): continue
    wide = 3.4 if names[kind].startswith('Giant') else 1.1 * size
    for _ in range(int(rng.integers(3, 8 if wide > 2 else 6))):
        a, away = rng.uniform(0, math.tau), wide + rng.exponential(1.1)
        px, py = x + math.cos(a) * away, y + math.sin(a) * away
        j, i = min(h - 1, int(py * S)), min(w - 1, int(px * S))
        if not dry[j, i] or gentle[j, i] > .8 or dr[j, i] < 7.5 or rr[j, i] < RIM_START + 8: continue
        name = str(rng.choice(UNDER[ids[region[j, i]]]))
        plant(name, px, py, float(rng.uniform(.3, .75) if name.startswith(('Stone', 'Cactus')) else rng.uniform(.75, 1.35)))

meadow, choice = fbm(24, 71, 2), fbm(40, 83, 2)
spots = rng.random((560000, 2)) * [W, H]
sj, si = (spots[:, 1] * S).astype(int), (spots[:, 0] * S).astype(int)
for x, y in spots[dry[sj, si] & (gentle[sj, si] < .8) & (dr[sj, si] > 7.5) & (rr[sj, si] > RIM_START + 8)]:
    j, i = int(y * S), int(x * S)
    amount, kinds = SMALL[ids[region[j, i]]]
    if rng.random() > amount * .72 * ss(-.5, .4, float(meadow[j, i])): continue
    if math.hypot(x - 600, y - 470) < 16: continue
    pick = int(np.clip((choice[j, i] + .6) / 1.2 * len(kinds) + rng.normal(0, .7), 0, len(kinds) - 1))
    name, low, high = kinds[pick]
    plant(name, x, y, float(rng.uniform(low, high)))
for x, y, _, kind, _ in POIS:
    if kind != 'garden': continue
    for n in range(90):
        a, r = rng.uniform(0, math.tau), rng.uniform(3.6, 9.5)
        bloom = ('Bloom_1/Gold', 'Bloom_2/White', 'Bloom_1/Rose')[int(a / math.tau * 6) % 3]
        plant(bloom, x + math.cos(a) * r, y + math.sin(a) * r, float(rng.uniform(.9, 1.3)))

from_water, from_land = reach(height <= -.62), reach(height >= -.62)
open_shore = (dr > 8) & (dg > 14) & (causeway > 8) & (rr > RIM_START + 8) & ~face & (reach(lava) > 6)


def shore(mask, count, rate):
    spots = np.argwhere((mask & open_shore)[::3, ::3]) * 3
    for j, i in spots[rng.integers(0, len(spots), int(count * len(spots) * 9 / S / S))]:
        if rng.random() < rate * ss(-.3, .35, float(meadow[j, i])): yield (i + rng.random()) / S, (j + rng.random()) / S, ids[region[j, i]]


calm = inlet | pool | (soft['lake'] > .5) | (soft['swamp'] > .5)
for x, y, k in shore((height > -.56) & (from_water < 3.2) & (blur(calm, 5) > .12), 1.4, .8):
    if k not in ('fire', 'desert', 'coral'): plant('Reed_1/' + ('Swamp' if k == 'swamp' else 'Dry' if k == 'mount' else 'Green'), x, y, float(rng.uniform(.75, 1.3)))
for x, y, k in shore((pool | inlet & ((soft['lake'] > .3) | (soft['swamp'] > .3) | (soft['plain'] > .5))) & (from_land > 1) & (from_land < 8), .16, 1):
    plant('Lily_1/Green' if rng.random() < .6 else 'Lily_2/Swamp', x, y, float(rng.uniform(.8, 1.4)))
for x, y, k in shore(land & (dl < 9) & (height > -.4) & (from_water > .6), .3, .75):
    name = str(rng.choice(['Stone_1/', 'Stone_2/', 'Stone_3/', 'Boulder_3/', 'Moss_1/'], p=[.3, .3, .24, .08, .08])) + ('Dark' if k == 'fire' else 'Desert' if k in ('desert', 'coral') else 'Snow' if k == 'mount' else 'Moss')
    if rng.random() < .16: name = 'Branch_2/Pale'
    plant(name, x, y, float(rng.uniform(.25, .9)))
for x, y, k in shore(~land & (height > -4) & (dsea > 3) & (soft['coral'] > .15), .22, 1):
    plant(str(rng.choice(['Coral_1/Rose', 'Coral_2/Orange', 'Coral_1/Blue', 'Coral_2/Rose', 'Coral_1/Gold'])), x, y, float(rng.uniform(.8, 1.9)))
small = len(plants)

used = []
for q in roads:
    step = np.r_[0, np.cumsum(np.hypot(*np.diff(q, axis=0).T))]
    side = 1
    for s in np.arange(16, step[-1] - 10, 9.):
        x, y = np.interp(s, step, q[:, 0]), np.interp(s, step, q[:, 1])
        dx, dy = np.interp(s + 2, step, q[:, 0]) - x, np.interp(s + 2, step, q[:, 1]) - y
        length = math.hypot(dx, dy)
        if length < .1: continue
        dx, dy = dx / length, dy / length
        lamp = int(s / 9) % 5 == 0
        if lamp: side = -side
        x, y = x + dy * side * (5.4 if lamp else 6.2), y - dx * side * (5.4 if lamp else 6.2)
        j, i = int(y * S), int(x * S)
        if not dry[j, i] or gentle[j, i] > .5 or dr[j, i] < 3.4 or math.hypot(x - 600, y - 470) < 24: continue
        wx, wz = world(x, y)
        if any(math.hypot(wx - (b[0] + b[3]) / 2, wz - (b[2] + b[5]) / 2) < 24 for b in bridges): continue
        if any((x - a) ** 2 + (y - b) ** 2 < (12 if lamp else 5) ** 2 for a, b in used): continue
        if any((x - p[0]) ** 2 + (y - p[1]) ** 2 < 11 ** 2 for p in POIS): continue
        turn = math.degrees(math.atan2(dy, dx))
        k = ids[region[j, i]]
        if lamp: plant('Lantern', x, y, 1, turn)
        elif k in ('plain', 'wind', 'earth', 'lake', 'pen') and int(s / 9) % 5 < 3 and cluster[j, i] > -.15: plant('Fence', x, y, 1, turn)
        else: continue
        used.append((x, y))
print({n: sum(names[p[2]].split('_')[0] == n for p in plants) for n in sorted({m.split('_')[0] for m in names})})
print('큰 식물', big, '작은 식물', small - big, '길가', len(plants) - small, '종류', len(names))

nx, nz = int(W / CELL) + 1, int(H / CELL) + 1
gx, gy = np.meshgrid(np.arange(nx) * CELL, np.arange(nz) * CELL)
at = [np.clip(gy * S, 0, h - 1), np.clip(gx * S, 0, w - 1)]
grid_h = nd.map_coordinates(height, at, order=1)
near = [np.round(a).astype(int) for a in at]
grid_region = region[near[0], near[1]]
surface = np.zeros((h, w), np.uint8)
surface[(dr < 7) | (np.hypot(X - 600, Y - 470) < 26)] = 1
surface[(height < -.35) | inlet | pool | (dg < 12)] = 2
surface[lava | rim_lava] = 3
surface[shell | summit] = 4
grid_surface = surface[near[0], near[1]]


os.makedirs(OUT + '/Resources', exist_ok=True)
img = nd.gaussian_filter(img, (1, 1, 0))
rgba = np.dstack([img[::-1].clip(0, 255), emission[::-1]]).astype(np.uint8)
if S >= 2.5:
    Image.fromarray(rgba[::-1], 'RGBA').save(OUT + '/Materials/WorldGround.png', optimize=False)
    deep = -.6 - height
    deep = deep - .55 * ss(0, 2.2, deep) * (1 - ss(2.2, 3, deep))
    depth = np.clip(deep / 4, 0, 1) * 255
    depth[face] = 255
    sy, sx = np.gradient(height, SCALE / S)
    shade = np.clip(128 - (sy + sx) * 70, 0, 255)
    paved = path & (spiral < 6.6)
    sandy = (R['desert'] | R['coral'] | beach | ~land) & ~road & ~shell
    earthy = ((R['fire'] | R['mount'] & (f2 <= .12)) & ~beach & ~road) | (road & ~paved) | edge | (R['earth'] & (f3 > .36)) | (dg < 11) | (causeway < 4)
    stony = (R['mount'] & (f2 > .12) & ~road & ~edge & ~beach) | shell | summit
    ash = soft['fire'] * ~road * ~beach
    snow = soft['mount'] * np.clip(ss(310, 190, Y) + ss(9, 17, height), 0, 1) * ~shell * ~summit
    fallen = soft['earth'] * ss(-.45, .3, f3 + f2) * ~road
    shore = np.where(land, ss(5.5, 2, np.minimum(dl, np.maximum(dv, 0))), ss(9, 3, dsea)) * ss(-.05, .3, f2 + .35 * f3) * ~road * (1 - soft['desert']) * (causeway > 5)
    biome = [Image.fromarray((np.clip(nd.gaussian_filter(m.astype(np.float32), .8 * S), 0, 1) * 255).astype(np.uint8)).resize((1200, 900), Image.BILINEAR) for m in (ash, snow, fallen, shore)]
    Image.merge('RGBA', biome).save(OUT + '/Materials/WorldBiome.png')
    splat, rest = [], np.ones((h, w), np.float32)
    for m in (paved, earthy, stony, sandy):
        soft_mask = np.minimum(nd.gaussian_filter(m.astype(np.float32), .45 * S), rest)
        rest = rest - soft_mask
        splat.append(soft_mask)
    bands = [Image.fromarray((splat[n] * 255).astype(np.uint8)).resize((1800, 1350), Image.BILINEAR) for n in (1, 3, 0, 2)]
    Image.merge('RGBA', bands).save(OUT + '/Materials/WorldSplat.png')
    swamp_water = soft['swamp'] * pool
    Image.fromarray(np.dstack([depth, swamp_water * 255, shade]).astype(np.uint8)).resize((1800, 1350), Image.BILINEAR).save(OUT + '/Materials/WorldDepth.png')


def text(s):
    b = s.encode('utf-8')
    return bytes([len(b)]) + b


with open(OUT + '/Resources/WorldMap.bytes', 'wb') as f:
    f.write(struct.pack('<iifff', nx, nz, CELL * SCALE, *world(0, H)))
    f.write((grid_h[::-1] * 100).round().astype('<i2').tobytes())
    f.write(grid_region[::-1].astype(np.uint8).tobytes())
    f.write(grid_surface[::-1].astype(np.uint8).tobytes())
    f.write(struct.pack('<i', len(ids)))
    for k in ids: f.write(text(k) + text(REGIONS[k][0]) + struct.pack('<ff', *world(*REGIONS[k][1:3])))
    f.write(struct.pack('<i', len(bridges)))
    for b in bridges: f.write(struct.pack('<6f', *b))
    f.write(struct.pack('<i', len(POIS)))
    for x, y, _, kind, name in POIS: f.write(text(kind) + text(name) + struct.pack('<ff', *world(x, y)))
    f.write(struct.pack('<i', len(names)))
    for name in names: f.write(text(name))
    f.write(struct.pack('<i', len(plants)))
    for q in plants: f.write(struct.pack('<ffBff', *q))

grid_walk = nd.map_coordinates(walk, at, order=1)
gh, gw = np.gradient(grid_walk, CELL * SCALE)
slope = np.degrees(np.arctan(np.hypot(gh, gw)))
stand = (grid_walk > -.6) & (slope < 42)
labels, _ = nd.label(stand)
row, col = int(round(ORIGIN[1] / CELL)), int(round(ORIGIN[0] / CELL))
home = labels[row, col]
print('grid', nx, nz, 'bridges', len(bridges), 'height', height.min().round(1), height.max().round(1))
for x, y, _, kind, name in POIS:
    r0, c0 = int(round(y / CELL)), int(round(x / CELL))
    if home not in labels[r0 - 2:r0 + 3, c0 - 2:c0 + 3]: print('못 감:', name, round(ground(x, y), 1))
for x, y, *_ in HILLS:
    r0, c0 = int(round(y / CELL)), int(round(x / CELL))
    if home not in labels[r0 - 2:r0 + 3, c0 - 2:c0 + 3]: print('언덕에 못 올라감:', x, y)
for x, y, r in WILD:
    m = np.hypot(gx - x, gy - y) * SCALE < r * HABITAT
    print('서식지', x, y, '설 수 있는 비율', round(float((labels[m] == home).mean()), 2), '평균 경사', round(float(slope[m].mean()), 1))
print('정상 연결', labels[int(my / CELL), int(mx / CELL)] == home)
gate_closed = stand.copy()
gate_closed[(np.abs(gx - GATE_X) * SCALE < 6.25) & (np.abs(gy - POIS[0][1]) * SCALE < 2)] = False
closed, _ = nd.label(gate_closed)
print('관문을 닫으면 정상 연결', closed[int(my / CELL), int(mx / CELL)] == closed[row, col])
if len(sys.argv) > 1:
    gx2, gy2 = np.gradient(height, SCALE / S)
    shade = np.clip(1 + (-gy2 - gx2) * .35, .55, 1.3)[..., None]
    out = img * shade
    wet = height < -.6
    out[wet] = rgb('87d6cc') + (rgb('367ca8') - rgb('87d6cc')) * ss(-.6, -4.6, height[wet, None])
    out[face] = rgb('25486a')
    im = Image.fromarray(out.clip(0, 255).astype(np.uint8))
    d = ImageDraw.Draw(im)
    for n, (x, z, kind, size, _) in enumerate(plants):
        px, py = (x / SCALE + 600) * S, (470 - z / SCALE) * S
        r, tone = (8, '#2f6b4a') if n < big else (2, '#e8a0c0') if n < small else (5, '#ffcf50')
        d.ellipse([px - r, py - r, px + r, py + r], fill=tone)
    for ax, _, az, bx, _, bz in bridges: d.line([((ax / SCALE + 600) * S, (470 - az / SCALE) * S), ((bx / SCALE + 600) * S, (470 - bz / SCALE) * S)], fill='#7d4f35', width=int(8 * S))

    im.resize((1400, 1050)).save(sys.argv[1])
