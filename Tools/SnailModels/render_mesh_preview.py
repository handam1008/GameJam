"""Offline orthographic preview of the exported OBJ geometry (not an AI image).

The NumPy/Numba rasterizer interpolates the actual exported smooth normals. This
also provides a review image when the Unity editor bridge is disconnected.
"""

import json
from pathlib import Path

import numpy as np
from numba import njit
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[2]
FOLDER = ROOT / "Assets/RYU/Models/RealSnails"


@njit
def rasterize(vertices, normals, faces, face_colors, pixels, depth, light):
    for triangle in range(len(faces)):
        a, b, c = faces[triangle]
        ax, ay, az = vertices[a]
        bx, by, bz = vertices[b]
        cx, cy, cz = vertices[c]
        denominator = (by - cy) * (ax - cx) + (cx - bx) * (ay - cy)
        if abs(denominator) < 1e-8:
            continue
        xmin = max(0, int(min(ax, bx, cx)))
        xmax = min(pixels.shape[1] - 1, int(max(ax, bx, cx)) + 1)
        ymin = max(0, int(min(ay, by, cy)))
        ymax = min(pixels.shape[0] - 1, int(max(ay, by, cy)) + 1)
        for y in range(ymin, ymax + 1):
            for x in range(xmin, xmax + 1):
                u = ((by - cy) * (x + .5 - cx) + (cx - bx) * (y + .5 - cy)) / denominator
                v = ((cy - ay) * (x + .5 - cx) + (ax - cx) * (y + .5 - cy)) / denominator
                w = 1 - u - v
                if min(u, v, w) < -.0001:
                    continue
                z = u * az + v * bz + w * cz
                if z <= depth[y, x]:
                    continue
                depth[y, x] = z
                normal = u * normals[a] + v * normals[b] + w * normals[c]
                normal /= max(1e-8, np.sqrt(np.sum(normal * normal)))
                key = max(0, np.sum(normal * light))
                sky = .5 + .5 * normal[1]
                fill = max(0, normal[0] * .65 + normal[1] * .4 - normal[2] * .64)
                illumination = .37 + .48 * key + .12 * sky + .09 * fill
                for channel in range(3):
                    pixels[y, x, channel] = min(255, 255 * face_colors[triangle, channel] * illumination ** .65)


def read_obj(path, palette):
    vertices, normals, faces, colors = [], [], [], []
    current = None
    for line in path.read_text(encoding="utf-8").splitlines():
        p = line.split()
        if not p:
            continue
        if p[0] == "v":
            vertices.append([float(v) for v in p[1:]])
        elif p[0] == "vn":
            normals.append([float(v) for v in p[1:]])
        elif p[0] == "usemtl":
            current = palette[p[1]]
        elif p[0] == "f":
            faces.append([int(v.split("//")[0]) - 1 for v in p[1:]])
            colors.append([int(current[i:i + 2], 16) / 255 for i in (0, 2, 4)])
    return np.array(vertices), np.array(normals), np.array(faces), np.array(colors)


def main():
    entries = json.loads((FOLDER / "manifest.json").read_text(encoding="utf-8"))
    size = 512
    height = 596
    pixels = np.full((height * 2, size * 4, 3), [244, 242, 234], dtype=np.uint8)
    camera = np.array([4, 2.4, 6], dtype=float)
    camera /= np.linalg.norm(camera)
    right = np.cross(camera, (0, 1, 0))
    right /= np.linalg.norm(right)
    up = np.cross(right, camera)
    basis = np.array([right, up, camera])
    light = np.array([-.5, .85, .45])
    light /= np.linalg.norm(light)
    for i, entry in enumerate(entries):
        mesh = FOLDER / entry["name"] / (entry["name"] + ".obj")
        vertices, normals, faces, colors = read_obj(mesh, entry["materials"])
        projected = vertices @ basis.T
        center = (projected.min(axis=0) + projected.max(axis=0)) * .5
        projected -= center
        projected[:, :2] *= 225
        projected[:, 0] += size * .5
        projected[:, 1] = size * .48 - projected[:, 1]
        tile = pixels[(i // 4) * height:(i // 4) * height + size, (i % 4) * size:(i % 4 + 1) * size]
        depth = np.full((size, size), -np.inf)
        rasterize(projected, normals, faces, colors, tile, depth, light)
    image = Image.fromarray(pixels)
    draw = ImageDraw.Draw(image)
    korean = ImageFont.truetype("C:/Windows/Fonts/malgun.ttf", 27)
    latin = ImageFont.truetype("C:/Windows/Fonts/arial.ttf", 18)
    for i, entry in enumerate(entries):
        x, y = (i % 4) * size + size // 2, (i // 4) * height + 516
        draw.text((x, y), entry["label"], font=korean, fill=(63, 55, 62), anchor="mt")
        draw.text((x, y + 40), entry["name"].replace("_", " "), font=latin, fill=(112, 101, 105), anchor="mt")
    output = FOLDER / "RealSnails-rounded-preview.png"
    image.save(output)
    print(output)


if __name__ == "__main__":
    main()
