# Elenco principal em cena

O trabalho aparece nos personagens usados pela campanha, não em avatares de exemplo:

- **Calado**: o traje inicial Maré Alta tem mechas penteadas, costura no ombro, pregas nos bolsos e rosto próprio. Equipar outra roupa, vestir farda e usar outro avatar seguem o guarda-roupa já existente.
- **Lia**: coque lateral alto, mechas assimétricas, lapelas de tecido esverdeado e pesponto visível perto da credencial.
- **Duda**: cachos curtos volumosos em vez de repetir o penteado de Lia, microfone conservado, lapela de lona e tecido franzido em um ombro.
- **Rui**: ombros e mangas de oficina mais largos, gola de serviço, bolsos pespontados e têmporas grisalhas.
- **Rafa**: corte chato curto sob o fone, painel de jaqueta acolchoado e costura diagonal perto da bolsa.
- **Varela**: rosto e figurino próprios no alvo do confronto final do capítulo 16. Casaco longo e lapelas vinho, cabelo grisalho, rosto sem óculos cobrindo os olhos. O anfitrião e a réplica escolhem o mesmo visual com o capítulo e o alvo já existentes, sem alterar o estado de combate.

Os rostos usam formas neutras próprias no mesmo rig. No Médio ou acima, em cenas com o elenco principal, a intenção muda durante a fala e é misturada por 156 ms ao trocar de turno. Quem escuta olha, concorda ou estranha em momentos próprios, sem reaproveitar a boca do falante. O volume da gravação continua sendo a única entrada para a boca; texto e escuta não geram fala. Pulo, sincronização, foco da câmera e restauração de controle permanecem na timeline existente. O conforto visual e os perfis leves mantêm a atuação simples de antes.

Os figurinos continuam em **uma malha e um material por ator equipado**. Celular, modo leve e pressão de GPU/memória recebem a versão leve quando o ator entra. O elenco já no mundo troca na próxima criação da cena/ator. O visual criado não altera pé, mão, colisão, navegação, roupa salva ou mensagens de sessão.

## Evidência

- 125.413 verificações novas de rosto/escuta/relógio a 15–120 Hz, junto das 198.370 verificações existentes.
- Seis formas neutras sobre os FBX reais, em 212.096 triângulos alterados avaliados com voz, expressão e piscada: nenhuma inversão.
- Seis silhuetas nas duas variantes e 166.428 verificações geométricas do figurino em poses reais do Walker no Blender. Os atores leves ficam entre 482 e 924 triângulos por figurino.
- C# em cinco alvos com referências Unity; importador facial compilado em assembly separada contra a API pública de escultura. Os testes com referências e Blender não substituem importar o FBX, vestir em cena, ouvir a dublagem e medir no Unity Player.
