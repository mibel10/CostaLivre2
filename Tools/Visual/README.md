# Luz e nitidez da Costa

**Reflexos leves.** `python Tools/Visual/assinar_ambientes.py --verificar` recalcula três
estudos de ambiente originais (rua, oficina, orla) e confere o arquivo **CLR1** e
seu FNV-1a. Para alterar a arte, execute sem `--verificar` e atualize a constante
em `CostaReflexosLocais.Valido`. 3 cubos × 6 faces × 6 níveis (32² a 1²), RGBA8
sRGB, 98.284 bytes com cabeçalho. São cenários analíticos pré-filtrados, não
capturas da cena, espelhos nem reflexos em tempo real.

**Verificação A/B no jogo (Windows/Linux).** Entre em uma partida **solo**,
em janela de até 1280×720, selecione a escala 3D a comparar e aperte **F7**.
Enquadre o letreiro da loja ao longo da rua, depois cabelo contra o céu,
uma cerca com vãos e o asfalto em ângulo rasante. Faça **Shift+F8** uma vez
por enquadramento. Não tire o foco da janela. **Esc** cancela. **F8** sem Shift
continua comparando os presets. Não há troca de perfil, gravação de preferências
ou compra de software para comparar FSR.

O par usa a mesma câmera, resolução da tela e escala nos dois filtros. Em escala
nativa, o teste usa 70% temporários, respeitando o mínimo do pipeline.
Grava em `Application.persistentDataPath/Fotos/Par-FSR-...`: `serie.csv` e
cinco PNG por filtro, com giro de −0,72° a +0,72°. Há uma referência de texto
da HUD no próprio quadro. A simulação está em pausa; efeitos que usam tempo
não escalado podem variar entre as duas passagens. Não use o tempo de captura
para medir desempenho.

Execute `python Tools/Visual/verificar_fsr.py "caminho/Par-FSR-..."`.
A ferramenta confere os pares, o CRC dos blocos PNG e os parâmetros registrados.
Com Pillow instalado, `--regiao 20,635,150,35` também mede diferenças de
luminância numa área escolhida (x,y,largura,altura a partir do topo esquerdo).
Não confundir diferença de luminância com garantia de nitidez. Compare cada
par em escala 1:1, passe os cinco quadros em sequência e procure halos nas
letras, mechas que desaparecem, cintilação nas barras, ruído nas faixas do
asfalto e perda de definição no texto. Refazer com o mesmo preset e aparelho.
O CSV registra a configuração conferida na URP, não uma leitura do driver.

**Verificação de LOD e luz.** Em gameplay, percorrer a rua de Santa Luz em
ambos os sentidos entre os cruzamentos, com sol baixo e depois ao meio-dia.
Conferir recorte da copa, pneus durante curva/frenagem e bordas dos telhados.
Entrar e sair de oficina e orla no preset leve; observar abertura das sombras e
o deslocamento dos reflexos da rua. Repetir sob chuva e à noite. No Android
avaliar o perfil móvel em aparelho, não apenas em simulação do editor.
