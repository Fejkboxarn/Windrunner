"""Pinned BK surface models using Windrunner's existing regional evaluator.
Never edits imported source. Re-audit source updates before changing hashes.
"""
from pathlib import Path
import hashlib, json, re, uuid

root = Path(__file__).resolve().parents[1]
pins = json.loads((root / 'Tools/BKFoliageShaderSources.json').read_text())
out = root / 'Assets/FoliageRegions/BK/Shaders'
for family, expected in pins.items():
    source = root / ('Assets/BK/Pure_Common/Shaders/BK_' + family + '.shader')
    assert hashlib.sha256(source.read_bytes()).hexdigest() == expected, str(source)
    text = source.read_text(encoding='utf-8-sig')
    text = text.split('/*ASEBEGIN')[0] # Generated variants are not editable Amplify graphs.
    text = re.sub(r'Shader "[^"]+"', 'Shader "Windrunner/Environment/BK Regional ' + family + '"', text, count=1)
    # These functions are compiled in every pass, retaining source pass layouts.
    marker = '#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Filtering.hlsl"'
    assert marker in text
    text = text.replace(marker, marker + '\n#include "Assets/FoliageRegions/Shaders/FoliageRegions.hlsl"\nfloat3 TF_WIND_DIRECTION;\nfloat TF_WIND_STRENGTH, TF_GRASS_WIND_STRENGTH;\nint TF_EnableGrassWind;\n')
    # TEXCOORD3 stores a derived root anchor, never replacing source vertex colours.
    text, attrs = re.subn(r'(float[34] positionOS\s*:\s*POSITION;)', r'\1\nfloat2 wrAnchor : TEXCOORD3;', text)
    assert attrs > 0
    vertex = re.compile(r'PackedVaryings VertexFunction\( Attributes input\s*\).*?return output;\s*}', re.S)
    def patch_vertex(match):
        s = re.sub(r'UNITY_SETUP_INSTANCE_ID\(\s*input\s*\);', 'UNITY_SETUP_INSTANCE_ID(input);', match[0])
        start = 'UNITY_SETUP_INSTANCE_ID(input);'
        assert start in s
        strength = 'TF_WIND_STRENGTH'
        locals = '\nWR_FoliageSample wr = WR_Evaluate(TransformObjectToWorld(input.positionOS.xyz), normalize(TF_WIND_DIRECTION + float3(0,0,0.000001)), '+strength+', _TimeParameters.x, 0.6);\n'
        locals += 'float WindPower = wr.strength, WindSpeed = 1, WindBurstsPower = 1, WindBurstsSpeed = 2, WindBurstsScale = 3;\nfloat MicroPower = wr.strength * 0.25, MicroSpeed = 1, MicroFrequency = 2;\n'
        if family == 'Grass': locals = locals.replace('wr.strength * 0.25', 'wr.strength * 0.25 * TF_GRASS_WIND_STRENGTH')
        # Regional integrated clocks, including noise panning; do not reset phases.
        s = s.replace('_TimeParameters.x', 'wr.time').replace('_Time.y', 'wr.time')
        s = s.replace(start, start + locals, 1)
        pattern = r'(float3 vertexValue = [^;]+;)'
        def orient(m):
            enable = ' * TF_EnableGrassWind' if family == 'Grass' else ''
            return m[0] + '\nfloat3 wrWorld = float3(wr.direction.x * vertexValue.x + wr.direction.z * vertexValue.z, vertexValue.y, wr.direction.z * vertexValue.x - wr.direction.x * vertexValue.z);\nvertexValue = mul((float3x3)GetWorldToObjectMatrix(), wrWorld) * saturate(input.wrAnchor.x)' + enable + ';\n'
        s, n = re.subn(pattern, orient, s)
        assert n == 1, (family, n)
        return s
    text, passes = vertex.subn(patch_vertex, text)
    assert passes >= 5, (family, passes)
    # Keep all BK palette/gradient/noise/normal/lighting expressions; only regional tint.
    text = re.sub(r'(float3 BaseColor = [^;]+;)', r'\1\nBaseColor *= WR_Evaluate(PositionWS,float3(0,0,1),1,_TimeParameters.x,0).tint;', text)
    # Source grass distance fade otherwise depends on a BK manager. Keep package 150m default.
    if family == 'Grass':
        text = text.replace('GrassRenderDist * _DepthFadeMultiplier', '150.0 * _DepthFadeMultiplier')
    path = out / ('BK_' + family + '.shader')
    path.write_text(text, encoding='utf-8')
    meta = Path(str(path)+'.meta')
    if not meta.exists(): meta.write_text('fileFormatVersion: 2\nguid: '+uuid.uuid4().hex+'\n')
    print(f'{family}: {passes} wind passes; original surface expressions retained')

