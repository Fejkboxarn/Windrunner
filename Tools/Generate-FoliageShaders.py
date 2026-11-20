import pathlib,re,json,hashlib
# Run from repository root. Fail closed on upstream changes until reviewed.
expected={entry['source']:entry['source_sha256'] for entry in json.loads(pathlib.Path('Documentation/FoliageShaderSources.json').read_text(encoding='utf-8'))}
for source,digest in expected.items():
 if hashlib.sha256(pathlib.Path(source).read_bytes()).hexdigest()!=digest:
  raise SystemExit('Upstream shader changed; audit before regeneration: '+source)
out=pathlib.Path('Assets/FoliageRegions/Shaders');ledger=[]
for name,label in [('TF_TreeBark','Tree Bark'),('TF_TreeLeaf','Tree Branch'),('TF_FWGrass','Grass')]:
 source=pathlib.Path(('Assets/WindrunnerCompatibility/TriForge/Shaders/' if name=='TF_TreeBark' else 'Assets/TriForge Assets/Fantasy Worlds - Common Files/Shaders/')+name+'.shader')
 s=source.read_text(encoding='utf-8-sig');s=re.sub(r'Shader\s+"[^"]+"','Shader "Windrunner/Environment/Regional '+label+'"',s,count=1)
 # Include once per independent HLSL program, after URP includes and material/global declarations.
 s=s.replace('float3 mod2D289(', '#include "Assets/FoliageRegions/Shaders/FoliageRegions.hlsl"\n\t\t\tfloat3 mod2D289(')
 # Programs without noise still need declarations for fragment tint evaluation.
 chunks=s.split('HLSLPROGRAM')
 for i in range(1,len(chunks)):
  code,sep,rest=chunks[i].partition('ENDHLSL')
  if 'FoliageRegions.hlsl' not in code:
   # Last URP include precedes declarations/functions.
   matches=list(re.finditer(r'^\s*#include[^\n]+',code,re.M));m=matches[-1];code=code[:m.end()]+'\n#include "Assets/FoliageRegions/Shaders/FoliageRegions.hlsl"\n'+code[m.end():]
  vertex_count=0
  for m in reversed(list(re.finditer(r'PackedVaryings VertexFunction\( Attributes input\s*\)\s*\{',code))):
   start=m.end();depth=1;j=start
   while depth:
    if code[j]=='{':depth+=1
    if code[j]=='}':depth-=1
    j+=1
   body=code[start:j-1]
   # Source motion-vector passes without foliage deformation must remain independent of TF globals.
   if 'TF_WIND_STRENGTH' not in body: continue
   body=body.replace('_TimeParameters.x','wr.time').replace('_Time.y','wr.time')
   body=re.sub(r'(float3 lerpResult41_\w+\s*=)[^;]+;',r'\1 wr.direction;',body)
   body=body.replace('TF_WIND_STRENGTH','wr.strength').replace('TF_ROTATION_MAP_INFLUENCE','wr.turbulence')
   marker=re.search(r'UNITY_SETUP_INSTANCE_ID\s*\(\s*input\s*\);',body).group(0)
   inject='\n WR_FoliageSample wr=WR_Evaluate(TransformObjectToWorld(input.positionOS.xyz),WR_LegacyDirection(TF_WIND_DIRECTION),TF_WIND_STRENGTH,_TimeParameters.x,TF_ROTATION_MAP_INFLUENCE);\n'
   assert marker in body
   body=body.replace(marker,marker+inject,1);code=code[:start]+body+code[j-1:];vertex_count+=1
  # Each fragment has its own PositionWS; use per-fragment tint, including terrain grass patch vertices.
  marker='float3 PositionWS = input.positionWS;'
  code=code.replace(marker,marker+'\n WR_FoliageSample wrColor=WR_Evaluate(PositionWS,float3(0,0,1),1,_TimeParameters.x,0);')
  # Replace native global color reads only in expression lines (never uniform declarations).
  mapping={'BiasShift':'x','Intensity':'y','Brightness':'z'}
  lines=[]
  for line in code.splitlines(True):
   if line.lstrip().startswith(('float TF_','int TF_')):lines.append(line);continue
   for prefix in ['TF_ColorVariance','TF_GrassVariance']:
    for suffix,component in [('BiasShift','x'),('Intensity','y')]:
     key=prefix+suffix;line=re.sub(r'\b'+key+r'\b',f'({key}*(1-wrColor.nativeColor.w)+wrColor.nativeColor.{component})',line)
    key=prefix+'Enable';line=re.sub(r'\b'+key+r'\b',f'lerp((float){key},1,wrColor.nativeColor.w)',line)
   for key in ['TF_BrightnessVariance','TF_GrassBrightnessVariance']:
    line=re.sub(r'\b'+key+r'\b',f'({key}*(1-wrColor.nativeColor.w)+wrColor.nativeColor.z)',line)
   if re.search(r'float3 BaseColor\s*=',line):line=line.rstrip()+'\n BaseColor *= wrColor.tint;\n'
   lines.append(line)
  chunks[i]=''.join(lines)+sep+rest
 result='HLSLPROGRAM'.join(chunks)
 # Keep vendor shader graph metadata as provenance, but this is a maintained generated compatibility variant.
 target=out/(name+'.shader');target.write_text(result,encoding='utf-8')
 ledger.append({'source':source.as_posix(),'source_sha256':hashlib.sha256(source.read_bytes()).hexdigest(),'variant':target.as_posix()})
pathlib.Path('Documentation/FoliageShaderSources.json').write_text(json.dumps(ledger,indent=2)+'\n',encoding='utf-8')
