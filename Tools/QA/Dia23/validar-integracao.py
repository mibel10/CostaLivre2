#!/usr/bin/env python3
"""Static release gates for Day 23. Does not run Unity or validate gameplay."""
from pathlib import Path
import re
import sys

root = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).resolve().parents[3]
assets = root / "Assets" / "HarborPrototype"
required = ("HarborRun.cs", "HarborRunPhotoMode.cs", "HarborRun.Dia23Missoes.cs", "HarborRun.Dia23Corridas.cs")
missing = [name for name in required if not (assets / name).is_file()]
if missing:
    print("Arquivos de produção ausentes: " + ", ".join(missing), file=sys.stderr)
    raise SystemExit(1)

code = {name: (assets / name).read_text(encoding="utf-8-sig") for name in required}
run, photo, missions, races = (code[name] for name in required)
sources = {path.name: path.read_text(encoding="utf-8-sig") for path in assets.glob("HarborRun*.cs")}
shared = "\n".join(source for name, source in sources.items() if name not in required[1:])

def calls(text, name):
    return bool(re.search(rf"\b{re.escape(name)}\s*\(", text))

def contains_all(text, words):
    return all(word in text for word in words)

checks = [
    ("editor de missões tem entrada, painel e atualização chamados pelo jogo",
        bool(re.search(r"\bAbrirEditorMissoes23\b", shared)) and
        all(calls(shared, method) for method in (
            "DesenharEditorMissoes23", "AtualizarMissaoCriada23"))),
    ("corrida criada tem painel e atualização chamados pelo jogo",
        all(calls(shared, method) for method in (
            "DesenharCriadorDeCorridas23", "AtualizarCorridaCriada23"))),
    ("jogo pode abortar os dois testes pela integração externa aos editores",
        all(calls(shared, method) for method in ("CancelarMissaoCriada23", "CancelarCorridaCriada23"))),
    ("Estúdio encaminha diretor para modo cinematográfico real",
        calls(shared, "TentarAbrirDiretor23") and "ContextoCriativo23" in shared),
    ("modo foto entra e sai pelo caminho de atualização já existente",
        calls(run, "UpdatePhotoMode") and calls(run, "DrawPhotoMode") and
        calls(photo, "BeginPhotoMode") and calls(photo, "EndPhotoMode")),
    ("saída do modo foto restaura câmera, FOV, tempo e cursor capturados ao entrar",
        contains_all(photo, (
            "followCamera.transform.SetPositionAndRotation(photoRestorePose.position, photoRestorePose.rotation)",
            "followCamera.fieldOfView = photoRestoreFov", "Time.timeScale = photoRestoreTimeScale",
            "Cursor.lockState = photoRestoreCursor", "Cursor.visible = photoRestoreCursorVisible"))),
    ("captura usa render real, caminho persistente e publicação do PNG temporário",
        contains_all(photo, ("CaptureScreenshotAsTexture", 'Application.persistentDataPath, "Fotos"',
            "EncodeArrayToPNG", "File.Move(temporario, destino)"))),
    ("IMGUI do jogo oferece navegação nos painéis novos",
        all(bool(re.search(rf"bool painelNavegavel\s*=\s*[^;]*\bFieldOverlay\.{overlay}\b", run))
            for overlay in ("Criadores23", "Missoes23", "Corridas23"))),
    ("propriedades de execução não criam chamada de recompensa direta nos criadores",
        not re.search(r"\b(?:RewardWorldActivity|RewardFashionActivity|TrySpendSolo)\s*\(", missions + races)),
]
for label, result in checks:
    print(f"{'OK' if result else 'FALHA'}  {label}")
print(f"{sum(result for _, result in checks)}/{len(checks)} guardas estáticos; não é teste de gameplay")
raise SystemExit(0 if all(result for _, result in checks) else 1)
