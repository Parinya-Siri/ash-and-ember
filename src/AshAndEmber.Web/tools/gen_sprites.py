"""Generates all pixel-art assets for Lumina Knight into assets/sprites/.
Cute FF1-4 inspired chibi pixel style, bright colors. Deterministic output.
"""
import os
from PIL import Image, ImageDraw

OUT = os.path.join(os.path.dirname(__file__), "..", "wwwroot", "images")
os.makedirs(OUT, exist_ok=True)

# ---------- palette ----------
P = {
    ".": (0, 0, 0, 0),          # transparent
    "k": (30, 24, 38, 255),     # outline dark
    "w": (250, 248, 245, 255),  # white
    "s": (255, 214, 170, 255),  # skin
    "S": (235, 180, 140, 255),  # skin shadow
    "h": (122, 76, 44, 255),    # brown hair
    "H": (168, 108, 60, 255),   # light brown hair
    "r": (232, 84, 84, 255),    # red
    "R": (176, 48, 60, 255),    # dark red
    "b": (84, 140, 232, 255),   # blue
    "B": (48, 88, 176, 255),    # dark blue
    "l": (140, 208, 250, 255),  # light blue
    "g": (96, 200, 120, 255),   # green
    "G": (52, 148, 84, 255),    # dark green
    "y": (250, 208, 84, 255),   # yellow
    "Y": (214, 156, 44, 255),   # dark yellow / gold
    "o": (244, 148, 64, 255),   # orange
    "p": (176, 108, 224, 255),  # purple
    "P": (120, 64, 168, 255),   # dark purple
    "m": (150, 106, 70, 255),   # brown
    "M": (104, 70, 44, 255),    # dark brown
    "d": (96, 96, 112, 255),    # dark gray
    "D": (60, 60, 76, 255),     # darker gray
    "L": (176, 176, 192, 255),  # light gray
    "c": (120, 232, 220, 255),  # cyan
    "e": (255, 150, 190, 255),  # pink
    "n": (40, 36, 52, 255),     # near black
    "t": (64, 214, 168, 255),   # teal
    "f": (255, 240, 200, 255),  # cream
}


def canvas(w, h):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    return img, ImageDraw.Draw(img)


def px(draw, x, y, c, w=1, h=1):
    draw.rectangle([x, y, x + w - 1, y + h - 1], fill=P[c] if isinstance(c, str) else c)


def rect(draw, x, y, w, h, c, outline=None):
    if outline:
        px(draw, x - 1, y - 1, outline, w + 2, 1)
        px(draw, x - 1, y + h, outline, w + 2, 1)
        px(draw, x - 1, y, outline, 1, h)
        px(draw, x + w, y, outline, 1, h)
    px(draw, x, y, c, w, h)


def ellipse(draw, x, y, w, h, c, outline=None):
    if outline:
        draw.ellipse([x - 1, y - 1, x + w, y + h], fill=P[outline] if isinstance(outline, str) else outline)
    draw.ellipse([x, y, x + w - 1, y + h - 1], fill=P[c] if isinstance(c, str) else c)


def save(img, name, scale=2):
    img = img.resize((img.width * scale, img.height * scale), Image.NEAREST)
    img.save(os.path.join(OUT, name + ".png"))
    print("wrote", name, img.size)


def grid_map(rows, scale=2, name=None):
    h = len(rows)
    w = max(len(r) for r in rows)
    img, draw = canvas(w, h)
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch != ".":
                px(draw, x, y, ch)
    if name:
        save(img, name, scale)
    return img


# =====================================================================
# HEROES (16x16 grid -> 32x32)
# =====================================================================

def hero(name, hair, tunic, tunic2, weapon, helmet=None, cape=None):
    rows = [
        "................",
        "................",
        ".....kkkkk......",
        "....khhhhhk.....",
        "...khhhhhhhk....",
        "...ksssssssk....",
        "...ksksssksk....",
        "...ksskkkssk....",
        "....ksssssk.....",
        "...ktttttttk....",
        "..ktt2tttt2tk...",
        "..kstttttttsk...",
        "..ktttttttttk...",
        "...ktt...ttk....",
        "...kmk...kmk....",
        "...kkk...kkk....",
    ]
    # substitute colors
    rep = {"h": hair, "t": tunic, "2": tunic2, "m": "M", "s": "s", "k": "k"}
    rows = ["".join(rep.get(c, c) for c in r) for r in rows]
    img, draw = canvas(16, 16)
    # body from map
    for y, row in enumerate(rows):
        for x, ch in enumerate(row):
            if ch != ".":
                px(draw, x, y, ch)
    # helmet overlay
    if helmet:
        rect(draw, 3, 2, 10, 3, helmet, outline="k")
        px(draw, 7, 1, helmet)
        px(draw, 6, 0, "y"); px(draw, 7, 0, "y"); px(draw, 8, 0, "y")
    # cape behind (left side)
    if cape:
        for y in range(9, 14):
            px(draw, 2, y, cape)
    # weapon on right
    if weapon == "sword":
        px(draw, 13, 4, "L", 1, 7)
        px(draw, 13, 3, "w")
        px(draw, 12, 10, "Y", 3, 1)
        px(draw, 13, 11, "M", 1, 2)
    elif weapon == "axe":
        px(draw, 13, 4, "M", 1, 9)
        rect(draw, 11, 4, 3, 4, "L", outline="k")
    elif weapon == "staff":
        px(draw, 13, 3, "M", 1, 11)
        ellipse(draw, 12, 1, 3, 3, "c", outline="k")
    elif weapon == "scepter":
        px(draw, 13, 5, "Y", 1, 9)
        px(draw, 12, 3, "y", 3, 3)
        px(draw, 13, 4, "w")
    elif weapon == "spear":
        px(draw, 13, 1, "L", 1, 12)
        px(draw, 13, 0, "w")
        px(draw, 12, 1, "w")
    elif weapon == "mace":
        px(draw, 13, 6, "M", 1, 7)
        rect(draw, 12, 3, 3, 3, "d", outline="k")
    # shield on left for knight type
    if weapon == "sword" and hair == "L":
        rect(draw, 1, 9, 3, 5, "b", outline="k")
        px(draw, 2, 11, "y")
    save(img, name, 2)


hero("hero_squire", "h", "b", "B", "sword")
hero("hero_knight", "L", "L", "d", "sword", helmet="L")
hero("hero_mage", "y", "p", "P", "staff")
hero("hero_cleric", "H", "w", "y", "scepter")
hero("hero_dragoon", "r", "r", "R", "spear", helmet="R")

# =====================================================================
# ENEMIES
# =====================================================================

def slime(name, body, dark, eye="k"):
    img, draw = canvas(16, 16)
    ellipse(draw, 3, 6, 10, 8, body, outline="k")
    ellipse(draw, 5, 4, 6, 4, body, outline="k")
    px(draw, 5, 6, "w"); px(draw, 6, 5, "w")
    px(draw, 6, 9, eye); px(draw, 9, 9, eye)
    px(draw, 7, 11, eye, 2, 1)
    px(draw, 4, 12, dark, 8, 1)
    save(img, name, 2)


slime("enemy_slime_blue", "l", "b")
slime("enemy_slime_red", "r", "R")
slime("enemy_slime_green", "g", "G")


def bat(name):
    img, draw = canvas(16, 16)
    # wings
    for i, (x, y) in enumerate([(1, 5), (2, 5), (12, 5), (13, 5)]):
        px(draw, x, y, "P")
    px(draw, 2, 6, "P", 2, 1); px(draw, 12, 6, "P", 2, 1)
    px(draw, 3, 6, "p"); px(draw, 12, 7, "p")
    ellipse(draw, 5, 5, 6, 7, "p", outline="k")
    px(draw, 5, 3, "P"); px(draw, 10, 3, "P")  # ears
    px(draw, 6, 7, "y"); px(draw, 9, 7, "y")   # eyes
    px(draw, 7, 10, "w", 2, 1)                  # fangs
    save(img, name, 2)


bat("enemy_bat")


def skeleton(name):
    img, draw = canvas(16, 16)
    ellipse(draw, 5, 2, 6, 6, "w", outline="k")
    px(draw, 6, 4, "n"); px(draw, 9, 4, "n")
    px(draw, 7, 6, "n", 2, 1)
    rect(draw, 7, 8, 2, 4, "w", outline="k")   # spine
    rect(draw, 5, 9, 6, 1, "w")                 # ribs
    rect(draw, 5, 11, 6, 1, "w")
    px(draw, 4, 9, "w", 1, 3); px(draw, 11, 9, "w", 1, 3)  # arms
    px(draw, 6, 13, "w", 1, 2); px(draw, 9, 13, "w", 1, 2) # legs
    px(draw, 12, 6, "L", 1, 6)                  # rusty sword
    px(draw, 11, 6, "Y", 3, 1)
    save(img, name, 2)


skeleton("enemy_skeleton")


def ghost(name, body="c"):
    img, draw = canvas(16, 16)
    ellipse(draw, 4, 2, 8, 7, body, outline="k")
    rect(draw, 4, 6, 8, 6, body)
    for x in range(4, 12, 2):
        px(draw, x, 12, body); px(draw, x + 1, 13, body)
    px(draw, 6, 5, "n"); px(draw, 9, 5, "n")
    px(draw, 7, 8, "n", 2, 2)
    px(draw, 5, 4, "w")
    save(img, name, 2)


ghost("enemy_ghost")


def mushroom(name):
    img, draw = canvas(16, 16)
    ellipse(draw, 2, 3, 12, 6, "r", outline="k")
    px(draw, 4, 5, "w", 2, 1); px(draw, 9, 4, "w", 2, 2); px(draw, 11, 6, "w")
    rect(draw, 5, 9, 6, 5, "f", outline="k")
    px(draw, 6, 11, "n"); px(draw, 9, 11, "n")
    px(draw, 7, 12, "e", 2, 1)
    save(img, name, 2)


mushroom("enemy_mushroom")


def golem(name):
    img, draw = canvas(16, 16)
    rect(draw, 4, 2, 8, 5, "d", outline="k")     # head
    px(draw, 6, 4, "o"); px(draw, 9, 4, "o")     # eyes
    rect(draw, 3, 7, 10, 6, "D", outline="k")    # body
    px(draw, 7, 9, "c", 2, 2)                    # core
    rect(draw, 1, 8, 2, 4, "d", outline="k")     # arms
    rect(draw, 13, 8, 2, 4, "d", outline="k")
    rect(draw, 4, 13, 3, 2, "d", outline="k")    # legs
    rect(draw, 9, 13, 3, 2, "d", outline="k")
    save(img, name, 2)


golem("enemy_golem")


def wolf(name):
    img, draw = canvas(16, 16)
    ellipse(draw, 3, 7, 9, 5, "d", outline="k")   # body
    ellipse(draw, 9, 3, 5, 5, "d", outline="k")   # head
    px(draw, 10, 2, "d"); px(draw, 13, 2, "d")    # ears
    px(draw, 11, 5, "y"); px(draw, 13, 5, "y")    # eyes
    px(draw, 14, 7, "w", 1, 1)                    # fang
    px(draw, 4, 12, "D", 1, 3); px(draw, 7, 12, "D", 1, 3); px(draw, 10, 12, "D", 1, 3)
    px(draw, 1, 6, "D", 2, 3)                     # tail
    save(img, name, 2)


wolf("enemy_wolf")


def imp(name):
    img, draw = canvas(16, 16)
    ellipse(draw, 5, 5, 6, 6, "R", outline="k")
    px(draw, 4, 3, "R"); px(draw, 11, 3, "R")     # horns
    px(draw, 6, 7, "y"); px(draw, 9, 7, "y")
    px(draw, 7, 9, "w", 2, 1)
    rect(draw, 6, 11, 4, 3, "R", outline="k")
    px(draw, 3, 8, "R", 2, 1); px(draw, 11, 8, "R", 2, 1)  # arms
    px(draw, 12, 11, "R", 2, 1); px(draw, 13, 10, "R")     # tail
    save(img, name, 2)


imp("enemy_imp")


def spider(name):
    img, draw = canvas(16, 16)
    ellipse(draw, 5, 6, 7, 6, "P", outline="k")
    ellipse(draw, 6, 3, 4, 3, "P", outline="k")
    px(draw, 6, 4, "r"); px(draw, 9, 4, "r")
    for y in (7, 9, 11):
        px(draw, 2, y, "n", 3, 1); px(draw, 11, y, "n", 3, 1)
    px(draw, 7, 8, "e"); px(draw, 8, 8, "e")
    save(img, name, 2)


spider("enemy_spider")


def knight_enemy(name):
    img, draw = canvas(16, 16)
    rect(draw, 5, 2, 6, 5, "d", outline="k")      # helm
    px(draw, 6, 4, "r"); px(draw, 9, 4, "r")      # glowing eyes
    px(draw, 7, 0, "r"); px(draw, 8, 1, "R")      # plume
    rect(draw, 4, 7, 8, 6, "D", outline="k")
    px(draw, 7, 9, "r", 2, 2)
    px(draw, 2, 8, "d", 2, 5)                      # shield arm
    rect(draw, 1, 8, 2, 5, "d", outline="k")
    px(draw, 13, 5, "L", 1, 8)                     # sword
    px(draw, 12, 8, "Y", 3, 1)
    px(draw, 5, 13, "d", 2, 2); px(draw, 9, 13, "d", 2, 2)
    save(img, name, 2)


knight_enemy("enemy_dark_knight")


def dragon(name):
    img, draw = canvas(24, 24)
    # wings
    for i in range(6):
        px(draw, 2 + i, 4 + i, "R")
        px(draw, 21 - i, 4 + i, "R")
    px(draw, 2, 4, "r", 6, 1); px(draw, 16, 4, "r", 6, 1)
    # body
    ellipse(draw, 7, 8, 10, 10, "r", outline="k")
    ellipse(draw, 9, 12, 6, 5, "y")
    # head
    ellipse(draw, 8, 3, 8, 6, "r", outline="k")
    px(draw, 9, 5, "y"); px(draw, 13, 5, "y")     # eyes
    px(draw, 8, 1, "Y"); px(draw, 15, 1, "Y")      # horns
    px(draw, 10, 8, "w", 1, 2); px(draw, 13, 8, "w", 1, 2)  # fangs
    # legs & tail
    px(draw, 8, 18, "R", 2, 3); px(draw, 14, 18, "R", 2, 3)
    px(draw, 17, 15, "r", 4, 2); px(draw, 20, 13, "r", 2, 3)
    save(img, name, 2)


dragon("enemy_boss_dragon")


def boss_knight(name):
    img, draw = canvas(24, 24)
    rect(draw, 8, 2, 8, 7, "n", outline="k")       # helm
    px(draw, 9, 5, "p"); px(draw, 13, 5, "p")      # eyes
    px(draw, 7, 0, "P", 2, 3); px(draw, 15, 0, "P", 2, 3)  # horns
    rect(draw, 6, 9, 12, 9, "D", outline="k")
    ellipse(draw, 10, 11, 4, 4, "p", outline="k")  # core
    px(draw, 11, 12, "w", 2, 2)
    rect(draw, 2, 10, 4, 7, "n", outline="k")      # pauldrons
    rect(draw, 18, 10, 4, 7, "n", outline="k")
    px(draw, 20, 4, "P", 2, 14)                    # greatsword
    px(draw, 18, 10, "Y", 6, 2)
    px(draw, 19, 2, "w", 4, 3)
    px(draw, 8, 18, "n", 3, 4); px(draw, 13, 18, "n", 3, 4)
    save(img, name, 2)


boss_knight("enemy_boss_knight")


def boss_crystal(name):
    img, draw = canvas(24, 24)
    # crystal cluster
    for (x, y, w, h, c) in [(10, 2, 4, 14, "c"), (5, 7, 4, 9, "l"), (15, 6, 4, 10, "l"),
                             (2, 11, 3, 5, "b"), (19, 10, 3, 6, "b")]:
        # diamond-ish
        rect(draw, x, y + 2, w, h - 4, c, outline="k")
        px(draw, x + 1, y, c); px(draw, x + w - 2, y, c)
        px(draw, x + 1, y + h - 1, c); px(draw, x + w - 2, y + h - 1, c)
        px(draw, x + 1, y + 3, "w")
    ellipse(draw, 8, 16, 8, 5, "p", outline="k")   # base
    px(draw, 10, 8, "w"); px(draw, 11, 7, "w")
    save(img, name, 2)


boss_crystal("enemy_boss_crystal")


def companion_archer(name):
    img, draw = canvas(16, 16)
    ellipse(draw, 5, 3, 6, 5, "g", outline="k")    # hood
    rect(draw, 6, 5, 4, 3, "s")
    px(draw, 6, 6, "n"); px(draw, 9, 6, "n")
    rect(draw, 5, 8, 6, 5, "G", outline="k")
    px(draw, 12, 3, "M", 1, 10)                    # bow
    px(draw, 13, 4, "M"); px(draw, 13, 11, "M"); px(draw, 12, 7, "w", 1, 3)
    px(draw, 6, 13, "G", 1, 2); px(draw, 9, 13, "G", 1, 2)
    save(img, name, 2)


companion_archer("comp_archer")


def companion_cleric(name):
    img, draw = canvas(16, 16)
    ellipse(draw, 5, 3, 6, 5, "H", outline="k")
    rect(draw, 6, 5, 4, 3, "s")
    px(draw, 6, 6, "n"); px(draw, 9, 6, "n")
    rect(draw, 4, 8, 8, 6, "w", outline="k")
    px(draw, 7, 9, "y", 2, 4); px(draw, 6, 10, "y", 4, 2)  # cross
    px(draw, 12, 6, "Y", 1, 8)                     # staff
    px(draw, 11, 4, "y", 3, 2)
    save(img, name, 2)


companion_cleric("comp_cleric")


def companion_tank(name):
    img, draw = canvas(16, 16)
    rect(draw, 5, 2, 6, 5, "L", outline="k")
    px(draw, 6, 4, "n", 1, 1); px(draw, 9, 4, "n", 1, 1)
    px(draw, 7, 0, "b"); px(draw, 8, 1, "b")
    rect(draw, 4, 7, 8, 6, "B", outline="k")
    rect(draw, 1, 8, 3, 6, "L", outline="k")       # big shield
    px(draw, 2, 10, "y")
    px(draw, 12, 7, "L", 2, 5)
    px(draw, 5, 13, "B", 2, 2); px(draw, 9, 13, "B", 2, 2)
    save(img, name, 2)


companion_tank("comp_tank")

# =====================================================================
# NODE / UI ICONS (16x16, scale 2 -> 32)
# =====================================================================

def icon_sword(name="icon_sword"):
    img, draw = canvas(16, 16)
    for i in range(8):
        px(draw, 11 - i, 3 + i, "L")
    px(draw, 12, 2, "w"); px(draw, 13, 2, "w"); px(draw, 13, 3, "w")
    px(draw, 4, 9, "Y", 4, 2)
    px(draw, 3, 11, "M", 2, 3)
    px(draw, 2, 13, "Y")
    save(img, name, 2)


icon_sword()


def icon_shield(name="icon_shield"):
    img, draw = canvas(16, 16)
    rect(draw, 3, 2, 10, 8, "b", outline="k")
    px(draw, 4, 10, "b", 8, 1)
    px(draw, 5, 11, "b", 6, 1); px(draw, 6, 12, "b", 4, 1); px(draw, 7, 13, "b", 2, 1)
    px(draw, 7, 4, "y", 2, 6); px(draw, 5, 6, "y", 6, 2)
    save(img, name, 2)


icon_shield()


def icon_fire(name="icon_fire"):
    img, draw = canvas(16, 16)
    px(draw, 7, 2, "o"); px(draw, 8, 3, "o")
    ellipse(draw, 5, 5, 6, 8, "o", outline="k")
    ellipse(draw, 6, 8, 4, 5, "y")
    px(draw, 7, 10, "w", 2, 2)
    save(img, name, 2)


icon_fire()


def icon_heart(name="icon_heart"):
    img, draw = canvas(16, 16)
    ellipse(draw, 3, 4, 5, 5, "r", outline="k")
    ellipse(draw, 8, 4, 5, 5, "r", outline="k")
    px(draw, 4, 8, "r", 8, 2)
    px(draw, 5, 10, "r", 6, 1); px(draw, 6, 11, "r", 4, 1); px(draw, 7, 12, "r", 2, 1)
    px(draw, 5, 5, "e", 2, 2)
    save(img, name, 2)


icon_heart()


def icon_coin(name="icon_coin"):
    img, draw = canvas(16, 16)
    ellipse(draw, 3, 3, 10, 10, "y", outline="k")
    ellipse(draw, 5, 5, 6, 6, "Y")
    px(draw, 7, 6, "y", 2, 4)
    px(draw, 5, 4, "w", 2, 1)
    save(img, name, 2)


icon_coin()


def icon_star(name="icon_star"):
    img, draw = canvas(16, 16)
    px(draw, 7, 2, "y", 2, 12)
    px(draw, 2, 7, "y", 12, 2)
    px(draw, 4, 4, "y", 2, 2); px(draw, 10, 4, "y", 2, 2)
    px(draw, 4, 10, "y", 2, 2); px(draw, 10, 10, "y", 2, 2)
    px(draw, 7, 6, "w", 2, 4); px(draw, 5, 7, "w", 6, 2)
    save(img, name, 2)


icon_star()


def icon_skull(name="icon_skull"):
    img, draw = canvas(16, 16)
    ellipse(draw, 4, 3, 8, 7, "w", outline="k")
    rect(draw, 5, 10, 6, 3, "w", outline="k")
    px(draw, 5, 6, "n", 2, 2); px(draw, 9, 6, "n", 2, 2)
    px(draw, 7, 9, "n", 2, 1)
    px(draw, 6, 11, "n"); px(draw, 8, 11, "n"); px(draw, 10, 11, "n")
    save(img, name, 2)


icon_skull()


def icon_question(name="icon_question"):
    img, draw = canvas(16, 16)
    px(draw, 5, 3, "c", 6, 2)
    px(draw, 4, 4, "c", 2, 3); px(draw, 10, 4, "c", 2, 2)
    px(draw, 8, 7, "c", 2, 2); px(draw, 7, 8, "c", 2, 1)
    px(draw, 7, 11, "c", 2, 2)
    save(img, name, 2)


icon_question()


def icon_shop(name="icon_shop"):
    img, draw = canvas(16, 16)
    rect(draw, 2, 6, 12, 8, "m", outline="k")
    px(draw, 2, 4, "r", 12, 2)
    for x in range(2, 14, 4):
        px(draw, x, 4, "w", 2, 2)
    rect(draw, 6, 9, 4, 5, "Y", outline="k")
    px(draw, 8, 11, "k")
    save(img, name, 2)


icon_shop()


def icon_camp(name="icon_camp"):
    img, draw = canvas(16, 16)
    px(draw, 3, 12, "M", 10, 2)
    px(draw, 5, 10, "M", 6, 2)
    ellipse(draw, 5, 4, 6, 7, "o", outline="k")
    ellipse(draw, 6, 7, 4, 4, "y")
    px(draw, 7, 8, "w", 2, 2)
    save(img, name, 2)


icon_camp()


def icon_chest(name="icon_chest"):
    img, draw = canvas(16, 16)
    rect(draw, 2, 5, 12, 8, "m", outline="k")
    rect(draw, 2, 3, 12, 3, "H", outline="k")
    px(draw, 2, 6, "Y", 12, 1)
    rect(draw, 6, 6, 4, 4, "y", outline="k")
    px(draw, 7, 8, "k")
    save(img, name, 2)


icon_chest()


def icon_crown(name="icon_crown"):
    img, draw = canvas(16, 16)
    px(draw, 2, 6, "y", 12, 6)
    px(draw, 2, 4, "y", 2, 3); px(draw, 7, 3, "y", 2, 4); px(draw, 12, 4, "y", 2, 3)
    px(draw, 3, 5, "r"); px(draw, 8, 4, "c"); px(draw, 12, 5, "r")
    px(draw, 2, 10, "Y", 12, 1)
    save(img, name, 2)


icon_crown()


def icon_potion(name="icon_potion"):
    img, draw = canvas(16, 16)
    rect(draw, 6, 2, 4, 2, "L", outline="k")
    px(draw, 5, 4, "L", 6, 3)
    ellipse(draw, 4, 6, 8, 8, "t", outline="k")
    px(draw, 6, 9, "w", 2, 2)
    save(img, name, 2)


icon_potion()


def icon_book(name="icon_book"):
    img, draw = canvas(16, 16)
    rect(draw, 3, 3, 10, 11, "B", outline="k")
    rect(draw, 4, 4, 8, 9, "w")
    px(draw, 7, 4, "Y", 2, 9)
    px(draw, 5, 6, "d", 2, 1); px(draw, 9, 6, "d", 2, 1)
    px(draw, 5, 8, "d", 2, 1); px(draw, 9, 8, "d", 2, 1)
    save(img, name, 2)


icon_book()


def icon_elixir(name="icon_elixir"):
    img, draw = canvas(16, 16)
    rect(draw, 6, 1, 4, 3, "L", outline="k")
    ellipse(draw, 3, 4, 10, 10, "e", outline="k")
    px(draw, 6, 7, "w", 2, 3); px(draw, 5, 8, "w", 4, 1)
    save(img, name, 2)


icon_elixir()


def icon_boot(name="icon_boot"):
    img, draw = canvas(16, 16)
    rect(draw, 5, 3, 5, 8, "M", outline="k")
    rect(draw, 5, 11, 9, 3, "m", outline="k")
    px(draw, 6, 4, "H", 3, 2)
    save(img, name, 2)


icon_boot()


def icon_spear(name="icon_spear"):
    img, draw = canvas(16, 16)
    for i in range(9):
        px(draw, 4 + i, 12 - i, "M")
    px(draw, 12, 2, "L", 2, 3)
    px(draw, 13, 1, "w")
    px(draw, 11, 3, "w")
    px(draw, 3, 12, "Y", 3, 2)
    save(img, name, 2)


icon_spear()


def icon_ghost(name="icon_ghost"):
    img, draw = canvas(16, 16)
    ellipse(draw, 4, 2, 8, 8, "c", outline="k")
    rect(draw, 4, 6, 8, 6, "c")
    for x in range(4, 12, 2):
        px(draw, x, 12, "c")
    px(draw, 6, 5, "n"); px(draw, 9, 5, "n")
    px(draw, 7, 8, "n", 2, 2)
    save(img, name, 2)


icon_ghost()


def icon_ring(name="icon_ring"):
    img, draw = canvas(16, 16)
    ellipse(draw, 4, 6, 8, 8, "y", outline="k")
    ellipse(draw, 6, 8, 4, 4, (0, 0, 0, 0))
    px(draw, 6, 3, "c", 4, 3)
    px(draw, 7, 2, "w", 2, 1)
    save(img, name, 2)


icon_ring()

# fix ring hole (transparent center) - redraw properly
img, draw = canvas(16, 16)
ellipse(draw, 4, 6, 8, 8, "y", outline="k")
for y in range(8, 12):
    for x in range(6, 10):
        px(draw, x, y, ".")
px(draw, 6, 3, "c", 4, 3)
px(draw, 7, 2, "w", 2, 1)
save(img, "icon_ring", 2)

# =====================================================================
# TILE + BACKGROUND
# =====================================================================

def floor_tile(name="tile_floor"):
    img, draw = canvas(32, 32)
    base = (58, 52, 78)
    draw.rectangle([0, 0, 31, 31], fill=base + (255,))
    import random
    rnd = random.Random(42)
    for _ in range(60):
        x, y = rnd.randrange(32), rnd.randrange(32)
        shade = rnd.choice([(70, 63, 94), (50, 45, 68), (64, 58, 86)])
        draw.rectangle([x, y, x + rnd.randrange(1, 3), y], fill=shade + (255,))
    # brick lines
    line = (44, 39, 60, 255)
    draw.line([0, 15, 31, 15], fill=line)
    draw.line([0, 31, 31, 31], fill=line)
    draw.line([15, 0, 15, 15], fill=line)
    draw.line([7, 16, 7, 31], fill=line)
    draw.line([23, 16, 23, 31], fill=line)
    img.save(os.path.join(OUT, name + ".png"))
    print("wrote", name, img.size)


floor_tile()

# simple 1px icons at native size for UI buttons (reuse same pngs)
print("ALL SPRITES DONE ->", os.path.abspath(OUT))
