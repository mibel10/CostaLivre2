# Otimização de CPU para o Costa Livre 2

Estas alterações reduzem o trabalho por quadro sem reduzir população, malhas,
resolução, texturas, alcance de desenho ou qualidade dos efeitos dos presets.
Não alteram a autoridade do anfitrião, colisões ou a lógica das interações.

| Recorte de teste | Antes | Depois |
| --- | ---: | ---: |
| Projeções para checar pedestres no caminho do trânsito | 240.000 | 71.033 |
| Testes de planos de visão das quadras, solo | 428.576 | 325.257 |
| Testes de planos de visão das quadras, tela dividida | 427.139 | 339.968 |
| Checagens de prédios ao observar soleiras | 667.137 | 38.721 |
| Checagens de prédios durante a busca de interiores | 1.012.752 | 168.510 |
| Checagens de prédios para avisos de interação | 568.150 | 33.717 |

Cada linha vem de uma bancada distinta e compara as mesmas entradas e saídas.
Os totais não são somáveis e não representam FPS, tempo de quadro ou ganho no
HD 4400. As faixas conservadoras de proximidade, os limites de visibilidade e o
filtro de pedestres só descartam candidatos provadamente fora do alcance. A rota
normal reaproveita direções fixas e mantém a busca original em rotas alternativas.

Quando HD e Ultra estão desligados, o caminho do jogador evita consultar posições
da decoração opcional e reconfigurar as prévias a cada quadro. A primeira troca de
ligado para desligado ainda restaura os modelos e descarrega a construção.

## Repetir em jogo

Comece no Super Batata. Faça duas medições de 30 s em **Opções → Gráficos →
Diagnóstico**, usando uma volta na orla com trânsito e uma caminhada por portas
e interiores. Exporte os dois JSONs na mesma resolução, preset e modo de câmera;
compare as builds anterior e candidata com o mesmo hardware e mesmo trajeto.
Quando possível, faça o teste solo e em tela dividida separadamente. Confirme
que as paradas do trânsito e os avisos nas portas ainda acontecem nos mesmos pontos.
