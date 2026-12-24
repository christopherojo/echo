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
def speed_of(clip, tip, f):
    return (where(clip, tip, f)[0] - where(clip, tip, f - 1)[0]).length * 30
def passes(clip, tip, f0, f1):
    """When the part goes through the line straight ahead of him; one that doesn't cross it counts where it reaches furthest."""
    a = [where(clip, tip, f)[2] for f in range(f0, f1 + 1)]
    for i in range(len(a) - 1):
        if a[i] * a[i + 1] <= 0 and abs(a[i] - a[i + 1]) < 120 and abs(a[i] - a[i + 1]) > 12:
            return f0 + i + a[i] / (a[i] - a[i + 1])
    return float(max(range(f0, f1 + 1), key=lambda f: where(clip, tip, f)[1]))
def released_at(clip, tip, f0, f1):
    """The end of the wind-up: going back from the hit, the last frame at which the part was still slow."""
    top_ = max(speed_of(clip, tip, f) for f in range(max(1, f0), f1 + 1))
    f = f0
    while f > 1 and speed_of(clip, tip, f) > .30 * top_:
        f -= 1
    return f
# Where nothing of him strikes, or the game moves it: by hand. (end of the wind-up, the moment)
BY_HAND = {"Shut": (35, 36), "Both": (27, 30), "Snatch": (17, 20), "Bind": (41, 43), "LightLamp": (33, 36), "Grasp": (27, 95)}
# He can be struck and can act again: before the clip's end, where it only settles.
FREE = {"Swing": 48, "SwingBack": 43, "Drop": 52, "Prod": 28, "Shut": 56, "Both": 52, "Dance": 70, "Snatch": 39, "Bind": 55, "LightLamp": 47, "Grasp": 117, "Flail": 78}
def times_of(clips):
    """The seconds stand apart from the clips, in a block of their own: docs/gameplay/old-capital/keeper/check.cjs compares the clips word for word."""
    out = {}
    for clip, e in clips.items():
        t = {"hits": [dict(what=h["what"], **{k: h.pop(k) for k in ("windup_end", "passes", "from_to") if k in h}) for h in e.get("hits", [])]}
        if "recovery_end" in e:
            t["recovery_end"] = e.pop("recovery_end")
        if t["hits"]:
            out[clip] = t
    return out
def measured():
    book = {}
    for clip, shown in TRACK.items():
        e = book[clip] = dict(frames=len(shown) - 1, seconds=round((len(shown) - 1) / 30, 3), loop=clip in LOOPS)
        if clip in SPEED:
            e["metres_per_second"] = SPEED[clip]
        if clip in SIDEWAYS:
            e["way"] = SIDEWAYS[clip]
        if clip in TURNS:
            e["degrees_per_second"] = TURNS[clip]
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
            if clip in BY_HAND and not (clip == "Grasp" and f0 < 90):
                h["windup_end"], h["passes"] = (round(x / 30, 3) for x in BY_HAND[clip])
            elif tips and clip != "Beam":
                h["windup_end"], h["passes"] = round(min(released_at(clip, t, f0, f1) for t in tips) / 30, 3), round(sum(passes(clip, t, f0, min(f1, len(shown) - 1)) for t in tips) / len(tips) / 30, 3)
            h["from_to"] = [round(f0 / 30, 3), round(f1 / 30, 3)]
            e.setdefault("hits", []).append(h)
        if clip in FREE:
            e["recovery_end"] = round(FREE[clip] / 30, 3)
        if clip in ("Swing", "SwingBack", "Drop"):
            e["lantern_path"] = [[round(c, 3) for c in where(clip, "lamp", f)[0]] for f in range(len(shown))]
    return dict(about="Lantern Keeper. 30 frames a second, frames count from 0. Metres; [to his right, ahead, up] from the spot between his feet. Reach is the furthest the part gets from that spot while it counts. Degrees: 0 ahead, + to his right. times: the same moments in seconds: windup_end (the part begins to strike), passes (it goes through the line straight ahead), from_to (it counts), recovery_end (he can act again; the rest of the clip only settles).",
                weak_spot=dict(bone="heart", open_when="the flaps of the cloak (flap_r, flap_l) lie open", radius=.45), crown_pieces=[f"crown_{i}" for i in range(1, 7)], standing_height=1.98,
                looks={k: list(v) for k, v in LOOKS.items()}, ahead_in_fbx="-Z", materials=dict(where_to_hit=["LK_heart", "LK_breast"], shut=["LK_flaps"], lantern=["LK_lantern", "LK_lamp", "LK_ghost"], crown=["LK_crown", "LK_crown_light"]),
                times=times_of(book), clips=book)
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
def slips():
    """How fast a foot that stands moves over the floor, in the clips that go somewhere or turn: metres a second."""
    for c in [*SPEED, *TURNS]:
        n, worst = len(TRACK[c]) - 1, 0.
        for f in range(n):
            a = radians(-TURNS.get(c, 0) / 30)
            for s, q in SIDE_.items():
                p0, p1 = (TRACK[c][f + i][f"foot_{s}"] @ m_(BALL, q) for i in (0, 1))
                if max(p0.z, p1.z) < BALL.z + .004:
                    v = V(((SPEED.get(c, 0) / 30) if c in SIDEWAYS and "right" in SIDEWAYS[c] else (-SPEED.get(c, 0) / 30) if c in SIDEWAYS else 0, 0 if c in SIDEWAYS else SPEED.get(c, 0) / 30, 0))
                    now = V((p1.x * cos(a) - p1.y * sin(a), p1.x * sin(a) + p1.y * cos(a), 0)) + v
                    worst = max(worst, (now - V((p0.x, p0.y, 0))).length * 30)
        print("SLIP", c, round(worst, 3))
if "check" in sys.argv:
    slips()
