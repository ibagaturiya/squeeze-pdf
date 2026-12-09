"""Staged demo GIF: drag 2 PDFs onto the 'Squeeze' icon, then real app screenshots, then the results."""
import glob, os, sys
from PIL import Image, ImageDraw, ImageFont

ICON = sys.argv[1]            # app icon (.ico)
OUT = sys.argv[2]
FRAMES = sys.argv[3]       # folder with size.png and prog*.png (real app screenshots)
W, H = 640, 400
FONT = ImageFont.truetype(r"C:\Windows\Fonts\segoeui.ttf", 12)
FONT_B = ImageFont.truetype(r"C:\Windows\Fonts\seguisb.ttf", 15)

app = Image.open(ICON)
app.size = (256, 256)
app = app.convert("RGBA").resize((56, 56), Image.LANCZOS)
def window_shot(path):
    """A screenshot without the 2-3 px invisible border (it shows whatever is behind the window)."""
    im = Image.open(path).convert("RGB")
    return im.crop((3, 0, im.width - 3, im.height - 3))

def opaque(im):
    """False while the window is still fading in (half see-through: the screen behind would show)."""
    pts = [(20, im.height // 2), (im.width - 20, im.height // 2), (im.width // 2, im.height - 20)]
    return all(min(im.getpixel(p)) > 200 for p in pts)

size_win = window_shot(os.path.join(FRAMES, "size.png"))
prog = [window_shot(p) for p in sorted(glob.glob(os.path.join(FRAMES, "prog*.png")))]
prog = [p for p in prog if opaque(p)]
prog = prog[:: max(1, len(prog) // 14)]
assert opaque(size_win) and prog, "window screenshots not clean"

def background():
    im = Image.new("RGB", (W, H))
    d = ImageDraw.Draw(im)
    for y in range(H):  # calm blue-grey gradient like a desktop
        t = y / H
        d.line([(0, y), (W, y)], fill=(int(205 - 25 * t), int(215 - 25 * t), int(228 - 20 * t)))
    return im

def pdf_icon(label, small=False, green=False):
    w, h = 44, 56
    ic = Image.new("RGBA", (110, 100), (0, 0, 0, 0))
    d = ImageDraw.Draw(ic)
    x0 = (110 - w) // 2
    d.polygon([(x0, 2), (x0 + w - 12, 2), (x0 + w, 14), (x0 + w, 2 + h), (x0, 2 + h)], fill="white", outline=(150, 150, 150))
    d.polygon([(x0 + w - 12, 2), (x0 + w - 12, 14), (x0 + w, 14)], fill=(220, 220, 220), outline=(150, 150, 150))
    band = (60, 170, 90) if green else (210, 50, 45)
    d.rectangle([x0 + 4, 30, x0 + w - 4, 44], fill=band)
    d.text((x0 + w // 2, 37), "PDF", font=FONT, fill="white", anchor="mm")
    d.text((55, 72), label, font=FONT, fill=(20, 20, 20), anchor="mm")
    if small:
        d.text((55, 86), small, font=FONT, fill=(40, 120, 60), anchor="mm")
    return ic

def cursor(im, x, y):
    d = ImageDraw.Draw(im)
    pts = [(x, y), (x, y + 18), (x + 5, y + 14), (x + 9, y + 22), (x + 12, y + 21), (x + 8, y + 13), (x + 14, y + 13)]
    d.polygon(pts, fill="black", outline="white")

A_POS, B_POS, APP_POS = (40, 60), (40, 170), (470, 150)

def scene(cur=None, drag=None, sel=False, hover=False, results=False, win=None, key=False):
    im = background()
    d = ImageDraw.Draw(im)
    if sel:
        d.rectangle([30, 52, 160, 270], fill=(190, 210, 240), outline=(90, 140, 220))
    if not drag:
        for pos, name in ((A_POS, "Plan A.pdf"), (B_POS, "Plan B.pdf")):
            im.paste(p := pdf_icon(name), pos, p)
    if results:
        for pos, name in (((150, 60), "Plan A_small.pdf"), ((150, 170), "Plan B_small.pdf")):
            im.paste(p := pdf_icon(name, "4 MB", green=True), pos, p)
    if hover:
        d.rounded_rectangle([APP_POS[0] - 22, APP_POS[1] - 10, APP_POS[0] + 78, APP_POS[1] + 92], 6,
                            fill=(190, 210, 240), outline=(90, 140, 220))
    im.paste(app, APP_POS, app)
    d.text((APP_POS[0] + 28, APP_POS[1] + 72), "Squeeze", font=FONT, fill=(20, 20, 20), anchor="mm")
    if drag:  # ghost icons following the cursor
        gx, gy = drag
        for i, name in enumerate(("Plan A.pdf", "Plan B.pdf")):
            g = pdf_icon(name)
            g.putalpha(g.getchannel("A").point(lambda a: a * 0.6))
            im.paste(g, (gx - 50 + i * 12, gy - 40 + i * 12), g)
    if win is not None:
        s = 0.9
        w = win.resize((int(win.width * s), int(win.height * s)), Image.LANCZOS)
        shadow = Image.new("RGBA", (w.width + 16, w.height + 16), (0, 0, 0, 0))
        ImageDraw.Draw(shadow).rounded_rectangle([0, 0, w.width + 15, w.height + 15], 10, fill=(0, 0, 0, 50))
        x, y = (W - w.width) // 2, (H - w.height) // 2 - 6
        im.paste(shadow, (x - 6, y - 2), shadow)
        im.paste(w, (x, y))
    if key:
        d.rounded_rectangle([W // 2 - 42, H - 34, W // 2 + 42, H - 8], 6, fill="white", outline=(120, 120, 120))
        d.text((W // 2, H - 21), "Enter", font=FONT_B, fill=(30, 30, 30), anchor="mm")
    if cur:
        cursor(im, *cur)
    return im

frames, delays = [], []
def add(im, ms):
    frames.append(im); delays.append(ms)

def lerp(a, b, t):
    return (int(a[0] + (b[0] - a[0]) * t), int(a[1] + (b[1] - a[1]) * t))

add(scene(cur=(300, 330)), 700)
for i in range(1, 9):                      # move to the PDFs
    add(scene(cur=lerp((300, 330), (95, 120), i / 8)), 40)
add(scene(cur=(95, 120), sel=True), 400)   # both selected
for i in range(1, 15):                     # drag to the app icon
    c = lerp((95, 120), (500, 180), i / 14)
    add(scene(cur=c, drag=c, hover=i > 11), 45)
add(scene(cur=(500, 180), drag=(500, 180), hover=True), 300)
add(scene(cur=(500, 180), win=size_win), 900)                      # size box appears
add(scene(cur=(500, 180), win=size_win, key=True), 700)            # Enter
for p in prog:                                                     # real progress, red -> green
    add(scene(win=p), 160)
add(scene(results=True), 2600)                                     # the two small files next to the originals

frames = [f.convert("P", palette=Image.ADAPTIVE, colors=128) for f in frames]
frames[0].save(OUT, save_all=True, append_images=frames[1:], duration=delays, loop=0, optimize=True)
print(OUT, round(os.path.getsize(OUT) / 1024), "KB,", len(frames), "frames,", sum(delays) / 1000, "s")
