# Verificação dos perfis e LOD

- `dotnet run --project Tools/PerfisVisuaisSmokeTests` testa os limites da foto, perfil Android, interpolação espacial.
- Em Unity 6000.3.29f1, testar no jogo solo em PC: F7 → F9 → F (profundidade opcional) → P; validar PNG, Esc, mudança de resolução, foco e restauração do perfil anterior. Controle: os dois analógicos entram no modo foto, LB + RB + ↓ alternam a qualidade, X fotografa e Select/Exibir sai. Verificar que F8 não sobrepõe uma segunda alteração. O perfil cinematográfico é de fotografia; não exporta vídeo e não está disponível em Android/Xbox.
- Rodar do Porto para a Orla e retornar, sob a mesma FOV, a pé e de carro; comparar serra, copas, fachadas com LOD e rodas. O limite desktop é 48 fachadas com dois renderizadores, mantendo o restante do caminho econômico. No celular só serras com proxy usam duas cascas; o Android não recebe a duplicação de fachadas. Verifique que colisões e cobertura visual não mudam.
- No Android: Opções → Gráficos → Costa Mobile. Confirmar as cores e reflexos baratos, espelhos em tempo real desativados e meta de 60 FPS (não medição). Trocar de preset e conferir que a preferência individual do espelho reaparece.
