# Costa Livre 2 — Reborn 2.0 | Dia 7
## Polimento, auditoria e preparação de lançamento

A numeração segue [o plano](dia-7.md). **Preparação não equivale a publicação.** Uma aprovação de bancada não substitui Player Unity, validação de dispositivo ou teste de FPS.

### Changelog candidato

- **Campanha e cutscenes:** mensagens de crachá no momento certo, objetivos limpos ao perder a conexão, foco e histórico da câmera sincronizados nos cortes.
- **Direção:** contato de rampas com tetos e pisos, pouso sem condutor, restauração dos estados do veículo e desembarque com câmera e lado corretos.
- **Controles:** reconexão do gamepad sem aceitar/encerrar sessões ou retomar em segundo plano, gestos cancelados não vendem itens nem contam como batidas; teclado navega na mochila.
- **Rede:** equipes privadas voltam a funcionar depois de dissolvidas, pousos não duplicam dano, ejeção evita sobrepor ocupantes, links de sessão são revalidados na hora de usar e as entregas em dupla esperam a janela de reconexão.
- **Visual e desempenho:** fotômetro estabilizado; neblina e exposição HDR protegidas contra valores inválidos; streaming recicla registros vazios, evita reprocessar visões paradas e solta visuais em reserva sob aviso de RAM.
- **Pacotes:** verificador local dos quatro formatos de saída; não confere instalação, certificado válido ou execução do binário.

### Matriz de aceite (25 objetivos)

| # | Objetivo | Evidência e limite | Estado |
|---|---|---|---|
| 1 | Código | Compilação C# com referências Unity nos cinco perfis (Windows, Linux, Android, GameCore, UWP). Editor não incluído. | Validado em bancada |
| 2 | Modelos | 58 pacotes CLM2, 497 entradas, 444 nomes distintos; leitura real em .NET e inspeção Blender, sem render no jogo. | Validado em bancada |
| 3 | Animações | Clipes, rigs, encaixe e foco de cutscenes em Blender e .NET; sem Animator em Play Mode. | Validado em bancada |
| 4 | Materiais e shaders | 113 materiais examinados; 630 compilações externas DXC com URP 17.3.0. Sem ShaderLab nem driver. | Validado em bancada |
| 5 | Memória | 4.393.104 → 0 bytes na thread medida em 8.192 travessias simuladas após aquecer; RAM do Player não medida. | Parcial |
| 6 | CPU | Em 10 mil consultas imóveis, 80 mil testes de quadra → 0. Em 1.000 consultas de streaming, mediana total .NET de 10,430 → 0,020 ms; não é frame time. | Parcial |
| 7 | GPU | Shaders compilam fora do Editor. Sem GPU/Player para medir frame time, draw calls ou FPS. | Pendente em dispositivo |
| 8 | Multiplayer | TCP privado, KCP controlado, entrega, equipe, convites, pouso e ejeção em bancada. Sem partidas entre Players. | Parcial |
| 9 | Missões | 32 rotas, 3.008 etapas e três finais na simulação ligada ao runner. Falta jogar a campanha. | Parcial |
| 10 | Veículos | 24 malhas de frota e oito suítes de condução/física; 31/31 contatos injetados. Sem PhysX. | Parcial |
| 11 | Interfaces | Mochila, controle 2P, HUD e menu exercitados em .NET; layout e legibilidade no Player não verificados. | Parcial |
| 12 | Touchscreen | Testes de troca de dedo, cancelamento e gestos; falta touchscreen físico. | Parcial |
| 13 | Teclado e mouse | Teclas e mouse injetados na mochila e no HUD; falta executar com periféricos em Player. | Parcial |
| 14 | Controle Xbox | Reconexão e navegação com entrada simulada; falta gamepad físico no Xbox. | Parcial |
| 15 | Colisões | Testes de tetos/pisos, saída e separação de ocupantes com contatos controlados. | Parcial |
| 16 | Câmera | Foco, cortes, enquadramento e posição em manobra verificados em bancada; falta câmera em jogo. | Parcial |
| 17 | Textos | 148 textos PT/EN e regressões de objetivo/crachá; falta inspeção em todas as resoluções. | Parcial |
| 18 | Presets altos/tela branca | HDR passou nos testes com limites para R11G11B10 e valores não finitos. Não comprova que tela branca sumiu. | Parcial |
| 19 | Travamentos e vazamentos | Liberar reserva sob pouca RAM foi reproduzido e corrigido; falta sessão longa, RAM nativa e perfil de GC. | Parcial |
| 20 | Integração launcher | Convites revalidados no jogo. Seletor Rust verificou os nomes estável e novo; primeira instalação e inicialização não testadas. | Parcial |
| 21 | Build Android | Método Unity e verificação de APK ARM64 preparados. Não foi gerado APK desta revisão. | Preparado, não compilado |
| 22 | Build Windows | Método Unity e verificação de PE x64 preparados. Build #60 é anterior ao candidato. | Preparado, não compilado |
| 23 | Build Linux | Método Unity, layout ELF x64 e verificação do TAR preparados. Não foi gerado Player desta revisão. | Preparado, não compilado |
| 24 | Build Xbox | Caminho UWP/IL2CPP Dev Mode, checagem estrutural de APPX e scripts examinados. Não houve APPX nem certificação. | Preparado, não compilado |
| 25 | Changelog, versão e lançamento | Changelog e critérios no repositório; bundleVersion de produção não promovida. Nenhuma versão publicada. | Preparado, release bloqueado |

### Evidência da integração

- Base: vitrines de fachada publicadas em `3c3b550`. A referência anterior às
  correções passou em 56 suítes de console .NET, 41 testes Python e 630 etapas
  de shader compiladas externamente.
- Candidato: 56 suítes .NET de console, incluindo cenários de rede rodados no
  processo de teste. Após a correção de recuperação do canal, **60/60** cenários
  de sessão e **15/15** na matriz de KCP passaram. Tempo de chat chegou a 6,95 s
  em uma rodada com 250 ms/10% de perda simulada; isso não é um teste de internet
  real nem comprova migração no MPS.
- As verificações Python cobrem gráficos (16), desempenho (14), cenas (13),
  estrutura dos pacotes (14) e integridade do publicador (7). Os verificadores de
  plataforma não produzem um binário.
- A bancada de integração não substitui um dispositivo: a compilação do código gerenciado
  usou referências Unity em cinco perfis e o shader foi compilado com DXC em
  630 combinações. Não verifica stripping, ShaderLab, execução ou certificação.
- A integração do launcher incluiu 166 testes Rust da biblioteca em Linux e
  quatro verificações extras do seletor com metadados públicos e amostras locais.
  Não foi preciso modificar o launcher.

### Distribuição e limites

No launcher verificado, o catálogo aceita tanto `CostaLivre2Windows.zip` quanto
`CostaLivre2-Windows-x64.zip`. O launcher atual instala o **ZIP Windows também
no Linux**, com Proton/umu ou Wine. Isso é independente da meta de compilar e
testar o Player **Linux nativo**. Dentro da build com chave pública de catálogo
configurada, o manifesto e a assinatura oficiais também são pré-requisitos;
não se deve relaxar esse caminho para aceitar um pacote não verificado.

O Editor exato (6000.3.29f1), suas toolchains de plataforma e hardware não estavam
disponíveis nesta rodada de bancada. Não houve disparo de Actions, upload de
binário ou publicação. **Não há APK, Player Windows/Linux ou APPX novo desta
revisão, e os 60 FPS no Android seguem como meta sem medição.**

### Antes de autorizar publicação

1. Compilar os quatro alvos a partir do mesmo commit. Arquivos de builds anteriores não são candidatos Reborn.
2. Testar campanha, direção, controles, pausa/reconexão e configuração máxima no próprio Player. Testar entrada em partida entre dois Players, além das provas de transporte local.
3. Medir no Android-alvo a mesma rota e configuração entre base e candidato. Registrar FPS, p95/p99, memória inicial/final, pausas de GC, duração e dispositivo. Não promover um resultado do Editor para o Android.
4. Para desktop, conferir no launcher a seleção do arquivo correto, instalação e primeira execução. Não publicar rascunho incompleto ou com arquivos de commits diferentes.
5. Somente publicar com aprovação e após corrigir falhas críticas e verificar as metas obrigatórias.

Veja o [roteiro de aceitação e preparo](preparo-release-dia-7.md) para executar os testes que faltam.
