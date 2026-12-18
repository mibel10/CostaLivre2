#!/usr/bin/env python3
"""Regressão estática da ordem do foco e da limpeza de toque do modo foto."""
from pathlib import Path
import sys

root = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).resolve().parents[3]
assets = root / "Assets" / "HarborPrototype"
foto = (assets / "HarborRunPhotoMode.cs").read_text()
diretor = (assets / "HarborRun.Dia23Diretor.cs").read_text()
update = foto.split("private bool UpdatePhotoMode()", 1)[1].split("private void PickPhotoSubject(", 1)[0]
foco = "if (photoActive && !Application.isFocused)"
contexto = "if (photoActive && !IsSinglePlayer)"
limpa = "LiberarToqueFoto23();"
checks = (
    ("rede invalida câmera antes do filtro de foco", contexto in update and foco in update and
        update.index(contexto) < update.index(foco) and
        "EndPhotoMode();" in update[update.index(contexto):update.index(foco)]),
    ("foco bloqueia tecla, comparação e comandos", foco in update and update.index(foco) <
        min(update.index(n) for n in ("Keyboard.current", "CapturarComparacao(", "AtualizarDiretor23("))),
    ("sem foco e sem dispositivo limpa toque", foco in update and
        limpa in update[update.index(foco):update.index("Keyboard.current")] and
        limpa in diretor.split("if (!CostaTouch.Available || Touchscreen.current == null)", 1)[1]
                         .split("Rect area", 1)[0]),
    ("prévia e reset limpam toque", limpa in diretor.split("else if (roteiroDiretor23.Iniciar())", 1)[1]
                                                    .split("AplicarMarcaDiretor23(", 1)[0] and
        limpa in diretor.split("private void ReiniciarDiretor23()", 1)[1].split("private void Alternar", 1)[0] and
        "dedoMover23 = dedoOlhar23 = -1;" in diretor),
)
for label, ok in checks:
    print(("OK    " if ok else "FALHA ") + label)
print(f"{sum(ok for _, ok in checks)}/{len(checks)} guardas de foco/toque")
raise SystemExit(0 if all(ok for _, ok in checks) else 1)
