# Avisos de pagamento pendente

Execute `python3 -B "Tools/QA/PagamentoPendente/validar.py"` com .NET 8 e Python 3.
A bancada lê a formatação, a HUD de táxi/entrega, o cancelamento e o clique de
troca de slot do próprio jogo. Só a API de apresentação é substituída. O livro
transacional e o ciclo de troca são reais, com dados em pastas temporárias.

Cobre textos PT/EN, troca de motivo na mesma HUD, publicação anterior incerta,
ausência de diagnóstico na réplica e isolamento entre contas/slots. Cobre
também o bloqueio original de troca após cancelar a atividade, sem recarga ou
prêmio novo. Não abre o Player nem mede a área renderizada da HUD.
