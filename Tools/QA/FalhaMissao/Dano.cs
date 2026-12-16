// Para a frota, injeta os valores de dano em vez de simular colisores.
// Para a segurança, a própria callback de HarborRun é chamada pela bancada.
partial class Bancada
{
    enum Cue { Incoming, Wasted }
    class Servico
    {
        internal Servico transform => this;
        internal Vector3 position;
        internal void Reset() {}
        internal void ResetActiveWar() {}
        internal void Clear() {}
        internal void HideEffects() {}
        internal void SetVisible(bool valor) {}
        internal void CancelarRecarga() {}
        internal void Play(Cue som, float volume) {}
    }
    static class CostaCity { internal static string RegionName(Vector3 ponto) => "Santa Luz"; }
    static class Physics { internal static int sincronizacoes; internal static void SyncTransforms() => sincronizacoes++; }
    readonly Servico player = new(), effects = new(), territories = new(), diretorEventos = new(),
        eventosMundo = new(), vehicleMotion = new(), arsenal = new();
    readonly Encontro encounter = new();
    object eventoCidadeAtual;
    bool FreteAtivo, segundaFrentePorto, aimingPose, encerrouContrato;
    int soloParkourCity, wantedLevel, hospital, falhasAbertas;
    CostaQueda quedaDoJogador;
    Vector3 eixoDeQueda;
    Action<int> danoSeguranca;
    float rollClock;
    void EncerrarRetirada() {}
    void RegistrarFalhaBanco() {}
    void AbrirFalhaDaCampanha() { falhasAbertas++; SetCursor(false); }
    void RespawnAtHospital(bool fromContract) { hospital++; encerrouContrato = fromContract; }

    bool fezSeguranca;

    static void TestarFalhaComVida()
    {
        foreach (bool online in new[] { false, true })
        foreach (bool falha in new[] { false, true })
        {
            var jogo = new Bancada { emMissao = true };
            jogo.campaignRunner.Failed = falha; // o acerto no aliado já chamou Fail
            jogo.session.Online = online;
            jogo.encounter.Health = 75;
            // O mouse estava capturado quando aconteceu o acerto.
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            jogo.AposDisparo();
            bool esperaFalha = falha && !online;
            jogo.Exigir(jogo.falhasAbertas == (esperaFalha ? 1 : 0) && !jogo.deathScreen.Active,
                "acerto em aliado não abriu diretamente o resultado da missão");
            jogo.Exigir(jogo.fezSeguranca != esperaFalha && jogo.movimentou != esperaFalha,
                "segurança ou interação no quadro da falha da missão");
            jogo.Exigir(Cursor.visible == esperaFalha &&
                Cursor.lockState == (esperaFalha ? CursorLockMode.None : CursorLockMode.Locked),
                "cursor não mudou junto da falha");
        }
    }

    static void TestarOutrosDanos()
    {
        TestarFalhaComVida();
        foreach (int dano in new[] { 9, 30, 45, 50 })
        foreach (int caso in Enumerable.Range(0, 32))
        {
            bool letal = (caso & 1) != 0, online = (caso & 2) != 0, contrato = (caso & 4) != 0,
                missao = (caso & 8) != 0, adiado = (caso & 16) != 0;
            var jogo = new Bancada { emMissao = missao, letal = letal };
            jogo.session.Online = online;
            jogo.campaignRunner.deveFalhar = missao;
            jogo.encounter.Active = contrato;
            jogo.encounter.Health = letal ? dano : dano + 1;
            Physics.sincronizacoes = 0;
            if (dano == 9)
                jogo.AposSeguranca();
            else
            {
                jogo.encounter.TakeDamage(dano);
                jogo.AposFrota(adiado);
            }
            bool morreu = letal && !online;
            bool falhou = morreu && !contrato && missao;
            jogo.Exigir(jogo.movimentou != morreu && jogo.deathScreen.BlocksGameplay == morreu,
                $"dano {dano} deixou prosseguir ou bloqueou indevidamente");
            jogo.Exigir(jogo.falhasAbertas == (falhou ? 1 : 0), "destino da missão");
            jogo.Exigir(Physics.sincronizacoes == (morreu && adiado && dano != 9 ? 1 : 0), "sincronização pendente");
            for (int i = 0; i < 100; i++) jogo.deathScreen.Tick(false);
            jogo.Exigir(jogo.hospital == (morreu && !falhou ? 1 : 0) &&
                jogo.encerrouContrato == (morreu && contrato), "hospital/contrato");
        }
        var esquiva = new Bancada { rollClock = .1f };
        esquiva.encounter.Health = 1;
        esquiva.AposSeguranca();
        esquiva.Exigir(!esquiva.deathScreen.Active && esquiva.encounter.Health == 1, "dano na esquiva");

        var dupla = new Bancada();
        dupla.campaignRunner.Failed = true;
        dupla.encounter.Health = 1;
        dupla.AposSeguranca();
        dupla.Exigir(!dupla.movimentou && dupla.falhasAbertas == 1 && !dupla.deathScreen.Active &&
            Cursor.visible, "a falha já registrada perdeu prioridade para o hospital");
        var rede = new Bancada();
        rede.session.Online = true;
        rede.TriggerSoloDeath(false);
        rede.Exigir(!rede.deathScreen.Active && rede.falhasAbertas == 0, "entrou em morte solo na sala");

        var repetida = new Bancada();
        repetida.TriggerSoloDeath(false);
        for (int i = 0; i < 70; i++) repetida.deathScreen.Tick(false);
        repetida.Exigir(repetida.hospital == 1 && repetida.deathScreen.Active &&
            !repetida.deathScreen.BlocksGameplay, "janela de retorno");
        repetida.TriggerSoloDeath(false);
        repetida.Exigir(repetida.deathScreen.BlocksGameplay, "nova morte ignorada durante o fade anterior");
        for (int i = 0; i < 36; i++) repetida.deathScreen.Tick(false);
        repetida.TriggerSoloDeath(false);
        for (int i = 0; i < 40; i++) repetida.deathScreen.Tick(false);
        repetida.Exigir(repetida.hospital == 2, "nova morte reiniciou ou perdeu a cobrança");
    }
}
