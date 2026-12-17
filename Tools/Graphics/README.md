# Roteiro de aceite gráfico · Costa Livre 2

Separe três evidências: compilação isolada, imagem renderizada pelo jogo e
desempenho observado. O DXC não executa o ShaderLab nem os passes da Unity.
Os ensaios .NET de regras não provam o resultado na tela ou no console.

## Verificações rápidas sem o Editor

Parta da raiz do repositório. Use os includes do repositório oficial
`Unity-Technologies/Graphics` para a mesma versão URP em `Packages/manifest.json`.
O compilador externo não reproduz a API gráfica ou o driver do dispositivo.

```sh
python3 -B -m unittest discover -s "Tools/Graphics" -p 'test_*.py'
dotnet run --project "Tools/Graphics/EntradasDaCamera"
python3 -B "Tools/Graphics/validar_hlsl.py" --graphics "/caminho/Graphics" --dxc "/caminho/dxc" --todas
```

## Olhar no jogo

Abra `Assets/Scenes/HarborRun.unity` com a Unity fixada pelo projeto; use um
save descartável e não misture medidas da build com as medidas do Editor.
Fixe o mesmo carro, câmera, local, clima e horário no A/B. Guarde logs e imagem
do caso antes/depois, além do commit, preset, resolução, FSR e API da build.

| Onde | O que observar e o que invalida o aceite |
|---|---|
| Cancela da rodovia ao norte | Aproxime-se em câmera interna e de ombro, sem atravessar a barreira. O fundo escuro conserva a adaptação quando enquadrado; o asfalto não deve ficar clareado se olhar para trás. Gire devagar e depois rápido. Repita sob chuva, com Clarões reduzidos e com duas vistas perto/longe da cancela. |
| Saída de garagem ao meio-dia | Os objetos em sombra continuam legíveis, e ela acompanha o personagem. A exposição não pode branquear a tela, ficar oscilando ou herdar o brilho da câmera anterior em um corte. |
| Avenida e postes à noite | Atravesse duas esquinas em baixa e alta velocidade. A sombra de contato deve permanecer no chão, a sombra distante deve trocar de resolução sem uma linha dura, e os faróis devem ter alcance diferente entre baixo e alto. |
| Porta do interior, com entrada e saída repetidas | Confira luz fixa, luz em pessoas, persistência do interior e memória. Diferencie iluminação já calculada de luzes locais preparadas em runtime. Uma ferramenta de bake sem dados produzidos não é uma cena assada. |
| Volta ao redor do carro e condução na chuva | Confira verniz/vidros em vários ângulos, poças, faróis na chuva e reflexo perto da borda da tela. Caso o reflexo de tela perca o objeto, deve cair para sonda/ambiente, não mostrar barras pretas. |
| Retrovisores e retorno da câmera | Entre e saia do veículo duas vezes, troque de câmera, faça pausa e volte ao menu. Espelhos não devem renderizar outros espelhos, herdar efeitos de tela ou persistir quando a visão não precisa deles. |
| Beira da água e asfalto no calor | Inspecione areia seca, água rasa/funda e a linha da espuma com câmera alta e baixa. A distorção deve afetar só a pequena região esperada; desative os efeitos que dependem de textura de cena e confira a água no modo simples. |
| Cruzamento com grades, cabelo e placas | Ande e pare de repente. Procure cintilação, rastros no antisserrilhado, pele com brilho exagerado e cortes de LOD. Compare 100% e FSR abaixo de 100% e veja se o HUD permanece nítido. |
| Cutscene, foto e retorno à partida | Teste lente e foco perto/longe, pausa, cancelamento, voltar ao menu e desfoque desligado. O perfil de foto não pode gravar por cima das preferências do jogo nem oferecer vantagem em rede. |
| Android / hardware antigo | Comece no leve. Use o Depurador de Frames para confirmar a ausência dos passes premium dispensados, e não só a mudança de texto no menu. Confirme que continuam visíveis água, tráfego, sombras e interface. |

Para FPS, use [o comparador já integrado ao jogo](../PerformanceSmokeTests/README.md).
Compare tempo de quadro P95/P99, picos, temperatura e escala de renderização no
mesmo dispositivo; não declare 60 FPS ou compatibilidade pela configuração.

### Vitrines de fachada

Padaria (Orla/Calado), eletrônicos (Antutu) e galeria (Mirante) compartilham um
atlas original de 512×512. Na qualidade padrão, o balcão se desloca antes do
fundo conforme a câmera passa; no perfil econômico, usa-se a composição pronta
com uma amostra de textura. A fachada usa o vidro opaco já combinado por setor:
não adiciona cômodos, luzes, transparências, colisores ou câmeras. As vitrines
das lojas visitáveis, portas e regras de horário não foram alteradas.

Regenerar: `python Tools/Graphics/gerar_vitrines.py`. Verificar:
`python -m unittest discover -s Tools/Graphics -p test_vitrines.py`.
No Unity, caminhe lateralmente em frente às lojas em cada bairro, teste dia e
noite e repita no Costa Mobile. Compare o custo da mesma rota e configuração
com a versão anterior para medir o impacto real.
