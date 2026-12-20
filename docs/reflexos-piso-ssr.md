# SSR opcional do asfalto molhado e das poças

No PC, vá em **Opções → Gráficos → Ajustes avançados → SSR molhado**. A opção vem desligada, funciona em Alto ou Ultra se houver suporte, e só entra perto das poças e manchas molhadas de Santa Luz. Não precisa do Pacote HD/Ultra. O jogo não ativa este SSR em tela dividida, Super Batata, Android, Xbox ou nas câmeras auxiliares. Pressão gráfica alta também suspende o passe.

Antes, o efeito óptico já conseguia traçar raios no material dos decalques. Agora o Render Graph gera um buffer à **metade da largura e da altura**, desenhando somente as poças e os trechos molhados identificados pelos shaders. A rastreada de cor e profundidade usa até 10 etapas, três refinamentos e uma confirmação; não usa outra câmera, histórico ou reflexo planar. A máscara exclui marcas secas, pintura de pista, vidro e água da baía. A composição preserva o filme, ondas, iluminação e a resolução normal do asfalto; falta de interseção, céu, borda da tela ou câmera incompatível voltam para as sondas/céu (o material da poça já usava sondas; as manchas de asfalto também misturam a sonda enquanto SSR estiver habilitado).

### Repetir no Unity Player
1. Em Santa Luz, vá à avenida da orla enquanto há chuva e um carro colorido próximo. Com a mesma câmera, ligue e desligue SSR molhado. O carro aparece só na área molhada com o SSR ligado quando cabe no quadro.
2. Gire devagar até que o carro saia do quadro. Na margem, a cor de tela desaparece suavemente em favor da sonda. Ocupe parte da poça com um veículo para procurar reflexo atravessando o objeto.
3. Compare seco/molhado, Alto/Ultra/Super Batata e tela dividida lado a lado/cima e baixo. Use o Render Graph Viewer para confirmar um único passe "Costa SSR do piso" apenas na câmera jogável elegível. O alvo em 1920×1080 é 960×540. Verifique reflexos de espelhos, prévias, placa e asfalto seco.
4. Faça duas capturas do mesmo percurso com mesma câmera, chuva, preset e resolução a 1080p antes de concluir ganho de desempenho. A bancada não mede FPS/VRAM nem confirma a aparência no Unity Player.

### Verificação disponível fora do Editor
- `Tools/Graphics/test_reflexo_poca.py`: máscaras, composição, limites do traçado, função de suavização e contrato Render Graph.
- `Tools/Graphics/OpticaSmokeTests` e `Tools/Graphics/DuplaSmokeTests/rodar.py`: opções e contexto da câmera (sem imagens).
- `Tools/Graphics/validar_ssr_isolado.py --dxc /caminho/dxc`: compila 24 combinações DXIL/SPIR-V dos dois shaders, **com dublês do contrato URP**. O compilador de referência do C# usa as DLLs Unity. A validação ShaderLab/driver ainda exige Editor e Player.
