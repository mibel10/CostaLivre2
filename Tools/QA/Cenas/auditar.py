"""Audita cenas de texto e vínculos de inicialização sem abrir ou alterar o projeto."""
import json
import re
from pathlib import Path

RAIZ = Path(__file__).resolve().parents[3]
INICIAL = "Assets/Scenes/HarborRun.unity"
CABECALHO = re.compile(r"^--- !u!(\d+) &(-?\d+)(?: stripped)?\s*$", re.M)
ARQUIVO = re.compile(r"\{fileID: (-?\d+)\}")
GUID = r"([a-f0-9]{32})"


def exigir(condicao, mensagem):
    if not condicao:
        raise ValueError(mensagem)


def ler(arquivo):
    return arquivo.read_text(encoding="utf-8-sig")


def guid(arquivo):
    meta = Path(str(arquivo) + ".meta")
    chave = re.search(r"^guid: " + GUID + "$", ler(meta), re.M)
    exigir(chave, f"{meta}: GUID ausente")
    return chave[1]


def objetos(arquivo):
    texto = ler(arquivo)
    cabecalhos = list(CABECALHO.finditer(texto))
    exigir(cabecalhos, f"{arquivo}: não é cena YAML de texto")
    indices = {}
    for i, item in enumerate(cabecalhos):
        fim = cabecalhos[i + 1].start() if i + 1 < len(cabecalhos) else len(texto)
        exigir(item[2] not in indices, f"{arquivo}: fileID repetido {item[2]}")
        indices[item[2]] = (item[1], texto[item.end():fim])
    # Referências externas (com GUID) pertencem a outros arquivos ou pacotes.
    faltando = set(ARQUIVO.findall(texto)) - {"0"} - indices.keys()
    exigir(not faltando, f"{arquivo}: fileIDs locais ausentes {sorted(faltando)}")
    return indices


def vinculos(raiz, indices):
    script = guid(raiz / "Assets/HarborPrototype/HarborRun.cs")
    donos = [dados for tipo, dados in indices.values() if tipo == "114" and
             re.search(r"^  m_Script: \{fileID: 11500000, guid: " + script + ",", dados, re.M)]
    exigir(len(donos) == 1, f"HarborRun: esperava um controlador, encontrei {len(donos)}")
    dono = donos[0]

    def componente(dados, chave, tipo):
        ref = re.search(r"^  " + chave + r": \{fileID: (-?\d+)\}$", dados, re.M)
        exigir(ref and ref[1] in indices and indices[ref[1]][0] == tipo, f"{chave}: vínculo incorreto")
        return indices[ref[1]][1]

    def ativo(dados, nome):
        go = componente(dados, "m_GameObject", "1")
        exigir("  m_IsActive: 1\n" in go and "  m_Enabled: 1\n" in dados, f"{nome}: inativo")

    ativo(dono, "HarborRun")
    for chave, tipo in (("followCamera", "20"), ("sun", "108"), ("volume", "114")):
        ativo(componente(dono, chave, tipo), chave)
    exigir(re.search(r"^  blockoutShader: \{fileID: 4800000, guid: " + GUID + ",", dono, re.M),
           "Shader ausente na cena de entrada")
    entrada = raiz / "Assets/InputSystem_Actions.inputactions"
    exigir(re.search(r"^  inputActions: \{fileID: -?[1-9]\d*, guid: " + guid(entrada) + ",", dono, re.M),
           "InputActionAsset diferente na cena")
    mapas = [m for m in json.loads(ler(entrada))["maps"] if m["name"] == "Player"]
    exigir(len(mapas) == 1, "Mapa Player ausente ou duplicado")
    acoes = {"Move", "Sprint", "Look", "Interact", "Jump", "Crouch"}
    for campo, atributo in (("actions", "name"), ("bindings", "action")):
        faltando = acoes - {b[atributo] for b in mapas[0][campo]}
        exigir(not faltando, f"Player/{campo}: {sorted(faltando)}")


def auditar(raiz=RAIZ):
    versao = ler(raiz / "ProjectSettings/ProjectVersion.txt").splitlines()[0]
    deps = json.loads(ler(raiz / "Packages/manifest.json"))["dependencies"]
    lock = json.loads(ler(raiz / "Packages/packages-lock.json"))["dependencies"]
    divergencias = [k for k, v in deps.items() if lock.get(k, {}).get("version") != v]
    exigir(not divergencias, f"Manifesto difere do lockfile: {divergencias}")

    build = ler(raiz / "ProjectSettings/EditorBuildSettings.asset")
    entradas = re.findall(r"^  - enabled: 1\n    path: (.+)\n    guid: " + GUID + "$", build, re.M)
    exigir(entradas and entradas[0][0] == INICIAL and len(entradas) == build.count("  - enabled: 1\n"),
           "A primeira cena habilitada deve ser HarborRun e todas devem ter path e GUID")
    exigir(len({g for _, g in entradas}) == len(entradas), "Cena duplicada no build")
    for caminho, esperado in entradas:
        exigir((raiz / caminho).is_file() and guid(raiz / caminho) == esperado,
               f"GUID/caminho da cena incorreto: {caminho}")

    cenas = sorted((raiz / "Assets").rglob("*.unity"))
    vistos = set()
    total = 0
    for arquivo in cenas:
        chave = guid(arquivo)
        exigir(chave not in vistos, f"GUID de cena duplicado: {arquivo}")
        vistos.add(chave)
        indices = objetos(arquivo)
        total += len(indices)
        if arquivo == raiz / INICIAL:
            vinculos(raiz, indices)
    return (f"{versao}; {len(deps)} dependências diretas / {len(lock)} no lock; "
            f"{len(cenas)} cenas YAML / {len(entradas)} no build; {total} objetos; "
            "fileIDs internos e vínculos iniciais verificados. "
            "Não valida importação, GUIDs de pacotes nem execução no Editor.")


if __name__ == "__main__":
    print(auditar())
