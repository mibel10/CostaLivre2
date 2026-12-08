"""Regressões estruturais read-only; não substituem compilação C# ou Play Mode."""
from pathlib import Path
import re

root = Path(__file__).resolve().parents[2]
source = root / "Assets" / "HarborPrototype"
names = ["CostaDailyRoutines", "CostaLivingWorld", "CostaVenueLife", "CostaNpcReactions",
         "CostaTerritorySystem", "CostaTraffic", "CostaCitizenRules", "CostaCitizenNavigation"]
text = {name: (source / (name + ".cs")).read_text(encoding="utf-8-sig") for name in names}
checks = 0

def check(condition, message):
    global checks
    assert condition, message
    checks += 1

for name, content in text.items():
    # Remove comentários e literais; chaves de interpolação ficam dentro de literais removidos.
    lexical = re.sub(r'//[^\n]*|/\*.*?\*/|@?"(?:""|\\.|[^"\\])*"|\'(?:\\.|[^\'\\])*\'',
                     "", content, flags=re.S)
    stack = []
    pairs = {"}": "{", ")": "(", "]": "["}
    for character in lexical:
        if character in "{([": stack.append(character)
        elif character in pairs:
            check(bool(stack) and stack.pop() == pairs[character], name + ": delimitador inválido")
    check(not stack, name + ": delimitador sem fechamento")
    check("<<<<<<<" not in content and ">>>>>>>" not in content, name + ": conflito de merge")

daily = text["CostaDailyRoutines"].split("internal static void Tick", 1)[1]
check(".position" not in daily and ".rotation" not in daily, "rotina legada não move Active")
territory = text["CostaTerritorySystem"]
check("internal int Health;" not in territory and "m.Health -=" not in territory, "gangue sem segundo HP")
check("slot.Reactions.ResetForSpawn(boss ? 140 : 65)" in territory, "pool reinicia vida por tipo")
check("reactions.Died +=" in territory, "morte atualiza membro/onda")
living = text["CostaLivingWorld"]
for signature in ["public struct CitizenSnapshot", "public CitizenSnapshot[] CaptureState()",
                  "public bool ApplyState(CitizenSnapshot[] states)", "public void SetReplicated(bool replica)",
                  "internal void TickAuthority(", "internal CostaCitizenFrame CaptureSnapshot(",
                  "internal bool ApplySnapshot(", "public void PresentReplicas("]:
    check(signature in living, "API ausente: " + signature)
check("mode != CostaCitizenSimulationMode.Replica || !ValidateStates(states)" in living, "aplicação só em réplica")
check("frame.sequence <= lastSequence" in living and "frame.epoch != epoch" in living, "ordem/epoch explícitos")
reaction = text["CostaNpcReactions"]
for signature in ["public bool Execute(", "public bool Kill(", "public bool TriggerDeath(", "public void ResetForSpawn(",
                  "public void ResetState(", "public event Action Died"]:
    check(signature in reaction, "API vital ausente: " + signature)
check("if (replica || !life.Kill()) return false" in reaction, "morte idempotente e sem autoridade em réplica")
check("if (!replica && !externalTick)" in reaction, "sem update local duplicado")
check("if (Hitbox != null) Hitbox.enabled = false" in reaction, "réplica sem hitbox")
navigation = text["CostaCitizenNavigation"]
for required in ["NavMeshPathStatus.PathComplete", "GetCornersNonAlloc", "CapsuleCastNonAlloc",
                 "OverlapCapsuleNonAlloc", "GeometryUtility.TestPlanesAABB", "Count == 0) return false"]:
    check(required in navigation, "garantia de navegação/visibilidade ausente: " + required)
traffic = text["CostaTraffic"]
check("!red && !waitingPerson" in traffic, "watchdog de trânsito respeita espera")
check("internal bool SetObservers(" in traffic and "observers.Blocks(" in traffic, "cápsulas autoritativas fora de layer")
for name in ["CostaCitizenRules", "CostaCitizenNavigation"]:
    meta = (source / (name + ".cs.meta")).read_text(encoding="utf-8")
    check(bool(re.search(r"^guid: [0-9a-f]{32}$", meta, re.M)), name + ": meta inválido")
print(f"Regressões estruturais: {checks} verificações. Sem compilação/Unity/runtime.")
