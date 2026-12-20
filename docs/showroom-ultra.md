# Costa Motors · Ateliê Ultra

O pavilhão abre na opção Ultra atrás do quiosque da Costa Motors em Santa Luz (a partir da placa, siga reto para o fundo). O quiosque original continua sendo a concessionária e a compra continua pela interface conhecida. A entrada da galeria fica aberta para caminhada.

- **Modelo:** troca o carro do expositor e atualiza a placa. Brisa Compact, Atlântico Executivo, Solstice Voluta, Mirante Vértice GT, Arraia Strada V12, Vento Corsa, Duna Trilha, Brasa Popular, Falcão Cupê e Corvo V12 são os dez carros **já existentes** detalhados no Ultra.
- **Elevador:** levanta ou desce a plataforma e o carro de demonstração. O curso de 1,36 m permite olhar as rodas e a parte de baixo. Não levanta veículo usado na rua e não muda a física.
- **Tuning:** alterna original e demonstração, com rodas, para-choque, pintura, faixas, cor interna e luzes aplicadas pelos sistemas já existentes. Abre as portas do carro exibido para ver a cabine. Não grava peças, preços, dinheiro ou propriedade.
- Cada um dos dez carros tem uma assinatura de interior (rádio, mostradores, comandos ou molduras próprias), aplicada ao carro conduzido e à prévia enquanto o Ultra está ligado. Kits no veículo em uso seguem a sua tunagem salva, não a demonstração da galeria.
- Em tela dividida, a galeria aparece perto de qualquer jogador local. P1 usa a ação normal e P2 usa X nos pedestais. Online, a exibição é local, não um estado competitivo ou uma compra sincronizada. A geometria da galeria não coloca colisões diferentes em quem usa outro preset.

## Validação

`dotnet run --project Tools/ShowroomUltraSmokeTests -- .` conta 2.582 verificações contra o catálogo e estilos reais, a sequência dos dez carros, curso, subida/descida e limites da plataforma. As referências de C# permitem conferir os tipos nas plataformas, não substituem Unity.

No Player, force a primeira visita com Ultra ligado; compare com Super Batata; confirme que os três painéis funcionam, que elevar e mudar de modelo preserva a posição da plataforma, que os carros não passam a existir na garagem, que P2 usa os pedestais sem conflitar com P1 e que desligar o Ultra remove a galeria. Revise o enquadramento das cabines/portas e a iluminação em dia e noite. Medir FPS no mesmo trajeto com e sem Ultra.
