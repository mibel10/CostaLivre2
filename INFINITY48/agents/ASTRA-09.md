# Astra 09 · Animações

- Estado no início: na fila; ainda não iniciado.
- Em execução: nenhuma tarefa atribuída nesta onda
- Concluído: nada verificado.
- Pendente: Animações e revisão cruzada.
- Arquivos e commits: nenhum nesta abertura.
- Testes: nenhum concluído nesta frente.
- Dependências e bloqueios: aguardar vaga e consultar fila de integração.
- Próxima ação: selecionar escopo verificável ao assumir a frente

Iniciado em GPT-6.3 Astra / Persistente. Investigará salto de fase entre caminhada e corrida no mixer sem relógio espacial. Ainda sem patch aceito.

Lote 1 `c410fc4d1abbb02d6ae470c2cddd5228ce8754dc`: `Assets/HarborPrototype/HarborCharacter.cs`, `Tools/QA/MisturaDeAnimacao/Bancada.cs`, `Tools/QA/MisturaDeAnimacao/README.md`, `Tools/QA/MisturaDeAnimacao/validar.py`. 10.248 quadros com Playables simulados. Ajuste de apoio do pé no agachamento em triagem.

Lote 2 `b3bd5f284c0abcb50d7037405eebfee7a17d6983`: `Assets/HarborPrototype/CostaPosturaBaixa.cs`, `Assets/HarborPrototype/HarborCharacter.cs`, `Tools/PosturaBaixaSmokeTests/Program.cs`. 832 amostras A/B com correção: apoios indevidos 492 → 0; 19.803 verificações de postura em integração. Encerra rodada; verificar rampas e pausa no Player.

Lote 3 `dd483ef076212d03a6403f7836c456d615306cb6`: fase visível residual durante retomada breve. Salto A/B 0,4951755→0,0000001 ciclo com Playables simulados. 2.016 sequências e 205.424 IK; sem render Player.

cee6fdb2cdfada46e5a6922d3529dbda1e80bf85: aproximação deixa 0/28.160 poses em repouso enquanto raiz anda; braços/porta no tempo original. Validação visual Unity pendente.
1769ef8c449302ae914fc11a387208b50e752e8c: P2 entrega a pose terminal uma única vez inclusive no arredondamento do relógio, novo salto cancela. 180 A/B + 52.761 regressões sem mudanças de física.