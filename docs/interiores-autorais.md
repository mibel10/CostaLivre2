# Interiores autorais

Integrados à montagem de `HarborRun`, sem download separado, sem arquivos de terceiros e sem reservar espaço artificialmente. Os ambientes abaixo já eram acessíveis; a nova decoração dá identidade e uso visual a cada sala sem criar portas, desbloqueios ou interações fictícias.

| Local | O que mudou | Acesso preservado |
| --- | --- | --- |
| Mercado do Cais (Calado) | Balcões de hortifrúti e peixaria, caixotes e despensas abastecidas | Corredor central entre as ilhas e vitrines originais |
| Oficina Costeira (Santa Luz) | Bancada com painel de ferramentas e gavetas, vitrine lateral efetivamente transparente | Entrada leste, vagas de serviço e passagem do elevador |
| Postos de Calado, Antutu e Vice | Duas vitrines reais por loja; caixa, produtos e banco junto ao mobiliário existente | Passagens sul–norte, serviço, bomba e guichê sem mudanças |
| Garagem do Cais (Calado) | Armários técnicos com gavetas, sinalização e demarcação do corredor | Portão, escada, elevador e destinos da oficina |
| Grand Hotel Atlântico (Santa Luz) | Salão com divãs estofados, mesas, passadeira e luminárias decorativas | Entrada principal, saída traseira de serviço, escada e elevador |

Os adereços entram nas malhas agrupadas da cidade; não adicionam atualização por quadro, luz em tempo real, espelhos ou alocação por jogador. No perfil leve há menos produtos e ferramentas, não menos paredes ou colisão. As novas janelas são sólidas; não criam rota alternativa nem evento para replicar. A mesma planta é usada solo, em tela dividida e online. Sem alterações a salvamento, ações autorizadas pelo anfitrião ou endereços das missões.

`dotnet run --project Tools/InterioresAutoraisSmokeTests`: 7.800 verificações de geometria sobre as rotinas novas e plantas existentes (tamanho positivo, travessias, vitrine com o mesmo volume de parede, navegação da janela), em dois perfis. Não equivale a caminhar no Unity, validar sessão anfitrião + cliente ou medir FPS. No Player, validar em Especial/Alto e Super Batata: atravessar cada entrada, observar a vitrine pelo lado de fora, estacionar na oficina e cruzar o corredor em tela dividida com P1 e P2 independentes.
