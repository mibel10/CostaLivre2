#!/usr/bin/env python3
"""Verificação de ligações estáticas, não testa Unity nem a jogabilidade."""
from pathlib import Path
import sys
d=Path(__file__).resolve().parents[3]
r=Path(sys.argv[1]) if len(sys.argv)>1 else d
world=(r/"Assets/HarborPrototype/CostaWorldInteractive.cs").read_text()
city=(r/"Assets/HarborPrototype/CostaCity.RemakeSantaLuz.cs").read_text()
mini=(r/"Assets/HarborPrototype/CostaMinigames.cs").read_text()
game=(r/"Assets/HarborPrototype/HarborRun.cs").read_text()
tres=(r/"Assets/HarborPrototype/HarborRun.TresPosicoes.cs").read_text()
checks={
 "nó único do Morro":world.count('Id = "minigame_basket_mare"')==1,
 "Morro usa posição da quadra": "Position = CostaCity.QuadraDoMorroDaMare, Radius = 3f" in world,
 "Morro disponível 24h": "OpenHour = 0, CloseHour = 24" in world[world.index('Id = "minigame_basket_mare"'):world.index('Id = "minigame_basket_mare"')+260],
 "desafio original preservado": "BuildBasketballCourt(new Vector3(60f, 0f, 108f), onStartBasketball);" in world,
 "mesmo callback de basquete": "OnInteract = onStartBasketball" in world[world.index('Id = "minigame_basket_mare"'):world.index('Id = "minigame_basket_mare"')+450],
 "pesca antiga preservada": "BuildFishingSpot(new Vector3(24.2f, 0f, 16f), onStartFishing);" in world,
 "academia preservada": "BuildGym(new Vector3(31f, 0f, 102f), onStartGym);" in world,
 "quadra possui dois aros": "CestaDoMorro(c + Vector3.right * (lado * 14.6f), lado);" in city and "for (int lado = -1; lado <= 1; lado += 2)" in city,
 "duas cestas montadas com suporte": "CestaDoMorro(" in city and "private void CestaDoMorro" in city,
 "bola 3D ligada à quadra ativa": "minigames.StartBasketball(CapturarPremioDeMinijogo(), followCamera, p," in tres and "PrimitiveType.Sphere" in mini,
 "salida por teclado controle e toque": "touchExit || Keyboard.current?.escapeKey.wasPressedThisFrame == true || pad?.buttonEast.wasPressedThisFrame == true" in mini,
 "entradas em interação offline": "if (interaction && !session.Online)" in game and "else if (TryWorldInteraction())" in game,
 "tempo retomado ao sair": "if (!minigames.BlocksWorld) RestaurarPausaDoMinigame(" in game and "Time.timeScale=pausaDoMinigame.Soltar(Time.timeScale);" in game,
 "finalização única desativa modo antes de pagar":mini.index("Active = Mode.None;",mini.index("private void FinishUi()")) < mini.index("EntregarRecompensa(cash",mini.index("private void FinishUi()"))
}
for n,v in checks.items():
 if not v: raise AssertionError(n)
print(f"{len(checks)}/{len(checks)} ligações estáticas (não é Unity)")
