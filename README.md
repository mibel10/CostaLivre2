# Costa Livre 2

**Mundo aberto em terceira pessoa ambientado no litoral brasileiro** — jogue **solo**, em **tela dividida** ou **multiplayer online/LAN** por quatro regiões costeiras: **Santa Luz**, **Calado**, **Vértice** e **Costa Rosa**.

> **Status do projeto:** em fase final de polimento para o **Beta Público `v0.9` em 10/01/2027** (Windows e Android). Lançamento **v1.0.0** previsto para **10/02/2027** (Windows, Linux, Android e Xbox em Dev Mode). Distribuição direta e gratuita.
>
> 📄 Planos e acompanhamento: [Plano do Beta v0.9](docs/plano-beta-v09-10-01.md) · [Plano de Lançamento 2027](docs/plano-lancamento-2027.md) · [Checklist Mestre](docs/checklist-mestre-lancamento.md) · [Roadmap](ROADMAP.md)

---

## O que tem no jogo

- **Mundo aberto tropical vivo:** quatro regiões distintas (**Santa Luz**, **Calado**, **Vértice** e **Costa Rosa**), ciclo dinâmico de dia e noite, clima/chuva com superfícies molhadas, praias, mirantes, interiores exploráveis e tráfego urbano.
- **Campanha cinematográfica (*O Preço da Liberdade*):** 16 capítulos, escolhas com consequências, três finais (**Liberdade**, **Império** e **Queda**), checkpoints, replay de cenas no diário e epílogo pós-jogo.
- **Grandes Golpes e Assaltos Cooperativos:** operações em múltiplas etapas com papéis reais (*Motorista*, *Operador*, *Vigia* e *Apoio*), rádio interativo e fuga com escalonamento policial e SWAT.
- **Concessionária, Garagem e Oficina:** 27 veículos civis jogáveis (incluindo carros populares, esportivos, supercarros, SUV e motos) mais frota de serviço, prévia 3D, tuning visual e mecânico (pintura, rodas, suspensão, turbo, escapes, neon, vidro fumê e nitro) e chamada rápida pela rua (`G`).
- **Profissões no Modo Livre:** 7 turnos jogáveis — *Taxista*, *Entregador*, *Motorista Particular*, *Caminhoneiro*, *Guincho*, *Mecânico* e *Emergência* (com ambulância dirigível).
- **Gangues, Territórios e Economia:** disputa de bairros entre facções rivais (*Tubarões do Cais*, *Sindicato Solar* e *Coroas da Costa Rosa*), renda passiva no cofre, compra de imóveis, loja de armas, banco, caixas eletrônicos e eventos dinâmicos (*Blitz Policial*, *Temporal na Orla* e *Carnaval da Orla*).
- **Perseguição Policial:** IA autoritativa no anfitrião com viaturas em perseguição ativa, manobra PIT, níveis de procurado e blindado da SWAT nos níveis mais altos.
- **Esportes, Lazer e Criatividade:** basquete, skate, bicicleta, academia, pesca, corridas de rua, arrancada, drift, encontro de carros, editor de missões, criador de corridas, modo diretor e câmera livre.
- **Acessibilidade e Idiomas:** interface e legendas em **PT-BR / EN**, conforto visual (redução de clarões, balanço e desfoque), tamanho de legenda configurável e remapeamento de controles.

---

## Multiplayer e Tela Dividida

- **Modos de jogo:** solo, **tela dividida local (2P)** no PC/Xbox ou salas **online/LAN** (públicas ou privadas com senha).
- **Arquitetura autoritativa:** o anfitrião valida movimento, colisões, economia, polícia e progresso dos golpes; o relay apenas transporta os pacotes.
- **Facilidades de sessão:** lista automática de partidas (LAN e Internet), entrada por código/IP, reconexão à mesma sala, migração automática de anfitrião em salas pela Internet, chat de texto (`T`) e suporte a voz (Vivox) / amigos (Unity Friends).

### Como jogar online
1. Abra **Multiplayer** no menu e defina seu nome de jogador.
2. Em **Partidas**, escolha uma sala **LAN** ou **Internet** — ou clique em **Criar sala** para definir nome, senha opcional e visibilidade.
3. Em **Código / IP**, você também pode conectar por código de convite, IPv4 direto (porta `7777`) ou servidor relay próprio.

### Rodar o servidor relay localmente
O relay Node.js fica em `Server/relay/` e é compatível com `render.yaml`:

```bash
cd Server/relay
npm ci
npm start
```

> **Endpoint de saúde:** `GET /health` (porta padrão `7777`).

---

## Controles (PC)

| Entrada | Ação |
| --- | --- |
| `W A S D` / Analógico esquerdo | Mover / Dirigir |
| `E` | Interagir / Entrar ou sair de veículos e serviços |
| `Shift esquerdo` | Correr a pé / Nitro no veículo |
| `Espaço` | Pular / Freio de mão |
| `Ctrl esquerdo` | Agachar |
| `C` | Rolar |
| `G` | Chamar veículo da garagem |
| `V` | Trocar ombro da câmera |
| `1` / `2` / `3` | Pistola / Arma pesada / Faca |
| `Mouse esquerdo` / `RT` | Atirar / Atacar |
| `Mouse direito` / `LT` | Mirar |
| `R` | Recarregar |
| `M` · `I` · `Tab` | Mapa · Mochila · Quadro de missões |
| `T` | Chat no Multiplayer (`Enter` envia · `Esc` fecha) |
| `F7` | Modo foto |
| `F5` / `Esc` | Reiniciar / Pausar |

No **Android**, os controles usam HUD de toque adaptável com área livre de câmera, layout canhoto e personalização de botões. No **controle/gamepad**, todos os menus e a partida oferecem navegação dedicada.

---

## Saves locais

Os saves ficam **locais no dispositivo** (`Application.persistentDataPath`):

- **Windows / Linux:** a partir da versão `1.0.0`, o `companyName` do projeto passou de `DefaultCompany` para **`Costa Livre`** (pasta `Costa Livre/Costa Livre 2`). Se você já tinha saves de builds antigas em `DefaultCompany`, copie o conteúdo da pasta antiga para a nova.
- **Android:** vinculado ao pacote `com.costalivre2.game` (não mudou).

---

## Requisitos de sistema (metas de compatibilidade)

> Os requisitos abaixo são **metas de projeto**, ainda em validação por benchmark nas builds finais do Beta e da `v1.0.0`. O desempenho real varia conforme cena, preset e drivers.

### PC (Windows / Linux)

| Componente | Mínimo (720p · Baixo/Médio) | Recomendado (1080p · Médio/Alto) |
| --- | --- | --- |
| SO | Windows 10 (64 bits) ou Linux 64 bits | Windows 10/11 ou Ubuntu 22.04/24.04 (64 bits) |
| CPU | Intel Core i3-4005U | Intel Core i5-8400 / Ryzen 5 2600 |
| GPU | Intel HD Graphics 4400 (ou equivalente) | GTX 1050 Ti / RX 570 (4 GB) |
| RAM | 4 GB | 8 GB (16 GB para maior folga) |
| Armazenamento | ~2 GB livres | ~2 GB livres (SSD recomendado) |

### Android (Beta v0.9)

| Perfil | Especificação de referência |
| --- | --- |
| Mínimo | Android 7.1+ (API 25, ARM64), Snapdragon 680 / Helio G85 ou equivalente, 4–6 GB RAM |
| Recomendado | Snapdragon 778G / 870 / 8 Gen 1+, 8 GB RAM |

> **Observação:** iOS **não** faz parte do lançamento atual.

---

## Estrutura do repositório

```text
CostaLivre2/
├── Assets/
│   ├── Editor/                      # Scripts de build e validação (Windows, Linux, Android, UWP/Xbox)
│   ├── HarborPrototype/             # Gameplay, mundo aberto, UI, áudio e multiplayer
│   │   ├── HarborRun.cs             # Controlador principal
│   │   ├── CostaSession.cs          # Sessões e sincronização multiplayer
│   │   ├── Resources/Harbor/        # Modelos, texturas, áudio, vozes e shaders
│   │   └── ThirdParty/Kcp/          # Transporte KCP legado
│   ├── Scenes/HarborRun.unity       # Cena principal
│   └── Settings/                    # URP, volumes e presets gráficos
├── Packages/                        # Dependências Unity
├── ProjectSettings/                 # Configuração do projeto (Unity 6000.3.29f1)
├── Server/relay/relay.mjs           # Servidor relay Node.js
├── Tools/                           # Bancadas de teste, validadores Python e QA
├── docs/                            # Planos de lançamento, checklist e release
├── .github/workflows/build.yml      # Builds automatizadas no GitHub Actions
└── render.yaml                      # Configuração do relay no Render
```

---

## Compilar o jogo

Requisito: **Unity `6000.3.29f1`** com o módulo da plataforma desejada (para Android, inclua SDK, NDK e OpenJDK do Unity Hub).

### GitHub Actions (recomendado)
1. Configure os secrets `UNITY_EMAIL` e `UNITY_PASSWORD` (licença Unity Personal) no repositório.
2. Para assinar APK de release no Android, siga [configuracao-release.md](docs/configuracao-release.md).
3. Abra **Actions → Build Costa Livre 2 → Run workflow**, escolha a plataforma (**Windows**, **Linux**, **Android**, **Xbox** ou **Todas**) e baixe o artefato ao concluir.

### Linha de comando (local)

**Windows (PowerShell)**
```powershell
$unity = "$env:ProgramFiles\Unity\Hub\Editor\6000.3.29f1\Editor\Unity.exe"
New-Item -ItemType Directory -Force Builds\Windows | Out-Null
& $unity -batchmode -nographics -quit -projectPath "$PWD" `
  -buildTarget Win64 -buildWindows64Player "$PWD\Builds\Windows\CostaLivre2.exe" `
  -logFile "$PWD\Builds\Windows\build.log"
```

**Linux (Bash)**
```bash
unity="$HOME/Unity/Hub/Editor/6000.3.29f1/Editor/Unity"
mkdir -p Builds/Linux
"$unity" -batchmode -nographics -quit -projectPath "$PWD" \
  -buildTarget Linux64 -buildLinux64Player "$PWD/Builds/Linux/CostaLivre2.x86_64" \
  -logFile "$PWD/Builds/Linux/build.log"
```

**Android / Xbox (Dev Mode)**
- Android: `-buildTarget Android -executeMethod CostaLivre.Editor.CostaPlatformBuild.Android` (saída em `Builds/Android/CostaLivre2.apk`).
- Xbox (Dev Mode): no Windows com módulo UWP e ferramentas C++ do Visual Studio, execute `build_xbox.bat` ou `build.ps1 -Target xbox`.

---

## Créditos e licenças

- **Texturas base:** Concreto 2K baseado em *Concrete 034* e asfalto anterior baseado em *Asphalt 010* ([ambientCG](https://ambientcg.com/), CC0).
- **Ruas e pintura viária:** texturas procedurais originais (`python3 Tools/Visual/ruas_costeiras.py --verificar`).
- **Efeitos de áudio:** consulte [LICENSE-Foley.md](Assets/HarborPrototype/Resources/Harbor/Foley2026/LICENSE-Foley.md).
- **Vozes em português:** sintetizadas offline com **Piper** (modelo `pt_BR/faber/medium`).
- **Transporte de rede legado:** KCP em `Assets/HarborPrototype/ThirdParty/Kcp/` (licença própria na pasta).
