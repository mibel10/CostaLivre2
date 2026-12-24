using System.IO;
using UnityEngine;
using static CostaLivre.CostaText;
using EditorCorridas = CostaLivre.CostaCorridasCriadas23;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private EditorCorridas bibliotecaCorridas23;
        private CostaArquivoTransacional arquivoCorridas23;
        private EditorCorridas.Corrida corridaCriada23;
        private CostaVehicle veiculoCriadorCorrida23;
        private CostaWorldBeacon farolCorridaCriada23;
        private int slotCorridaCriada23, slotConfirmarLimpeza23 = -1;
        private bool leituraCorridas23Bloqueada;
        private string mensagemCorridaCriada23 = "";
        private bool CorridaCriada23Ativa => corridaCriada23?.Ativa == true;
        private Vector3? PontoCorridaCriada23 => CorridaCriada23Ativa ? PosicaoCorrida23(corridaCriada23.Alvo) : null;

        private string StatusCorridaCriada23
        {
            get
            {
                if (!CorridaCriada23Ativa) return "";
                var prova = corridaCriada23;
                string sentido = prova.Invertida ? L("Reverse · ", "Inversa · ") : "";
                if (prova.Estado == EditorCorridas.Corrida.Resultado.Aguardando)
                    return sentido + L("Custom race · Drive through the start", "Corrida criada · Passe pela largada");
                int proximo = prova.Indice + 1;
                return sentido + L($"Lap {prova.Volta}/{prova.Voltas} · Gate {proximo}/{prova.Total} · {prova.Tempo:F1}s",
                    $"Volta {prova.Volta}/{prova.Voltas} · Ponto {proximo}/{prova.Total} · {prova.Tempo:F1}s");
            }
        }

        private static Vector3 PosicaoCorrida23(EditorCorridas.Ponto p) => new(p.X, p.Y, p.Z);
        private static EditorCorridas.Ponto PontoDeCorrida23(Vector3 p) => new(p.x, p.y, p.z);

        private void CarregarCorridasCriadas23()
        {
            if (bibliotecaCorridas23 != null) return;
            arquivoCorridas23 = new CostaArquivoTransacional(Path.Combine(Application.persistentDataPath, "CostaCorridasCriadas23-v1"));
            bibliotecaCorridas23 = arquivoCorridas23.Ler(EditorCorridas.Ler);
            leituraCorridas23Bloqueada = arquivoCorridas23.LeituraInsegura ||
                bibliotecaCorridas23 == null && arquivoCorridas23.EncontrouGeracao;
            bibliotecaCorridas23 ??= new EditorCorridas();
            if (leituraCorridas23Bloqueada)
                mensagemCorridaCriada23 = L("Saved tracks could not be verified. They were not changed.",
                    "Não foi possível verificar as pistas salvas. Nenhum arquivo foi alterado.");
        }

        private bool SalvarPistaCriada23(EditorCorridas.Pista pista)
        {
            if (leituraCorridas23Bloqueada) return false;
            var gravacao = arquivoCorridas23.GravarComDiagnostico(bibliotecaCorridas23.Serializar(slotCorridaCriada23, pista));
            if (gravacao == CostaArquivoTransacional.Gravacao.Confirmada)
            {
                bibliotecaCorridas23.Pistas[slotCorridaCriada23] = pista;
                mensagemCorridaCriada23 = L("Track saved on this device.", "Pista salva neste dispositivo.");
                return true;
            }
            mensagemCorridaCriada23 = L("Could not save. The previous track was kept.",
                "Não deu para salvar. A pista anterior foi mantida.");
            if (gravacao is CostaArquivoTransacional.Gravacao.PublicacaoIndeterminada or
                CostaArquivoTransacional.Gravacao.ConflitoDeBase)
            {
                bibliotecaCorridas23 = null;
                CarregarCorridasCriadas23();
                mensagemCorridaCriada23 = L("Reloaded tracks after a storage conflict. Check the selected track.",
                    "As pistas foram recarregadas após um conflito de gravação. Confira a pista selecionada.");
            }
            return false;
        }

        private bool PodeCorridaCriada23 => ContextoCriativo23 && !MissaoCriada23Ativa &&
            CanUseDrivingControls && !car.Wrecked && !car.FuelBurning && !vehicleMotion.Active &&
            !EstouNaLancha && !Mergulhando && !RachaEmCurso &&
            CheckpointDaProva == null && CheckpointDaTemporada == null;

        private void AtualizarCorridaCriada23()
        {
            if (!CorridaCriada23Ativa) return;
            // Pausa não troca carro nem conta tempo/pontos. Retorno ao menu
            // mantém a prova somente se continuar na mesma sessão e no mesmo carro.
            if (!PodeCorridaCriada23 || car != veiculoCriadorCorrida23)
            {
                CancelarCorridaCriada23();
                ShowWorldNotice(mensagemCorridaCriada23);
                return;
            }
            if (inMenu || overlay != FieldOverlay.None || pausedForFocus || aplicativoSuspenso || Time.timeScale <= 0f)
            {
                corridaCriada23.PausarAmostra();
                farolCorridaCriada23?.Set(null);
                return;
            }
            corridaCriada23.Avancar(PontoDeCorrida23(car.Root.position), Time.deltaTime);
            if (!corridaCriada23.Ativa)
            {
                mensagemCorridaCriada23 = corridaCriada23.Estado switch
                {
                    EditorCorridas.Corrida.Resultado.Concluida => L(
                        $"Custom race finished: {corridaCriada23.Tempo:F2}s", $"Corrida concluída: {corridaCriada23.Tempo:F2}s"),
                    EditorCorridas.Corrida.Resultado.TempoEsgotado => L("Custom race timed out.", "Tempo da corrida esgotado."),
                    _ => L("Custom race interrupted.", "Corrida interrompida.")
                };
                ShowWorldNotice(mensagemCorridaCriada23);
                if (corridaCriada23.Estado == EditorCorridas.Corrida.Resultado.Concluida)
                    ExibirCartaoMissaoConcluida(L("Race complete", "Corrida concluída"), mensagemCorridaCriada23);
                veiculoCriadorCorrida23 = null;
                farolCorridaCriada23?.Set(null);
                return;
            }
            farolCorridaCriada23 ??= new CostaWorldBeacon(transform, new Color(.25f, .77f, 1f));
            farolCorridaCriada23.Set(PontoCorridaCriada23, EditorCorridas.Raio);
            farolCorridaCriada23.Update(Time.unscaledTime);
        }

        private void CancelarCorridaCriada23()
        {
            if (CorridaCriada23Ativa)
            {
                corridaCriada23.Cancelar();
                mensagemCorridaCriada23 = L("Custom race cancelled.", "Corrida cancelada.");
            }
            slotConfirmarLimpeza23 = -1;
            veiculoCriadorCorrida23 = null;
            farolCorridaCriada23?.Set(null);
        }

        private void LiberarCorridasCriadas23()
        {
            CancelarCorridaCriada23();
            farolCorridaCriada23?.Dispose();
            farolCorridaCriada23 = null;
        }

        private void IniciarCorridaDoCriador23(EditorCorridas.Pista pista, bool invertida)
        {
            if (overlay != FieldOverlay.Corridas23 || CorridaCriada23Ativa || !PodeCorridaCriada23 ||
                !(Mathf.Abs(car.SignedSpeed) <= 1f) || pista?.Jogavel != true ||
                (invertida && leituraCorridas23Bloqueada)) return;
            corridaCriada23 = new EditorCorridas.Corrida(pista, invertida);
            veiculoCriadorCorrida23 = car;
            slotConfirmarLimpeza23 = -1;
            ShowWorldNotice(invertida
                ? L("Reverse run · Follow the blue start gate. Saved track unchanged.",
                    "Corrida inversa · Vá até a largada azul. A pista salva não mudou.")
                : L("Find the blue start gate. No cash or online stats.", "Encontre a largada azul. Sem dinheiro ou estatísticas online."));
            CloseOverlay();
        }

        private void DesenharCriadorDeCorridas23()
        {
            DrawServiceFrame(L("CUSTOM RACES · SOLO", "CORRIDAS CRIADAS · SOLO"), 371, rodape: true);
            bool habilitado = GUI.enabled;
            try
            {
                if (!ContextoCriativo23)
                {
                    GUI.Label(new Rect(20, 58, 580, 35), L("Available in solo Free Roam.", "Disponível no Modo Livre solo."));
                    return;
                }
                CarregarCorridasCriadas23();
                for (int i = 0; i < EditorCorridas.Slots; ++i)
                {
                    int n = bibliotecaCorridas23.Pistas[i].Pontos.Count;
                    string nome = L($"Track {i + 1} · {n} pts", $"Pista {i + 1} · {n} pts");
                    GUI.enabled = habilitado && !CorridaCriada23Ativa && i != slotCorridaCriada23;
                    if (CostaUi.Button(new Rect(20 + i * 146, 56, 137, 37), nome, serviceButton, focusId: 0x6B2230 + i))
                    {
                        slotCorridaCriada23 = i;
                        slotConfirmarLimpeza23 = -1;
                        if (!leituraCorridas23Bloqueada) mensagemCorridaCriada23 = "";
                    }
                }
                var pista = bibliotecaCorridas23.Pistas[slotCorridaCriada23];
                GUI.enabled = habilitado;
                GUI.Label(new Rect(20, 101, 580, 23), L(
                    $"Track {slotCorridaCriada23 + 1} · {pista.Pontos.Count}/{EditorCorridas.MaxPontos} gates · {pista.Voltas} lap(s)",
                    $"Pista {slotCorridaCriada23 + 1} · {pista.Pontos.Count}/{EditorCorridas.MaxPontos} pontos · {pista.Voltas} volta(s)"));
                GUI.Label(new Rect(20, 122, 580, 24), L(
                    "Stop the car, mark a gate, then drive to the next location.",
                    "Pare o carro, marque um ponto e dirija até o próximo local."));
                GUI.Label(new Rect(20, 143, 580, 24), L(
                    "First point is the start. 3+ points. Keep gates 12 m apart.",
                    "O primeiro ponto é a largada. Mínimo 3, com 12 m entre eles."));
                bool editar = habilitado && !leituraCorridas23Bloqueada && !CorridaCriada23Ativa && !MissaoCriada23Ativa;
                bool parado = PodeCorridaCriada23 && Mathf.Abs(car.SignedSpeed) <= 1f;
                GUI.enabled = editar && parado && pista.Pontos.Count < EditorCorridas.MaxPontos;
                if (CostaUi.Button(new Rect(20, 174, 184, 39), L("Mark here", "Marcar aqui"), serviceButton, focusId: 0x6B2234))
                {
                    var copia = pista.Copiar();
                    Vector3 pos = car.Root.position;
                    if (!copia.Adicionar(PontoDeCorrida23(pos)))
                        mensagemCorridaCriada23 = L("Outside the city bounds or too close to another gate.",
                            "Fora da área ou muito perto de um ponto já marcado.");
                    else if (SalvarPistaCriada23(copia))
                    {
                        slotConfirmarLimpeza23 = -1;
                        ShowWorldNotice(L("Gate saved! Open the creator at the next point.", "Ponto salvo! Reabra o criador no próximo local."));
                        CloseOverlay();
                    }
                }
                GUI.enabled = editar && pista.Pontos.Count > 0;
                if (CostaUi.Button(new Rect(218, 174, 180, 39), L("Undo last", "Desfazer último"), serviceButton, focusId: 0x6B2235))
                {
                    var copia = pista.Copiar();
                    if (copia.Desfazer()) SalvarPistaCriada23(copia);
                    slotConfirmarLimpeza23 = -1;
                }
                GUI.enabled = editar;
                if (CostaUi.Button(new Rect(411, 174, 185, 39), L("Change laps", "Mudar voltas"), serviceButton, focusId: 0x6B2236))
                {
                    var copia = pista.Copiar();
                    copia.CiclarVoltas();
                    SalvarPistaCriada23(copia);
                    slotConfirmarLimpeza23 = -1;
                }
                GUI.enabled = habilitado && (CorridaCriada23Ativa || parado && pista.Jogavel && !MissaoCriada23Ativa);
                if (CostaUi.Button(new Rect(20, 223, 277, 41), CorridaCriada23Ativa ?
                    L("Cancel race", "Cancelar corrida") : L("Drive this track", "Correr nesta pista"), serviceButton, focusId: 0x6B2237))
                {
                    if (CorridaCriada23Ativa) CancelarCorridaCriada23();
                    else IniciarCorridaDoCriador23(pista, invertida: false);
                }
                GUI.enabled = editar && pista.Pontos.Count > 0;
                if (CostaUi.Button(new Rect(312, 223, 284, 41), slotConfirmarLimpeza23 == slotCorridaCriada23 ?
                    L("Confirm clear this track", "Confirmar limpeza desta pista") : L("Clear track…", "Limpar pista…"),
                    serviceButton, focusId: 0x6B2238))
                {
                    if (slotConfirmarLimpeza23 == slotCorridaCriada23)
                    {
                        SalvarPistaCriada23(new EditorCorridas.Pista());
                        slotConfirmarLimpeza23 = -1;
                    }
                    else slotConfirmarLimpeza23 = slotCorridaCriada23;
                }
                GUI.enabled = habilitado && overlay == FieldOverlay.Corridas23 && !CorridaCriada23Ativa &&
                    parado && pista.Jogavel && !leituraCorridas23Bloqueada;
                if (CostaUi.Button(new Rect(20, 272, 277, 37), L("Drive in reverse order", "Correr no sentido inverso"),
                    serviceButton, focusId: 0x6B2239))
                    IniciarCorridaDoCriador23(pista, invertida: true);
                GUI.enabled = habilitado;
                GUI.Label(new Rect(20, 320, 585, 34), CorridaCriada23Ativa ? StatusCorridaCriada23 : mensagemCorridaCriada23);
            }
            finally
            {
                GUI.enabled = habilitado;
                EndServiceFrame();
            }
        }
    }
}
