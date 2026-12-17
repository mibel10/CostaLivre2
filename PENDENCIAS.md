# PENDENCIAS — Costa Livre 2

## Bloqueios/limites desta sessão
- Sem Unity Editor/Player disponível para validação visual/jogável (Play, câmera, cabine, colisão, física, LOD, iluminação em cena). Mudanças de veículos foram validadas por geradores/validadores Python e smoke tests .NET, não por runtime Unity.
- Sem build Unity (regra do projeto/ambiente). Nenhum benchmark de FPS/VRAM medido.
- `AudioVeiculosSmokeTests` falha em asserção de clima (`clima real, com temporal na região`, Tools/AudioVeiculosSmokeTests/Program.cs:122) após o loop de veículos; parece independente dos veículos, mas precisa confirmação.
- `ChassiSmokeTests` imprime "14 modelos" no texto final hardcoded; a asserção foi atualizada para 22 estilos. Ajuste cosmético pendente.

## Pendências técnicas (18/12)
- Validar no Unity: spawn/garagem/loja/oficina/câmera/interior/portas/luzes/som de Furia, Corvo, Falcao, Lince, Brasa, Vila, Serra, Flecha.
- Ajustar posição de mãos/câmera/painel por modelo após teste visual.
- Confirmar que saves antigos (16/17/20 slots) migram para 28 sem perder dados.
- Confirmar multiplayer: slots 20–27 permanecem locais (NetworkGarageSize=17) e não entram no sync de frota de rede.
- Refinar geometria/material dos novos CLV1/CLM2 após inspeção in-game (meta qualidade visual AAA).

## Seguir roadmap
- 19/12 ajustes visuais/mecânicos; 20/12 corridas/drift/combustível/desgaste; etc.
