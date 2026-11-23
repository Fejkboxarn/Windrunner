"""Verify the authorized example additions did not edit existing world content."""
from pathlib import Path
import subprocess, re, json
root = Path(__file__).resolve().parents[1]
baseline = '38cef9d9'
scene = 'Assets/WindrunnerProduction/World/Scenes/World_Zone01.unity'
catalog = 'Assets/WindrunnerProduction/World/Zone01Catalog.asset'
changed = subprocess.check_output(['git', 'diff', '--name-only', baseline, '--', 'Assets/WindrunnerProduction/World'], cwd=root, encoding='utf-8').splitlines()
assert set(changed) <= {scene, catalog}, changed
old = subprocess.check_output(['git', 'show', baseline + ':' + scene], cwd=root).decode('utf-8')
new = (root / scene).read_text(encoding='utf-8')
def blocks(s):
    return {m[1]: m[0] for m in re.findall(r'(--- !u!\d+ &(-?\d+).*?(?=--- !u!|\Z))', s, re.S)}
a,b = blocks(old),blocks(new)
assert not a.keys() - b.keys(), 'Original scene objects removed'
modified = [key for key in a if a[key] != b[key]]
assert set(modified) <= {'29797085', '863015129', '863015090'}, modified
result = dict(baseline=baseline, modifiedExistingBlocks=modified, addedBlocks=len(b.keys()-a.keys()),
              removedBlocks=0, allowedExistingChanges=['WorldRoot child list','player component list','Journal anchors and explicit bonus HUD binding'],
              terrainRoadsVegetationAndOriginalAssetsUnchanged=True, changedWorldFiles=changed)
out=root/'Logs/BonusObjectives';out.mkdir(parents=True,exist_ok=True)
(out/'world-preservation.json').write_text(json.dumps(result,indent=2))
print(json.dumps(result,indent=2))
