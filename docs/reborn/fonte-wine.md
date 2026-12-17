# Texto da interface no Wine

O Player Windows passa a usar a fonte empacotada Costa Compat quando detecta Wine.
O menu, HUD e placas compartilham essa fonte, sem precisar instalar fontes no
prefixo. Windows nativo, Linux nativo, Android e Xbox continuam com a fonte
padrão da Unity. O jogo não altera o prefixo, saves ou configurações.

Para comparar em uma build que já contém a correção, use o argumento
`-costa-font-compat`. O `Player.log` registra `[CostaFont]` na seleção;
se o arquivo não carregar, o jogo mantém a fonte anterior e registra um aviso.
A fonte deriva de DejaVu Sans; os avisos acompanham o jogo em
`StreamingAssets/costa-font-notice.txt`.

Na bancada, 77 amostras foram rasterizadas em FreeType (11 textos × 7 tamanhos),
cinco cenários .NET cobriram a seleção e o fallback, e o C# compilou em cinco
perfis. Isso não confirma o desenho no Unity Player. Antes de fechar o relato,
verificar o menu, texto em negrito, HUD e placas em Wine e no Windows nativo.
