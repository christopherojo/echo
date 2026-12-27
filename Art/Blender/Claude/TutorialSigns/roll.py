"""The players' roll as white silhouettes, for the sign of the dodge lesson: signs.py draws it from them. The eye is that of InterfaceKit/moves.py.

  blender -b --python-exit-code 1 -P roll.py [-- <folder> <frame> <frame> ...]      writes moves/Roll_<frame>.png
"""
import sys
from pathlib import Path

HERE = Path(__file__).resolve().parent
KIT = HERE.parent / "InterfaceKit" / "moves.py"
arguments = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
out = Path(arguments[0]) if arguments else HERE / "moves"
frames = [int(a) for a in arguments[1:]] or [7, 19]

# The same scene, light and camera; only the clip and the place it writes to are other ones.
sys.argv = sys.argv[:1]
source = KIT.read_text(encoding="utf8")
start = source.index("POSES = [")
source = source[:start] + f"POSES = {[('Roll', f) for f in frames]!r}\n" + source[source.index("\n", start) + 1:]
source = source.replace('else ROOT / "moves"', f"else Path({str(out)!r})")
exec(compile(source, str(KIT), "exec"), dict(__file__=str(KIT), __name__="roll"))
