"""Collect executed evidence; never infer a passing result from a missing run."""
import json, xml.etree.ElementTree as ET
from pathlib import Path
root = Path(__file__).resolve().parents[1]
runs = []
for label in ['bonus-core-01', 'bonus-edit-02', 'bonus-edit-03', 'bonus-edit-04', 'bonus-play-01',
              'bonus-edit-05', 'bonus-play-full-02', 'bonus-final-edit-06', 'bonus-baseline-cast-01',
              'bonus-final-play-03', 'bonus-final-edit-full-07', 'bonus-final-edit-08', 'bonus-final-play-04']:
    path = root / 'Logs/CharacterShader' / (label + '.xml')
    if not path.exists(): raise FileNotFoundError(path)
    run = ET.parse(path).getroot()
    runs.append(dict(label=label, result=run.get('result'), total=int(run.get('total')), passed=int(run.get('passed')),
                     failed=int(run.get('failed')), xml=str(path.relative_to(root)).replace('\\','/'),
                     failures=[dict(test=t.get('fullname'), message=t.findtext('failure/message')) for t in run.findall('.//test-case') if t.get('result') == 'Failed']))
result = dict(branch='feature/zone01-world-blockout', recoveryCheckpoint='38cef9d9', cleanupCheckpoint='b84502ed',
              unity='6000.6.2f1', tests=runs,
              world=json.loads((root/'Logs/BonusObjectives/world-preservation.json').read_text()),
              retirement=json.loads((root/'Logs/BonusObjectives/cleanup-audit.json').read_text()),
              build=json.loads((root/'Logs/BonusObjectives/build-result.json').read_text()),
              renderedEvidence='Logs/BonusObjectives/RenderedRelease',
              renderedPlayerExitCode=0,
              renderedPlayerLog='Logs/BonusObjectives/rendered-guard-player.log',
              renderedScope='Standalone D3D11, disposable memory session; scripted verified kill facts, actual collectible and PursuitHost interactions; temporary capture/reward catalog entries exist only in player memory.',
              acceptanceComplete=False,
              pending=['Manual authoring window/Scene handles ergonomics and screenshots (no desktop control authorized)',
                       'Real player-driven bonus combat/capture, death/respawn and visual acceptance',
                       'Existing four-story-quest Cast path fails in both integrated and pre-integration scene/catalog comparison',
                       'Existing extra Air Node route spacing exceeds the old 35m layout gate; original node-count test expects eight, actual scene has nineteen'],
              deliberatelyUnsupported=['XP economy','Numeric relationship reputation','Repeatable bonus reward payouts','Reset-on-exit with permanently consumed collections'])
(root/'Documentation/BonusObjectivesValidation.json').write_text(json.dumps(result, indent=2), encoding='utf-8')
print('Recorded', len(runs), 'executed test runs; full acceptance remains false.')
