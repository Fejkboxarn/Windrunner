"""Reproduce pre-Bonus world wiring and pursuit gate; restore exact current bytes even on failure.

This is a controlled integration comparison, not a historical full-project checkout.
The Cast/projectile sources are unchanged between the two checkpoints.
Run only with Windrunner closed. Logs are kept outside Assets.
"""
from pathlib import Path
import subprocess
import json
import time
import argparse
from datetime import datetime, timezone
parser=argparse.ArgumentParser()
parser.add_argument('--label',default='regression-baseline-'+datetime.now(timezone.utc).strftime('%Y%m%d-%H%M%S'))
label_prefix=parser.parse_args().label
root = Path(__file__).resolve().parents[1]
runner = root / 'Tools/Invoke-WindrunnerValidation.ps1'
guard = runner.read_text().split('$log=')[0]
guard = guard[guard.index("$ErrorActionPreference"):]
subprocess.run(['pwsh','-NoProfile','-Command', "$Project='D:\\Fork\\Windrunner';" + guard], check=True, cwd=root)
paths = ['Assets/WindrunnerProduction/World/Scenes/World_Zone01.unity',
         'Assets/WindrunnerProduction/World/Zone01Catalog.asset',
         'Assets/WindrunnerActivities/Runtime/PursuitHost.cs',
         'Assets/WindrunnerProduction/Tests/PlayMode/ZoneActivityFlowTests.cs',
         'Assets/WindrunnerProduction/Tests/PlayMode/ZoneNodePlacementTests.cs',
         'Assets/WindrunnerFrontend/Editor/Zone01WorldBuilding.cs',
         'Assets/EnvironmentVolumes/Tests/Editor/Zone01VolumeTests.cs',
         'Assets/FoliageRegions/Tests/Editor/Zone01FoliageTests.cs']
prior = {p:(root/p).read_bytes() for p in paths}
out=root/'Logs/BonusObjectives/baseline-recovery';out.mkdir(parents=True,exist_ok=True)
for i,(p,data) in enumerate(prior.items()): (out/str(i)).write_bytes(data)
(out/'paths.json').write_text(json.dumps(paths))
try:
    for p in paths:
        version='38cef9d9' if p in paths[:3] else '8ec17f85'
        (root/p).write_bytes(subprocess.check_output(['git','show',version+':'+p],cwd=root))
    for platform,filters,label in [
        ('EditMode','ProductionNodeRoutesAndWorldBuildingHierarchyRemainValid;NativeBlendingCameraOffsetsAndFastTraversal;NativeRegionsProfilesAndCameraBindings;ProductionTerrainContentAndMappingsSurviveReload',label_prefix+'-edit'),
        ('PlayMode','FourZoneQuestsUseNpcAbilitiesRetriesAndRealSaveReload;CinematicZoneFourQuestRenderedIntegration;ZoneProductionPlayerAcquiresEveryAuthoredAirNode',label_prefix+'-play')]:
        run=subprocess.run(['pwsh','-NoProfile','-File',str(runner),'-TestPlatform',platform,
                            '-Filter',filters,'-Label',label],cwd=root)
        print(platform,'baseline runner exit:',run.returncode)

finally:
    failed=[]
    for p,data in prior.items():
        for attempt in range(5):
            try:
                (root/p).write_bytes(data)
                break
            except OSError:
                if attempt==4: failed.append(p)
                else: time.sleep(1) # Windows can briefly retain an import/indexing handle after exit.
    if failed: raise RuntimeError('Restore failed; exact recovery bytes remain in '+str(out)+': '+str(failed))
    assert all((root/p).read_bytes()==data for p,data in prior.items())
    print('Integrated scene, catalog and pursuit source restored byte-for-byte.')
