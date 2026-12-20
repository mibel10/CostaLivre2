"""DXC dos shaders de piso com dublês explícitos da fronteira URP.

Conferência de sintaxe, tipos e perfis DXIL/SPIR-V sem os pacotes/Editor.
Não substitui traduzir ShaderLab no Editor nem renderizar no Player.
Com os includes oficiais use o validar_hlsl.py completo.
"""
from argparse import ArgumentParser
from pathlib import Path
from tempfile import TemporaryDirectory
import re
import subprocess

URP = "Packages/com.unity.render-pipelines.universal/ShaderLibrary"
CORE = """
#ifndef SSR_HLSL_STUB
#define SSR_HLSL_STUB
#define UNITY_BRANCH [branch]
#define CBUFFER_START(name) cbuffer name {
#define CBUFFER_END };
#define TEXTURE2D(name) Texture2D<half4> name
#define SAMPLE_TEXTURE2D(tex, samp, uv) tex.Sample(samp, uv)
#define SAMPLE_TEXTURE2D_LOD(tex, samp, uv, lod) tex.SampleLevel(samp, uv, lod)
#define SAMPLER(name) SamplerState name
#define FRONT_FACE_TYPE bool
#define FRONT_FACE_SEMANTIC SV_IsFrontFace
#define IS_FRONT_VFACE(face, frente, fundo) (face ? frente : fundo)
float3 _WorldSpaceCameraPos;
float4 _Time, _ZBufferParams, _ProjectionParams, _ScaledScreenParams;
float4x4 dboModel, dboView, dboViewProjection;
SamplerState sampler_LinearClamp;
float3 TransformObjectToWorld(float3 p){ return mul(dboModel, float4(p,1)).xyz; }
float4 TransformWorldToHClip(float3 p){ return mul(dboViewProjection,float4(p,1)); }
float4 TransformObjectToHClip(float3 p){ return TransformWorldToHClip(TransformObjectToWorld(p)); }
float3 TransformObjectToWorldNormal(float3 n){ return normalize(mul((float3x3)dboModel,n)); }
float3 SafeNormalize(float3 d){ return d*rsqrt(max(dot(d,d),.0001)); }
float3 TransformWorldToView(float3 p){ return mul(dboView,float4(p,1)).xyz; }
float3 TransformWorldToViewDir(float3 p,bool n){ return mul(dboView,float4(p,0)).xyz; }
float4 GetScaledScreenParams(){ return _ScaledScreenParams; }
void TransformNormalizedScreenUV(inout float2 uv){ uv += _ScaledScreenParams.zw; }
float2 GetNormalizedScreenSpaceUV(float4 p){ return p.xy / _ScaledScreenParams.xy; }
float3 GetWorldSpaceNormalizeViewDir(float3 p){ return normalize(_WorldSpaceCameraPos-p); }
float ComputeFogFactor(float z){return saturate(z);}
half3 MixFog(half3 col,half z){return col*z;}
float LinearEyeDepth(float raw,float4 z){return 1.0/(z.x*raw+z.y);}
struct VertexPositionInputs {float4 positionCS;float3 positionWS;};
VertexPositionInputs GetVertexPositionInputs(float3 p){
    VertexPositionInputs v;
    v.positionWS=TransformObjectToWorld(p);
    v.positionCS=TransformWorldToHClip(v.positionWS);
    return v;
}
#endif
"""
STUBS = {
    "Core.hlsl": CORE,
    "Lighting.hlsl": '''#include "Core.hlsl"
half3 GlossyEnvironmentReflection(half3 d,float3 p,half r,half k,float2 uv){return d*k+r*uv.x+p.y;}
struct Light {float3 direction; half3 color;};
Light GetMainLight(){Light l; l.direction=float3(.3,.94,0); l.color=half3(1,1,1); return l;}
''',
    "DeclareDepthTexture.hlsl": '''#include "Core.hlsl"
Texture2D<float> stubDepth;
float SampleSceneDepth(float2 uv){return stubDepth.SampleLevel(sampler_LinearClamp,uv,0);}
''',
    "DeclareOpaqueTexture.hlsl": '''#include "Core.hlsl"
Texture2D<half4> stubColor;
half3 SampleSceneColor(float2 uv){return stubColor.SampleLevel(sampler_LinearClamp,uv,0).rgb;}
''',
}


def main():
    p = ArgumentParser(description=__doc__)
    p.add_argument("--dxc", type=Path, required=True)
    p.add_argument("--clima-noturno", action="store_true", help="Inclui vidro, vitrine e letreiro no teste de sintaxe.")
    p.add_argument("--mar", action="store_true", help="Valida mar-base e mar com profundidade.")
    args = p.parse_args()
    harbor = Path(__file__).resolve().parents[2] / "Assets/HarborPrototype/Resources/Harbor"
    count = 0
    with TemporaryDirectory() as tmp:
        root = Path(tmp)
        (root / URP).mkdir(parents=True)
        for nome, fonte in STUBS.items():
            (root / URP / nome).write_text(fonte)
        nomes = ("CoastalPuddle", "CostaMarcasDeRua")
        if args.clima_noturno:
            nomes += ("CoastalAutoGlass", "CostaJanelaDistante", "CostaLetreiroNoturno")
        if args.mar:
            nomes += ("CoastalWater",)
        for nome in nomes:
            shader = (harbor / (nome + ".shader")).read_text(encoding="utf-8")
            for i, passagem in enumerate(re.findall(r"HLSLPROGRAM(.*?)ENDHLSL", shader, re.S)):
                fonte = root / f"{nome}{i}.hlsl"
                fonte.write_text(re.sub(r"(?m)^\s*#pragma.*$", "", passagem))
                for etapa, tipo in (("vertex", "vs"), ("fragment", "ps")):
                    entry = re.search(r"#pragma\s+" + etapa + r"\s+(\w+)", passagem)[1]
                    for destino, flags in (
                        ("DXIL", ["-DUNITY_REVERSED_Z=1", "-DUNITY_UV_STARTS_AT_TOP=1"]),
                        ("SPIR-V", ["-spirv", "-fspv-target-env=vulkan1.1", "-DUNITY_REVERSED_Z=1"]),
                        ("SPIR-V Mobile", ["-spirv", "-fspv-target-env=vulkan1.1", "-DSHADER_API_MOBILE=1"]),
                    ):
                        variantes = ((), ("-DCOSTA_AGUA_PROFUNDIDADE=1",)) if nome == "CoastalWater" else ((),)
                        for variante in variantes:
                            output = root / "probe.bin"
                            comando = [str(args.dxc), "-HV", "2018", "-I", str(root), "-I", str(harbor),
                                       "-T", tipo + "_6_0", "-E", entry, "-Fo", str(output), *flags, *variante, str(fonte)]
                            r = subprocess.run(comando, text=True, capture_output=True, timeout=30)
                            if r.returncode:
                                raise ValueError(f"{nome} passe {i} {destino} {entry} {variante}:\n{r.stderr}")
                            assert output.read_bytes()[:4] == (b"DXBC" if destino == "DXIL" else b"\x03\x02#\x07")
                            count += 1
    print(f"{count} compilações HLSL: DXIL/SPIR-V com dublês URP; sem Player.")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
