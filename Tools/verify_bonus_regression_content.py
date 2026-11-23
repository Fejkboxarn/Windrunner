"""Read-only regression gate: authored content and Zone01 GUID/local references."""
from pathlib import Path
import subprocess, re, json
root=Path(__file__).resolve().parents[1]
scene='Assets/WindrunnerProduction/World/Scenes/World_Zone01.unity'
catalog='Assets/WindrunnerProduction/World/Zone01Catalog.asset'
protected=['Assets/WindrunnerProduction/World','Assets/FoliageRegions','Assets/EnvironmentVolumes',
           'Assets/ShaderCharacter','Assets/JMO Assets','Assets/TriForge Assets','Assets/Raygeas','ProjectSettings']
lines=subprocess.check_output(['git','diff','--numstat','8ec17f85','--',*protected],cwd=root,text=True).splitlines()
diff='\n'.join(line for line in lines if not ('/Tests/' in line.split('\t',2)[-1] and line.endswith('.cs')))
assert not diff, 'Protected authored content changed:\n'+diff
content=subprocess.check_output(['git','diff','--numstat','8ec17f85','--','Assets','Packages','ProjectSettings'],cwd=root,text=True).splitlines()
noncode=[line for line in content if Path(line.split('\t',2)[-1]).suffix not in {'.cs','.asmdef'}]
assert not noncode, 'Unexpected serialized/imported content changes:\n'+'\n'.join(noncode)
metadata=subprocess.check_output(['rg','--no-ignore','--hidden','--no-heading','--no-filename','-g','*.meta',
                                  '^guid: [a-f0-9]{32}','Assets','Packages','Library/PackageCache'],cwd=root,text=True)
guids=set(re.findall(r'^guid: ([a-f0-9]{32})',metadata,re.M))
missing={}
for name in [scene,catalog]:
    source=(root/name).read_text(encoding='utf-8-sig')
    missing[name]=sorted({g for g in re.findall(r'guid: ([a-f0-9]{32})',source) if g not in guids and not g.startswith('0000000000000000')})
source=(root/scene).read_text(encoding='utf-8-sig')
objects=set(re.findall(r'^--- !u!\d+ &(-?\d+)',source,re.M))
local=set(re.findall(r'\{fileID: (-?\d+)\}',source)) - {'0'}
unresolved=sorted(local-objects)
result=dict(baseline='8ec17f85',protectedContentUnchanged=True,missingAssetGuids=missing,unresolvedLocalSceneReferences=unresolved)
out=root/'Logs/BonusObjectives/regression-content.json';out.write_text(json.dumps(result,indent=2))
print(json.dumps(result,indent=2))
assert not any(missing.values()) and not unresolved
