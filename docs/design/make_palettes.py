# Draws docs/design/palettes.svg. Usage: python docs/design/make_palettes.py docs/design/palettes.svg
import sys
INK = "#2B2733"
# (group, palette name, mood, [(hex, role)])
P = [
 ("Game-wide (fixed)", "Reserved signals", "never used by the environment", [
   ("#F28C33", "Player 1 echo"), ("#33B3D9", "Player 2 echo"), ("#E8483A", "Danger accent"), ("#D9C8FF", "Network glow"), ("#F4F1EA", "Echo white"), ("#2B2733", "Outline ink")]),
 ("Tangled zone (pick one)", "A. Overgrown memory", "moss over ruins at dusk; quiet and sad", [
   ("#5E6B4E", "Moss"), ("#8C9A73", "Lichen"), ("#D8D2BF", "Bone stone"), ("#4A4060", "Dusk shadow"), ("#9C8FB8", "Haze"), ("#D9C8FF", "Network glow")]),
 ("Tangled zone (pick one)", "B. Bleached afterimage", "an overexposed photo; pale and eerie", [
   ("#E6DFCF", "Ash white"), ("#C9C0AE", "Faded sand"), ("#A7B4B8", "Washed blue"), ("#B9A3C9", "Pale lilac"), ("#6B6478", "Soft shadow"), ("#FFFFFF", "Flare")]),
 ("Tangled zone (pick one)", "C. Rust and root", "machine grown into earth; warm decay", [
   ("#7A4A34", "Rust"), ("#B5774A", "Copper"), ("#6E7048", "Olive root"), ("#3B2E3A", "Plum dark"), ("#CDB89A", "Dust"), ("#D9C8FF", "Network glow")]),
 ("Tangled zone (pick one)", "D. Deep tangle", "under a canopy of wire; cold night", [
   ("#1F3340", "Deep teal"), ("#2F5156", "Pine shadow"), ("#557A72", "Verdigris"), ("#9DB6A8", "Mist"), ("#3A2F52", "Violet dark"), ("#D9C8FF", "Network glow")]),
 ("Regions", "War fronts", "smoke, mud, banners", [
   ("#6F6A63", "Smoke"), ("#8B7A61", "Mud"), ("#B9B0A1", "Ash"), ("#4E4741", "Charred"), ("#A08A63", "Trampled grass"), ("#C9B98E", "Torn banner")]),
 ("Regions", "Old capital", "marble, tarnished gold, royal indigo", [
   ("#ECE6DA", "Marble"), ("#C9A85A", "Tarnished gold"), ("#3E3A66", "Royal indigo"), ("#8F8AA8", "Slate violet"), ("#5D5A62", "Iron"), ("#D9C8FF", "Network glow")]),
 ("Kingdoms (draft)", "Saltcoast", "sea cliffs, salt flats", [
   ("#2F6F73", "Sea"), ("#7FB3A8", "Shallows"), ("#EFE9DC", "Salt"), ("#C7785A", "Terracotta"), ("#E3C98F", "Sand")]),
 ("Kingdoms (draft)", "Greenwood", "old forest, timber halls", [
   ("#2F4A33", "Deep forest"), ("#5F7F45", "Leaf"), ("#A9B86A", "Sunlit"), ("#7B5636", "Timber"), ("#D7B46A", "Amber")]),
 ("Kingdoms (draft)", "Highmarch", "mountain passes, stone keeps", [
   ("#4F5D73", "Slate"), ("#8FA0B8", "Cold sky"), ("#E9EEF2", "Snow"), ("#3E4A3F", "Pine"), ("#A0866A", "Hide")]),
 ("Kingdoms (draft)", "Ashforge", "dry plateau, foundries", [
   ("#C99A64", "Sandstone"), ("#9C5B3A", "Clay"), ("#3D3433", "Soot"), ("#A9553A", "Ember (muted)"), ("#E8D6B4", "Pale rock")]),
 ("Kingdoms (draft)", "Fenlight", "marsh towns, lanterns on stilts", [
   ("#4B5A52", "Fen water"), ("#8A9A7A", "Reed"), ("#B7AEC4", "Fog lilac"), ("#E6B95C", "Lantern"), ("#2E2C36", "Night")]),
]
W = 1400; SW, SH = 150, 92
rows = len(P); H = 150 + rows * 150 + 40
o = [f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 {W} {H}" width="{W}" height="{H}" font-family="Segoe UI, Helvetica, Arial, sans-serif">',
     f'<rect width="{W}" height="{H}" fill="#E9E4D8"/>',
     f'<text x="40" y="58" font-size="34" font-weight="700" fill="{INK}">Afterimage: palettes (draft)</text>',
     f'<text x="40" y="90" font-size="17" fill="#5A5466">Pick one tangled zone palette now. Kingdom palettes are rough and settle when each kingdom is built. Each level may shift its region\'s palette (time of day, how tangled).</text>']
y = 130; last = None
for group, name, mood, cols in P:
    if group != last:
        o.append(f'<text x="40" y="{y+22}" font-size="15" font-weight="700" fill="#7A7286" letter-spacing="1.5">{group.upper()}</text>')
        y += 34; last = group
    o.append(f'<text x="40" y="{y+30}" font-size="20" font-weight="700" fill="{INK}">{name}</text>')
    o.append(f'<text x="40" y="{y+54}" font-size="14" fill="#5A5466">{mood}</text>')
    for i, (hexc, role) in enumerate(cols):
        x = 330 + i * (SW + 14)
        o.append(f'<rect x="{x}" y="{y}" width="{SW}" height="{SH}" rx="8" fill="{hexc}" stroke="{INK}" stroke-width="1.5"/>')
        o.append(f'<text x="{x+2}" y="{y+SH+18}" font-size="13" font-weight="600" fill="{INK}">{role}</text>')
        o.append(f'<text x="{x+SW-2}" y="{y+SH+18}" text-anchor="end" font-size="12" fill="#6A6474">{hexc}</text>')
    y += 132
H = y + 20
o[0] = o[0].replace(f'viewBox="0 0 {W} {150 + rows * 150 + 40}" width="{W}" height="{150 + rows * 150 + 40}"', f'viewBox="0 0 {W} {H}" width="{W}" height="{H}"')
o[1] = f'<rect width="{W}" height="{H}" fill="#E9E4D8"/>'
o.append('</svg>')
open(sys.argv[1], "w", encoding="utf-8", newline="\n").write("\n".join(o) + "\n")
