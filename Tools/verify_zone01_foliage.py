"""Read-only scene/GUID preservation gate for the explicit Zone01 foliage migration."""
import collections
import json
import re
import subprocess
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
BASELINE = "2bfbf638"
SCENE = "Assets/WindrunnerProduction/World/Scenes/World_Zone01.unity"
TERRAIN = "Assets/WindrunnerProduction/World/Terrain/CentralBasin working.asset"

def git(*args):
    return subprocess.check_output(["git", *args], cwd=ROOT).decode("utf-8")

def blocks(text):
    return {m[1]: m[0] for m in re.finditer(r"^--- !u!\d+ &(-?\d+).*?(?=^--- !u!|\Z)", text.replace("\r\n", "\n"), re.M | re.S)}

def main():
    before = blocks(git("show", BASELINE + ":" + SCENE))
    after = blocks((ROOT / SCENE).read_text(encoding="utf-8-sig"))
    changed = sorted(k for k in before.keys() & after.keys() if before[k] != after[k])
    removed = sorted(before.keys() - after.keys())
    allowed = {"816112991", "1283019094", "1283019095", "1283019096", "2090537224", "9223372036854775807"}
    assert not removed, removed
    assert set(changed) <= allowed, changed
    protected = git("diff", "--name-only", BASELINE, "--", "Assets/WindrunnerProduction/World", "Assets/TriForge Assets", "Assets/Raygeas", "Packages", "ProjectSettings").splitlines()
    assert set(protected) <= {SCENE, TERRAIN}, protected
    assert not git("diff", BASELINE, "--", SCENE + ".meta", TERRAIN + ".meta")
    guids = collections.defaultdict(list)
    meta_paths = subprocess.check_output(["rg", "--files", "--hidden", "-g", "*.meta", "Assets"], cwd=ROOT).decode("utf-8").splitlines()
    for name in meta_paths:
        meta = ROOT / name
        match = re.search(r"^guid: ([0-9a-f]{32})$", meta.read_text(encoding="utf-8-sig"), re.M)
        if match:
            guids[match[1]].append(meta.relative_to(ROOT).as_posix())
    duplicates = {g: paths for g, paths in guids.items() if len(paths) > 1 and any(p.startswith("Assets/FoliageRegions/") for p in paths)}
    assert not duplicates, duplicates
    missing = [p.as_posix() for p in (ROOT / "Assets/FoliageRegions").rglob("*") if p.suffix != ".meta" and not Path(str(p) + ".meta").exists()]
    assert not missing, missing
    print(json.dumps({"baseline": BASELINE, "changed_existing_scene_blocks": changed, "removed_blocks": removed, "added_blocks": sorted(after.keys() - before.keys()), "protected_changed_assets": protected, "new_foliage_guid_collisions": duplicates, "missing_foliage_metas": missing}, indent=2))

if __name__ == "__main__":
    main()
