#!/usr/bin/env python3
"""Guarda estática de integração Dia 22. NÃO substitui Unity/PhysX.
Uso: python3 verificar-guardas.py /caminho/checkout
"""
import re,sys
from pathlib import Path
root=Path(sys.argv[1]); base=root/'Assets'/'HarborPrototype'
def read(s):return (base/s).read_text(encoding='utf-8-sig')
def segment(src,start,end):return src.split(start,1)[1].split(end,1)[0]
tests=[]
def check(ok,desc):tests.append((bool(ok),desc))
run=read('HarborRun.cs');split=read('HarborRunSplitScreen.cs');ck=read('CostaCheckpoint.cs')
extra=read('HarborRun.Dia22Lazer.cs')
check('bola' not in '', 'Verificador executado')
check('if (AtualizarBoliche22()) return;' in run,'boliche intercepta o update')
check('boliche22.Desenhar();' in run,'boliche desenha no HUD')
for nm,a,b in [('foco','private void OnApplicationFocus','private void OnApplicationPause'),
               ('pausa','private void OnApplicationPause','private void OnApplicationQuit'),
               ('sair','private void ReturnToMainMenu','private bool CanStartSoloFootball'),
               ('reset','private void ResetRun(','private void ')]:
 try:s=segment(run,a,b)
 except IndexError:s=''
 check('EncerrarBoliche22' in s,'boliche cancela em '+nm)
autos=segment(ck,'private void TentarAutosave','private bool HasFreeCheckpoint')
check('boliche22.Ativo' in autos,'não autossalva durante boliche')
local=segment(split,'private bool AceitaConviteLocal','private bool EvitarQueConviteRoubeP1')
check('boliche22.Ativo' in local,'não convida P2 durante boliche')
check('CostaBoliche22' in extra and 'Time.timeScale = escalaAntesDoBoliche22' in extra,'fim restaura escala de tempo')
board=read('CostaBoliche22.Ui.cs')
check('Mouse.current' in board,'boliche aceita mouse')
check('Touchscreen.current' in board,'boliche aceita toque')
check('buttonSouth' in board and 'buttonEast' in board,'boliche aceita confirmação e cancelamento no controle')
check('acumulado' in read('HarborRun.Dia22CampoMesa.cs') or 'sinucaTempo22' in read('HarborRun.Dia22CampoMesa.cs'),'sinuca usa relógio próprio')
check('AtualizarSinucaSolo22();' in run and run.index('AtualizarSinucaSolo22();')<run.index('if (overlay != FieldOverlay.None)',run.index('AtualizarSinucaSolo22();')-250),'sinuca atualiza antes do retorno do overlay')
jet=read('HarborRun.Dia22Jetski.cs')
check('JetEmRede' in jet and all(f'session.{s}' in jet for s in ['Online','Hosting','Connecting','Migrating']),'jetski recusa estados de rede')
check('if (interagirLancha && UsarJet())' in run,'jetski precede interação de lancha')
for ok,desc in tests:print(('OK   ' if ok else 'FAIL ')+desc)
print(f'{sum(ok for ok,_ in tests)}/{len(tests)} guardas')
sys.exit(0 if all(ok for ok,_ in tests) else 1)
