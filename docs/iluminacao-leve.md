# Iluminação e reflexos sem ray tracing · roteiro de aceite

Use a mesma revisão do jogo, mantenha resolução, hora, clima e câmera. Não confunda
custo da GPU, tempo de quadro e FPS total. Nenhum item tem meta comprovada de 10×.

| Caso | O que conferir no Player |
| --- | --- |
| Costa Motors e Oficina | Em Médio, aproxime-se de uma parede clara junto à iluminação colorida. A luz indireta deve aparecer de forma suave, sem clarear o exterior nem mudar com a câmera. Compare em pleno dia e à noite. |
| Sair da loja | Observe a mesma lataria no showroom e na rua. O reflexo deve se misturar gradualmente sem a cidade ser renderizada de novo a cada quadro. Repita com a câmera da prévia da garagem. |
| Carro e personagem | Veja pneus, pés e cenário à luz do dia. De perto a sombra deve fixar os objetos ao chão; à distância, sem mudança brusca ou sombra cara de NPC distante. Repita em tela dividida. |
| SSAO | Compare rodapés e cantos em Médio. Ative Super Batata e verifique que a passagem SSAO não é feita, inclusive na segunda câmera. |
| Poças | Em Alto, ligue o SSR, compare em rua molhada e mova o letreiro refletido para fora da tela; o reflexo deve voltar ao ambiente sem bordas duras. Desligue SSR e confirme reflexo de ambiente. Repita no seco, em câmera de garagem e em tela dividida; não usar SSR nessas vistas. |

## Como medir

Use **Gráficos → Diagnóstico → Medição · 30 s** em duas builds próximas: anterior
e candidata. Em uma máquina com a HD 4400, comece pelo Super Batata e por Médio
nas áreas do comércio, sem SSR. Em GPU compatível, repita em Alto no mesmo trecho
com SSR ligado e desligado. Faça duas passagens após aquecer a cena; exporte os
JSONs e compare p95/p99 de tempo de quadro, CPU/GPU quando disponíveis e memória.
Registre a plataforma e a resolução. Use o Frame Debugger para confirmar passagens
SSAO e SSR e custo de sombras; as bancadas não desenham pixels no Unity Player.
