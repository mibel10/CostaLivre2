# Trilhas dos desafios de ritmo

Os MP3 vieram dos anexos originais fornecidos pelo usuário. As cópias sob
`Assets/HarborPrototype/ArteConvidados/` mantêm os bytes originais e ficam fora
de `Resources`. Na cena HarborRun, o callback de build inclui as duas faixas
e os três modelos nas builds normais e de desenvolvimento. O Editor carrega os
mesmos arquivos ao abrir o jogo em Play Mode.

| Missão e arquivo original | Bytes | MP3 | SHA-256 |
| --- | ---: | --- | --- |
| Pose ou Perde · Mista Narancia Fugo Dance - JoJo's Bizarre Adventure Part 5_ Golden Wind Ep 7.mp3 | 1.486.495 | Estéreo, 48 kHz, 58,896 s | `29396df2a2d3f39cf7bbec6eb8d2baaf7be570e580a8a3f0468aa7f4b79f8012` |
| Último Refrão · KATSEYE - Gnarly (Lyrics).mp3 | 3.323.762 | Estéreo, 48 kHz, 137,064 s | `5e3af1bd61eecad07fd260daaf70c5f491cf4e8d1ba3d538dca30343d30f13ab` |

No componente `HarborRun`, `Marcacao Pose` e `Marcacao Refrao` controlam ponto
na faixa, tempo de entrada da missão, intervalo, rodadas, tolerância e ganho.

- Golden Wind começa em 1,16 s, com base nos primeiros ataques da batida do
  trecho de dança. A análise de transientes indicou pulsos de aproximadamente
  0,5608 s. Doze rodadas ocupam cerca de 53,84 s da gravação.
- Gnarly usa provisoriamente 11,15 s, ponto de entrada marcado pelo pulso
  grave. É um ponto musical medido, ainda sem confirmação de ser o começo do
  refrão. A grade usa a semínima pontuada de 0,6667 s, derivada de cerca de
  135 BPM. Onze rodadas ocupam cerca de 58,67 s da gravação.
- Ganhos iniciais de fonte: 0,90 em Golden Wind e 0,16 em Gnarly, compensando
  os níveis RMS distintos medidos nos trechos. O grupo Music e o controle
  geral ainda se aplicam. O teste de escuta e sincronização no Unity está pendente.
