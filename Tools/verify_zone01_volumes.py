"""Read-only preservation gate for the local URP Volume integration baseline."""
import collections
import json
import re
import subprocess
from pathlib import Path
ROOT=Path(__file__).resolve().parents[1]
BASELINE="f7b4a63d"
SCENE="Assets/WindrunnerProduction/World/Scenes/World_Zone01.unity"
def git(*args):return subprocess.check_output(["git",*args],cwd=ROOT).decode("utf-8")
def blocks(text):return {m[1]:m[0] for m in re.finditer(r"^--- !u!\d+ &(-?\d+).*?(?=^--- !u!|\Z)",text.replace("\r\n","\n"),re.M|re.S)}
def main():
 a=blocks(git("show",BASELINE+":"+SCENE));b=blocks((ROOT/SCENE).read_text(encoding="utf-8-sig"))
 changed=sorted(k for k in a.keys()&b.keys() if a[k]!=b[k]);removed=sorted(a.keys()-b.keys())
 assert set(changed)<={"2136163834","816112991","81101925"},changed
 assert not removed,removed
 protected=git("diff","--name-only",BASELINE,"--","Assets/FoliageRegions","Assets/WindrunnerProduction","Assets/TriForge Assets","Assets/Raygeas","Assets/BK","Assets/Settings","ProjectSettings","Packages").splitlines()
 assert set(protected)<={SCENE},protected
 guids=collections.defaultdict(list)
 for line in subprocess.check_output(["rg","--crlf","--with-filename","--no-heading","^guid: [0-9a-f]{32}$","Assets","-g","*.meta"],cwd=ROOT).decode("utf-8").splitlines():
  name,guid=line.rsplit(":guid: ",1);guids[guid].append(name.replace("\\","/"))
 duplicates={k:v for k,v in guids.items() if len(v)>1 and any(p.startswith("Assets/EnvironmentVolumes/") for p in v)}
 assert not duplicates,duplicates
 missing=[str(p) for p in (ROOT/"Assets/EnvironmentVolumes").rglob("*") if p.suffix!=".meta" and not Path(str(p)+".meta").exists()]
 assert not missing,missing
 print(json.dumps({"baseline":BASELINE,"changedExistingSceneBlocks":changed,"removedBlocks":removed,"addedBlocks":sorted(b.keys()-a.keys()),"protectedChangedAssets":protected,"newGuidCollisions":duplicates,"missingMetas":missing},indent=2))
if __name__=="__main__":main()
