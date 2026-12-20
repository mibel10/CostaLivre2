"""Valida o núcleo do verniz e as bifurcações do passe DXC sem instalar Unity."""
import argparse
import math
from pathlib import Path
import random
import subprocess
import tempfile

RAIZ = Path(__file__).resolve().parents[3]
ARTE = RAIZ / "Assets/HarborPrototype/Resources/Harbor"


def perola(rgb, ndv):
    rasante = 1-min(max(ndv,0),1)
    peso = rasante*rasante*(.36+rasante*.64)*.70
    brilho = sum(a*b for a,b in zip(rgb,(.2126,.7152,.0722)))
    filme = [q + (f-q)*rasante for q,f in zip((1.21,.96,.80),(.78,.94,1.20))]
    return [min(1,max(0,t + (t*k + (.023 + .047*brilho)*(k-.56)-t)*peso))
            for t,k in zip(rgb,filme)]


def validar():
    sorte=random.Random(2607)
    n=0
    for _ in range(2000):
        rgb = [sorte.random() for _ in range(3)]
        assert perola(rgb,1)==rgb
        for vista in range(37):
            p=perola(rgb,vista/36)
            assert all(math.isfinite(q) and 0 <= q <= 1 for q in p)
            # No pior ângulo, limitar a resposta do pigmento a 20 pontos
            # percentuais. A tinta do usuário não vira outra desde qualquer ângulo.
            assert max(abs(a-b) for a,b in zip(rgb,p)) < .20
            n+=1
    assert perola([.15,.15,.15],0)[2] > perola([.15,.15,.15],0)[0]
    print(f"{n} combinações cor/olhar; cor preservada de frente, efeito limitado.")

    corpo=(ARTE/"CostaVernizVeicular.shader").read_text()
    funcao=corpo[corpo.index("half4 CostaFragmentoVeicular"):corpo.index("// Usar geometria/luz/GI")]
    assert 'return UniversalFragmentPBR' in funcao and 'dados.emission' not in funcao
    assert all(f'/{p}"' in corpo for p in ("ShadowCaster","DepthOnly","DepthNormalsOnly","MotionVectors"))
    return funcao


def dxc(exec_dxc, funcao):
    cabecalho = r'''
#include "CostaVernizVeicular.hlsl"
struct InputData { half3 normalWS; half3 viewDirectionWS; float3 positionWS; };
struct SurfaceData { half3 albedo; half smoothness; half clearCoatMask;
    half clearCoatSmoothness; half3 emission; };
float3 TransformWorldToObject(float3 p) { return p - float3(2,2,1); }
half4 UniversalFragmentPBR(InputData e, SurfaceData s) {
    return half4(s.albedo*(.57h+s.smoothness*.22h+s.clearCoatMask*.15h)+s.emission,1);
}
'''
    entrada = r'''
half4 Testar(float4 p:SV_POSITION, half4 uv:TEXCOORD0) : SV_TARGET0 {
    InputData e; SurfaceData s;
    e.normalWS = normalize(half3(uv.x,uv.y,1)); e.viewDirectionWS = normalize((half3)p.xyz);
    e.positionWS = p.xyz; s.albedo = uv.rgb; s.smoothness = uv.a;
    s.clearCoatMask = .8h; s.clearCoatSmoothness = .89h; s.emission = uv.rgb*.2h;
    return CostaFragmentoVeicular(e,s);
}
'''
    with tempfile.TemporaryDirectory(prefix="verniz-dxc-") as pasta:
        fonte=Path(pasta)/"verniz.hlsl"
        fonte.write_text(cabecalho+funcao+entrada)
        saida=Path(pasta)/"verniz.bin"
        for spv in (False,True):
            for lente in (False, True):
                args=[str(exec_dxc.resolve()), "-I",str(ARTE),"-T","ps_6_0","-E","Testar","-Fo",str(saida)]
                if spv: args += ["-spirv","-fspv-target-env=vulkan1.1"]
                if lente: args += ["-D_EMISSION"]
                subprocess.run([*args,str(fonte)],check=True)
                assert saida.read_bytes()[:4] == (b'\x03\x02#\x07' if spv else b'DXBC')
        print("4/4 variantes isoladas de cor/lente em DXIL e SPIR-V. Não importa ShaderLab.")


if __name__ == "__main__":
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--dxc", type=Path)
    args=parser.parse_args()
    f=validar()
    if args.dxc: dxc(args.dxc,f)
