"""Summarize executed regression runs and compare equivalent player build warnings."""
from pathlib import Path
import json, re, xml.etree.ElementTree as ET
root=Path(__file__).resolve().parents[1]; logs=root/'Logs/BonusObjectives'
runs=[]
for path in sorted(logs.glob('regression-*.xml')):
    r=ET.parse(path).getroot()
    runs.append(dict(label=path.stem,result=r.get('result'),total=r.get('total'),passed=r.get('passed'),failed=r.get('failed'),skipped=r.get('skipped'),
                     failures=[dict(test=t.get('fullname'),message=t.findtext('failure/message')) for t in r.findall('.//test-case') if t.get('result')=='Failed']))
old=json.loads((logs/'pre-regression-build-result.json').read_text());new=json.loads((logs/'build-result.json').read_text())
final=[next(r for r in runs if r['label']==label) for label in ['regression-all-edit-03','regression-all-play-01']]
assert all(r['result']=='Passed' and int(r['failed'])==0 and int(r['skipped'])==0 for r in final), final
def normalize(w):
    return re.sub(r'\(\d+,\d+\)(?=: warning)', '(line,column)',w.replace('\\','/'))
before={normalize(w) for w in old['warningDetails']};after={normalize(w) for w in new['warningDetails']}
earlier=(root/'Logs/CharacterShader/bonus-build-release-03.log').read_text(errors='replace')
signatures=lambda messages:{w.splitlines()[0] for w in messages}
foliage=(root/'Logs/FoliageRegions/windows-build-validated.log').read_text(errors='replace')
result=dict(baseline='8ec17f85',runs=runs,finalSuites=final,build=new,
            warnings=dict(previousCount=old['warnings'],currentCount=new['warnings'],added=sorted(after-before),removed=sorted(before-after),
                          addedSignatures=sorted(signatures(after)-signatures(before)),removedSignatures=sorted(signatures(before)-signatures(after)),
                          precedingEquivalentBuild='Logs/CharacterShader/bonus-build-release-03.log',precedingEquivalentWarningCount=74,
                          reappearingWarningsPreviouslyRecorded={w:w in foliage for w in sorted(signatures(after)-signatures(before))},
                          historicalFoliageBuild='Logs/FoliageRegions/windows-build-validated.log',
                          incomingSignaturesAbsentFromPrecedingBuild=[w.splitlines()[0] for w in old['warningDetails'] if w.splitlines()[0] not in earlier]),
            content=json.loads((logs/'regression-content.json').read_text()),
            standalone=dict(exitCode=0,log='Logs/BonusObjectives/regression-player.log',screenshots='Logs/BonusObjectives/RenderedRegression',
                            scope='Disposable memory-only D3D11 player: scripted kill facts, actual collection and pursuit interactions. Shared-progress and collection-completion renders inspected.'),
            manualAcceptanceComplete=False,
            baselineScope='Recovery scene/catalog and pre-Bonus pursuit eligibility gate; original acceptance fixtures/validator. Current shared runtime; Cast/projectile/relay code is unchanged. Not a complete historical checkout.',
            manualAcceptance='Real-input traversal/interception and designer/visual acceptance remain manual. Scripted airborne Cast setup temporarily disables only the test actor motor; target movement, input, projectile and progression remain production code.')
(root/'Documentation/BonusObjectiveRegressionValidation.json').write_text(json.dumps(result,indent=2))
print(json.dumps(dict(runs=len(runs),build=new['result'],warningCount=new['warnings'],
                      addedWarningSignatures=result['warnings']['addedSignatures'],removedWarningSignatures=result['warnings']['removedSignatures']),indent=2))
