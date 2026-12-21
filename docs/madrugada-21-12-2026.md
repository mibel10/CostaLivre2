# Madrugada de 20 a 21/12: visual e desempenho

- Até 06h BRT: melhorar materiais, luz e atmosfera usando os recursos já instalados; não adicionar pacotes de texturas ou cenários.
- Das 06h às 10h BRT: melhorar o tempo de quadro sem baixar presets, resolução, sombras, alcance, densidade ou materiais. Manter o perfil integrado e cada efeito visível.
- Às 10h BRT: parar as alterações deste ciclo e separar código publicado, testes de bancada, builds e resultados reais.

## Base para comparação

- Partida: `85bf1937bd9b2bcac1ba8e2fd98636c9574ab463`. Arquivos monitorados: Assets, Packages e ProjectSettings. A soma dos blobs Git nesta base é 90.586.258 bytes; isto **não** é o tamanho da instalação ou do download.
- Alvo de medição: i5-4210U, HD 4400, 4 GB compartilhados e HDD. Alvo de 60 FPS: aproximadamente 16,67 ms por quadro. Não inferir FPS de contagem de instruções ou compilação.
- Comparação em Player: Opções → Gráficos → Diagnóstico. Mesma resolução, preset, efeitos, hora/clima, rota, câmera e modo. Aquecer na mesma rota e repetir a janela de 30 s três vezes por revisão. Medir uma volta na orla com trânsito e uma caminhada por interiores. Comparar média, quadros lentos (P95 e P99), memória, CPU e GPU quando disponíveis. Trocar uma coisa de cada vez e conferir os mesmos quadros, interações e tráfego.
- Nesta sessão não há acesso verificado ao laptop. Sem novo pacote não há tamanho comprimido ou tempo de quadro medido no hardware.

## Primeira rodada

- Verniz: acabamento de fábrica responde à maresia; fosco, metálico e perolizado têm brilhos distintos nos modelos normais e HD. Reutiliza materiais e não adiciona textura ou processamento por quadro. Commit inicial: `5678ac18a7879f5e8b01d1ca52bec79f5d1f9247`.
- Trégua da chuva: a faixa baixa do céu, a bruma e o reflexo do mar passam a acompanhar a luz difusa da abertura entre nuvens. Tempo seco, noite e chuva forte continuam com a paleta anterior. Commit `f01b16a59c9e69d709f5b74e03ab85a3e424277b`.
- Evidência: os cinco perfis C# de referência compilaram (Windows, Linux, Android, Xbox GameCore e UWP); 1.265 GUIDs válidos; 454.543 verificações de regras de luz/clima/verniz em .NET. Nenhuma nova textura, malha, luz ou etapa de desenho. O total rastreado de Assets, Packages e ProjectSettings subiu de 90.586.258 para 90.588.518 bytes (+2.260 bytes de fonte), sem estimar tamanho do pacote.
