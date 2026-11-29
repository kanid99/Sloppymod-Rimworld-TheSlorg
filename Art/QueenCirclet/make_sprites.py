# Turns the Blender renders into the game's 128px head-attachment textures, and makes a preview sheet.
#
#   python make_sprites.py <render_dir> <texture_dir> [preview.png] [old_texture_dir]
#
# Each render is downscaled to 128px and given a thin dark outline, so it reads at RimWorld's zoom like the
# rest of the game's art. The preview draws each facing on a stand-in head (same proportions as the
# Blender holdout, in the queen's skin colour) at 3x, optionally next to the old textures.

import sys

from PIL import Image, ImageChops, ImageDraw, ImageFilter

SIZE = 128
FACINGS = ("south", "east", "north")

# Must match circlet.py: 128px = ORTHO units, head half-widths, camera offset.
ORTHO = 2.286
HEAD_X, HEAD_Y, HEAD_Z = 0.50, 0.55, 0.60
CAMERA_Z = 0.10


def outline(img, color=(20, 16, 24, 255)):
    alpha = img.getchannel("A")
    solid = alpha.point(lambda a: 255 if a > 60 else 0)
    grown = solid.filter(ImageFilter.MaxFilter(3))
    ring = ImageChops.subtract(grown, solid)
    edge = Image.new("RGBA", img.size, color)
    edge.putalpha(ring.point(lambda a: 210 if a else 0))
    out = Image.new("RGBA", img.size)
    out.alpha_composite(edge)
    out.alpha_composite(img)
    return out


def make_textures(render_dir, texture_dir):
    for facing in FACINGS:
        img = Image.open(f"{render_dir}/circlet_{facing}.png").convert("RGBA")
        img = img.resize((SIZE, SIZE), Image.LANCZOS)
        img = outline(img)
        img.save(f"{texture_dir}/Slorg_QueenCrest_{facing}.png")
        print(facing, img.getbbox())


def stand_in(facing, scale):
    c = SIZE * scale
    px = SIZE / ORTHO * scale
    im = Image.new("RGBA", (c, c), (52, 58, 48, 255))
    d = ImageDraw.Draw(im)
    cx, cy = c / 2, c / 2 + CAMERA_Z * px
    d.rounded_rectangle([cx - 0.62 * px, cy + 0.45 * px, cx + 0.62 * px, c], int(0.2 * px), fill=(80, 62, 98, 255))
    hw = (HEAD_Y if facing == "east" else HEAD_X) * px
    hh = HEAD_Z * px
    d.ellipse([cx - hw, cy - hh, cx + hw, cy + hh], fill=(92, 70, 112, 255), outline=(20, 16, 24, 255), width=scale)
    if facing == "south":
        for ex in (-0.18, 0.18):
            d.ellipse([cx + ex * px - 0.05 * px, cy - 0.02 * px, cx + ex * px + 0.05 * px, cy + 0.08 * px], fill=(30, 30, 30, 255))
    elif facing == "east":
        d.ellipse([cx + 0.30 * px, cy - 0.02 * px, cx + 0.38 * px, cy + 0.08 * px], fill=(30, 30, 30, 255))
    return im


def frame(texture, facing, scale, draw_size=1.0):
    im = stand_in(facing, scale)
    s = int(SIZE * scale * draw_size)
    tex = texture.resize((s, s), Image.NEAREST if draw_size == 1.0 else Image.LANCZOS)
    c = SIZE * scale
    layer = Image.new("RGBA", (c, c))
    if s <= c:
        layer.alpha_composite(tex, ((c - s) // 2, (c - s) // 2))
    else:
        o = (s - c) // 2
        layer = tex.crop((o, o, o + c, o + c))
    im.alpha_composite(layer)
    return im


def preview(texture_dir, out_path, old_dir=None, scale=3):
    rows = []
    if old_dir:
        rows.append(("Before", old_dir))
    rows.append(("After", texture_dir))
    cell = SIZE * scale
    sheet = Image.new("RGBA", (len(FACINGS) * (cell + 10) + 10, len(rows) * (cell + 30) + 10), (30, 30, 30, 255))
    d = ImageDraw.Draw(sheet)
    for r, (label, directory) in enumerate(rows):
        y = 10 + r * (cell + 30)
        d.text((10, y), label, fill=(255, 255, 255, 255))
        for i, facing in enumerate(FACINGS):
            tex = Image.open(f"{directory}/Slorg_QueenCrest_{facing}.png").convert("RGBA")
            sheet.alpha_composite(frame(tex, facing, scale), (10 + i * (cell + 10), y + 18))
    sheet.save(out_path)


if __name__ == "__main__":
    render_dir, texture_dir = sys.argv[1], sys.argv[2]
    make_textures(render_dir, texture_dir)
    if len(sys.argv) > 3:
        preview(texture_dir, sys.argv[3], sys.argv[4] if len(sys.argv) > 4 else None)
