"""Pictures of a person. Run by build.py."""
view = Look(rig, made)
rig.animation_data_create()
only_ = [c for c in option("only").split(",") if c]
if "looks" in sys.argv:
    # Standing as in the picture.
    LIKE = {"KiteMaker": {**BASE, "nod": 14., "lean": 3., "lh": (-.205, .17, .84), "lf": (.12, .55, -.80), "ln": (1., .1, .1), "lc": .7, "rh": (.222, .03, .785)},
            "Washer": {**BASE, "nod": 2., "lean": 3., "rh": (.12, .30, .96), "rf": (-.75, .45, -.45), "rn": (-.3, -.9, -.2), "lh": (-.12, .30, .92), "lf": (.75, .45, -.45), "ln": (.3, -.9, -.2), "rc": .4, "lc": .4}}
    strike(LIKE.get(WHO, BASE))
    view.size(480, 900)
    for name, yaw in (("front", 0), ("quarter", 38), ("side", 90), ("back", 180), ("left", -62)):
        view.shot(f"{WHO}_{name}", yaw, (0, 0, .88), 1.95, .10)
    view.size(700, 700)
    for name, yaw in (("hf", 0), ("hq", 35), ("hs", 90), ("hl", -70), ("hb", 160)):
        view.shot(f"{WHO}_{name}", yaw, (0, 0, 1.52), .56, .06)
if "clips" in sys.argv:
    run("things.py")
    count_, yaw = int(option("frames", "6")), float(option("yaw", "40"))
    view.size(400, 460)
    for c in [c for c in TRACK if not only_ or c in only_]:
        last = len(TRACK[c]) - 1
        marks = [int(x) for x in option("at").split(",") if int(x) <= last] if option("at") else sorted({round(i * last / (count_ - 1)) for i in range(count_)})
        for f in marks:
            view.pose(clip_name(c), f + 1)
            set_stage(c, f)
            view.shot(f"c_{WHO}_{c}_{f:03d}", yaw, (0, .12, 1.03), 2.35, .20)
        print("SHOTS", *(f"c_{WHO}_{c}_{f:03d}.png" for f in marks))
if "game" in sys.argv:
    run("things.py")
    view.size(1920, 1080)
    show = {"KiteMaker": ("Stand", 0), "Washer": ("HangUp", 80), "Miller": ("TurnCrank", 15), "Baker": ("OfferBread", 40)}[WHO]
    view.pose(clip_name(show[0]), show[1] + 1)
    set_stage(*show)
    if WHO == "Miller":
        props["block"].hide_render = True
    view.game(f"g_{WHO}", float(option("yaw", "20")))
