# PENDENCIAS — Costa Livre 2

## Bloqueios/limites desta sessão
- Sem Unity Editor/Player disponível para validação visual/jogável (Play, câmera, cabine, colisão, física, LOD, iluminação em cena). Mudanças de veículos foram validadas por geradores/validadores Python e smoke tests .NET, não por runtime Unity.
- Sem build Unity (regra do projeto/ambiente). Nenhum benchmark de FPS/VRAM medido.
- A falha anterior no teste de clima de `AudioVeiculosSmokeTests` não se reproduziu na revisão: 169.458 verificações passaram. Reprodução do áudio no Unity continua pendente.
- (resolvido) `ChassiSmokeTests` tinha texto hardcoded "14 modelos"; ajustado para `{frota.Length}`.

## Pendências técnicas (18/12) — fora do escopo sem Unity
- Validar no Unity (quando houver): spawn/garagem/loja/oficina/câmera/interior/portas/luzes/som de Furia, Corvo, Falcao, Lince, Brasa, Vila, Serra, Flecha.
- Ajustar posição de mãos/câmera/painel por modelo após teste visual.
- Migração de 16/17/20 para 28 validada em bancada com livro em disco, saldo, posse, carro ativo, tunagem e extras. Repetir com saves reais no Player.
- Na próxima build 52, testar compra, retirada e tuning dos 27 modelos civis em host + cliente no Unity; validar o trânsito separado (IDs 28–37). Builds no protocolo 51 não entram nessas salas.
- Refinar geometria/material dos novos CLV1/CLM2 após inspeção in-game (meta qualidade visual AAA).

## Validação no Player (19/12)
- Na garagem, abrir oficina com um sedã, um supercarro e as duas motos. Aplicar e remover cada vinil, roda e neon; conferir em movimento, à noite, com chuva, portas abertas e transições de detalhe. Incluir Vulkan Android, DX11 no Windows e os renderizadores efetivamente usados em Linux e Xbox.
- Conferir foco/legibilidade na interface real com toque, teclado e controle; comparar condução e ouvir escape/turbo no jogo, inclusive após trocar de carro. Repetir compra e reconexão com host + cliente no Player, além da bancada.
- Validar com uma build da fase. Nenhum resultado de FPS, áudio reproduzido ou compatibilidade de Player foi medido.

## Seguir roadmap
- 20/12: corridas, arrancadas, drift, encontros, combustível, manutenção e desgaste.
