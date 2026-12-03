"""Generate the blue folio icon embedded in the native Windows application."""

from __future__ import annotations

from itertools import pairwise
from math import copysign, cos, pi, radians, sin
from pathlib import Path

from PIL import Image, ImageColor, ImageDraw, ImageFilter

OUT = Path(__file__).resolve().parent
SIZES = (16, 20, 24, 32, 40, 48, 64, 96, 128, 256)


def icon(size: int) -> Image.Image:
    n = max(512, size * 2)
    k = n / 100
    tiny = size <= 24
    master = Image.new("RGBA", (n, n))

    def paint(
        mask: Image.Image,
        stops: list[tuple[float, str]],
        *,
        top: float = 0,
        bottom: float = 100,
        shadow: float = 0.0,
        lift: float = 0.0,
    ) -> None:
        if shadow:
            shade = Image.new("RGBA", master.size, (8, 32, 54, 255))
            alpha = Image.new("L", master.size)
            alpha.paste(mask, (0, round(lift * k)))
            shade.putalpha(
                alpha.filter(ImageFilter.GaussianBlur(shadow * k)).point(lambda x: x * 0.40)
            )
            master.alpha_composite(shade)
        buf = Image.new("RGB", (1, n))
        pixels = buf.load()
        colors = [(s, ImageColor.getrgb(c)) for s, c in stops]
        for y in range(n):
            val = max(0, min(1, (y / k - top) / (bottom - top)))
            (lo, a), (hi, b) = next(
                ((left, right) for left, right in pairwise(colors) if val <= right[0]),
                (colors[-2], colors[-1]),
            )
            t = (val - lo) / (hi - lo)
            pixels[0, y] = tuple(round(x + (z - x) * t) for x, z in zip(a, b, strict=True))
        layer = buf.resize((n, n)).convert("RGBA")
        layer.putalpha(mask)
        master.alpha_composite(layer)

    def path(points: list[tuple[float, float]]) -> Image.Image:
        m = Image.new("L", master.size)
        ImageDraw.Draw(m).polygon([(round(x * k), round(y * k)) for x, y in points], fill=255)
        return m

    def squircle(a: float, b: float, r: float) -> Image.Image:
        return path(
            [
                (
                    50 + r * copysign(abs(cos(t * pi / 180)) ** 0.49, cos(t * pi / 180)),
                    (a + b) / 2 + r * copysign(abs(sin(t * pi / 180)) ** 0.49, sin(t * pi / 180)),
                )
                for t in range(360)
            ]
        )

    def card(x: float, y: float, w: float, h: float, rad: float, angle: float) -> Image.Image:
        theta = radians(angle)
        points = []
        for cx, cy, start in [
            (x + rad, y + rad, 180),
            (x + w - rad, y + rad, 270),
            (x + w - rad, y + h - rad, 0),
            (x + rad, y + h - rad, 90),
        ]:
            for i in range(16):
                t = radians(start + 90 * i / 15)
                xx = cx + rad * cos(t) - 55
                yy = cy + rad * sin(t) - 70
                points.append(
                    (55 + xx * cos(theta) - yy * sin(theta), 70 + xx * sin(theta) + yy * cos(theta))
                )
        return path(points)

    # Continuous rounded shell with a narrow bevel rather than a thick enclosing stroke.
    tile = squircle(3, 97, 47)
    paint(tile, [(0, "#afe2ff"), (0.38, "#479bd4"), (1, "#123d65")], top=3, bottom=97)
    paint(
        squircle(4, 96, 46), [(0, "#48aff6"), (0.46, "#187dcc"), (1, "#094a83")], top=4, bottom=96
    )
    # Three fanned leaves; the shared lower pivot keeps the silhouette legible at 16 px.
    paint(
        card(37, 23, 35, 49, 5, -32),
        [(0, "#b8f2f6"), (1, "#5cbecb")],
        top=24,
        bottom=75,
        shadow=0.9,
        lift=1.2,
    )
    paint(
        card(36, 23, 35, 51, 5, -17),
        [(0, "#c3e6ff"), (1, "#76b2df")],
        top=21,
        bottom=76,
        shadow=0.9,
        lift=1.2,
    )
    paper = card(37, 23, 37, 52, 5, 4)
    paint(
        paper,
        [(0, "#ffffff"), (0.66, "#f4faff"), (1, "#d4e5ef")],
        top=20,
        bottom=77,
        shadow=1.7,
        lift=2.2,
    )
    # The shorter second line makes the top leaf read as a document, not a deck of cards.
    for x, y, w, h, c in [(43, 36, 23, 4.4, "#183c57"), (43, 45, 14, 3.5, "#57778b")]:
        paint(card(x, y, w, h, h / 2, 4), [(0, c), (1, c)])
    if not tiny:
        for x, c in [(43, "#1479bf"), (50, "#57aecf"), (57, "#81cdc9")]:
            paint(card(x, 60, 5.5, 5.5, 1.4, 4), [(0, c), (1, c)])
    output = master.resize((size, size), Image.Resampling.LANCZOS)
    output.putalpha(output.getchannel("A").point(lambda a: 0 if a <= 1 else a))
    return output


def main() -> None:
    images = {size: icon(size) for size in SIZES}
    images[256].save(
        OUT / "design-folio.ico",
        sizes=[(s, s) for s in SIZES],
        append_images=list(images.values())[:-1],
    )


if __name__ == "__main__":
    main()
