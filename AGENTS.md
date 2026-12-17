# Instruções do projeto Costa Livre 2

## Segurança no terminal

- Use aspas em todos os caminhos passados ao shell, inclusive nas expansões de variáveis que contêm caminhos. Exemplo: `cd -- "/home/mibel/Costa Livre 2"`.

## Compatibilidade com o multiplayer

- Planeje toda mudança considerando como ela afeta o multiplayer. Ao alterar ações de jogadores ou estado compartilhado, preserve a validação pelo anfitrião e a sincronização entre os clientes.
- Verifique o comportamento alterado em uma sessão com anfitrião e cliente quando a mudança afetar a partida em rede.
- O anfitrião é autoritativo; clientes aplicam estado recebido. Não mover lógica de validação para o cliente.

## Commits

- Faça um commit para cada mudança concluída. Mensagem curta e específica (ex.: `Corrige sincronização da mochila`). Separe mudanças independentes em commits próprios.
- Faça push para `origin/main` (`https://github.com/mibel10/CostaLivre2.git`) após cada commit.

## Ambiente e estrutura

- Unity `6000.3.29f1` (ProjectSettings/ProjectVersion.txt). Cena principal: `Assets/Scenes/HarborRun.unity`.
- Código de gameplay/mundo/multiplayer/UI: `Assets/HarborPrototype/` (controlador principal `HarborRun.cs`, sessão `CostaSession.cs`).
- Editor/build scripts: `Assets/Editor/` (`CostaPlatformBuild.cs`, `CostaUwpBuild.cs`).
- Transporte de rede legado (Kcp) em `Assets/HarborPrototype/ThirdParty/Kcp/`. Servidor relay (Node): `Server/relay/` (`npm ci && npm start`, porta padrão 7777; compatível com `render.yaml`).
- UGS: Authentication, Core, Vivox, Multiplayer (MPS), Friends — pacotes em `Packages/manifest.json`.
- Builds locais vão em `Builds/` (ignorado). Cache de importação em `Library/` (ignorado). Não commitar.

## Artefatos a preservar

- `.utmp/` e `CostaLivre2-main.slnx` são não rastreados e devem ser preservados (não deletar, não commitar).

## Comandos

- Relay local: `cd Server/relay && npm ci && npm start`.
- Build Android (CLI): `unity -batchmode -quit -projectPath "$PWD" -buildTarget Android -executeMethod CostaLivre.Editor.CostaPlatformBuild.Android`.
- Build Windows/Linux: ver README.md (Unity batchmode) ou `build.ps1 -Target windows|linux|android|xbox|all`.
- Não execute builds da Unity a menos que o usuário peça; o projeto é grande e o CI (GitHub Actions, workflow_dispatch) faz isso.

## Notas

- Idioma do código/comentários: português. Mensagens de commit em português.
- Ao editar C#, preserve estilo existente (sem reformatação em massa). Edições cirúrgicas.
- Sem testes automatizados versionados além do Unity Test Framework; verificação é manual no Editor (Play) e em sessão host+cliente.


## Roadmap e continuidade

- Roadmap oficial: Notion "Costa Livre 2 - Roadmap de Desenvolvimento 2026-2027" (fase 1 inicia 18/12/2026; 55 dias até 10/02/2027).
- Manter `ROADMAP.md`, `PROGRESS.md`, `PENDENCIAS.md` atualizados a cada tarefa validada.
- Veículos locais novos (fase 1) usam IDs de garagem além de `NetworkGarageSize` até handshake de rede futuro; não mover slots locais para sync sem protocolo.
- Antes de marcar tarefa concluída: validar (Python/C# smoke/Play quando disponível), registrar limitações e só então commitar/push.
