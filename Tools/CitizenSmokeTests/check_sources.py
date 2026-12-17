"""Regressões estruturais read-only; não substituem compilação C# ou Play Mode."""
from pathlib import Path
import re

root = Path(__file__).resolve().parents[2]
source = root / "Assets" / "HarborPrototype"
names = ["CostaDailyRoutines", "CostaLivingWorld", "CostaVenueLife", "CostaNpcReactions",
         "CostaTerritorySystem", "CostaTraffic", "CostaCitizenRules", "CostaCitizenNavigation"]
text = {name: (source / (name + ".cs")).read_text(encoding="utf-8-sig") for name in names}
checks = 0
delimiter_checks = 0

def check(condition, message):
    global checks
    assert condition, message
    checks += 1

lexical_text = {}
for name, content in text.items():
    # Remove comentários e literais; chaves de interpolação ficam dentro de literais removidos.
    # Todas as buscas semânticas usam este texto: texto presente só em comentário/literal não passa.
    lexical = re.sub(r'//[^\n]*|/\*.*?\*/|@?"(?:""|\\.|[^"\\])*"|\'(?:\\.|[^\'\\])*\'',
                     "", content, flags=re.S)
    lexical_text[name] = lexical
    stack = []
    pairs = {"}": "{", ")": "(", "]": "["}
    for character in lexical:
        if character in "{([": stack.append(character)
        elif character in pairs:
            # Contado à parte: balancear delimitadores não infla as verificações semânticas.
            assert bool(stack) and stack.pop() == pairs[character], name + ": delimitador inválido"
            delimiter_checks += 1
    assert not stack, name + ": delimitador sem fechamento"
    check("<<<<<<<" not in content and ">>>>>>>" not in content, name + ": conflito de merge")

daily_source = lexical_text["CostaDailyRoutines"]
tick_at = daily_source.find("internal static void Tick")
check(tick_at >= 0, "assinatura de CostaDailyRoutines.Tick ausente")
tick_brace = daily_source.find("{", tick_at)
check(tick_brace >= 0, "corpo de CostaDailyRoutines.Tick ausente")
depth = 0
tick_end = -1
for index in range(tick_brace, len(daily_source)):
    if daily_source[index] == "{":
        depth += 1
    elif daily_source[index] == "}":
        depth -= 1
        if depth == 0:
            tick_end = index
            break
check(tick_end >= 0, "corpo de CostaDailyRoutines.Tick sem fechamento")
daily = daily_source[tick_brace:tick_end + 1]
check(".position" not in daily and ".rotation" not in daily, "rotina legada não move Active")
territory = lexical_text["CostaTerritorySystem"]
check("internal int Health;" not in territory and "m.Health -=" not in territory, "gangue sem segundo HP")
check("slot.Reactions.ResetForSpawn(boss ? 140 : 65)" in territory, "pool reinicia vida por tipo")
check("reactions.Died +=" in territory, "morte atualiza membro/onda")
living = lexical_text["CostaLivingWorld"]
for signature in ["public struct CitizenSnapshot", "public CitizenSnapshot[] CaptureState()",
                  "public bool ApplyState(CitizenSnapshot[] states)", "public void SetReplicated(bool replica)",
                  "internal void TickAuthority(", "internal CostaCitizenFrame CaptureSnapshot(",
                  "internal bool ApplySnapshot(", "public void PresentReplicas("]:
    check(signature in living, "API ausente: " + signature)
check("mode != CostaCitizenSimulationMode.Replica || !ValidateStates(states)" in living, "aplicação só em réplica")
check("frame.sequence <= lastSequence" in living and "frame.epoch != epoch" in living, "ordem/epoch explícitos")
check("FindPoint(c, c.Target," in living and "c.Target = c.Navigation.Destination" not in living,
      "replano não desloca o endereço da rotina a cada amostra")
check("out target, c.FailedPaths + c.SondaDeRota" in living and
      "c.SondaDeRota = CostaCitizenNavigation.OrdemDaAmostra(1, c.SondaDeRota)" in living,
      "a falha física alterna a primeira sonda sem deslocar o centro")
check("(c.Position - c.Navigation.Destination).sqrMagnitude" in living,
      "concluir ao alcançar o ponto de chegada amostrado, não a origem da busca")
check(living.count("CostaCitizenNavigation.Covered(c.Position)") == 1 and
      "protegido = !c.Exposed && c.Completed && c.Goal == CostaCitizenGoal.Shelter" in living and
      "perdeuTeto = protegido && c.Exposed && chuvaLocal >= .30f" in living and
      "goal != c.Goal || mudouParada || perdeuTeto" in living,
      "abrigo concluído é reaberto quando a sonda existente encontra céu aberto")
reaction = lexical_text["CostaNpcReactions"]
for signature in ["public bool Execute(", "public bool Kill(", "public bool TriggerDeath(", "public void ResetForSpawn(",
                  "public void ResetState(", "public event Action Died"]:
    check(signature in reaction, "API vital ausente: " + signature)
check("if (replica || !life.Kill()) return false" in reaction, "morte idempotente e sem autoridade em réplica")
check("if (!replica && !externalTick)" in reaction, "sem update local duplicado")
check("if (Hitbox != null) Hitbox.enabled = false" in reaction, "réplica sem hitbox")
navigation = lexical_text["CostaCitizenNavigation"]
for required in ["NavMeshPathStatus.PathComplete", "GetCornersNonAlloc", "CapsuleCastNonAlloc",
                 "OverlapCapsuleNonAlloc", "GeometryUtility.TestPlanesAABB", "Count == 0) return false"]:
    check(required in navigation, "garantia de navegação/visibilidade ausente: " + required)
traffic = lexical_text["CostaTraffic"]
watchdog = re.search(r"progress\[index\]\.Tick\(([^;]+)\);", traffic)
condicao = re.search(r"bool\s+deveAvancar\s*=\s*([^;]+);", traffic)
corredor = re.search(r"if\s*\(deveAvancar\)\s+deveAvancar\s*=\s*([^;]+);", traffic)
check(watchdog is not None and re.search(r",\s*deveAvancar\s*$", watchdog.group(1)) is not None and
      condicao is not None and re.search(r"!\(red\s*&&\s*distance\s*<=\s*stopLine\s*\+\s*1f\)\s*&&\s*!aguardarFila\s*&&",
                                        condicao.group(1)) is not None and
      corredor is not None and re.search(r"!observers\.Blocks\([^;]+?\)\s*&&\s*citizens\?\.BlocksTraffic\([^;]+?\)\s*!=\s*true",
                                        corredor.group(1)) is not None,
      "watchdog respeita retenção, fila e ambos os tipos de pedestre")
check("internal bool SetObservers(" in traffic and "observers.Blocks(" in traffic, "cápsulas autoritativas fora de layer")
for name in ["CostaCitizenRules", "CostaCitizenNavigation"]:
    meta = (source / (name + ".cs.meta")).read_text(encoding="utf-8")
    check(bool(re.search(r"^guid: [0-9a-f]{32}$", meta, re.M)), name + ": meta inválido")
print(f"Regressões estruturais: {checks} verificações semânticas, {delimiter_checks} delimitadores balanceados. Sem compilação/Unity/runtime.")
