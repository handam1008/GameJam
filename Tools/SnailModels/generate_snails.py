"""Create original, static stylized meshes of eight documented gastropod species.

Run from the repository root. OBJ coordinates are right-handed, Y-up, forward +Z.
Unity's native OBJ importer mirrors X; the longitudinal axis stays +Z.
Only files in Assets/RYU/Models/RealSnails are generated.
"""

import json
import math
from pathlib import Path

import numpy as np
from scipy.interpolate import PchipInterpolator

ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "Assets/RYU/Models/RealSnails"
TAU = math.tau


def rgb(value):
    return tuple(int(value[i:i + 2], 16) / 255 for i in (0, 2, 4))


class Model:
    def __init__(self, name, colors):
        self.name = name
        self.colors = colors
        self.parts = []

    def surface(self, name, rings, material, wrap=True, caps=True):
        """Rows of a parametric surface. Maintain separate parts for later editing."""
        rows, cols = len(rings), len(rings[0])
        vertices = np.asarray(rings, dtype=float).reshape(-1, 3)
        faces, mats = [], []
        for i in range(rows - 1):
            for j in range(cols if wrap else cols - 1):
                k = (j + 1) % cols
                a, b, c, d = i * cols + j, i * cols + k, (i + 1) * cols + k, (i + 1) * cols + j
                faces.extend(((a, b, c), (a, c, d)))
                mat = material((i + .5) / (rows - 1), (j + .5) / cols) if callable(material) else material
                mats.extend((mat, mat))
        if caps and wrap:
            for row, reverse in ((0, True), (rows - 1, False)):
                center = len(vertices)
                vertices = np.vstack((vertices, np.mean(vertices[row * cols:(row + 1) * cols], axis=0)))
                for j in range(cols):
                    a, b = row * cols + j, row * cols + (j + 1) % cols
                    faces.append((center, b, a) if reverse else (center, a, b))
                    mats.append(material(row / (rows - 1), j / cols) if callable(material) else material)
        faces = np.asarray(faces, dtype=int)
        # Remove zero-area triangles (sphere poles) and orient closed components outward.
        cross = np.cross(vertices[faces[:, 1]] - vertices[faces[:, 0]], vertices[faces[:, 2]] - vertices[faces[:, 0]])
        valid = np.linalg.norm(cross, axis=1) > 1e-10
        faces = faces[valid]
        mats = [m for m, good in zip(mats, valid) if good]
        volume = np.einsum("ij,ij->i", vertices[faces[:, 0]], np.cross(vertices[faces[:, 1]], vertices[faces[:, 2]])).sum()
        if volume < 0 and caps:
            faces = faces[:, ::-1]
        self.parts.append((name, vertices, faces, mats))

    def ellipsoid(self, name, center, scale, material, segments=24, stacks=12):
        rings = []
        for i in range(stacks + 1):
            latitude = math.pi * (.001 + .998 * i / stacks)
            rings.append([(center[0] + scale[0] * math.sin(latitude) * math.cos(TAU * j / segments),
                           center[1] + scale[1] * math.cos(latitude),
                           center[2] + scale[2] * math.sin(latitude) * math.sin(TAU * j / segments)) for j in range(segments)])
        self.surface(name, rings, material)

    def tube(self, name, points, radii, material, segments=10):
        points = np.asarray(points, dtype=float)
        rings = []
        for i, point in enumerate(points):
            tangent = points[min(i + 1, len(points) - 1)] - points[max(0, i - 1)]
            tangent /= np.linalg.norm(tangent)
            ref = np.array((0, 0, 1) if abs(tangent[2]) < .9 else (0, 1, 0))
            side = np.cross(tangent, ref)
            side /= np.linalg.norm(side)
            up = np.cross(tangent, side)
            rings.append([point + radii[i] * (math.cos(TAU * j / segments) * side + math.sin(TAU * j / segments) * up) for j in range(segments)])
        self.surface(name, rings, material)

    def save(self):
        folder = OUT / self.name
        folder.mkdir(parents=True, exist_ok=True)
        # Feet touch Y=0. Leave longitudinal coordinates in +Z.
        minimum = min(v[:, 1].min() for _, v, _, _ in self.parts)
        offset = 0
        obj = [f"# Original stylized {self.name}; Y up; static mesh", f"mtllib {self.name}.mtl"]
        for name, vertices, faces, materials in self.parts:
            vertices = vertices.copy()
            vertices[:, 1] -= minimum
            normals = np.zeros_like(vertices)
            face_normals = np.cross(vertices[faces[:, 1]] - vertices[faces[:, 0]], vertices[faces[:, 2]] - vertices[faces[:, 0]])
            for k in range(3):
                np.add.at(normals, faces[:, k], face_normals)
            lengths = np.linalg.norm(normals, axis=1)
            normals /= np.maximum(lengths[:, None], 1e-10)
            obj.append(f"o {name}")
            obj.extend("v %.6f %.6f %.6f" % tuple(v) for v in vertices)
            obj.extend("vn %.6f %.6f %.6f" % tuple(n) for n in normals)
            obj.append("s 1")
            current = None
            for face, material in zip(faces, materials):
                if material != current:
                    obj.append("usemtl " + material)
                    current = material
                obj.append("f " + " ".join(f"{index + offset + 1}//{index + offset + 1}" for index in face))
            offset += len(vertices)
        (folder / f"{self.name}.obj").write_text("\n".join(obj) + "\n", encoding="utf-8")
        mtl = []
        for material, color in self.colors.items():
            mtl.extend((f"newmtl {material}", "Kd %.5f %.5f %.5f" % rgb(color), "Ka 0.1 0.1 0.1", "Ks 0.05 0.05 0.05", "Ns 12", "d 1", "illum 2", ""))
        (folder / f"{self.name}.mtl").write_text("\n".join(mtl), encoding="utf-8")
        return {"name": self.name, "materials": self.colors, "vertices": offset,
                "triangles": sum(len(f) for _, _, f, _ in self.parts),
                "parts": [n for n, _, _, _ in self.parts]}


def body(model, marine=False, width=.34, length=1.3):
    # One plump bean-shaped surface, including smoothly blended antenna stubs.
    # The broad upper back envelops the lower shell, hiding the shell/body junction.
    width = max(.43, width * 1.12)
    length = .92 + .25 * (length - 1)
    knots = [-1, -.91, -.68, -.30, .14, .50, .74, .93, 1.04]
    widths = PchipInterpolator(knots, np.array([.008, .32, .80, 1, 1.03, 1.01, .91, .56, .008]) * width)
    bottoms = PchipInterpolator(knots, [.19, .08, .035, .025, .025, .04, .10, .27, .43])
    tops = PchipInterpolator(knots, [.20, .35, .50, .62, .74, .83, .79, .66, .44])

    def front_surface(x, y):
        lo, hi = .50, 1.039
        for _ in range(36):
            z = (lo + hi) * .5
            w = float(widths(z))
            bottom, top = float(bottoms(z)), float(tops(z))
            ellipse = (x / w) ** 2 + ((y - (top + bottom) * .5) / ((top - bottom) * .5)) ** 2
            if ellipse < 1:
                lo = z
            else:
                hi = z
        return lo * length

    rings = []
    count, segments = 84, 64
    for i in range(count + 1):
        z = -1 + 2.04 * (.001 + .998 * i / count)
        w, bottom, top = float(widths(z)), float(bottoms(z)), float(tops(z))
        ring = []
        for j in range(segments):
            theta = TAU * j / segments
            x = w * math.cos(theta)
            upper = max(0, math.sin(theta))
            y = bottom + (top - bottom) * (.5 + .5 * math.sin(theta))
            for side in (-1, 1):
                bump = math.exp(-((x - side * .235) / .080) ** 2 - ((z - .62) / .083) ** 2)
                y += (.22 if marine else .26) * bump * upper ** 2
            ring.append((x, y, z * length))
        rings.append(ring)
    model.surface("RoundedBodyAndAntennae", rings, "Body")
    for side in (-1, 1):
        x, y = side * .228, .495
        z = front_surface(x, y)
        model.ellipsoid("FaceEye" + str(side), (x, y, z + .007), (.041, .045, .025), "Eyes", 20, 10)
    mouth = []
    for j in range(17):
        x = -.12 + .24 * j / 16
        y = .355 + .014 * (x / .12) ** 2
        mouth.append((x, y, front_surface(x, y) + .006))
    model.tube("SmallMouth", mouth, [.009] * len(mouth), "Eyes", 8)


def shell(model, radius=.58, height=.94, whorls=4.5, tilt=-22, material=None,
          center=(0, .34, -.23), groove=.045, handed=1, cone=False, elongated=False):
    """Shell envelope with helical sutures, shaped from apex to expanded body whorl.

    This stylized envelope is a single surface; whorls are not disconnected rings.
    """
    rows, cols = 80, 48
    angle = math.radians(tilt)

    def transform(p):
        x, y, z = p
        return (x + center[0], y * math.cos(angle) - z * math.sin(angle) + center[1],
                y * math.sin(angle) + z * math.cos(angle) + center[2])

    rings = []
    for i in range(rows + 1):
        t = .001 + .998 * i / rows  # base -> apex
        if cone:
            # Cone shells broaden toward the posterior shoulder, then have a short spire.
            profile = np.interp(t, [0, .07, .76, .82, .90, .96, 1], [.08, .18, 1, 1, .65, .35, .005])
            phase = (t - .82) * 20 if t > .82 else .1
        else:
            profile = math.sin(math.pi * t) ** (.67 if elongated else .58) * (1 - (.5 if elongated else .20) * t)
            # Log progression concentrates whorls close to the apex, as in real shells.
            phase = -math.log(max(.017, 1 - t)) / -math.log(.017) * whorls
        ring = []
        for j in range(cols):
            theta = TAU * j / cols
            suture = math.exp(-((math.sin(math.pi * (phase - handed * theta / TAU))) / .20) ** 2)
            r = radius * profile * (1 - groove * suture)
            ring.append(transform((r * math.cos(theta), height * t, r * math.sin(theta))))
        rings.append(ring)
    model.surface("Shell", rings, material or "Shell")
    # Tuck the aperture into the continuous body. An exposed black inset and a
    # separate rim made the previous shells read as empty objects floating above it.


def wing(model, side):
    # Broad parapodium emerging from the foot, rather than an insect wing attached to shell.
    rings = []
    for i in range(19):
        t = .001 + .998 * i / 18
        x = side * (.09 + .78 * t)
        breadth = .31 * math.sin(math.pi * t) ** .7
        rings.append([(x, .66 + .28 * t + .035 * math.cos(TAU * j / 12),
                       .22 + breadth * math.sin(TAU * j / 12)) for j in range(12)])
    model.surface("Parapodium" + str(side), rings, "Body")


def build():
    common = {"Eyes": "24201C", "Interior": "4D4038"}
    specs = []
    m = Model("Chrysomallon_squamiferum", {**common, "Body": "584C43", "Shell": "302D2C", "Lip": "777064", "Scale": "262625"})
    body(m, marine=True, width=.43, length=1.03)
    shell(m, radius=.77, height=1.22, whorls=3, groove=.025, tilt=-8, center=(0, .31, -.28))
    # Keep the foot sclerites recognizable as overlapping, rounded scale plates.
    for row in range(2):
        for j in range(19):
            theta = TAU * (j + row * .35) / 19
            x, z = (.41 + .045 * row) * math.cos(theta), -.10 + (.65 + .035 * row) * math.sin(theta)
            m.ellipsoid(f"FootSclerite_{row}_{j}", (x, .12 + row * .055, z), (.072, .055, .085), "Scale", 12, 6)
    specs.append((m, "화산달팽이", "불", "Black Kairei morph; coiled shell and foot sclerites, no lava seams."))

    m = Model("Sphincterochila_boissieri", {**common, "Body": "C5BDA5", "Shell": "F2EEDD", "Lip": "E2DACA"})
    body(m, width=.31, length=1.02)
    shell(m, radius=.78, height=1.18, whorls=5, groove=.018, tilt=-10, center=(0, .31, -.27))
    specs.append((m, "사막달팽이", "불", "Chalk-white globose shell; rounded body, integrated short antennae and stylized dot eyes."))

    m = Model("Conus_textile", {**common, "Body": "C2A67D", "Shell": "D8B477", "Mark": "76512D", "Cream": "F5E8C9", "Lip": "E4D8B9"})
    body(m, marine=True, width=.27, length=1.01)
    def textile(t, u):
        # Reduced triangular ivory markings on a warm brown net, not invented blue stripes.
        row = int(t * 7)
        local = (u * 8 + .5 * (row % 2)) % 1
        v = (t * 7) % 1
        if abs(local - .5) < .46 * (1 - v):
            return "Cream"
        return "Mark" if local < .11 else "Shell"
    shell(m, radius=.68, height=1.25, whorls=6, tilt=-32, center=(0, .28, -.12), cone=True, groove=.012, material=textile)
    m.ellipsoid("ShortSiphon", (0, .31, .95), (.052, .043, .075), "Body", 16, 8)
    specs.append((m, "청자고둥", "물", "Textile cone: broad posterior shoulder, tapering anterior, ivory triangular marks."))

    m = Model("Pomacea_canaliculata", {**common, "Body": "70654B", "Shell": "B29C52", "Band": "625130", "Lip": "D1B779", "Operculum": "62452D"})
    body(m, marine=True, width=.36, length=1.02)
    shell(m, radius=.81, height=1.23, whorls=5.5, tilt=-8, groove=.055, center=(0, .30, -.25),
          material=lambda t, u: "Band" if (t * 6) % 1 < .12 else "Shell")
    m.ellipsoid("OperculumOnPosteriorFoot", (.03, .22, -.70), (.23, .045, .22), "Operculum")
    m.tube("ShortLeftRespiratorySiphon", [(-.32, .54, .12), (-.38, .63, .18), (-.38, .70, .22)], [.073, .063, .047], "Body", 12)
    specs.append((m, "왕우렁이", "물", "Sutural channels, olive-brown bands, rear operculum; shortened siphon and antennae."))

    m = Model("Limacina_helicina", {**common, "Body": "C2B4CB", "Shell": "B5AFC1", "Lip": "D5D0DC"})
    m.ellipsoid("FootLobes", (0, .62, .12), (.26, .23, .32), "Body")
    shell(m, radius=.55, height=.68, whorls=5.5, tilt=15, center=(0, .27, -.10), handed=-1, groove=.025)
    wing(m, -1)
    wing(m, 1)
    specs.append((m, "바다나비", "바람", "Sinistral low-spired coiled shell and two foot-derived parapodia; no invented face."))

    m = Model("Janthina_janthina", {**common, "Body": "554060", "Shell": "987AAE", "Lip": "C5ACD0", "Bubble": "DCD9E6"})
    # Model the animal in its natural upside-down surface-floating pose.
    shell(m, radius=.64, height=.87, whorls=4, tilt=0, center=(0, .05, -.12), groove=.025)
    for i, (name, vertices, faces, materials) in enumerate(m.parts):
        vertices[:, 1] = 1.06 - vertices[:, 1]
        vertices[:, 2] = -vertices[:, 2]
    m.ellipsoid("FootAttachedToRaft", (0, .91, .16), (.30, .20, .34), "Body")
    m.ellipsoid("RoundedSnout", (0, .86, .42), (.15, .13, .22), "Body", 24, 12)
    for side in (-1, 1):
        m.ellipsoid("ShortCephalicTentacle" + str(side), (side * .13, .94, .45), (.047, .073, .06), "Body", 12, 8)
    for j in range(13):
        theta = TAU * j / 13
        r = .15 + .25 * (j % 3) / 2
        m.ellipsoid(f"MucusBubble_{j}", (r * math.cos(theta), 1.13 + .018 * (j % 2), .12 + r * .8 * math.sin(theta)), (.15, .095, .14), "Bubble", 16, 8)
    specs.append((m, "보라고둥", "바람", "Naturally violet shell hangs below mucus bubble raft; adult has no eyes."))

    m = Model("Karaftohelix_gainesi", {**common, "Body": "8B7761", "Shell": "AA794A", "Band": "5E3F29", "Lip": "DEC9A3"})
    body(m, width=.32, length=1.12)
    shell(m, radius=.84, height=.97, whorls=5.5, tilt=-12, center=(0, .31, -.27), groove=.018,
          material=lambda t, u: "Band" if .44 < t < .485 else "Shell")
    specs.append((m, "휘두름달팽이", "땅", "Broad low-spired brown shell embedded in the rounded body; aperture tucked inside."))

    m = Model("Lissachatina_fulica", {**common, "Body": "8A7F67", "Shell": "A47540", "Stripe": "543721", "Light": "DCC092", "Lip": "E8DDC5"})
    body(m, width=.33, length=1.22)
    shell(m, radius=.79, height=1.61, whorls=8, tilt=-16, center=(0, .29, -.26), elongated=True, groove=.04,
          material=lambda t, u: "Stripe" if math.sin(TAU * (u * 7 + .065 * math.sin(t * 9))) > .35 else ("Light" if math.sin(TAU * (u * 7 + .065 * math.sin(t * 9))) < -.70 else "Shell"))
    specs.append((m, "아프리카왕달팽이", "땅", "Plump elongated brown shell with longitudinal streaks; short stylized antennae and dot eyes."))

    manifest = []
    for model, label, element, note in specs:
        info = model.save()
        info.update(label=label, element=element, note=note)
        manifest.append(info)
    (OUT / "manifest.json").write_text(json.dumps(manifest, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")
    for item in manifest:
        print(f"{item['name']}: {item['vertices']} vertices, {item['triangles']} triangles")


if __name__ == "__main__":
    build()
