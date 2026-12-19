// Só a Unity, o mundo físico e o checkpoint em disco são simulados.
partial class Replay
{
    readonly record struct Vector3(float X)
    {
        internal static Vector3 left => new(-1f);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.X + b.X);
        public static Vector3 operator *(Vector3 a, float f) => new(a.X * f);
    }
    static class CostaCity { internal static Vector3 CitySpawn => new(10f); }
    static class Physics { internal static void SyncTransforms() { } }
    class Mundo
    {
        internal Mundo transform => this;
        internal Mundo gameObject => this;
        internal bool enabled = true, Active, showDeploy, desenhado;
        internal int paradas;
        internal float orientacao;
        internal Vector3 position;
        internal void SetActive(bool ativo) => Active = ativo;
        internal void SetVisible(bool ativo) => Active = ativo;
        internal void ShowDeploy() => showDeploy = true;
        internal void Stop() => paradas++;
        internal void Parar() => paradas++;
        internal void StopForBoarding() => paradas++;
        internal void Clear() => Active = false;
        internal void SetPositionAndRotation(Vector3 local, float rotacao)
        { position = local; orientacao = rotacao; }
    }
    record struct Piso(Vector3 point);
    class Campanha
    {
        internal bool Visivel = true, Excluida;
        internal void Dispose() => Excluida = true;
        internal void MostrarDuranteReplay(bool exibir) => Visivel = exibir;
    }
    class Sala
    {
        internal bool Online, Hosting, Connecting, EmRetomada;
        internal string pedido;
        internal void Request(string valor) => pedido = valor;
    }
    class Trabalhos { internal bool InProgress; }
    class Arma : Mundo
    {
        internal int restauracoes;
        internal void RestaurarPenteDoReplay(int[] pente, int arma) => restauracoes++;
    }
    class Encontro
    {
        internal int Health = 1;
        internal void RestoreHealth(int valor) => Health += valor;
    }
    enum FreteEtapa { Disponivel, Show, Concluido }

    readonly Campanha principal = new();
    Campanha campaignRunner, suspendedCampaign;
    readonly Encontro encounter = new();
    readonly Sala session = new();
    readonly Trabalhos jobs = new();
    readonly Mundo menu = new(), player = new(), playerModel = new(), kombiDoFrete = new(),
        caixaDoFrete = new(), palcoDoFrete = new(), vozFrete = new(), vehicleMotion = new();
    readonly Arma arsenal = new();
    readonly int[] penteAntesDoReplay = { 5 };
    readonly Vector3 posicaoAntesDoReplay = new(11f), caixaAntesDoReplay = new(12f), rafaPorto = new(13f);
    Mundo car;
    bool enteredRun = true, skipCheckpointOnStart, worldReady = true, segundaFrentePorto, EstouNaLancha,
        wasOnline, soloConnectionPending;
    int resets, retornosDePosicao, frenteReposta, armaAntesDoReplay, vidaAntesDoReplay = 75,
        progressoFreteReplay = 1, paradaFrete = 2, amostraFrete = 3;
    float yawRafaPorto, rumoAntesDoReplay, orientacaoAntesDoReplay = 43f,
        showcaseUntil, animacaoFrete = 3f, revelacaoFrete = 4f;
    double soloDaySeconds = 40, diaAntesDoReplay = 20;
    FreteEtapa etapaFrete = FreteEtapa.Show, etapaAntesDoReplay = FreteEtapa.Disponivel;
    string replayRecord;
    bool FreteEmReplay => suspendedCampaign != null && replayRecord == "frete";
    void ShowMenu() => menu.desenhado = true;
    void ResetRun(bool capturarCursor) { Exigir(!capturarCursor, "não captura cursor ao sair"); resets++; }
    int encerrouBoliche, encerrouCeu, encerrouCarga, encerrouServico;
    readonly Profissoes sideJobs = new();
    class Profissoes
    {
        internal bool Active;
        internal void Cancel() => Active = false;
    }
    bool Carga21Ativa = true, Servico21Ativo = true;
    void CancelarCarga21() { encerrouCarga++; Carga21Ativa = false; }
    void CancelarServico21() { encerrouServico++; Servico21Ativo = false; }
    void EncerrarBoliche22() => encerrouBoliche++;
    void CancelarCeu22() => encerrouCeu++;
    void StopPursuit() { }
    bool TemPisoDeRetomada(Vector3 alvo, out Piso piso) { piso = new Piso(alvo); return true; }
    bool TemEspacoDeRetomada(Vector3 pos) => true;
    void MoverFrentePorto(Vector3 pos, float rumo) { retornosDePosicao++; player.position = pos; }
    void AplicarAtorPorto(bool alternate, string node) { segundaFrentePorto = alternate; frenteReposta++; }
    void ApplyVehiclePresentation() { }
    void AtualizarCenarioFrete() { }

    static int verificacoes, falhas;
    static void Exigir(bool ok, string nome)
    {
        verificacoes++;
        if (!ok) { falhas++; Console.Error.WriteLine(nome); }
    }

    static int Main()
    {
        foreach (string caminho in new[] { "solo", "replay", "frete", "duas_frentes", "online", "online_com_servico" })
        {
            bool repete = caminho is "replay" or "frete" or "duas_frentes";
            var jogo = new Replay();
            jogo.session.Online = caminho.StartsWith("online", StringComparison.Ordinal);
            jogo.sideJobs.Active = caminho != "online";
            jogo.campaignRunner = jogo.principal;
            if (repete)
            {
                jogo.suspendedCampaign = jogo.principal;
                jogo.principal.Visivel = false;
                jogo.campaignRunner = new Campanha();
                jogo.replayRecord = caminho;
                jogo.showcaseUntil = 4f;
            }
            if (caminho == "frete") jogo.car = jogo.kombiDoFrete;
            if (caminho == "duas_frentes") jogo.segundaFrentePorto = true;
            var anterior = jogo.campaignRunner;
            if (repete) Exigir(!jogo.RestoreCheckpoint(), caminho + ": não pode continuar durante replay");

            jogo.ReturnToMainMenu();
            Exigir(jogo.encerrouBoliche == 1 && jogo.encerrouCeu == 1 &&
                jogo.encerrouCarga == 1 && jogo.encerrouServico == 1 && (jogo.session.Online || !jogo.sideJobs.Active),
                caminho + ": encerra atividades antes de trocar de contexto");
            Exigir(jogo.menu.desenhado && jogo.menu.showDeploy && !jogo.enteredRun, caminho + ": volta ao menu");
            Exigir(jogo.suspendedCampaign == null && jogo.replayRecord == null &&
                jogo.campaignRunner == jogo.principal && jogo.principal.Visivel, caminho + ": campanha principal");
            Exigir(anterior.Excluida == repete && jogo.showcaseUntil == 0f, caminho + ": limpa apresentação do replay");
            Exigir(jogo.RestoreCheckpoint() != jogo.session.Online, caminho + ": libera Continuar no solo");
            Exigir(jogo.resets == (jogo.session.Online ? 0 : 1), caminho + ": reset único e só offline");
            Exigir(jogo.session.pedido == (caminho == "online_com_servico" ? "side_job_cancel" : null), caminho + ": rede intacta");
            Exigir(jogo.arsenal.restauracoes == (repete ? 1 : 0), caminho + ": só restaura equipamento de replay");
            Exigir(jogo.encounter.Health == (repete ? 75 : 1), caminho + ": saúde antes do replay");
            if (caminho == "frete")
                Exigir(jogo.caixaDoFrete.position == jogo.caixaAntesDoReplay &&
                    jogo.caixaDoFrete.orientacao == jogo.orientacaoAntesDoReplay &&
                    jogo.etapaFrete == jogo.etapaAntesDoReplay && jogo.progressoFreteReplay == 0 &&
                    jogo.PalcoRestaurado(), caminho + ": palco, relógio e caixa restaurados");
            if (caminho == "duas_frentes")
                Exigir(jogo.frenteReposta == 1 && !jogo.segundaFrentePorto && jogo.retornosDePosicao == 2,
                    caminho + ": retoma o ator e a posição principais");
        }
        Console.WriteLine($"Saída do replay: {verificacoes} verificações, {falhas} falhas.");
        return falhas == 0 ? 0 : 1;
    }
    bool PalcoRestaurado() => palcoDoFrete.paradas == 1 && soloDaySeconds == diaAntesDoReplay;
}
