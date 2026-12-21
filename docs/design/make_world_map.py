# Draws docs/design/world_map.svg. Usage: python docs/design/make_world_map.py docs/design/world_map.svg
import math, random, sys
random.seed(7)
W, H = 1400, 1080
CX, CY = 600, 540
R_CAP, R_OUT = 105, 430
out = []
def P(r, a):  # a in degrees, 0 = east, 90 = south (SVG y down)
    t = math.radians(a)
    return CX + r * math.cos(t), CY + r * math.sin(t)
def wob(a, base, amp, k):
    return base + amp * (math.sin(math.radians(a) * k) * 0.6 + math.sin(math.radians(a) * (k + 3) + 1.3) * 0.4)
def outer(a): return wob(a, R_OUT, 18, 5)
def inner(a): return wob(a, R_CAP + 10, 6, 7)
def border(a, r):  # slight wobble of a radial border
    return a + 3.0 * math.sin(r / 45.0 + a)
def sector(a0, a1):
    pts = []
    steps = 40
    for i in range(steps + 1):
        a = a0 + (a1 - a0) * i / steps; pts.append(P(outer(a), a))
    for i in range(20, -1, -1):
        r = inner(a1) + (outer(a1) - inner(a1)) * i / 20; pts.append(P(r, border(a1, r)))
    for i in range(steps, -1, -1):
        a = a0 + (a1 - a0) * i / steps; pts.append(P(inner(a), a))
    for i in range(21):
        r = inner(a0) + (outer(a0) - inner(a0)) * i / 20; pts.append(P(r, border(a0, r)))
    return "M" + " L".join(f"{x:.1f},{y:.1f}" for x, y in pts) + " Z"
def blob(cx, cy, r, seed):
    rnd = random.Random(seed); pts = []
    ph = [rnd.uniform(0, 6.28) for _ in range(3)]
    for i in range(48):
        t = i / 48 * 6.283
        rr = r * (1 + 0.18 * math.sin(3 * t + ph[0]) + 0.1 * math.sin(5 * t + ph[1]) + 0.06 * math.sin(7 * t + ph[2]))
        pts.append((cx + rr * math.cos(t), cy + rr * math.sin(t)))
    return "M" + " L".join(f"{x:.1f},{y:.1f}" for x, y in pts) + " Z"

INK = "#2B2733"
kingdoms = [  # (start angle, name, fill, note)
    (0, "Saltcoast", "#C9D8CF", "sea cliffs, salt flats"),
    (180, "Greenwood", "#B9CBA3", "old forest, timber halls"),
    (240, "Highmarch", "#BFC6D6", "mountain passes, stone keeps"),
    (300, "Ashforge", "#DCC4A2", "dry plateau, foundries"),
    (120, "Fenlight", "#CDBFD3", "marsh towns, lanterns on stilts"),
]
out.append(f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W} {H}" width="{W}" height="{H}" font-family="Segoe UI, Helvetica, Arial, sans-serif">')
out.append('''<defs>
<pattern id="tangle" width="14" height="14" patternUnits="userSpaceOnUse" patternTransform="rotate(35)">
  <rect width="14" height="14" fill="#7A6A9E"/><line x1="0" y1="0" x2="0" y2="14" stroke="#B7A6E0" stroke-width="5"/>
</pattern>
<radialGradient id="glow"><stop offset="0" stop-color="#D9C8FF" stop-opacity="0.9"/><stop offset="1" stop-color="#D9C8FF" stop-opacity="0"/></radialGradient>
<marker id="arrow" viewBox="0 0 10 10" refX="8" refY="5" markerWidth="7" markerHeight="7" orient="auto-start-reverse"><path d="M0,0 L10,5 L0,10 z" fill="#E8862E"/></marker>
</defs>''')
out.append(f'<rect width="{W}" height="{H}" fill="#E9E4D8"/>')
# sea to the east and south-east, wilds elsewhere
out.append(f'<path d="M{W*0.62:.0f},0 C{W*0.75:.0f},300 {W*0.8:.0f},700 {W*0.6:.0f},{H} L{W},{H} L{W},0 Z" fill="#C3D3DA" opacity="0.0"/>')
out.append(f'<text x="40" y="58" font-size="34" font-weight="700" fill="{INK}">Afterimage: the realm (draft)</text>')
out.append(f'<text x="40" y="88" font-size="17" fill="#5A5466">Five guard kingdoms in a broken ring around the old capital. All names are working names (D31).</text>')
HALO = 'stroke="#F6F3EC" stroke-width="5" paint-order="stroke" stroke-linejoin="round"'
# realm sectors
for a0, name, fill, note in kingdoms:
    out.append(f'<path d="{sector(a0 + 1, a0 + 59)}" fill="{fill}" stroke="{INK}" stroke-width="2.5"/>')
# the sacrificed region = first tangled zone (60..120)
out.append(f'<path d="{sector(61, 119)}" fill="url(#tangle)" stroke="{INK}" stroke-width="2.5"/>')
x, y = P(300, 90); out.append(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="150" fill="url(#glow)"/>')
# capital: heavily tangled core
out.append(f'<circle cx="{CX}" cy="{CY}" r="{R_CAP+4}" fill="url(#tangle)" stroke="{INK}" stroke-width="2.5"/>')
out.append(f'<circle cx="{CX}" cy="{CY}" r="70" fill="#E3D6A6" stroke="{INK}" stroke-width="2"/>')
out.append(f'<circle cx="{CX}" cy="{CY}" r="130" fill="url(#glow)"/>')
out.append(f'<text x="{CX}" y="{CY-6}" text-anchor="middle" font-size="19" font-weight="700" fill="{INK}">Old capital</text>')
out.append(f'<text x="{CX}" y="{CY+16}" text-anchor="middle" font-size="13" fill="{INK}">where the king died,</text>')
out.append(f'<text x="{CX}" y="{CY+32}" text-anchor="middle" font-size="13" fill="{INK}">the crown shattered</text>')
# war fronts: dashed along kingdom borders
for a in (0, 60, 120, 180, 240, 300):
    pts = [P(r, border(a, r)) for r in range(int(inner(a)) + 18, int(outer(a)) - 10, 8)]
    d = "M" + " L".join(f"{px:.1f},{py:.1f}" for px, py in pts)
    out.append(f'<path d="{d}" fill="none" stroke="#B5483E" stroke-width="7" stroke-dasharray="14 9" opacity="0.85"/>')
# kingdom labels and their tangled zones
for i, (a0, name, fill, note) in enumerate(kingdoms):
    mid = a0 + 30
    lx, ly = P(250, mid)
    out.append(f'<text x="{lx:.0f}" y="{ly-8:.0f}" text-anchor="middle" font-size="22" font-weight="700" fill="{INK}" {HALO}>{name}</text>')
    out.append(f'<text x="{lx:.0f}" y="{ly+12:.0f}" text-anchor="middle" font-size="13" fill="#4A4555" {HALO}>{note}</text>')
    bx, by = P(360, mid + (12 if i % 2 else -12))
    out.append(f'<path d="{blob(bx, by, 30, i)}" fill="url(#tangle)" stroke="{INK}" stroke-width="1.8"/>')
    out.append(f'<circle cx="{bx:.0f}" cy="{by:.0f}" r="5" fill="#FFFFFF" stroke="{INK}" stroke-width="1.5"/>')
# first tangled zone label
lx, ly = P(250, 90)
out.append(f'<rect x="{lx-120:.0f}" y="{ly-30:.0f}" width="240" height="52" rx="8" fill="#F4F0FF" stroke="{INK}" stroke-width="1.5"/>')
out.append(f'<text x="{lx:.0f}" y="{ly-8:.0f}" text-anchor="middle" font-size="19" font-weight="700" fill="{INK}">First tangled zone</text>')
out.append(f'<text x="{lx:.0f}" y="{ly+12:.0f}" text-anchor="middle" font-size="13" fill="#4A4555">the region the king let go</text>')
# route
HALO = 'stroke="#F6F3EC" stroke-width="5" paint-order="stroke" stroke-linejoin="round"'
def step(n, x, y, lines, lx, ly, anchor="start"):
    out.append(f'<circle cx="{x:.0f}" cy="{y:.0f}" r="17" fill="#E8862E" stroke="{INK}" stroke-width="2"/>')
    out.append(f'<text x="{x:.0f}" y="{y+6:.0f}" text-anchor="middle" font-size="17" font-weight="700" fill="#FFFFFF">{n}</text>')
    for i, line in enumerate(lines):
        out.append(f'<text x="{lx:.0f}" y="{ly + i * 19:.0f}" text-anchor="{anchor}" font-size="15" font-weight="600" fill="{INK}" {HALO}>{line}</text>')
s1 = P(370, 90); step(1, *s1, ["You wake where you died;", "echoes of your last fight teach you"], s1[0] + 26, s1[1] - 2)
s2 = P(380, 40)
out.append(f'<path d="M{s1[0]+16:.0f},{s1[1]-8:.0f} Q{P(420,62)[0]:.0f},{P(420,62)[1]:.0f} {s2[0]-4:.0f},{s2[1]+18:.0f}" fill="none" stroke="#E8862E" stroke-width="4" marker-end="url(#arrow)"/>')
step(2, *s2, ["Cross a war front:", "the first guard-lord"], s2[0] + 26, s2[1] - 4)
arc = [P(398, a) for a in range(14, -200, -4)]
out.append('<path d="M' + " L".join(f"{x:.1f},{y:.1f}" for x, y in arc) + '" fill="none" stroke="#E8862E" stroke-width="3" stroke-dasharray="3 8" marker-end="url(#arrow)"/>')
s3 = P(470, 205); step(3, *s3, ["Kingdoms in any order;", "echo powers open routes"], s3[0] - 4, s3[1] + 40, anchor="middle")
s4 = P(165, 226); step(4, *s4, ["Assassin's kingdom:", "unknown, last"], s4[0] - 24, s4[1] + 32, anchor="end")
out.append(f'<path d="M{s4[0]+14:.0f},{s4[1]+12:.0f} L{CX-52:.0f},{CY-48:.0f}" fill="none" stroke="#E8862E" stroke-width="4" marker-end="url(#arrow)"/>')
s5 = (CX - 128, CY + 40); step(5, *s5, ["The crown,", "the ending"], s5[0] - 24, s5[1] - 2, anchor="end")
# legend
lx, ly = 1080, 160
out.append(f'<rect x="{lx-20}" y="{ly-40}" width="300" height="390" rx="10" fill="#F6F3EC" stroke="{INK}" stroke-width="1.5"/>')
out.append(f'<text x="{lx}" y="{ly-10}" font-size="20" font-weight="700" fill="{INK}">Legend</text>')
items = [
    ('<rect x="{x}" y="{y}" width="34" height="22" fill="#C9D8CF" stroke="#2B2733" stroke-width="1.5"/>', "Guard kingdom (living)"),
    ('<rect x="{x}" y="{y}" width="34" height="22" fill="url(#tangle)" stroke="#2B2733" stroke-width="1.5"/>', "Tangled zone: only echoes survive"),
    ('<circle cx="{cx}" cy="{cy}" r="6" fill="#FFFFFF" stroke="#2B2733" stroke-width="1.5"/>', "Shard"),
    ('<line x1="{x}" y1="{cy}" x2="{x2}" y2="{cy}" stroke="#B5483E" stroke-width="7" stroke-dasharray="14 9"/>', "War front: the war replays"),
    ('<circle cx="{cx}" cy="{cy}" r="12" fill="#E8862E" stroke="#2B2733" stroke-width="2"/>', "Story progression"),
    ('<circle cx="{cx}" cy="{cy}" r="14" fill="url(#glow)"/>', "Network glow"),
]
for i, (shape, label) in enumerate(items):
    y = ly + 22 + i * 50
    out.append(shape.format(x=lx, y=y - 4, cx=lx + 17, cy=y + 7, x2=lx + 40))
    out.append(f'<text x="{lx+52}" y="{y+13}" font-size="15" fill="{INK}">{label}</text>')
out.append(f'<text x="{lx-10}" y="{ly+340}" font-size="13" fill="#5A5466">Kingdom themes and positions are a draft;</text>')
out.append(f'<text x="{lx-10}" y="{ly+358}" font-size="13" fill="#5A5466">which one is the assassin\'s is still open.</text>')
# compass
out.append(f'<g transform="translate(1210,920)"><circle r="34" fill="#F6F3EC" stroke="{INK}" stroke-width="1.5"/><path d="M0,-28 L7,0 L0,28 L-7,0 Z" fill="{INK}"/><text y="-38" text-anchor="middle" font-size="15" font-weight="700" fill="{INK}">N</text></g>')
out.append('</svg>')
open(sys.argv[1], "w", encoding="utf-8", newline="\n").write("\n".join(out) + "\n")
