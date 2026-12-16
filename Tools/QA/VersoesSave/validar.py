"""Bancada A/B, sem alteração de código de produção ou saves reais."""
import argparse
import hashlib
import json
import os
from pathlib import Path
from queue import Queue
import shutil
import struct
import subprocess
import tempfile
from threading import Thread
import xml.etree.ElementTree as ET

if not __debug__:
    raise SystemExit("Use Python sem -O para executar as verificações.")
ROOT = Path(__file__).resolve().parent
ap = argparse.ArgumentParser(description=__doc__)
ap.add_argument("--repo", type=Path, default=ROOT.parents[2])
ap.add_argument("--a", default="68fcd416e92e9c3eaf3e7388ee6319f0bd2f8502")
ap.add_argument("--b", default="HEAD")
args = ap.parse_args()
REPO = str(args.repo.resolve(strict=True))
DOTNET = os.environ.get("DOTNET", "dotnet")


def fixar(rev):
    # Ler cada comparação de um SHA imutável, mesmo se HEAD mudar durante a prova.
    return subprocess.check_output(["git", "-C", REPO, "rev-parse", "--verify",
                                    "--end-of-options", rev+"^{commit}"], text=True).strip()


A,B = fixar(args.a),fixar(args.b)
NOMES = ("CostaBank-v1.json", "CostaBank-solo-2.json", "CostaBank-solo-3.json")
CHAVE = "recibosServicoTeste"


def blob(rev, nome):
    return subprocess.check_output(["git", "-C", REPO, "show", f"{rev}:{nome}"])


def montar(root, nome, rev):
    projeto = root / nome
    projeto.mkdir()
    base = "Tools/LiberdadeSmokeTests/"
    refer = ET.fromstring(blob(rev, base + "LiberdadeSmokeTests.csproj"))
    fontes = {os.path.normpath(base + v.attrib["Include"]) for v in refer.findall(".//Compile")}
    fontes.add(base + "Adaptadores.cs")
    for fonte in sorted(fontes):
        (projeto / Path(fonte).name).write_bytes(blob(rev, fonte))
    shutil.copyfile(ROOT / "Bancada.cs", projeto / "Program.cs")
    (projeto / "Teste.csproj").write_text("""<Project Sdk="Microsoft.NET.Sdk">
      <PropertyGroup><OutputType>Exe</OutputType><TargetFramework>net8.0</TargetFramework>
        <ImplicitUsings>enable</ImplicitUsings><NoWarn>0649;0414</NoWarn></PropertyGroup>
    </Project>""")
    (projeto / "NuGet.Config").write_text("<configuration><packageSources><clear/></packageSources></configuration>")
    subprocess.run([DOTNET, "build", "-c", "Release", "--nologo", "-v:q"], cwd=projeto, check=True, timeout=30)
    return projeto / "bin/Release/net8.0/Teste.dll"


def chamar(asm, p, fase, slot, *args):
    r = subprocess.run([DOTNET, str(asm), fase, str(slot), *map(str, args)], cwd=p,
                       text=True, stdout=subprocess.PIPE, check=True, timeout=12)
    return r.stdout.strip()


def vivo(asm, p, fase, slot):
    filho = subprocess.Popen([DOTNET, str(asm), fase, str(slot)], cwd=p, text=True,
                             stdin=subprocess.PIPE, stdout=subprocess.PIPE)
    try:
        saida = Queue(maxsize=1)
        reader = Thread(target=lambda: saida.put(filho.stdout.readline()), daemon=True)
        reader.start()
        assert saida.get(timeout=8).strip() == "READY " + fase
        reader.join(timeout=2)
        assert not reader.is_alive()
        return filho
    except BaseException:
        filho.kill()
        filho.communicate()
        raise


def est(asm, p, slot, saldo, mochila=3):
    r = chamar(asm, p, "estado", slot)
    alvo = f"True:{saldo}:{mochila}" if saldo is not None else "False:-1:-1"
    assert r.splitlines()[-1] == alvo, (r, alvo)


def geracoes(p, slot, sufixo=""):
    r = {}
    for n in range(2):
        f = p / (NOMES[slot] + sufixo + "." + str(n))
        if f.exists():
            b = f.read_bytes()
            assert len(b) > 40 and b[8:40] == hashlib.sha256(b[:8]+b[40:]).digest(), f
            r[n] = (struct.unpack("<q", b[:8])[0], hashlib.sha256(b).hexdigest(), json.loads(b[40:]))
    return r


def recente(p, slot, sufixo=""):
    # Empate (não esperado aqui) mantém preferência do leitor por .0.
    g = geracoes(p, slot, sufixo)
    k = max(sorted(g), key=lambda k:g[k][0])
    return k,g[k][2]


with tempfile.TemporaryDirectory(prefix="costa-versoes-") as root:
    root = Path(root)
    a,b = montar(root, "A", A), montar(root, "B", B)
    print(f"A: {A}; B: {B}", flush=True)
    n = 0
    cenarios = 0
    def local():
        global n
        n+=1
        pasta=root/str(n)
        pasta.mkdir()
        return pasta

    for slot in range(3):
        saldo=103+slot*277
        for paridade in (1,2):
            # A aberto antes de B é recusado; A reaberto sobre uma v1 atrás de v2
            # tem ambos selos conhecidos e pode escrever sobre a geração incompatível.
            p=local()
            for outro in range(3):
                chamar(a,p,"base",outro,paridade)
            originais = {i:geracoes(p,i) for i in range(3) if i != slot}
            velho=vivo(a,p,"obsoleto",slot)
            try:
                chamar(b,p,"novo-v2",slot)
                idx, novo = recente(p,slot)
                assert novo["version"]==2 and novo[CHAVE][0]["quitado"] and novo["accounts"][0]["cash"]==saldo+40
                foto=geracoes(p,slot)
                velho.communicate("prosseguir\n",timeout=8)
                assert velho.returncode==0 and geracoes(p,slot)==foto
            finally:
                if velho.poll() is None:
                    velho.kill()
                    velho.communicate()
            est(a,p,slot,saldo)
            chamar(a,p,"saldo",slot,7,True)
            idx2, substituto=recente(p,slot)
            assert idx2==idx and substituto["version"]==1 and CHAVE not in substituto
            assert foto[idx][0] == geracoes(p,slot)[idx][0] and not any(
                    gen[2]["version"]==2 for gen in geracoes(p,slot).values())
            est(a,p,slot,saldo+7)
            assert all(geracoes(p,i)==v for i,v in originais.items())
            print(f"slot {slot+1} v2 em .{idx}: A obsoleto recusado; A reaberto {saldo}->{saldo+7}, perda de B {saldo+40}/mochila 4.",flush=True)
            cenarios+=1

            # v1 extensível: A aceita o saldo e a mochila de B, mas descarta o campo
            # que não existe na classe Book. Outra escrita de A apaga a última reserva do recibo.
            p=local()
            chamar(a,p,"base",slot,paridade)
            chamar(b,p,"novo-opcional",slot)
            idx,novo=recente(p,slot)
            assert novo["version"]==1 and novo[CHAVE][0]["quitado"]
            est(a,p,slot,saldo+40,4)
            chamar(a,p,"saldo",slot,7,True)
            assert CHAVE not in recente(p,slot)[1]
            assert any(CHAVE in gen[2] for gen in geracoes(p,slot).values())
            chamar(a,p,"saldo",slot,1,True)
            assert not any(CHAVE in gen[2] for gen in geracoes(p,slot).values())
            est(a,p,slot,saldo+48,4)
            print(f"slot {slot+1} v1 extensível em .{idx}: A manteve saldo/itens, mas perdeu recibo de B (primeiro na geração ativa, depois em ambas).",flush=True)
            cenarios+=1

        # Só se não houver geração v1 elegível: o A testado falha fechado.
        p=local()
        chamar(a,p,"base",slot,2)
        chamar(b,p,"novo-v2",slot)
        chamar(b,p,"repete-v2",slot)
        antes=geracoes(p,slot)
        assert len(antes)==2 and all(g[2]["version"]==2 for g in antes.values())
        est(a,p,slot,None)
        chamar(a,p,"saldo",slot,7,False)
        assert geracoes(p,slot)==antes
        print(f"slot {slot+1} duas v2: A falhou fechado; hashes intactos. Janela de uma v2 continua vulnerável.",flush=True)
        cenarios+=1

        # Autoridade isolada e rollback explícito para a cópia pré-migração.
        p=local()
        voltar=local()
        chamar(a,p,"base",slot,2)
        for i in range(2):
            f=p/(NOMES[slot]+"."+str(i))
            shutil.copyfile(f,voltar/f.name)
        chamar(b,p,"nova-autoridade",slot)
        antes=geracoes(p,slot,".isolado-prova")
        assert recente(p,slot,".isolado-prova")[1]["accounts"][0]["cash"]==saldo+40
        est(a,voltar,slot,saldo)
        chamar(a,voltar,"saldo",slot,7,True)
        est(a,voltar,slot,saldo+7)
        chamar(a,p,"saldo",slot,17,True) # exe antigo direto ainda só toca sua autoridade
        est(a,p,slot,saldo+17)
        assert geracoes(p,slot,".isolado-prova")==antes
        print(f"slot {slot+1} rollback em perfil separado e A direto: nova autoridade mantém {saldo+40}/mochila 4; sem merge.",flush=True)
        cenarios+=1

        # Mesmo um marcador no sidecar fisicamente sincronizado não participa
        # da publicação do saldo. Parada em cada ordem mostra as duas falhas.
        for ordem in ("credito-antes","marca-antes"):
            p=local()
            chamar(a,p,"base",slot,2)
            chamar(b,p,"marca-pendente",slot)
            filho=vivo(a,p,ordem,slot)
            filho.kill()
            filho.communicate(timeout=4)
            assert filho.returncode != 0
            rec_path=p/(NOMES[slot]+".sidecar-prova")
            recibo=json.loads(rec_path.read_text())
            credito=ordem=="credito-antes"
            assert recibo["quitado"] != credito
            est(a,p,slot,saldo+(40 if credito else 0))
            if credito:
                _, premiado=recente(p,slot)
                id_credito=premiado["accounts"][0]["history"][-1]["id"]
                hash_credito=max(geracoes(p,slot).values())[1]
                chamar(a,p,"girar",slot)
                assert all(g[1] != hash_credito for g in geracoes(p,slot).values())
                assert not any(x["id"]==id_credito for x in recente(p,slot)[1]["accounts"][0]["history"])
            chamar(a,p,"reenvio-prova",slot)
            est(a,p,slot,saldo+(92 if credito else 0))
            assert json.loads(rec_path.read_text())["quitado"] is True
            print(f"slot {slot+1} sidecar {ordem}: " +
                ("reenvio após perda dos selos e histórico duplicou o crédito de teste."
                 if credito else "marca quitada sobreviveu; recompensa nunca entrou."),
                flush=True)
            cenarios+=1
    assert cenarios==24
    print("24/24 cenários A/B sobre livros descartáveis, .NET 8, sem Player ou saves do usuário.",flush=True)
