"""Contratos de integração do estúdio com mapa e radar; sem render Unity."""
from pathlib import Path
import sys

repo = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).resolve().parents[3]
root = repo / "Assets" / "HarborPrototype"
run = (root / "HarborRun.cs").read_text(encoding="utf-8")
mapa = (root / "CostaMap.cs").read_text(encoding="utf-8")
studio = (root / "HarborRun.Dia23Estudio.cs").read_text(encoding="utf-8")
rota = run.split("private (Vector3? Interacao, Vector3? Obrigatorio, Vector3? Missao) RotaVisualDaPartida(", 1)[1].split("private CostaHudConducao", 1)[0]
checks = {
    "mapa grande recebe o próximo alvo do teste via rota compartilhada": (
        "AlvoCriativo23 ?? ObjetivoCarga21" in rota
        and "var rotaNoMapa = RotaVisualDaPartida(" in run
        and "rotaNoMapa.Obrigatorio, rotaNoMapa.Missao" in run
    ),
    "mapa e radar adotam a mesma precedência": (
        "CostaRadar.Destinos(obrigatorio, mostrarGps ? Waypoint : null, objective)" in mapa
        and "var rotaVisual = RotaVisualDaPartida(parkourCheckpoint)" in run
        and "CostaRadar.Destinos(rotaVisual.Obrigatorio," in run
    ),
    "o pino pessoal é preservado ao exibir o objetivo": (
        "GPS guardado · objetivo primeiro" in mapa and "Waypoint =" not in rota
    ),
    "estúdio oferece cancelar sem desbloquear editor incorreto": all(t in studio for t in (
        "if (MissaoCriada23Ativa || CorridaCriada23Ativa)", "CancelarAtividadesCriadas23();", "Cancelar teste atual"
    )),
}
for n, ok in checks.items():
    print(("OK" if ok else "FALHA") + " · " + n)
sys.exit(0 if all(checks.values()) else 1)
