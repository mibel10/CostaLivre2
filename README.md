# Costa Livre 2

Jogo de mundo aberto em terceira pessoa ambientado no litoral brasileiro, para jogar **solo** ou **multiplayer** (Internet e rede local). Explore **Santa Luz**, **Calado City**, **Antutu City** e **Vice City**, dirija carros e motos, monte sua garagem, dispute territórios de gangue e cumpra contratos pela cidade.

## Sobre o jogo

- **Mundo aberto tropical**: quatro regiões com identidade própria, ciclo completo de dia e noite, clima dinâmico, mar costeiro, praias, parque, interiores exploráveis e tráfego urbano.
- **Concessionária, garagem e oficina**: compre veículos na **Costa Motors**, guarde-os na sua garagem nas vilas ou na Garagem do Cais, chame seu carro pela rua (`G`) e personalize com peças mecânicas, pintura, neon sob o chassi, vidro fumê e nitro (`Shift`).
- **Gangues e territórios**: sete territórios disputados por três facções rivais (*Tubarões do Cais*, *Sindicato Solar* e *Coroas de Vice*), com guerras de bairro em três ondas, defesas de território e renda passiva acumulada no cofre.
- **Economia e atividades**: contratos, assaltos, loja de armas, banco e caixas eletrônicos, compra de imóveis, academia, pesca, corrida de rua, desafio de drift, basquete e fliperama.
- **Multiplayer**: lista de partidas ativas (LAN e Internet) com entrada em um clique, salas públicas ou privadas com senha opcional, migração automática de anfitrião, papéis de criminoso ou policial e chat de texto (`T`).

## Multiplayer

### Entrar em uma partida
1. Abra **Multiplayer** no menu. No primeiro acesso, escolha seu nome de jogador.
2. Na aba **Partidas**, o jogo lista automaticamente salas abertas na rede local (**LAN**) e na **Internet**.
3. Clique em **Entrar** na sala desejada (se houver cadeado, informe a senha).

### Criar uma sala
1. Vá em **Multiplayer → Criar sala**.
2. Defina o **Nome da sala**, **Senha (opcional)**, visibilidade (**Pública** ou **Privada**) e rede (**Internet** ou **LAN**).
3. Em salas pela Internet, caso o anfitrião saia enquanto houver outros jogadores, o servidor transfere a hospedagem automaticamente para outro participante.

### Servidor Relay
O servidor relay utilizado pelas salas pela Internet fica em `Server/relay` (compatível com `render.yaml`). Para executar localmente:

```bash
cd Server/relay
npm ci
npm start
```

Na aba **Multiplayer → Código / IP**, também é possível conectar por código de convite, IPv4 direto (porta padrão `7777`) ou apontar para um servidor relay próprio.

### Piloto do Epic Online Services

A aba **Multiplayer → EOS** está disponível nas builds de teste que habilitam o piloto. Ela usa EOS Connect com Device ID para entrar como convidado e EOS Lobbies para listar salas públicas de mundo aberto. As partidas continuam passando pelo relay padrão do jogo. A senha é conferida pelo anfitrião, e o convite por código do relay continua disponível.

1. Baixe o [plugin EOS para Unity v6.3.0](https://github.com/EOS-Contrib/eos_plugin_for_unity/releases/tag/v6.3.0) e instale o arquivo `.tgz` com **Window → Package Manager → + → Install package from tarball** em uma cópia de teste do projeto.
2. No [Epic Developer Portal](https://dev.epicgames.com/portal/), configure um produto e um deployment de teste. Use uma [política de cliente de jogo](https://dev.epicgames.com/docs/epic-online-services/eos-fundamentals/client-and-client-policy/client-policy-guide) com usuário obrigatório e acesso a **Lobbies**. Use credenciais de cliente do piloto. Credenciais de servidor e configurações com chaves devem ficar fora do repositório.
3. Em **EOS Plugin → EOS Configuration**, configure o produto e as plataformas Windows e Android com o mesmo sandbox e deployment. Adicione o símbolo `COSTA_EOS` em **Player → Other Settings → Scripting Define Symbols** para esses alvos. O piloto precisa do plugin e da configuração antes de compilar. As builds normais do repositório continuam sem essa dependência.
4. Abra **Multiplayer → EOS** nas duas builds de teste. Crie uma sala no Windows, atualize a lista no Android, entre e confira o mundo com anfitrião e cliente. Repita no sentido inverso e teste senha incorreta, saída e reconexão. A listagem EOS termina quando seu proprietário sai. A recuperação da partida continua pelo fluxo já existente do relay.

## Controles

| Entrada | Ação |
| --- | --- |
| W A S D / Analógico esquerdo | Mover / Dirigir |
| E | Interagir, entrar ou sair de veículos e serviços |
| Shift esquerdo | Correr a pé / Acionar Nitro no veículo |
| G | Chamar veículo da garagem |
| T | Chat de texto no Multiplayer (`Enter` envia · `Esc` fecha) |
| Espaço | Pular / Freio de mão no veículo |
| Ctrl esquerdo | Agachar |
| C | Rolar |
| V | Trocar ombro da câmera |
| M | Mapa |
| I | Mochila |
| Tab | Quadro de missões |
| 1 / 2 / 3 | Pistola / Arma pesada / Faca |
| Mouse esquerdo / RT | Atirar / Atacar |
| Mouse direito / LT | Mirar |
| R | Recarregar |
| F5 / Esc | Reiniciar / Pausar |

## Requisitos de sistema

### PC (Windows / Linux)

| Componente | Mínimo (720p/1080p · Baixo/Médio · 30–60 FPS) | Recomendado (1080p · Alto/Ultra · 60 FPS) |
| --- | --- | --- |
| Sistema Operacional | Windows 10 21H1+ ou Ubuntu 22.04/24.04 (64 bits) | Windows 10/11 ou Ubuntu 22.04/24.04 (64 bits) |
| Processador | Intel Core i3-8100 / i5-6400 ou AMD Ryzen 3 3200G | Intel Core i5-10400F ou AMD Ryzen 5 3600 / 5600 |
| Placa de vídeo | GTX 1050 / RX 560 (2–4 GB) ou vídeo integrado moderno | GeForce GTX 1660 / RTX 2060 ou Radeon RX 6600 |
| Memória RAM | 6 GB (8 GB recomendado) | 16 GB |
| Armazenamento | 2 GB livres | 2 GB livres em SSD |

### Mobile (Android / iOS)

| Plataforma | Mínimo (Baixo · 30 FPS) | Recomendado (Médio · 60 FPS) |
| --- | --- | --- |
| Android | Android 7.1+ (API 25, ARM64), Snapdragon 680 / Helio G85 ou equivalente, 4–6 GB RAM | Snapdragon 778G / 870 / 8 Gen 1+, 8 GB RAM |
| iPhone | iPhone XR / iPhone 11 (iOS 15+, Metal) | iPhone 13 / 15 Pro |

## Estrutura do repositório

```text
CostaLivre2/
├── Assets/                              # Cenas, código e recursos da Unity
│   ├── Editor/                          # Ferramentas de autoria, validação e build
│   │   ├── CostaPlatformBuild.cs        # Builds de Android, Windows e Linux
│   │   └── CostaUwpBuild.cs             # Projeto UWP para Xbox em Dev Mode
│   ├── HarborPrototype/                 # Gameplay, mundo aberto, interface e multiplayer
│   │   ├── HarborRun.cs                 # Controlador principal do jogo
│   │   ├── CostaSession.cs              # Sessões multiplayer
│   │   ├── Resources/Harbor/            # Modelos, áudio, shaders, campanha e cutscenes
│   │   └── ThirdParty/Kcp/              # Código de terceiros para transporte de rede
│   ├── Scenes/
│   │   └── HarborRun.unity              # Cena principal
│   ├── Settings/                        # Presets gráficos, renderizadores URP e volumes
│   └── InputSystem_Actions.inputactions # Ações de controle do Unity Input System
├── Packages/                            # Dependências e versões dos pacotes Unity
├── ProjectSettings/                     # Versão do Editor e configurações do projeto
├── Server/relay/
│   └── relay.mjs                        # Servidor Node.js para salas pela Internet
├── .github/workflows/
│   └── build.yml                        # Builds manuais no GitHub Actions
├── build.ps1                            # Menu e comandos de build no Windows
├── build_android.sh                     # Build local de Android
├── build_linux.sh                       # Build local de Linux
├── build_windows.sh                     # Build local de Windows
├── build_xbox.bat                       # Build local de Xbox em Dev Mode
└── render.yaml                          # Configuração de hospedagem do relay no Render
```

O ponto de entrada no Editor é a [cena HarborRun](Assets/Scenes/HarborRun.unity). Os builds locais ficam em `Builds/`, e a Unity gera o cache de importação em `Library/`. As duas pastas são ignoradas pelo Git.

## Compilar o jogo

1. Clone [mibel10/CostaLivre2](https://github.com/mibel10/CostaLivre2).
2. Instale o **Unity 6000.3.29f1** pelo Unity Hub com o módulo da plataforma desejada (para Android, inclua SDK, NDK e OpenJDK do Hub).
3. Abra o projeto no Unity Hub, carregue `Assets/Scenes/HarborRun.unity` e pressione **Play** para testar no Editor.

### GitHub Actions

#### Configurar Unity Personal

1. Entre no **Unity Hub** com a conta que vai compilar. Em **Preferences → Licenses**, confirme que **Unity Personal** está ativa. Se ainda estiver sem licença, clique em **Add → Get a free personal license**.
2. No repositório, abra **Settings → Secrets and variables → Actions → Secrets → New repository secret**. Crie `UNITY_EMAIL` com o e-mail da conta Unity e `UNITY_PASSWORD` com a senha dessa mesma conta. Informe os valores apenas no formulário de secrets. [Criar secrets no GitHub](https://docs.github.com/en/actions/how-tos/write-workflows/choose-what-workflows-do/use-secrets#creating-secrets-for-a-repository)
3. O GameCI CLI usado aqui solicita a licença Personal diretamente à Unity. Para esse caminho, deixe `UNITY_SERIAL` e `UNITY_LICENSE` vazios. Se a execução disser que não há uma vaga de ativação disponível, saia do Unity Hub em um computador onde a licença esteja em uso e tente novamente. [Ativação Personal no GameCI CLI](https://github.com/game-ci/cli/blob/v0.1.77/dist/platforms/windows/activate.ps1) · [Licenças da Unity](https://docs.unity.com/en-us/engine/6000.6/manual/get-started/install-and-upgrade/licenses-and-activation/activation-faq)

#### Compilar e baixar

Abra **Actions → Build Costa Livre 2 → Run workflow** na branch `main` e escolha **Android**, **Windows**, **Linux**, **Xbox** ou **Todas**. Quando a execução terminar, baixe os arquivos em **Artifacts**. Os artefatos ficam disponíveis por 14 dias.

O artefato **CostaLivre2-Xbox** contém o pacote UWP x64 `.appx` para Xbox em **Dev Mode**, as dependências que o MSBuild fornecer e o certificado público de teste `.cer`. A assinatura é gerada para cada execução. Para atualizar um pacote anterior assinado com outro certificado, pode ser necessário desinstalá-lo do console, o que pode apagar seus dados locais. Use o Xbox Device Portal para instalar o pacote. [Instalação de teste no Xbox](https://learn.microsoft.com/en-us/windows/uwp/apps-for-xbox/development-options)

### Windows e Linux (linha de comando)

**Linux (Bash)**
```bash
unity="$HOME/Unity/Hub/Editor/6000.3.29f1/Editor/Unity"
mkdir -p Builds/Linux
"$unity" -batchmode -nographics -quit -projectPath "$PWD" \
  -buildTarget Linux64 -buildLinux64Player "$PWD/Builds/Linux/CostaLivre2.x86_64" \
  -logFile "$PWD/Builds/Linux/build.log"
```

**Windows (PowerShell)**
```powershell
$unity = "$env:ProgramFiles\Unity\Hub\Editor\6000.3.29f1\Editor\Unity.exe"
New-Item -ItemType Directory -Force Builds/Windows | Out-Null
& $unity -batchmode -nographics -quit -projectPath "$PWD" `
  -buildTarget Win64 -buildWindows64Player "$PWD/Builds/Windows/CostaLivre2.exe" `
  -logFile "$PWD/Builds/Windows/build.log"
```

### Android e Xbox

- **Android**: selecione a plataforma Android em **Build Profiles** e execute **Costa Livre → Build → Android APK** (saída em `Builds/Android/CostaLivre2.apk`). Via CLI, use `-buildTarget Android -executeMethod CostaLivre.Editor.CostaPlatformBuild.Android`.
- **Xbox (Dev Mode)**: no Windows com o módulo UWP da Unity e ferramentas UWP/C++ do Visual Studio, execute `build_xbox.bat` ou `build.ps1 -Target xbox`.

## Créditos e assets

- Texturas de asfalto e concreto 2K baseadas em **Asphalt 010** e **Concrete 034** ([ambientCG](https://ambientcg.com/), CC0).
- Vozes em português sintetizadas com **Piper** (modelo `pt_BR/faber/medium`).
