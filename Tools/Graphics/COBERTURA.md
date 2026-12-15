# Costa Livre 2 · Cobertura dos 35 itens selecionados

**No código** significa que a rotina foi ligada ao jogo. Não significa que o
efeito foi visto em um Player da Unity ou que o desempenho foi medido.
**Parcial** indica uma diferença entre a ideia e o que foi entregue.

| Item | O que está ligado ao jogo | Escopo ou limite |
|---|---|---|
| 1 | Luz de rebote ajustada em espaço linear; resposta local nos interiores. | Aproximação, sem GI física em tempo real. |
| 2 | Textura de resposta luminosa assada fora da Unity, aplicada às lajes internas superiores, respeitando os vãos. | Parcial: não é um lightmap completo de paredes, móveis e andares térreos. |
| 3 | Personagens Lit recebem o preenchimento local de salas próximas. | Sem alteração nos shaders de personagens que não recebem esse tipo de luz. |
| 4 | Sombras de contato do jogador e veículo local reaproveitam o apoio de pés e rodas. | Sem novos raycasts nem sombras artificiais em salto. |
| 5 | Mais resolução de atlas e prioritização das cascatas próximas no PC alto. | Limites mais baixos no mobile e console. |
| 6 | Cascatas e configurações do atlas deixam de atualizar sem mudança útil; transição solar contínua. | O teste de cintilação dirigindo ainda precisa do Player. |
| 7 | Sombras filtradas por perfil; penumbra aumenta com a separação real de pés e pneus. | Parcial: a penumbra variável não é generalizada para todas as sombras do mundo. |
| 8 | SSAO desligado, suave ou forte nas opções avançadas desktop. | Não roda em câmeras de espelho ou outras câmeras de captura fora da tela. |
| 9 | Facho local projetado na pista com baixo/alto automático. | Alto só em condições elegíveis; sem um emissor por carro do trânsito. |
| 10 | Um poste próximo pode projetar sombra no desktop alto, sem alternância a cada frame. | Limite de um, sem essa sombra adicional no mobile. |
| 11 | Reflexos ambientais acompanham a lataria com sondas locais. | Reutiliza a infraestrutura existente de cubemaps. |
| 12 | Prioridades e âncoras das sondas refinam as transições entre zonas. | Usa o ambiente quando uma sonda local não está disponível. |
| 13 | Reflexo de tela nas poças próximas da Orla e Santa Luz, com fallback de ambiente. | Só Ultra compatível, não SSR global; objetos fora da imagem continuam no fallback. |
| 15 | Retrovisor interno funcional, com resolução, frequência e visibilidade limitadas. | Mantém fallback; Costa Mobile desliga captura ao vivo. |
| 17 | Vidro mantém reflexão por ângulo e transparência de frente. | Sem cobrar cópia da tela no caminho simples. |
| 18 | Refração discreta usa a cor opaca e rejeita cruzar contornos pela profundidade. | Caminho de alto custo condicionado ao hardware/perfil. |
| 20 | Filtragem anisotrópica ajusta as texturas usadas nas pistas. | Respeita textura baixa e pressão gráfica. |
| 21 | Asfalto e concreto ganham película molhada coerente com chuva/umidade. | Não muda a aderência compartilhada da sessão de rede. |
| 22 | Ondas circulares nas poças deslocam levemente os reflexos. | Sem simular gota por objeto. |
| 23 | Gotas visíveis no cone real dos faróis. | Um cone local; o restante reaproveita a chuva existente. |
| 26 | Bruma com dispersão localizada na marina e entrada do túnel. | Marcha curta e limitada pela profundidade da cena; não roda no modo leve. |
| 28 | Espuma de costa e contornos locais guiados pela coluna de água. | Aproximação espacial no shader leve. |
| 29 | Fundo costeiro visível com absorção conforme profundidade e ângulo. | Quatro malhas visuais; não muda colisão nem navegação. |
| 30 | Miragem localizada no escapamento e asfalto quente do Porto. | Só sob condições e perfil alto compatível. |
| 31 | Ajuste dos meios-tons, limites de exposição e reinício em cortes. | Foto e pausa conservam a exposição; sem medição visual no Player. |
| 32 | ACES no SDR alto; modo neutro nos perfis/configurações que pedem compatibilidade. | Continua respeitando pipeline, HDR de saída e perfis leves. |
| 34 | Bloom controlado por luminância HDR e limitador; HUD fica fora do passe. | Parcial: sem máscara exclusiva de materiais emissores; reflexo HDR pode florescer. |
| 35 | Desfoque usa vetores de objetos no desktop e rejeita amostras atrás da silhueta. | Celular/console têm fallback de câmera; não há vetores garantidos em todo material transparente. |
| 36 | Foco por perfil no modo foto e nas cenas compatíveis, restaurado ao sair. | Bokeh alto desktop; opção de foco leve onde suportado. |
| 38 | TAA em condições estáveis a 100%; SMAA/FXAA quando necessário. | TAA não compete com FSR ou tela dividida. |
| 39 | Nitidez do FSR 1 por escala, sem passar o HUD pelo filtro. | Continua sendo o mesmo toggle de FSR 1; não introduz outro upscaler. |
| 41 | Sinal de transmissão sutil só nos contornos finos da pele do Dio. | Parcial: não cobre todos os personagens e depende da importação do FBX. |
| 47 | Transições graduais em copas, fachadas elegíveis, serras e outros detalhes. | Não há duplicação de fachadas no Android. |
| 49 | F7 → F9 alterna perfil cinematográfico temporário no modo foto solo. | Parcial: não há modo de gravação de vídeo; configurações da gameplay voltam ao sair. |
| 50 | Costa Mobile preserva a aparência básica, limita partículas e corta espelhos ao vivo. | 60 FPS é a meta, não um resultado medido. |

O [roteiro de aceite](README.md) lista os casos que ainda precisam ser conferidos
no Editor e em builds reais. O fluxo não executa nem publica builds.
