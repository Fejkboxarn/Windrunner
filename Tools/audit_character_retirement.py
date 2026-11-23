"""Read-only dependency gate for the transferred, isolated character experiment."""
from pathlib import Path
import json, re, subprocess

ROOT = Path(__file__).resolve().parents[1]
TD = Path('D:/Fork/TD-Production')
SCOPE = 'Assets/ShaderCharacter/'

def files(root):
    return [root / p for p in subprocess.check_output(['rg', '--files', '--hidden', 'Assets'], cwd=root, text=True, encoding='utf-8').splitlines()]

def guid(path):
    m = re.search(r'^guid: (\w+)', path.read_text(errors='ignore'), re.M)
    return m[1] if m else None

source = files(ROOT)
retired = {guid(p): p for p in source if p.suffix == '.meta' and p.relative_to(ROOT).as_posix().startswith(SCOPE)}
if not retired:
    # Keep the audit meaningful after removal by loading the recovery checkpoint's GUID ledger.
    paths = subprocess.check_output(['git', 'ls-tree', '-r', '--name-only', '38cef9d9', '--', SCOPE], cwd=ROOT, text=True, encoding='utf-8').splitlines()
    for path in paths:
        if path.endswith('.meta'):
            data = subprocess.check_output(['git', 'show', '38cef9d9:' + path], cwd=ROOT).decode('utf-8')
            match = re.search(r'^guid: (\w+)', data, re.M)
            if match: retired[match[1]] = ROOT / path
external = []
for p in source:
    if p.suffix not in ('.unity', '.prefab', '.mat', '.asset', '.asmdef', '.cs', '.shader') or p.relative_to(ROOT).as_posix().startswith(SCOPE):
        continue
    for g in set(re.findall(r'\b[0-9a-f]{32}\b', p.read_text(errors='ignore'))) & retired.keys():
        external.append([str(p.relative_to(ROOT)), str(retired[g].relative_to(ROOT))])
destination = files(TD)
guids = {guid(p) for p in destination if p.suffix == '.meta'}
cache = TD / 'Library/PackageCache'
for path in subprocess.check_output(['rg', '--files', '--hidden', '-g', '*.meta', str(cache)], text=True, encoding='utf-8').splitlines():
    guids.add(guid(Path(path)))
package = TD / SCOPE / 'CharacterShaderPackage'
missing = []
for p in package.rglob('*'):
    if p.is_file() and p.suffix in ('.mat', '.prefab', '.unity', '.asset'):
        for g in re.findall(r'guid: ([0-9a-f]{32})', p.read_text(errors='ignore')):
            if g not in guids and not g.startswith('0000000000000000'):
                missing.append([str(p), g])
result = dict(retiredGuidCount=len(retired), externalSourceReferences=external, destinationMissingReferences=missing,
              shaders=len(list(package.rglob('*.shader'))), materials=len(list(package.rglob('*.mat'))),
              textures=len(list(package.rglob('*.png'))), prefabs=len(list(package.rglob('*.prefab'))),
              preview=(package / 'Editor/CharacterPreviewWindow.cs').exists(),
              nativeInspector=any(p.name == 'MaterialInspector_SG2.cs' for p in destination))
out = ROOT / 'Logs/BonusObjectives'
out.mkdir(parents=True, exist_ok=True)
(out / 'cleanup-audit.json').write_text(json.dumps(result, indent=2))
print(json.dumps(result, indent=2))
assert not external and not missing
assert result['shaders'] == 3 and result['materials'] == 7 and result['prefabs'] == 1
assert result['preview'] and result['nativeInspector']

