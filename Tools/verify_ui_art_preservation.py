"""Read-only artwork migration gate; run after restoring isolated import/test side effects."""
from pathlib import Path
import subprocess,re,json
root=Path(__file__).resolve().parents[1]
baseline='1cd9f91e'
def git(*args):return subprocess.check_output(['git',*args],cwd=root)
tracked=set(git('ls-tree','-r','--name-only','-z',baseline).decode('utf-8').split('\0'))
allowed={'Assets/WindrunnerProduction/Runtime/Resources/WindrunnerUITheme.asset'}
content={'.unity','.prefab','.asset','.mat','.meta','.inputactions','.controller','.anim','.asmdef'}
changed=git('diff','--name-only','--no-renames','-z',baseline,'--','Assets','Packages','ProjectSettings').decode('utf-8').split('\0')
failures=[]
for name in changed:
 if not name or name not in tracked:continue
 if (Path(name).suffix in content or name.startswith(('Packages/','ProjectSettings/'))) and name not in allowed:
  if git('diff','--numstat',baseline,'--',name).strip():failures.append('Unexpected existing content change: '+name)
old=git('show',baseline+':'+next(iter(allowed))).decode('utf-8-sig').replace('\r\n','\n')
new=(root/next(iter(allowed))).read_text(encoding='utf-8-sig')
assert re.sub(r'^  artwork:.*\n','',new,flags=re.M)==old,'Theme changed beyond optional artwork reference'
metadata={}
manifest=subprocess.check_output(['rg','--no-ignore','--hidden','--no-heading','--with-filename','-g','*.meta','^guid: [a-f0-9]{32}','Assets','Packages','Library/PackageCache'],cwd=root).decode('utf-8')
for line in manifest.splitlines():
 name,guid=line.rsplit(':guid: ',1);name=name.replace('\\','/')
 metadata.setdefault(guid.strip(),[]).append(name)
new_meta=[]
for guid,names in metadata.items():
 for name in names:
  if name.startswith('Assets/') and name not in tracked:
   new_meta.append(name)
   if len(names)!=1:failures.append('Duplicate new GUID: '+name)
missing={}
for name in ['Assets/WindrunnerProduction/World/Scenes/World_Zone01.unity','Assets/WindrunnerProduction/World/Zone01Catalog.asset',*allowed,'Assets/WindrunnerProduction/Runtime/Resources/UIArtConfiguration.asset']:
 text=(root/name).read_text(encoding='utf-8-sig')
 missing[name]=sorted({g for g in re.findall(r'guid: ([a-f0-9]{32})',text) if g not in metadata and not g.startswith('0000000000000000')})
 if missing[name]:failures.append('Unresolved asset GUID: '+name)
scene=(root/'Assets/WindrunnerProduction/World/Scenes/World_Zone01.unity').read_text(encoding='utf-8-sig')
local=set(re.findall(r'\{fileID: (-?\d+)\}',scene))-{'0'};objects=set(re.findall(r'^--- !u!\d+ &(-?\d+)',scene,re.M))
if local-objects:failures.append('Unresolved local Zone01 references: '+str(sorted(local-objects)))
result={'baseline':baseline,'failures':failures,'newMetadataChecked':len(new_meta),'missingGuids':missing,'zoneLocalReferences':len(local),'allowedExistingAssetChange':list(allowed)}
out=root/'Logs/UIArt/preservation.json';out.parent.mkdir(parents=True,exist_ok=True);out.write_text(json.dumps(result,indent=2),encoding='utf-8')
print(json.dumps(result,indent=2));raise SystemExit(bool(failures))
