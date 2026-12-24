"""Where everything that strikes is, frame by frame: written to contact.json. Run by build.py after the clips."""
def hook_points(q):
    g, u, f = m_(HOLD, q), m_(UP_, q), m_(FORE_, q)
    mid = g + u * .215 + f * .205
    return [mid + (f * cos(radians(a)) + u * sin(radians(a))) * .255 for a in range(150, -20, -12)]
TIPS = {"top": ("pole", [bow(a, CRESCENT + .035) for a in range(170, -45, -15)]), "foot": ("pole", [HOLD - UP_ * (POLE_DOWN + .075)]), "lamp": ("lamp", [LINK - Z * (LINKS + LAMP_TALL * k) for k in (.45, .85)]),
        "hook_r": ("hook_r", hook_points(1)), "hook_l": ("hook_l", hook_points(-1))}
def where(clip, tip, f):
    """The part's furthest point from him at a frame: [to his right, ahead, up], how far, which way (0 ahead, + to his right)."""
    bone, points = TIPS[tip]
    p = max((TRACK[clip][f][bone] @ q for q in points), key=lambda p: math.hypot(p.x, p.y))
    return p, math.hypot(p.x, p.y) + (.10 if tip == "lamp" else 0), math.degrees(math.atan2(p.x, p.y))
def measured():
    book = {}
    for clip, shown in TRACK.items():
        e = book[clip] = dict(frames=len(shown) - 1, seconds=round((len(shown) - 1) / 30, 3), loop=clip in LOOPS)
        if clip in SPEED:
            e["metres_per_second"] = SPEED[clip]
        if clip in CHANGE:
            e["change"] = CHANGE[clip]
        if clip in NOTE:
            e["note"] = NOTE[clip]
        for h in HITS.get(clip, []):
            h = dict(h)
            f0, f1 = h["frames"]
            tips = {"hook": [t for t in ("hook_r", "hook_l") if t in h["bone"]]}.get(h["tip"], [h["tip"]]) if h.get("tip") else []
            at = [where(clip, t, f) for t in tips for f in range(f0, min(f1, len(shown) - 1) + 1)]
            if at:
                h.setdefault("reach", round(max(a[1] for a in at), 2))
                h["height"] = [round(min(a[0].z for a in at), 2), round(max(a[0].z for a in at), 2)]
                h["from_degrees"], h["to_degrees"] = round(at[0][2]), round(at[-1][2])
            h["frames"] = [f0, f1]
            e.setdefault("hits", []).append(h)
        if clip in ("Swing", "SwingBack", "Drop"):
            e["lantern_path"] = [[round(c, 3) for c in where(clip, "lamp", f)[0]] for f in range(len(shown))]
    return dict(about="Lantern Keeper. 30 frames a second, frames count from 0. Metres; [to his right, ahead, up] from the spot between his feet. Reach is the furthest the part gets from that spot while it counts. Degrees: 0 ahead, + to his right.",
                weak_spot=dict(bone="heart", open_when="the flaps of the cloak (flap_r, flap_l) lie open", radius=.45), crown_pieces=[f"crown_{i}" for i in range(1, 7)], standing_height=1.98,
                looks={k: list(v) for k, v in LOOKS.items()}, clips=book)
def table(clip, *tips):
    for f in range(len(TRACK[clip])):
        print("AT", clip, f, *(f"{t}: {where(clip, t, f)[1]:.2f} m {where(clip, t, f)[2]:+.0f} deg z {where(clip, t, f)[0].z:.2f} |" for t in tips))
book = measured()
(ROOT / "contact.json").write_text(json.dumps(book, indent=1) + "\n", encoding="utf-8")
for c, e in book["clips"].items():
    for h in e.get("hits", []):
        print("HIT", c, h["frames"], h["what"], "reach", h.get("reach"), "height", h.get("height"), "from", h.get("from_degrees"), "to", h.get("to_degrees"))
if "table" in sys.argv:
    for c, t in (("Swing", ("top", "lamp")), ("SwingBack", ("top", "lamp")), ("Drop", ("top", "lamp")), ("Prod", ("foot",)), ("Dance", ("hook_r", "hook_l")), ("Flail", ("lamp",))):
        table(c, *t)
