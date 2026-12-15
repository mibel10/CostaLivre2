# Fotografia e imagem: roteiro de verificação

`dotnet run --project Tools/FotografiaSmokeTests` testa a seleção de AA e DOF,
os limites de EV, RCAS e halo; não abre a Unity nem valida o vídeo final.
`Tools/Graphics/validar_hlsl.py` verifica código HLSL contra os includes da URP
17.3 com DXC. Não substitui importação, variantes ou hardware no Player.

No Editor e num Player:

1. Na cena HarborRun, abra jogo solo. Em Alto/Ultra no PC, desligue resolução
   adaptativa e deixe escala 100%. Em movimento, verifique grades/fios e faróis;
   atravesse a cidade, abra o menu e pule uma cena. Sem histórico da câmera
   anterior no primeiro quadro depois do corte. Faça o mesmo em tela dividida,
   a 70% e com FSR ligado: o temporal não deve competir com o upscaler.
2. Entre num interior e volte à rua ao meio-dia; repita de noite e pule uma cena
   num ponto de iluminação bem diferente. Compare com HDR da tela desligado e,
   em monitor compatível, ligado; a adaptação continua aproveitando o brilho
   real amostrado no PC, mas sem carregar o ajuste anterior no corte.
3. À noite, observe os faróis e os neons contra uma parede clara: a seleção em
   HDR é por limiar de luminância/canal, não por máscara de material. Reflexo HDR
   muito brilhante pode receber halo. Ative Reduzir clarões e compare. O HUD é
   desenhado depois do pós-processamento e não recebe bloom nem RCAS.
4. Use uma câmera parada junto ao trânsito, depois vire a câmera pela cidade.
   No PC compatível, compare Desfoque de objetos entre desligado e 100%: rodas e
   carros podem desfocar mesmo com câmera parada, mas estáticos devem ficar
   nítidos dentro do limite de precisão dos vetores de movimento. Verifique
   o cruzamento entre carro e muro. O efeito não garante blur em materiais
   transparentes que não escrevem seus vetores. No móvel/console o controle
   é explicitamente Desfoque de câmera, leve, não desfoque por objeto.
5. Observe foco em planos de fala e na foto. Alterne foco e abertura no modo
   foto; pule a cena durante um close e assegure retorno sem desfoque residual.
   Bokeh só no PC elegível sem pressão, Gaussian de fundo no alto móvel/console
   sem pressão, e desligado no leve.
6. Compare o mesmo trecho com FSR desligado/ligado nas escalas 50%, 70% e 100%.
   No PC, capture com o atalho Shift+F8 e confira a série com
   `python3 Tools/Visual/verificar_fsr.py <pasta>`. Confirme fonte do HUD
   intacta, legibilidade do chão e ausência de anéis fortes. Em 100%, FSR não
   deve ser aplicado. Repita no preset leve, com fullscreen e janela.

A implementação não é uma medição de FPS nem valida automaticamente
redução de ghosting, suporte por driver ou aparência do preset final.
