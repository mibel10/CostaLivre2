# Elenco jogável de Santa Luz

A tela dividida mantém o protagonista e dá ao segundo jogador o figurino Rota:
anoraque terracota, bolsa transversal integrada à malha, cabelo Trilha e óculos
âmbar. Em cada metade, o parceiro identificado como P1/P2 só ganha uma etiqueta
quando está em linha de visão e a menos de 45 m. A etiqueta não aparece no HUD
mínimo nem durante o assalto furtivo.

No mundo online, os 16 lugares fornecem 16 combinações de quatro trajes e quatro
cabeças. Farol tem gola alta e faixas, Viaduto tem corte curto e painel em V, Maré
tem lapelas transpassadas, e Noite tem corte comprido com ombros retos. Os cortes
mudam junto de armações, argolas ou barba curta. O identificador numérico fica
separado do nome e continua legível mesmo sem distinguir cores. As regras de
visibilidade originais do online, o uniforme policial e as roupas personalizadas
continuam válidas. Não mudam personagens da campanha, física, inventário ou
mensagens multiplayer.

Cada torso padrão usa duas superfícies no desktop e uma no celular. Moldes
reutilizados pela coleção; a criação da instância ocorre sob demanda. Na falta de
um molde, aplica-se a peça original correspondente.

- Gerar: `python3 Tools/CostaCarros/elenco_jogavel.py`.
- Conferir escala e encaixe na pose do rig: `blender -b --python-exit-code 1 -P Tools/CostaPersonagens/VerificarElenco.py`.
- Rede em bancada: `vagasvisuais` cobre 16 perfis e a retomada da vaga.
- Falta conferir câmera, sombras, interpenetração de roupas em movimento,
  oclusão dos marcadores e leitura nas duas orientações no Unity Player.
