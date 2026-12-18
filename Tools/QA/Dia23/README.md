# Dia 23: validação no Player para Windows

Este roteiro é para **uma build Windows do commit em teste**, não para o editor Unity nem para uma build anterior. Anote o SHA do run, resolução, tipo de controle e plataforma. Os testes estáticos não substituem este roteiro.

## Preparação

1. Baixe o artefato Windows do run indicado, extraia o ZIP inteiro e abra o executável da pasta extraída. Confirme que o menu abre e que o Modo Livre carrega.
2. Use um perfil/slot de teste separado. Antes de começar, anote o saldo, o ponto de campanha e a posição do jogador. Não importe arquivos de outras pessoas para seu perfil principal.
3. Abra **Pausa → Estúdio de criação**. Comece offline, sem P2 nem atividade ativa.

| Fluxo | Ação | Esperado |
|---|---|---|
| Editor de missões | Abra o editor, marque pontos separados no mundo, mude a ordem/condições se disponíveis, salve e reabra. Conclua uma rota e repita cancelando no meio. | Ordem e regras continuam corretas após reabrir. Um ponto futuro não pula a sequência; conclusão e cancelamento devolvem os controles. Saldo e campanha não mudam. |
| Criação de corridas | Crie um percurso curto em via segura com curvas, salve e dirija os portões na ordem. Faça uma passagem rápida e tente cruzar fora da sequência. Pause por alguns segundos e retome. | Detecta a passagem rápida válida sem permitir atalhos por um portão futuro. O cronômetro não avança em pausa. Repita após reabrir o jogo e confira progresso/regras da corrida local. |
| Modo diretor | Entre pelo Estúdio, monte dois enquadramentos bem diferentes e reproduza o plano. Interrompa no meio e reproduza de novo; volte ao Modo Livre. | A câmera interpola movimento e enquadramento sem mover o jogador. Cancelar ou sair devolve a câmera e os comandos normais. |
| Câmera livre | F7 (se não remapeada) ou pressione os dois analógicos no controle para o modo foto. Use WASD/mouse e Q/E ou analógicos/gatilhos para mudar posição, direção e altura. Alterne voo e órbita, mude o FOV e saia com Esc ou Select/View. | A câmera se desloca no espaço sem teleportar o jogador. FOV, cursor, relógio e controles são restaurados ao sair. |
| Fotografia | Faça duas capturas seguidas com P ou X/Quadrado. Depois de receber a confirmação, abra os dois PNGs e compare os enquadramentos. | Arquivos válidos em `Fotos` sob a pasta de dados persistentes Unity; nomes diferentes e nenhum HUD de fotografia no quadro. Uma gravação ocupada não trava a interface. |

## Casos de regressão

- Com teclado e com controle, confirme que o direcional tem foco visível, A/Enter aciona a opção focada e B/Esc retorna sem deixar a reprodução pausada. Repita em janela 720p e em tela cheia.
- Em editor, missão criada, corrida criada e diretor, alterne Alt+Tab; depois retome. Verifique que teclas não ficam presas, o relógio salva o tempo correto e não há captura involuntária.
- Durante uma atividade de autoria, tente trocar de slot/sessão ou retornar ao menu principal. Verifique que o rascunho salvo é recuperado normalmente, mas a partida antiga não entra na nova sessão.
- Em multiplayer e tela dividida, confirme que recursos **solo** são recusados claramente, sem transmitir criação, atribuir prêmio ou travar P2. O modo foto preexistente pode suspender a tela dividida local; se permitido, confirme que P2 volta com a divisão original.
- Se a pasta do Windows não for óbvia, abra `%USERPROFILE%\AppData\LocalLow`, procure a pasta do jogo e depois `Fotos`. Não apague imagens existentes nem edite saves da conta principal para executar este roteiro.
- Compare com o saldo e o ponto da campanha anotados. Se notar tela preta, câmera presa, erro de renderização ou perda de dados, salve `Player.log` da pasta do produto e anote o último passo reproduzível.

## Gate em código, sem Unity

Da raiz do checkout, rode:

```powershell
py -3 Tools/QA/Dia23/validar-integracao.py .
```

O gate detecta perda de ligações básicas de produção. Não demonstra passagem física por portões, renderização, foto sem HUD, comportamento de controles reais, FPS, nem substitui o roteiro acima.

## Regras implementadas e bancadas reproduzíveis

- Missões: quatro rascunhos por perfil, 2–12 objetivos ordenáveis de chegada ou permanência curta, tempo opcional, teste no mapa e cancelamento.
- Corridas: quatro pistas locais, 3–24 balizas registradas com o carro parado, 1–5 voltas e cronômetro; balizas devem estar a pelo menos 12 m. Sem ranking, dinheiro ou publicação online.
- Diretor: acrescente até oito marcas por sessão; selecione a duração e a lente, reproduza e interrompa. A câmera livre também pode ser aberta pela fotografia. **F7** abre a câmera, **F6** alterna diretor, **1/2** marcam e desmarcam, **3** reproduz/interrompe, **4** muda lente, **5/6** ajustam tempo e **Tab** libera o cursor. **P** captura um PNG. No controle, os atalhos do diretor usam os dois botões de ombro; o painel exibe as ações. Toque usa áreas de arrastar e botões.

```sh
dotnet run --project Tools/Missoes23Tests
dotnet run --project Tools/CorridasCriadas23Tests
dotnet run --project Tools/Diretor23Tests
dotnet run --project Tools/FotografiaSmokeTests
python3 Tools/QA/Dia23/validar-integracao.py .
```

### Polimento posterior à build #83

No meio de um teste, abra o mapa grande: ele deve destacar o próximo ponto do teste sem apagar o pino de viagem que você marcou. Em **Pausa → Estúdio**, retome ou cancele sem reabrir o editor; cancelar descarta o teste em curso, não o rascunho nem a pista salva. No diretor, alternar de janela não deve disparar captura, fechar a câmera nem continuar um arrasto interrompido. Volte a esta janela para usar os atalhos.

```sh
python3 Tools/QA/Dia23/validar-polimento.py .
python3 Tools/QA/FotoFoco23/verificar.py .
```
