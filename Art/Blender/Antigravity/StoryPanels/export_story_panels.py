"""
Exports crisp graphic-novel comic story plates from Echo's StoryPages source (READ-ONLY) into
Assets/Echo/Resources/StoryPanels/ inside this worktree.

Each of the 8 campaign chapters gets 3 sequential beat images (1280x720 high-quality PNG/JPG):
  - 01_awakening_prologue (Pages 1, 2, 3 of Awakening's graphic-novel prologue)
  - 02_warfront_march     (3 progressive panel-reveal beats of WarFront's comic page)
  - 03_saltpans_mirror    (3 progressive panel-reveal beats of SaltPans's comic page)
  - 04_highmarch_ascent   (3 progressive panel-reveal beats of Highmarch's comic page)
  - 05_buriedpass_ridge   (3 progressive panel-reveal beats of BuriedPass's comic page)
  - 06_ashforge_kilns     (3 progressive panel-reveal beats of Ashforge's comic page)
  - 07_fenlight_dusk      (3 progressive panel-reveal beats of Fenlight's comic page)
  - 08_greenwood_belfry   (3 progressive panel-reveal beats of Greenwood's comic page)

Run with Blender 4.2's bundled Python:
  "C:/Program Files/Blender Foundation/Blender 4.2/4.2/python/bin/python.exe" export_story_panels.py
"""
import sys
from pathlib import Path

WORKTREE_ROOT = Path(__file__).resolve().parents[4]
MAIN_STORY_DIR = Path(r"c:\Users\Ojo\Documents\Projects\echo\Art\Blender\Claude\StoryPages")
OUT_DIR = WORKTREE_ROOT / "Assets" / "Echo" / "Resources" / "StoryPanels"

sys.path.insert(0, str(MAIN_STORY_DIR))
import book  # noqa: E402
import inkkit  # noqa: E402

# Point book.HERE explicitly at the read-only source StoryPages directory
book.HERE = MAIN_STORY_DIR
inkkit.HERE = MAIN_STORY_DIR

CHAPTERS = [
    ("01_awakening_prologue", "Awakening", "pages"),
    ("02_warfront_march", "WarFront", "progressive"),
    ("03_saltpans_mirror", "SaltPans", "progressive"),
    ("04_highmarch_ascent", "Highmarch", "progressive"),
    ("05_buriedpass_ridge", "BuriedPass", "progressive"),
    ("06_ashforge_kilns", "Ashforge", "progressive"),
    ("07_fenlight_dusk", "Fenlight", "progressive"),
    ("08_greenwood_belfry", "Greenwood", "progressive"),
]

WIDTH = 1280


def export_chapter(chapter_id, stage, mode):
    player = book.Player(stage, width=WIDTH)
    pages = player.data["pages"]
    if mode == "pages":
        for idx in range(min(3, len(pages))):
            t = player.length(idx) + 0.5
            img = player.frame(idx, t)
            out_path = OUT_DIR / f"{chapter_id}_{idx + 1:02d}.png"
            inkkit.save(out_path, img)
            print(f"[StoryPanels] Wrote {out_path.name} ({img.shape[1]}x{img.shape[0]})")
    else:
        panels = pages[0]["panels"]
        n = len(panels)
        # Choose 3 progressive reveal milestones: ~1-2 panels, ~n-1 panels, all n panels
        counts = sorted(set([max(1, n // 3), max(2, (2 * n) // 3), n]))
        while len(counts) < 3:
            counts.insert(0, 1)
        counts = counts[:3]
        for beat_idx, panel_count in enumerate(counts):
            t = sum(p["seconds"] for p in panels[:panel_count]) - 0.05
            if beat_idx == 2:
                t = player.length(0) + 0.5
            img = player.frame(0, t)
            out_path = OUT_DIR / f"{chapter_id}_{beat_idx + 1:02d}.png"
            inkkit.save(out_path, img)
            print(f"[StoryPanels] Wrote {out_path.name} ({panel_count}/{n} panels, {img.shape[1]}x{img.shape[0]})")


def main():
    OUT_DIR.mkdir(parents=True, exist_ok=True)
    for chapter_id, stage, mode in CHAPTERS:
        export_chapter(chapter_id, stage, mode)
    print(f"[StoryPanels] Exported all {len(CHAPTERS)} chapters into {OUT_DIR}")


if __name__ == "__main__":
    main()
