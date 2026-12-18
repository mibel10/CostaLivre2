from pathlib import Path
import sys, re
root = Path(sys.argv[1]) / 'Assets' / 'HarborPrototype'
run = (root / 'HarborRun.cs').read_text()
mapa = (root / 'CostaMap.cs').read_text()
studio = (root / 'HarborRun.Dia23Estudio.cs').read_text()
checks = {
  'mapa grande recebe o próximo alvo do teste': 'AlvoCriativo23 ?? MissionLocation()' in run,
  'mapa e radar adotam a mesma precedência': 'CostaRadar.Destinos(priorizarObjetivo ? objective : null, Waypoint, objective)' in mapa and 'CostaRadar.Destinos(obrigatorio, cityMap.Waypoint, pontoDaMissao)' in run,
  'mapa prioriza alvo sem apagar pino pessoal': 'if (Waypoint is Vector3 marcado)' in mapa and 'bool prioridadeCriativa' in run and 'priorizarObjetivo: prioridadeCriativa' in run,
  'estúdio oferece cancelar a atividade sem desbloquear editor incorreto': all(t in studio for t in ('if (MissaoCriada23Ativa || CorridaCriada23Ativa)', 'CancelarAtividadesCriadas23();', 'Cancelar teste atual')),
}
for n,ok in checks.items(): print(('OK' if ok else 'FALHA') + ' · ' + n)
sys.exit(0 if all(checks.values()) else 1)
