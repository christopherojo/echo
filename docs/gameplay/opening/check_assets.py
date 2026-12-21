"""Run with Python 3 to check the Awakening source inventory without opening Unity."""
import json
from pathlib import Path

repo = Path(__file__).resolve().parents[3]
kit = repo / 'Art/Blender/Awakening'
extra = kit / 'Expansion'
unity = repo / 'Assets/Echo'
guard = unity / 'Art/Characters/EchoGuard'
errors = []


def check(path):
    if not path.is_file() or not path.stat().st_size:
        errors.append(f'Missing or empty: {path.relative_to(repo)}')
        return False
    with path.open('rb') as stream:
        if stream.read(64).startswith(b'version https://git-lfs.github.com'):
            errors.append(f'LFS pointer: {path.relative_to(repo)}')
            return False
    return True


for folder, prefix, count, layout in [(kit, 'AW_', 20, 'AwakeningLayout'), (extra, 'AX_', 33, 'Scenery')]:
    check(folder / (layout + '.fbx'))
    data = json.loads((folder / 'modules.json').read_text(encoding='utf-8'))
    names = {prefix + name for name in data['modules']}
    found = sum(check(folder / 'FBX' / (name + '.fbx')) for name in sorted(names))
    print(f'{folder.name}: {found}/{count} exports, {len(data["unity"])} placements')
    if len(names) != count:
        errors.append(f'Review changed module baseline for {folder.name}')
    for row in data['unity']:
        if row['module'] not in names:
            errors.append(f'Unknown module in layout: {row["module"]}')

cast = json.loads((extra / 'actors.json').read_text(encoding='utf-8'))
expected = set('Farmer Carrier Merchant Elder Child Traveller Woodcutter Pipback Bellwing'.split())
found = sum(check(extra / 'Actors' / (n + '.fbx')) for n in sorted(expected))
print(f'Ambient actors: {found}/{len(expected)}')
if expected != set(cast):
    errors.append('Check actor manifest against expected cast')

model = guard / 'EchoGuard.fbx'
for f in [model, guard / 'EchoGuard_Animations.fbx', guard / 'EchoGuard.controller']:
    check(f)
meta = guard / 'EchoGuard.fbx.meta'
if check(meta):
    guid = next((line.split()[1] for line in meta.read_text().splitlines() if line.startswith('guid: ')), None)
    for name in ['Player', 'EchoGhost']:
        prefab = unity / 'Prefabs' / (name + '.prefab')
        if check(prefab) and (not guid or guid not in prefab.read_text()):
            errors.append(f'Check model reference in {name}')
if errors:
    raise SystemExit('\n'.join(errors))
print('Source inventory passed. Unity import, animation playback and playability still require in-engine checks.')
