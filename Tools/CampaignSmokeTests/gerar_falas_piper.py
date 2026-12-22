#!/usr/bin/env python3
"""Prepara e gera offline as falas pendentes do Beta v0.9 com Piper TTS.

Segue os parâmetros de Tools/CampaignSmokeTests/VOZES.md:
- Modelo: rhasspy/piper-voices pt_BR/faber/medium v1.0.0
- noise_scale: 0.51 | noise_w_scale: 0.32
- Saída: mono PCM16 a 22.050 Hz, passa-alta 65 Hz, ajuste opcional Praat/Parselmouth,
  normalização com limitador suave e fade de entrada/saída de 6 ms.

Uso:
  python Tools/CampaignSmokeTests/gerar_falas_piper.py --verificar
  python Tools/CampaignSmokeTests/gerar_falas_piper.py --dry-run
  python Tools/CampaignSmokeTests/gerar_falas_piper.py --modelo caminho/pt_BR-faber-medium.onnx
"""
from array import array
import argparse
import hashlib
import json
import math
import shutil
import subprocess
import sys
import wave
from pathlib import Path

RAIZ = Path(__file__).resolve().parents[2]
MANIFESTO_PADRAO = Path(__file__).with_name("falas_beta09_pendentes.json")
SAIDA_PADRAO = RAIZ / "Assets/HarborPrototype/Resources/Harbor/Falas"


def carregar_manifesto(caminho):
    dados = json.loads(caminho.read_text(encoding="utf8"))
    for chave in ("modelo", "noise_scale", "noise_w_scale", "taxa_hz", "canais", "bits", "filtro_passa_alta_hz", "fade_ms", "perfis", "falas"):
        if chave not in dados:
            raise ValueError(f"Campo obrigatório ausente no manifesto: {chave}")
    if dados["taxa_hz"] != 22050 or dados["canais"] != 1 or dados["bits"] != 16:
        raise ValueError("Formato esperado pelo jogo: mono PCM16 a 22.050 Hz.")
    return dados


def validar_manifesto(manifesto):
    falas = manifesto["falas"]
    perfis = manifesto["perfis"]
    if not falas:
        raise ValueError("Manifesto sem falas.")
    arquivos_cache = {}
    chamadas = 0
    for fala_id, item in falas.items():
        for campo in ("personagem", "perfil", "origem", "linhas", "pt", "en"):
            if campo not in item or not item[campo]:
                raise ValueError(f"{fala_id}: campo obrigatório ausente ou vazio ({campo})")
        if item["perfil"] not in perfis:
            raise ValueError(f"{fala_id}: perfil desconhecido ({item['perfil']})")
        caminho_origem = RAIZ / item["origem"]
        if not caminho_origem.is_file():
            raise ValueError(f"{fala_id}: arquivo de origem não encontrado ({item['origem']})")
        if caminho_origem not in arquivos_cache:
            arquivos_cache[caminho_origem] = caminho_origem.read_text(encoding="utf8")
        fonte = arquivos_cache[caminho_origem]
        pt_completo = f"{item['personagem']}: {item['pt']}"
        en_completo = f"{item['personagem']}: {item['en']}"
        if pt_completo not in fonte:
            raise ValueError(f"{fala_id}: texto PT não encontrado em {item['origem']}: {pt_completo}")
        if en_completo not in fonte:
            raise ValueError(f"{fala_id}: texto EN não encontrado em {item['origem']}: {en_completo}")
        chamadas += 1 if item["origem"].endswith("CostaCampaignRunner.cs") else len(item["linhas"])
    return len(falas), chamadas


def passa_alta(amostras, taxa_hz, corte_hz):
    rc = 1.0 / (2.0 * math.pi * corte_hz)
    dt = 1.0 / taxa_hz
    alpha = rc / (rc + dt)
    saida = [0.0] * len(amostras)
    x_ant = 0.0
    y_ant = 0.0
    for i, x in enumerate(amostras):
        y = alpha * (y_ant + x - x_ant)
        saida[i] = y
        x_ant = x
        y_ant = y
    return saida


def aplicar_fade(amostras, taxa_hz, fade_ms):
    n = min(len(amostras) // 2, max(1, int(taxa_hz * fade_ms / 1000.0)))
    for i in range(n):
        ganho = i / n
        amostras[i] *= ganho
        amostras[-1 - i] *= ganho
    return amostras


def normalizar_e_limitar(amostras, rms_alvo_db=-18.5, pico_max_db=-1.5):
    if not amostras:
        return amostras
    rms = math.sqrt(sum(x * x for x in amostras) / len(amostras))
    if rms > 1e-6:
        alvo = 10.0 ** (rms_alvo_db / 20.0)
        ganho = alvo / rms
        amostras = [x * ganho for x in amostras]
    limite = 10.0 ** (pico_max_db / 20.0)
    pico = max(abs(x) for x in amostras)
    if pico > limite:
        escala = limite / pico
        amostras = [math.tanh((x * escala) * 1.15) / math.tanh(1.15) * limite for x in amostras]
    return amostras


def pos_processar_wav(caminho_wav, taxa_hz, corte_hz, fade_ms, perfil):
    try:
        import parselmouth  # type: ignore
        from parselmouth.praat import call  # type: ignore

        som = parselmouth.Sound(str(caminho_wav))
        som = call(
            som,
            "Change gender",
            75,
            600,
            float(perfil["formantes"]),
            float(perfil["f0_hz"]),
            1.0,
            1.0,
        )
        som.save(str(caminho_wav), "WAV")
    except ImportError:
        pass

    with wave.open(str(caminho_wav), "rb") as w:
        ch = w.getnchannels()
        sr = w.getframerate()
        sw = w.getsampwidth()
        bruto = array("h", w.readframes(w.getnframes()))
    if sys.byteorder != "little":
        bruto.byteswap()
    if ch != 1 or sr != taxa_hz or sw != 2:
        raise ValueError(f"{caminho_wav}: esperado mono PCM16 {taxa_hz} Hz, recebido {ch}ch/{sw*8}b/{sr}Hz")

    amostras = [x / 32768.0 for x in bruto]
    amostras = passa_alta(amostras, taxa_hz, corte_hz)
    amostras = normalizar_e_limitar(amostras)
    amostras = aplicar_fade(amostras, taxa_hz, fade_ms)
    pcm = array("h", [max(-32768, min(32767, int(round(x * 32767.0)))) for x in amostras])
    if sys.byteorder != "little":
        pcm.byteswap()
    with wave.open(str(caminho_wav), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(taxa_hz)
        w.writeframes(pcm.tobytes())


def guid_deterministico(fala_id):
    return hashlib.sha256(f"costa-livre-2:beta09:{fala_id}".encode("utf8")).hexdigest()[:32]


def gerar_meta(caminho_wav, fala_id):
    caminho_meta = caminho_wav.with_suffix(".wav.meta")
    if caminho_meta.exists():
        return
    guid = guid_deterministico(fala_id)
    caminho_meta.write_text(f"fileFormatVersion: 2\nguid: {guid}\n", encoding="utf8")


def main():
    parser = argparse.ArgumentParser(description="Gerador offline Piper para falas pendentes do Beta v0.9.")
    parser.add_argument("--manifesto", type=Path, default=MANIFESTO_PADRAO)
    parser.add_argument("--saida", type=Path, default=SAIDA_PADRAO)
    parser.add_argument("--modelo", type=Path, default=None, help="Caminho para pt_BR-faber-medium.onnx")
    parser.add_argument("--verificar", action="store_true", help="Valida manifesto e textos nos arquivos .cs")
    parser.add_argument("--dry-run", action="store_true", help="Mostra os comandos Piper sem sintetizar áudio")
    args = parser.parse_args()

    manifesto = carregar_manifesto(args.manifesto)
    qtd_unicas, qtd_chamadas = validar_manifesto(manifesto)
    print(f"Manifesto válido: {qtd_unicas} falas únicas ({qtd_chamadas} pontos de chamada).")

    if args.verificar:
        return

    piper = shutil.which("piper")
    if args.dry_run:
        for fala_id, item in manifesto["falas"].items():
            perfil = manifesto["perfis"][item["perfil"]]
            destino = args.saida / f"{fala_id}.wav"
            print(
                f"[dry-run] {fala_id} ({item['personagem']}) -> {destino} "
                f"| length_scale={perfil['length_scale']} noise_scale={manifesto['noise_scale']} "
                f"noise_w={manifesto['noise_w_scale']} | {item['pt']}"
            )
        return

    if not piper:
        sys.exit("Erro: 'piper' não encontrado no PATH. Instale piper-tts 1.3.0 ou use --verificar/--dry-run.")
    if not args.modelo or not args.modelo.is_file():
        sys.exit("Erro: informe --modelo caminho/para/pt_BR-faber-medium.onnx")

    args.saida.mkdir(parents=True, exist_ok=True)
    hashes = {}
    for fala_id, item in manifesto["falas"].items():
        perfil = manifesto["perfis"][item["perfil"]]
        destino = args.saida / f"{fala_id}.wav"
        cmd = [
            piper,
            "--model",
            str(args.modelo),
            "--length_scale",
            str(perfil["length_scale"]),
            "--noise_scale",
            str(manifesto["noise_scale"]),
            "--noise_w",
            str(manifesto["noise_w_scale"]),
            "--output_file",
            str(destino),
        ]
        subprocess.run(cmd, input=item["pt"], text=True, encoding="utf8", check=True)
        pos_processar_wav(destino, manifesto["taxa_hz"], manifesto["filtro_passa_alta_hz"], manifesto["fade_ms"], perfil)
        gerar_meta(destino, fala_id)
        digest = hashlib.sha256(destino.read_bytes()).hexdigest()
        hashes[fala_id] = {"personagem": item["personagem"], "pt": item["pt"], "sha256": digest}
        print(f"Gerado: {destino.name} ({digest[:12]}...)")

    print(json.dumps(hashes, ensure_ascii=False, indent=2))


if __name__ == "__main__":
    main()
