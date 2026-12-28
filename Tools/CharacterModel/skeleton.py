import numpy as np
from geo import smooth, unit

S = np.array([0.080, 0.008, 0.808])
A = unit([0.530, -0.03, -0.848])
E = S + A * 0.140 + [0, 0.004, 0]
W = E + unit(A + [0, -0.10, 0]) * 0.130
HA = unit(A + [0, -0.10, 0])
HC = unit(np.cross(HA, [0, 1, 0]) * -1)
HC = HC if HC[2] > 0 else -HC
HB = np.cross(HC, HA)
HB = HB if HB[1] < 0 else -HB


def hand(a, b, c):
    return W + HA * a + HB * b + HC * c


FINGERS = {
    "Index": [(0.032, 0.0130, 0.001), (0.046, 0.0146, -0.0005), (0.058, 0.0156, -0.004)],
    "Middle": [(0.033, 0.0044, 0.002), (0.049, 0.0048, 0.0005), (0.062, 0.0052, -0.003)],
    "Ring": [(0.032, -0.0042, 0.001), (0.047, -0.0050, -0.0005), (0.059, -0.0056, -0.004)],
    "Little": [(0.029, -0.0124, -0.001), (0.040, -0.0142, -0.0025), (0.050, -0.0156, -0.006)],
    "Thumb": [(0.009, 0.0120, -0.003), (0.022, 0.0215, -0.006), (0.034, 0.0265, -0.009)]}

BONES = {
    "Hips": ((0, 0.008, 0.600), (0, 0.008, 0.660), None),
    "Spine": ((0, 0.008, 0.660), (0, 0.008, 0.730), "Hips"),
    "Chest": ((0, 0.008, 0.730), (0, 0.012, 0.830), "Spine"),
    "Neck": ((0, 0.012, 0.830), (0, 0.010, 0.900), "Chest"),
    "Head": ((0, 0.010, 0.900), (0, 0.010, 1.130), "Neck"),
    "LeftShoulder": ((0.022, 0.010, 0.815), tuple(S), "Chest"),
    "LeftUpperArm": (tuple(S), tuple(E), "LeftShoulder"),
    "LeftLowerArm": (tuple(E), tuple(W), "LeftUpperArm"),
    "LeftHand": (tuple(W), tuple(hand(0.030, 0, 0)), "LeftLowerArm"),
    "LeftUpperLeg": ((0.046, 0.008, 0.585), (0.046, 0.002, 0.320), "Hips"),
    "LeftLowerLeg": ((0.046, 0.002, 0.320), (0.046, 0.010, 0.075), "LeftUpperLeg"),
    "LeftFoot": ((0.046, 0.010, 0.075), (0.052, -0.045, 0.022), "LeftLowerLeg"),
    "LeftToes": ((0.052, -0.045, 0.022), (0.056, -0.085, 0.022), "LeftFoot")}
for k, p in FINGERS.items():
    BONES[f"Left{k}Proximal"] = (tuple(hand(*p[0])), tuple(hand(*p[1])), "LeftHand")
    BONES[f"Left{k}Intermediate"] = (tuple(hand(*p[1])), tuple(hand(*p[2])), f"Left{k}Proximal")
for k in [k for k in BONES if k.startswith("Left")]:
    h, t, p = BONES[k]
    flip = lambda q: (-q[0], q[1], q[2])
    BONES["Right" + k[4:]] = (flip(h), flip(t), "Right" + p[4:] if p.startswith("Left") else p)


def torso(v):
    z = v[:, 2]
    a, b, c = smooth(0.64, 0.69, z), smooth(0.70, 0.76, z), smooth(0.838, 0.875, z)
    side = 0.6 * smooth(0.045, 0.085, np.abs(v[:, 0])) * smooth(0.74, 0.79, z)
    chest = a * b * (1 - c)
    return {"Hips": 1 - a, "Spine": a * (1 - b), "Chest": chest * (1 - side), "Neck": a * b * c,
            "LeftShoulder": chest * side * (v[:, 0] > 0), "RightShoulder": chest * side * (v[:, 0] <= 0)}


def cape(v):
    k = smooth(0.075, 0.165, np.abs(v[:, 0]))
    arm, sh = 0.72 * k, 0.20 * smooth(0.03, 0.10, np.abs(v[:, 0]))
    l = v[:, 0] > 0
    return {"Chest": 1 - arm - sh, "LeftUpperArm": arm * l, "RightUpperArm": arm * ~l, "LeftShoulder": sh * l, "RightShoulder": sh * ~l}


def arm(v):
    s = (v - S) @ A
    a, b = smooth(-0.01, 0.045, s), smooth(0.110, 0.170, s)
    return {"LeftShoulder": 1 - a, "LeftUpperArm": a * (1 - b), "LeftLowerArm": a * b}


def skirt(v):
    t = 0.62 * smooth(0.65, 0.47, v[:, 2])
    l = smooth(-0.07, 0.07, v[:, 0])
    return {"Hips": 1 - t, "LeftUpperLeg": t * l, "RightUpperLeg": t * (1 - l)}


def leg(v):
    a, b = smooth(0.545, 0.60, v[:, 2]), smooth(0.350, 0.290, v[:, 2])
    return {"Hips": a, "LeftUpperLeg": (1 - a) * (1 - b), "LeftLowerLeg": (1 - a) * b}


def boot(v):
    a = smooth(0.115, 0.060, v[:, 2])
    b = a * smooth(-0.030, -0.060, v[:, 1])
    return {"LeftLowerLeg": 1 - a, "LeftFoot": a - b, "LeftToes": b}


def seg(p, a, b):
    a, b = np.asarray(a), np.asarray(b)
    t = np.clip((p - a) @ (b - a) / ((b - a) @ (b - a)), 0, 1)
    return np.linalg.norm(p - a - t[:, None] * (b - a), axis=1)


def palm(v):
    names = ["LeftHand"] + [f"Left{k}{j}" for k in FINGERS for j in ("Proximal", "Intermediate")]
    d = np.stack([seg(v, BONES[n][0], BONES[n][1]) for n in names], 1)
    d[:, 0] = np.minimum(d[:, 0], np.maximum((v - W) @ HA - 0.026, 0) + 0.002)
    w = 1 / (d + 0.0006) ** 4
    w /= w.sum(1, keepdims=True)
    return {n: w[:, i] for i, n in enumerate(names)}
