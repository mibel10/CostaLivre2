# Aceite de reflexos e vidros na rua

**Local sem editor:** `dotnet run --project Tools/Graphics/OpticaSmokeTests`
exercita a política usada pelo jogo, não renderiza. O compilador externo
`validar_hlsl.py` verifica fontes e variantes, mas não substitui a importação e
renderização com o driver da Unity.

## Roteiro para Player ou Editor

- No solo, no Ultra em um desktop com VRAM 3 GB e RAM 6 GB ou mais, molhe a
  Orla/Santa Luz e dirija lentamente junto a uma poça. Vire até um carro ou um
  poste luminoso sair da tela: o reflexo em espaço de tela precisa desaparecer na
  borda sem deixar pixels presos; a sonda ainda cobre o céu. Compare com Alto,
  que não faz a marcha SSR. No Frame Debugger, o passe não captura outra câmera.
- Entre e saia da oficina em um carro grande. Conferir a lataria e os vidros no
  mesmo ponto: teto e céu se misturam nas bordas. Em Alto/Ultra, olhe em ângulos
  diferentes para bordas finas atrás do para-brisa. A refração é discreta e não
  deve copiar um objeto que esteja na frente do vidro.
- Alterne 3ª pessoa e visual de cabine, ligue e desligue Espelhos e repita em
  diferentes veículos. Retrovisores laterais e interno devem mostrar a rua real
  quando visíveis e selecionados. O interno só é candidato a menos de 2,3 m.
  Confira a ausência de cópia ao olhar para longe, e o desaparecimento da captura
  de um retrovisor lateral danificado. Nas predefinições mínimas e sob pressão
  os espelhos ficam estáticos ou em uma única captura por vez de até 128 px.
- Compare em PC Desktop (D3D11/D3D12), Linux Vulkan e Android. No Android,
  Xbox/UWP, tela dividida ou sem orçamento não deve existir a solicitação de
  copiar profundidade/cor para SSR ou refração; outros efeitos do jogo ainda
  podem solicitar a própria cópia. No asfalto o nível baixo deve aplicar filtro
  mais leve sem cópia de texturas; perfis altos devem manter a pista mais nítida
  em ângulos rasantes.
- No perfil leve sem névoa volumétrica, olhe do ponto alto da rodovia com
  tempo seco, chuva e neblina de manhã. Avance com a câmera de foto para
  cruzar o plano distante com uma silhueta no centro e outra na margem.
  O início da névoa não muda e o objeto distante deve chegar à cor da
  névoa antes de ser recortado. Compare o contraste contra o céu no meio
  do dia e à noite, em especial no topo das torres de Antutu a 320 e 900 m.
  De dia e durante a hora azul, a paleta anterior deve ficar intacta.
  Alterne os presets e provoque a entrada de um temporal no mesmo local.
  Virar uma câmera não pode mudar a cor da outra. Repita no Android
  e na tela dividida do Xbox, e confira no Frame Debugger que não há passe
  novo nem mudança no alcance de desenho.
- Salve capturas do mesmo local/hora/câmera e tempos de quadro no mesmo hardware.
  Não promova submissão do shader ou teste de política como imagem/FPS obtido.

Para a diferença entre névoa e óptica de água em tela dividida, consulte
[o diagnóstico e roteiro de validação](DuplaSmokeTests/README.md).
