# Reborn · Como aprovar um candidato do Dia 7

Este é o roteiro para reproduzir os [25 objetivos](dia-7.md), não uma declaração de que o jogo passou. O [resultado da rodada](resultado-dia-7.md) separa os testes de bancada do que ainda falta fazer. **Não publicar enquanto faltar uma plataforma, uma meta obrigatória ou a resolução de uma falha crítica.** Aprovar a revisão do código não é autorizar build, envio, tag ou release.

## Fixar revisão, versão e evidências

- Partir da base `3c3b5500144ee689b8421f4207bfe2b26e56a437` para medir o efeito do Dia 7. O candidato é o SHA completo da integração final, não o nome da branch. A build Windows #60 é anterior. Não renomear aquela build nem aproveitar um APK, TAR ou APPX antigo.
- **Reborn Update 2.0** é o nome da atualização. Em `ProjectSettings/ProjectSettings.asset`, a base declara `bundleVersion: 0.1.0`, Android `com.costalivre2.game` e `AndroidBundleVersionCode: 2`. Não presumir que estes valores são os das lojas. Conferir também o identificador Standalone, ainda de template, e a identidade e versão do manifesto UWP. Não trocar identificadores para “corrigir” a versão: isso pode separar dados e invalidar atualizações.
- Para distribuir, obter aprovação da versão, conferir a versão efetiva em cada pacote, garantir continuidade da assinatura e avanço do código Android sobre o último distribuído. Uma mudança de versão gera **novo SHA**: repetir os testes com esse candidato. O protocolo de sessão `49` em `CostaSession.cs` não é a versão comercial.
- Em um checkout completo, limpo e separado por alvo, registrar os comandos abaixo. Se o primeiro listar alterações, parar e preservá-las. Não reaproveitar diretórios de saída. Verificar que a base é ancestral e que o histórico contém ambos os commits antes de gerar o changelog.

```sh
git status --porcelain
git rev-parse HEAD
git merge-base --is-ancestor 3c3b5500144ee689b8421f4207bfe2b26e56a437 HEAD
git diff --check 3c3b5500144ee689b8421f4207bfe2b26e56a437 HEAD
git log --reverse --oneline 3c3b5500144ee689b8421f4207bfe2b26e56a437..HEAD
python3 -B "Tools/QA/Cenas/auditar.py"
python3 -B -m unittest discover -s "Tools/PerformanceSmokeTests" -p "test_*.py"
python3 -B -m unittest discover -s "Tools/QA/Pacotes" -p "test_*.py"
```

Registrar por caso: objetivo, SHA, data, plataforma, modelo de aparelho, SO e driver, Unity, backend e API gráfica reais, resolução, preset, FSR, controle, cenário, resultado esperado e observado, log/captura e responsável. Associar o SHA-256 do arquivo que foi instalado e, quando disponível, o `buildGuid`. No Linux usar `sha256sum "$PACOTE"`; no PowerShell, `Get-FileHash -Algorithm SHA256 -LiteralPath $Pacote`, com o caminho do arquivo final. Guardar evidências fora do build e sem dados pessoais, conversas, tokens ou chaves. Separar **passou**, **falhou**, **não testado** e **não aplicável** (justificar). Dado ausente não vale zero.

## Entrada do jogo e testes de regressão

Abrir com o Unity **6000.3.29f1** licenciado. `CostaPlatformBuild` e `CostaUwpBuild` usam `CostaCenasDoBuild`: a primeira cena habilitada deve ser `Assets/Scenes/HarborRun.unity`. Não incluir todas as cenas de autoria. Na instância normal do jogo, conferir `Harbor Prototype` → `HarborRun.Awake` → vínculos de câmera, sol, volume, shader e controles → menu. Escolher solo: `WithWorld` pede `PrepararCidade` em `HarborRunCenas.cs`, que combina a pré-carga de texturas com `BuildWorld`. **Chegar ao menu não prova que a cidade carregou.** Voltar ao menu, trocar slot de teste e entrar de novo.

Executar os [testes isolados e a matriz de rede](../../Tools/QA/README.md) antes dos testes físicos. Para `SessionIntegrationTests`, usar .NET 8 com referências Managed compatíveis, sem redistribuí-las. Repetir no Player com cópias de saves, usuários de teste e anfitrião e cliente distintos. Não alterar dados de produção.

| Objetivo | Ação no candidato e condição de aprovação |
|---|---|
| 1 · Código | Importação limpa, Play, build e primeira entrada a frio e a quente. Sem erros de compilação, componentes ausentes, exceções ou perda de comando. |
| 2 · Modelos | Visitar rua, vitrine, interior e garagem. Aproximar e afastar a câmera, dirigir e trocar de bairro. Sem peças soltas, pivôs errados, buracos nem objetos ausentes após o retorno. |
| 3 · Animações | Caminhar, correr, saltar, entrar e sair do veículo e pular uma cena. Conferir pés, assentos, personagens e retomada do controle, também na visão remota. |
| 4 · Materiais | Ver vidro, água, carros e fachadas sob sol, chuva e noite. Sem material rosa, perda de transparência, reflexos inválidos ou variantes ausentes no Player. |
| 5 · Memória | Registrar início, 15, 30 e 60 min, pico, retorno ao menu e segunda entrada. Repetir o mesmo trajeto; investigar crescimento contínuo de objetos, RAM, alocações nativas ou GC sem estabilização. |
| 6 · CPU | Comparar quadros de circulação, ruas cheias, pouso e câmera parada, com uma e duas vistas. Separar tempo de thread principal, física e GC; comparar p95/p99, não só a média. |
| 7 · GPU | Comparar mesma rota, efeitos, escala interna e resolução. Registrar tempo de GPU, draw calls e troca de materiais se disponíveis. Sem contador, não atribuir ganho à GPU. |
| 8 · Multiplayer | Duas instâncias do mesmo SHA: dissolver e recriar equipe, desembarcar, pousar em plataforma; interromper a rede de um participante na entrega e voltar dentro e fora do prazo. Inverter os papéis. Sem ocupantes sobrepostos, dano ou pagamento duplo, sala presa nem progresso indevido. |
| 9 · Missões | Em save novo e antigo, retomar checkpoint, falhar, repetir e concluir; verificar os capítulos, as rotas finais e a hora do aviso de crachá em Última Corrida. Testar pular cena e perder conexão. Sem objetivo órfão, recompensa duplicada ou controle preso. |
| 10 · Veículos | Comparar carro e moto em rampa, plataforma, capotamento e saída em curva. Restaurar durante voo e observar pouso sem condutor. Sem impulso residual, queda contínua ou impacto repetido. |
| 11 · Interface | Conferir HUD, mochila, minimapa, pausa, configurações, tela dividida onde disponível e retorno após falha. Testar tela estreita, TV e área segura. Nenhum comando encoberto ou invisível. |
| 12 · Toque | No celular, cruzar dedos, trocar um dedo no mesmo quadro e interromper gesto de venda ou ritmo. Não perder o outro controle, vender nem pontuar após cancelamento. |
| 13 · Teclado e mouse | Navegar na mochila com Tab/Enter, cancelar, digitar no chat, remapear ações, sair de missão e alternar foco. Cursor e atalhos voltam ao contexto correto. |
| 14 · Controle Xbox | Conectar com botão e eixo pressionados, navegar, desligar e reconectar o segundo controle. Sem confirmação, ajuste de valor ou encerramento involuntário da tela dividida. |
| 15 · Colisões | Saltar sob teto baixo e sobre piso elevado, sair junto a parede e calçada estreita. Validar no PhysX e no cliente remoto; sem atravessar teto, afundar no piso ou sobrepor ocupantes. |
| 16 · Câmera | Alternar foto, pausa, corte, retorno e desembarque em curva perto de parede. Sem clarão no primeiro quadro, foco herdado, visão dentro da parede ou posição no banco errado. |
| 17 · Textos | Conferir PT e EN em avisos, objetivos, nomes longos, legendas e botão de retorno com cada dispositivo. Sem cortes, mensagens antecipadas ou indicação de tecla errada. |
| 18 · Tela branca | Percorrer os presets do mínimo ao máximo e voltar, ligar/desligar gráficos avançados e FSR, reiniciar no alto. Repetir sob neblina, contraluz, chuva e noite. Sem tela branca, pixels inválidos ou configuração irrecuperável. |
| 19 · Travamentos | Repetir cidade → interior → perseguição → menu, suspender e retomar, simular aviso de pouca memória em laboratório. Sem bloqueio, perda de save, descarte de conteúdo visível ou acúmulo a cada ciclo. |
| 20 · Launcher | Em perfil de teste, instalar, interromper e retomar, verificar arquivos, iniciar e entrar por convite. Repetir com convite vencido ao colar e ao reenviar senha. Apenas a sala autorizada abre; offline segue funcional. |

## Pacotes: somente após autorização de build

Não executar Actions ou iniciar publicação como parte deste roteiro. Usar módulos Unity específicos e saídas padrão, sem sobrescrever os caminhos com variáveis de ambiente. Em Linux, `UNITY_EXE` pode indicar o executável do Editor; no Windows, `build.ps1` aceita `-UnityPath`. Conferir código de saída, log completo, pacote e instalação: nenhuma etapa substitui a próxima.

| Objetivo | Comando local por alvo | O que precisa passar no aparelho |
|---|---|---|
| 21 · Android | `bash "build_android.sh"` com módulo Android, SDK, NDK e JDK. Saída `Builds/Android/CostaLivre2.apk`. | APK ARM64 IL2CPP, assinatura, instalação limpa e atualização sobre versão de teste anterior compatível. Retomar dados, testar toque, foco, rotação suportada, memória e série térmica abaixo. |
| 22 · Windows | Em PowerShell: `& ".\build.ps1" -Target windows`. Saída `Builds/Windows/CostaLivre2.exe`. | Windows x64 real, `UnityPlayer.dll` e `CostaLivre2_Data` juntos. Iniciar fora do Editor, em caminho com espaço, via launcher e direto, inclusive sem internet. Registrar backend real; não supor IL2CPP. |
| 23 · Linux | `bash "build_linux.sh"` com suporte Linux. Saída `Builds/Linux/CostaLivre2.x86_64`. | ELF x64 executável, `UnityPlayer.so` e `CostaLivre2_Data`. Extrair o TAR em outro diretório, conferir permissões e jogar nativamente. Identificar API e driver realmente usados. |
| 24 · Xbox | No Windows: `& ".\build.ps1" -Target xbox`. Exige Unity UWP IL2CPP, Visual Studio com UWP/C++, MSBuild, SDK Windows e assinatura válida para o projeto. | `Builds/UWP` é projeto intermediário; exigir o APPX principal x64 Master em `AppPackagesAppx`, não uma dependência. Validar identidade, assinatura e dependências. Instalar no Xbox em Dev Mode autorizado; testar controle, área segura, suspensão, retomada e rede. Não é GDK, aprovação de loja nem certificação. |

Depois de compilar, usar também a [conferência estrutural](../../Tools/QA/Pacotes/README.md), quando aplicável: por exemplo, `python3 -B "Tools/QA/Pacotes/validar.py" Linux` antes de empacotar no Unix. Os argumentos são `Android`, `Windows`, `Linux` e `Xbox`. O perfil Xbox do verificador espera o certificado público de teste do caminho `-PackageOnly`, que exige projeto UWP já gerado. Não trocar a assinatura do desenvolvedor só para passar nessa checagem. CRC e cabeçalhos não validam confiança criptográfica.

**Launcher e Linux são duas provas diferentes.** O launcher reconhece o ZIP Windows atual `CostaLivre2-Windows-x64.zip` e o legado `CostaLivre2Windows.zip`; no Linux, a instalação desse ZIP depende de Proton/Wine. Confirmar a seleção do arquivo e a inicialização por esse caminho. Isso não valida o Player Linux nativo. O pacote Linux da preparação desktop é `CostaLivre2-Linux-x64.tar.gz`; confirmar a presença do ELF e testá-lo à parte. Não prometer instalação nativa pelo launcher sem evidência.

## Android: aceitar desempenho sustentado, não uma captura isolada

1. Comparar A e B com instrumentação v2 idêntica, no mesmo aparelho físico, nível de bateria, estado térmico inicial, brilho, API, resolução, FSR, preset e limite de 60. Alternar A/B e B/A após estabilização. Registrar a escala real; baixar a qualidade sem informar invalida a comparação. Não misturar Editor, ensaio, depuração e release.
2. No APK normal: solo → pausa → **Opções → Gráficos → Diagnóstico → Medição · 30 s**. Retomar, respeitar 5 s de aquecimento, repetir a rota, abrir após 36 s e **Exportar JSON**. Repetir a frio e após 15, 30 e 60 minutos. Comparar memória e estabilidade também fora da janela.
3. Para o [percurso automatizado](../../Tools/PerformanceSmokeTests/README.md), usar outro checkout limpo, ADB autorizado e um telefone físico. Com autorização, gerar o APK de ensaio separado com `python3 -B "Tools/PerformanceSmokeTests/android.py" build --unity "$UNITY_EXE"`. Instalar manualmente `Builds/Ensaio/Costa-<sha>.apk` sem abri-lo. Não distribuir esse pacote e não substituir o APK normal.
4. Na mesma revisão, usar `python3 -B "Tools/PerformanceSmokeTests/android.py" capturar "$(git rev-parse HEAD)" --ciclos 1` para verificar Bairro, Combate e ChuvaNoite. Se tudo estiver normal, repetir com `--ciclos 20` e depois `--ciclos 40`: 30 e 60 min **medidos** em janelas separadas, pelo menos 35 e 70 min reais. Não juntar sessões interrompidas. Sem leitura térmica válida, bloquear a rodada longa; parar se houver aquecimento excessivo ou nível ≥3, sem interferir nas proteções.
5. Com os caminhos retornados, usar `python3 -B "Tools/PerformanceSmokeTests/relatorio_android.py" "$PASTA_B"` e depois a forma com `"$PASTA_A" "$PASTA_B"`. Para cada janela de B, o laudo exige pedido e alvo de 60, média ≥60 FPS, p95 ≤1000/60 ms, p99 ≤2000/60 ms e nenhum quadro ≥50 ms. O A/B acrescenta por rota redução ≥40% de draw calls e ≥30% de memória alocada pelo Unity, não RAM total. Código 0 aprova somente o escopo medido; 1 falhou, 2 é inválido, 3 é curto ou inconclusivo. Para a meta acumulada do Dia 6 usar a referência do Dia 5 indicada no guia, não a base do Dia 7. Não inferir desempenho de aparelhos ausentes.

## 25 · Decisão de lançamento

Conferir o changelog contra o histórico e o diff completos: separar as mudanças anteriores do Reborn das correções do Dia 7, descrever no idioma do jogador as mudanças de direção, câmera, campanha, controles, rede e gráficos, e registrar limitações e incompatibilidades. Remover promessas sem medição. Distinguir o histórico desde a última versão distribuída do resumo de uma única rodada.

Aprovar por plataforma apenas após vincular os testes ao mesmo SHA e aos artefatos exatos, inclusive atualização de save sem perda de inventário, saldo ou progresso. Se faltar dado, registrar a causa e quem precisa repetir o caso. Em caso de regressão, reter o candidato, preservar os logs e voltar ao último artefato aprovado com a cópia de dados compatível, sem sobrescrever saves reais. Após a correção, refazer os casos afetados e o percurso de entrada nas quatro plataformas.

Somente com aprovação explícita de distribuição, conferir a [preparação desktop](../../.github/PUBLICAR-NO-LAUNCHER.md). A escolha automática pode retornar uma compilação anterior. Conferir o SHA e os hashes dos dois arquivos antes de qualquer envio. **Beta opt-in, rascunho e lançamento oficial são decisões diferentes.**
