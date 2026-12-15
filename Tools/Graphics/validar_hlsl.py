"""Compilação de controle dos passes HLSL, fora do editor (não é uma build Unity).

Exemplo: python3 Tools/Graphics/validar_hlsl.py --dxc /caminho/dxc
    --graphics /caminho/Graphics --todas

Use o repositório oficial Unity-Technologies/Graphics com os pacotes
Universal, Universal-config e Core da versão do jogo. Nada é baixado.
DXC usa SM 6.0; as macros selecionam ramificações do HLSL, não emulam
hardware, stripping, ShaderLab, compilador de um console ou driver.
"""
from argparse import ArgumentParser
from concurrent.futures import ThreadPoolExecutor
from itertools import product
from pathlib import Path
import json
import re
import subprocess
import tempfile


RAIZ = Path(__file__).resolve().parents[2]
URP = "com.unity.render-pipelines.universal"
PERFIS = ("DXIL", "SPIRV", "SPIRV-Mobile")


def variantes(fonte, etapa, todas):
    grupos = []
    diretivas = r"(?m)^\s*#pragma[ \t]+(multi_compile|shader_feature)(\w*)[ \t]*(.*)$"
    for familia, tipo, valores in re.findall(diretivas, fonte):
        if tipo.endswith("_fragment") and etapa != "fragment":
            continue
        if tipo.endswith("_vertex") and etapa != "vertex":
            continue
        if familia == "multi_compile" and tipo == "_fog":
            grupos.append(("", "FOG_LINEAR", "FOG_EXP", "FOG_EXP2"))
        elif familia == "multi_compile" and tipo == "_instancing":
            grupos.append(("", "INSTANCING_ON"))
        else:
            escolhas = valores.split("//")[0].split()
            if not escolhas:
                raise ValueError("diretiva sem lista explícita: " + familia + tipo)
            opcoes = tuple("" if s in ("_", "__") else s for s in escolhas)
            # A forma de um único shader_feature também tem a variante desligada.
            if familia == "shader_feature" and len(opcoes) == 1 and opcoes[0]:
                opcoes = ("", *opcoes)
            grupos.append(opcoes)
    if not todas:
        grupos = [g[:1] for g in grupos]
    for opcoes in product(*grupos):
        yield tuple(x for x in opcoes if x)


def passes(arquivo):
    texto = arquivo.read_text(encoding="utf-8-sig")
    comum = "\n".join(re.findall(r"\bHLSLINCLUDE\b(.*?)\bENDHLSL\b", texto, re.S))
    programas = re.findall(r"\bHLSLPROGRAM\b(.*?)\bENDHLSL\b", texto, re.S)
    if not programas or len(programas) != texto.count("HLSLPROGRAM"):
        raise ValueError(f"{arquivo}: formato de shader não reconhecido")
    for indice, corpo in enumerate(programas):
        fonte = comum + "\n" + corpo
        alvo = re.search(r"#pragma\s+target\s+(\d)\.(\d)", fonte)
        nivel = "".join(alvo.groups()) if alvo else "25"
        for etapa in ("vertex", "fragment"):
            entrada = re.search(r"#pragma\s+" + etapa + r"\s+(\w+)", fonte)
            if not entrada:
                raise ValueError(f"{arquivo}: sem {etapa} no passe {indice}")
            yield fonte, indice, nivel, etapa, entrada[1]


def programas(pasta, todos, selecionados=None):
    for arquivo in sorted((RAIZ / "Assets" / "HarborPrototype").rglob("*.shader")):
        if selecionados is not None and arquivo.resolve() not in selecionados:
            continue
        for fonte, indice, nivel, etapa, entrada in passes(arquivo):
            caminho = pasta / f"{arquivo.stem}-{indice}-{etapa}.hlsl"
            if caminho.exists():
                raise ValueError(f"Nome repetido: {caminho.name}")
            caminho.write_text(re.sub(r"(?m)^[ \t]*#pragma.*$", "", fonte), encoding="utf-8")
            for perfil in PERFIS:
                for opcoes in variantes(fonte, etapa, todos):
                    yield caminho, arquivo.parent, nivel, etapa, entrada, perfil, opcoes


def compilar(config, tarefa):
    indice, (caminho, includes, nivel, etapa, entrada, perfil, opcoes) = tarefa
    spv = perfil.startswith("SPIRV")
    defines = ["UNITY_COMPILER_DXC", "UNITY_COMPILER_HLSL", "UNITY_VERSION=600030",
               "SHADER_STAGE_" + etapa.upper(), "SHADER_TARGET=" + nivel,
               "SHADER_API_VULKAN" if spv else "SHADER_API_D3D11"]
    if perfil.endswith("-Mobile"):
        defines.append("SHADER_API_MOBILE")
    saida = caminho.parent / f"{indice}.bin"
    args = [str(config.dxc), "-HV", "2018", "-I", str(config.graphics), "-I", str(includes),
            "-T", "vs_6_0" if etapa == "vertex" else "ps_6_0", "-E", entrada,
            "-Fo", str(saida)]
    if spv:
        args.extend(("-spirv", "-fspv-target-env=vulkan1.1"))
    args.extend("-D" + d for d in (*defines, *opcoes))
    r = subprocess.run([*args, str(caminho)], text=True, capture_output=True, timeout=60)
    rotulo = f"{caminho.stem}: {entrada} {perfil} {' '.join(opcoes)}"
    erros = [s for s in r.stderr.splitlines() if "error:" in s]
    if r.returncode or not saida.exists():
        return rotulo, erros or [r.stderr[-1800:] or str(r.returncode)], set()
    with saida.open("rb") as b:
        if b.read(4) != (b"\x03\x02#\x07" if spv else b"DXBC"):
            return rotulo, ["Saída DXIL/SPIR-V inválida"], set()
    avisos = {s for s in r.stderr.splitlines() if "warning:" in s}
    return rotulo, [], avisos


def main():
    p = ArgumentParser(description=__doc__)
    p.add_argument("--graphics", required=True, type=Path)
    p.add_argument("--dxc", required=True, type=Path)
    p.add_argument("--todas", action="store_true", help="Cruza as combinações multi_compile e shader_feature locais.")
    p.add_argument("--shader", action="append", type=Path,
                   help="Compila só este shader do jogo (repita para cada arquivo).")
    p.add_argument("--avisos", action="store_true")
    p.add_argument("--jobs", type=int, default=2, choices=range(1, 9))
    config = p.parse_args()
    config.dxc = config.dxc.resolve()
    config.graphics = config.graphics.resolve()
    selecionados = {c.resolve() for c in config.shader} if config.shader else None
    raiz_shaders = (RAIZ / "Assets" / "HarborPrototype").resolve()
    if selecionados and any(not c.is_file() or c.suffix != ".shader" or raiz_shaders not in c.parents
                             for c in selecionados):
        p.error("--shader precisa apontar para um arquivo .shader em Assets/HarborPrototype")
    pacotes = config.graphics / "Packages"
    pacote = json.loads((pacotes / URP / "package.json").read_text(encoding="utf-8-sig"))
    projeto = json.loads((RAIZ / "Packages" / "manifest.json").read_text(encoding="utf-8-sig"))
    esperado = projeto["dependencies"][URP]
    if pacote["version"] != esperado:
        p.error(f"URP {pacote['version']}, esperado {esperado}")
    print(f"URP {esperado}, DXC externo, sem Unity/driver", flush=True)
    with tempfile.TemporaryDirectory() as tmp, ThreadPoolExecutor(config.jobs) as pool:
        tarefas = list(programas(Path(tmp), config.todas, selecionados))
        if not tarefas:
            p.error("Nenhum programa encontrado")
        avisos = set()
        erros = 0
        for rotulo, mensagens, notas in pool.map(lambda t: compilar(config, t), enumerate(tarefas)):
            if mensagens:
                erros += 1
                print(rotulo, *mensagens[:5], sep="\n", flush=True)
            avisos.update(notas)
        if config.avisos:
            print(*sorted(avisos), sep="\n")
        print(f"{len(tarefas)-erros}/{len(tarefas)} compilações, {erros} falhas, "
              f"{len(avisos)} avisos distintos (incluindo os pacotes)")
        return int(erros > 0)


if __name__ == "__main__":
    raise SystemExit(main())
