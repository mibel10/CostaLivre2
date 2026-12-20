# Acabamento dos carros · verniz, lente e cabine

No Windows/Linux, a partir do **Médio**, o acabamento aparece no carro dirigido por cada jogador e nas prévias. Os presets Muito Baixo/Super Batata, o modo leve do launcher e a pressão de GPU/memória preservam a aparência antiga. Android, Xbox e trânsito distante não usam os materiais e as malhas novas.

- **Pérola:** escolha o acabamento perolado na oficina. O shader conserva o RGB de frente e muda o reflexo do pigmento em ângulo rasante. A iluminação, as sondas, as sombras, o verniz, a oclusão e os mapas continuam nos passes da URP. Nada de RT, câmera nova, render extra de reflexão ou camada sobre a lataria. As outras pinturas e o valor de cor salvo permanecem intactos.
- **Óptica:** os faróis e lanternas das carrocerias CLV1 detalhadas ganham pequenos prismas no relevo da própria malha, sem duplicar o renderer. As estrias pintam só a cor difusa da lente, com filtragem de pixels para não virar cintilação. Farol, freio, luz de posição e dano ainda usam os controles existentes.
- **Guarnições:** um friso chanfrado de borracha por jogo de vidros, preso à carroceria. Segue o contorno do modelo sem trocar vidro, comportamento de abrir/quebrar, espessura aparente da janela nem visão da cabine.
- **Cabine:** executivos com couro quente, esportivos com couro escuro, Duna/Serra com trama técnica, populares com tecido e painel fosco. O material alterna nas peças existentes e nas três opções de banco da oficina. Não acrescenta luzes.

Validação: 19 carrocerias CLV1 reais, 19 frisos e 57 ópticas em 80.325 verificações de geometria no código de produção; até 1.416 vértices por friso e 84 vértices novos por lente. Núcleo da cor em 74.000 combinações e quatro compilações DXC isoladas (lente/verniz em DXIL e SPIR-V). Cinco alvos C# de referência. Esses testes não substituem importar o shader completo no Editor e conferir os materiais, o recorte e o FPS no Player.

```sh
dotnet run -c Release --project "Tools/QA/AcabamentoDosCarros" -- "Assets/HarborPrototype/Resources/Harbor"
python3 "Tools/QA/AcabamentoDosCarros/validar_verniz.py" --dxc "/caminho/dxc"
```
