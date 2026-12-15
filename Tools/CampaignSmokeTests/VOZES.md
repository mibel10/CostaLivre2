# Vozes offline: Banco das Marés e Último Frete

## Origem e distribuição

As 15 falas em `Assets/HarborPrototype/Resources/Harbor/Falas` são síntese local de textos pré-existentes do jogo em português brasileiro. Não são interpretações humanas nem vozes clonadas a partir de gravações dos personagens. Não há áudio de terceiros colado nas falas, inferência em jogo ou envio do roteiro para serviços.

- **Motor de síntese**: [Piper TTS 1.3.0](https://pypi.org/project/piper-tts/1.3.0/) (GPL-3.0-or-later), executado à parte. Pós-processamento offline com Praat via [Parselmouth 0.4.6](https://pypi.org/project/praat-parselmouth/0.4.6/) (GPL-3.0-or-later).
- **Modelo**: [rhasspy/piper-voices, pt_BR/faber/medium, v1.0.0](https://huggingface.co/rhasspy/piper-voices/blob/v1.0.0/pt/pt_BR/faber/medium/pt_BR-faber-medium.onnx). A coleção indica MIT. SHA-256 do ONNX: `858555e3a064209c57088fe6bd70c4c3dc54d03eaa00c45d5ecaf43a33f95aa7`. Configuração JSON: `7e694de195ae3fc36dd732c445eb04fb49b649854893cb5506b978f0d50a1d6f`.
- **Dados de treinamento**: a [ficha específica de faber/medium](https://huggingface.co/rhasspy/piper-voices/blob/v1.0.0/pt/pt_BR/faber/medium/MODEL_CARD) informa CC0 para o conjunto de dados, uma só voz e ajuste a partir de lessac. Isso não é uma licença CC0 para o texto do jogo ou para sua trilha sonora.
- **Saída**: a única mídia acrescentada ao jogo são os WAV gerados. Não redistribuir motor, pesos ou conjunto de treino como parte da build. As fontes consultadas não especificam uma licença separada para os WAV de saída e não comprovam a origem individual das 66 falas anteriores. O manifesto `falas_ptbr.json` registra autoria de personagem, texto e SHA-256 dos 15 arquivos novos, não uma autorização geral de distribuição dos demais assets.

Perfis de interpretação (formantes / frequência-alvo / escala de duração Piper): Rui 0,92 / 105 Hz / 1,04; Lia 1,12 / 193 Hz / 1,02; guia 1,09 / 177 Hz / 1,06. Síntese com noise_scale 0,51, noise_w_scale 0,32. Filtragem de graves (65 Hz), ajuste de formantes e tom com preservação de duração, normalização com limitador suave e entrada/saída de 6 ms. Formato fonte mono PCM16 a 22.050 Hz. O ganho de reprodução passa pelo mesmo CostaDialogueLevel das cutscenes e canal Diálogo. As medidas do inventário são dos arquivos-fonte, antes de importação, compressão e mixagem Unity.

## Verificação local

```sh
python3 "Tools/CampaignSmokeTests/validar_vozes.py" --inventario > "vozes.csv"
python3 "Tools/CampaignSmokeTests/validar_vozes.py" --exigir-ativas
python3 "Tools/CampaignSmokeTests/testar_recados.py"
```

O inventário examina as cenas serializadas, as chamadas de FalaLocal e as falas identificadas pelo nome no código. O aceite de rotas ativas verifica entradas identificadas estaticamente, não prova que todas foram alcançadas no jogo. `--exigir-completo` continua sinalizando os 17 textos da rota legada e 10 da abertura antiga da Orla sem áudio. O teste .NET 8 usa código real de seleção, relógio e ganho e lê os WAV originais, com substitutos de teste para Resources e AudioSource. Não executa o mixer Unity.

## Como conferir em uma build

1. Solo, em um save sem Último Frete concluído, ir à lanchonete e abrir **Último Frete**. Ouvir a oferta do Rui uma única vez mesmo deixando a janela aberta. Voltar: o áudio deve cessar. Reabrir, escolher avenida ou mercado. Confirmar orientação correspondente, depois o recado da barca no primeiro marco e o do portão no último. A direção não deve ser bloqueada.
2. Estacionar a Kombi, operar o guindaste e ativar a mesa de som. A revelação usa a mesma linha do tempo para legendas e voz: Rui a 0 s; Lia a 2,9 e 5,6 s. Trocar o foco, retornar e pular a cena: não deve sobrar diálogo no mundo. Repetir desde o checkpoint do cais e testar a outra rota em outro save.
3. No Banco das Marés em Calado, falar com a guia e concluir a exposição pela partitura ou mosaico. Repetir no Mirante. São duas aberturas, uma instrução compartilhada e quatro falas de retorno. Conferir a boca da guia quando seu modelo está carregado. O jogador não deve mover a boca no lugar dela.
4. Testar legendas nos dois idiomas, voz sempre PT-BR, canal Diálogo no mínimo e no máximo, rádio ligado e perda de foco no celular. Comparar em dispositivo real, não só no editor.
