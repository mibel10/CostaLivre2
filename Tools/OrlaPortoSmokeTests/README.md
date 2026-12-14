# Linha 02: da sede à câmara fria

Este diretório testa a planta, a lógica dos turnos e o coletor. Não contém um
build do jogo. A validação física e a medição de quadros precisam do Unity.

## Jogar no solo

No mapa de Santa Luz procure **Sede do clube · Linha 02**. Chegue a pé e use a
ação normal na varanda ou dentro da sede. Escolha o turno e pare diante do mural
de avisos, à esquerda de quem entra pela frente. A confirmação acontece quando a
barra amarela enche. No mesmo painel dá para encerrar uma tentativa.

- **Gelo na feira:** pare no balcão da câmara fria, atravesse a Rua do Mercado
  pelas duas faixas, reponha o gelo no abrigo 02 e entregue junto aos quiosques.
  Só vale a pé. Ao sol o gelo acaba mais rápido; chuva, noite e sombra ajudam.
  Se perder a carga, volte ao balcão, sem repetir a inscrição.
- **Postais:** a pé, pare nas marcas e enquadre por 1,2 s a faixa da sede, o
  letreiro da saída norte da câmara e o pórtico Santa Luz. O jogo valida o
  enquadramento e obstáculos da câmera. Não grava fotos nem abre a galeria.
- **Volta da 02:** entre em um carro e cruze as cinco setas no sentido indicado
  em até 145 s a partir da largada. Máximo na seta: 36 km/h no seco, 30 km/h
  na chuva. Troca de veículo ou tempo esgotado devolvem à largada.

O recorde fica na memória por slot durante a sessão. A conclusão recupera
fôlego; não credita dinheiro nem grava inventário ou progresso de campanha.
Uma marcação manual no GPS encerra a rota opcional. Missão em conflito,
perseguição, mudança de etapa/slot ou entrada na rede também interrompem.
O convite ainda não aceito do primeiro frete não impede jogar na sede.

## Verificações sem Unity

Da raiz do repositório, com .NET 8 e Python 3:

```sh
dotnet run --project "Tools/OrlaPortoSmokeTests/OrlaPortoSmokeTests.csproj"
python3 "Tools/OrlaPortoSmokeTests/check_hooks.py"
dotnet run --project "Tools/CitizenSmokeTests/CitizenSmokeTests.csproj"
python3 "Tools/CitizenSmokeTests/check_sources.py"
```

O primeiro programa liga diretamente as regras e os volumes usados pelo jogo.
Verifica interseção contínua com retângulos inflados, ambas as portas de cada
sala, percursos de moradores, tempos dos sinais e progressão dos três turnos.
Os obstáculos antigos em `Program.cs` são uma seleção conservadora, não o
cenário inteiro. Há 48 ensaios dos turnos (dia e noite, com e sem chuva, passos
de 30/45/60/120 Hz). Eles injetam posição, relógio e enquadramento; não rodam
a física de direção, câmera, animação ou renderização. O coletor também recebe
dados sintéticos para detectar leituras incompletas e erros de classificação.
O script Python confere ligações e prioridades no texto do código.

## Play Mode: validar no cenário real

Use um **perfil de teste separado**, abra a cena `Assets/Scenes/HarborRun.unity`,
entre no solo e espere a cidade e a navegação carregarem. No Inspector, abra
o menu de contexto do componente **HarborRun → Linha 02**. As opções só existem
com `UNITY_EDITOR`; não iniciam uma sessão, não movem o personagem nem alteram
o clima. São independentes do benchmark do jogo.

1. **Conferir vãos, malha e pistas** testa espaço inicial, varreduras retas com
   cápsula a pé e caixa no carro, piso a cada 50 cm, caminho completo e desvios
   do NavMesh. Confira o Console. Se aparecer um obstáculo, confira seu nome e
   repita após ele sair do caminho. Verifique os quatro vãos nos dois sentidos,
   o acesso ao hospital, bem como as curvas, que a caixa reta não valida.
2. **Medir caminhada do mural à feira** aguarda a partida junto ao mural
   (35,95; 44,02). Passe pela frente da sede, abrigo, duas faixas e porta norte
   até o balcão frio; volte pelas faixas e pelo abrigo, siga pelo calçadão
   leste, passe à esquerda dos dois postes e termine junto à feira. É o mesmo
   caminho do turno do gelo.
3. **Medir volta de carro** aguarda a largada em (30,25; 26,75), rumo leste.
   Passe pela avenida do mercado, siga para norte, vire a oeste e volte para
   sul até a esquina do sinal. Cruze a largada no sentido original. Use o mesmo
   carro durante a volta e faça as curvas perto das marcas.
4. Os gizmos do objeto selecionado desenham o percurso e o próximo ponto.
   Para capturar, retorne à aba Game. Não abra o mapa ou troque de janela durante
   a passagem. **Cancelar captura** não publica um resultado parcial.

Faça seis passagens: a pé e de carro em **dia seco, noite seca e chuva**. Só
conte uma categoria quando ela predominar em 90% do tempo. Repita leituras
mistas. Mantenha perfil gráfico, resolução, cena e carro iguais; registre versão,
plataforma, CPU/GPU, rota, clima e linhas do Console. Confira também as reações
dos moradores à chuva, a espera em ambas as faixas, os faróis, o som e a câmera
ao entrar e sair de cada porta. Em rede, confirme a agenda legada e a ausência
do quadro de turnos e do quarto semáforo solo.

Uma captura completa mostra duração, quadros, média e tempos p50/p95/p99, além
das contagens acima de 16,67 e 33,33 ms. O tempo vem de `Time.unscaledDeltaTime`
do **Editor**, não de um contador da GPU nem de um aparelho Android. Pausa,
perda de foco, salto de posição, troca de veículo ou trajeto incompleto
invalidam a amostra. Não use esses números como certificação da meta no aparelho.
