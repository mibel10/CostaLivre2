#!/usr/bin/env python3
"""Regressão da seleção de checkout: muda somente o espelho temporário, nunca o jogo."""
from pathlib import Path
from tempfile import TemporaryDirectory
import subprocess, sys, shutil

root = Path(sys.argv[1]).resolve() if len(sys.argv) > 1 else Path(__file__).resolve().parents[3]
script = Path(__file__).with_name('verificar.py')
files = ['CostaWorldInteractive.cs', 'CostaCity.RemakeSantaLuz.cs', 'CostaMinigames.cs', 'HarborRun.cs']
with TemporaryDirectory() as tmp:
    path = Path(tmp) / 'Assets' / 'HarborPrototype'
    path.mkdir(parents=True)
    for name in files:
        shutil.copyfile(root / 'Assets' / 'HarborPrototype' / name, path / name)
    def run():
        return subprocess.run([sys.executable, str(script), tmp], capture_output=True, text=True)
    initial = run()
    assert initial.returncode == 0, initial.stderr
    cases = [
        ('CostaWorldInteractive.cs', 'BuildFishingSpot(new Vector3(24.2f, 0f, 16f), onStartFishing);'),
        ('CostaCity.RemakeSantaLuz.cs', 'private void CestaDoMorro'),
        ('CostaMinigames.cs', 'touchExit || Keyboard.current?.escapeKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true'),
        ('HarborRun.cs', 'if (interaction && !session.Online)'),
    ]
    for name, token in cases:
        target = path / name
        original = target.read_text()
        assert token in original, name
        target.write_text(original.replace(token, 'MUTACAO_DIA22_TESTE', 1))
        result = run()
        assert result.returncode != 0, f'{name} não foi checado no checkout alternativo'
        target.write_text(original)
    print('5/5 checkout alternativo: baseline passou; 4 mutações rejeitadas')
