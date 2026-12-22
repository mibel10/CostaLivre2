using UnityEngine;
using static CostaLivre.CostaText;
using Boletim = CostaLivre.CostaBoletimDeRua;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private int paradaDoAvisoDeChuva = -1;
        private int slotDoAvisoDeChuva;
        private CostaLedger.Account contaDoAvisoDeChuva;
        private float proximaLeituraDaChuva, inicioDeAlivioDaChuva;
        private bool avisoDeChegadaDaChuva;

        private bool ContextoDoBoletim => !inMenu && overlay == FieldOverlay.None && ContextoManterBoletim;
        private bool ContextoManterBoletim => Lazer22ContextoValido && car == null && !photoActive && !usandoJet &&
            !AberturaAtiva && !UsandoPlanoSolo && !trocandoSlot && !worldLoadFailed &&
            !pursuit && wantedLevel == 0 && jobs?.Account != null;

        private string DicaBoletim(Vector3 p, string usar)
        {
            int parada = Boletim.Perto(p.x,p.y,p.z,1.22f);
            return parada < 0 || !ContextoDoBoletim || !grounded || Sliding || rollClock > 0f ? "" :
                textoConducao.Acao(usar, parada == paradaDoAvisoDeChuva
                    ? L("Cancel rain alert", "Cancelar aviso de chuva")
                    : crouching ? L("Watch for rain changes", "Acompanhar mudanças da chuva") :
                        L("Check weather · Crouch to watch", "Boletim do tempo · Agache para avisos"));
        }

        private bool UsarBoletimDaRua()
        {
            Vector3 p = player.transform.position;
            int parada = Boletim.Perto(p.x,p.y,p.z,1.22f);
            if (parada < 0 || !ContextoDoBoletim || !grounded || Sliding || rollClock > 0f) return false;
            if (paradaDoAvisoDeChuva == parada)
            {
                EncerrarBoletimDaRua();
                ShowWorldNotice(L("Weather alert cancelled.", "Aviso do tempo cancelado."));
                return true;
            }
            float hora = InteriorHour;
            float agora = CostaClimaVisual.TemporalNaOrla(worldWeather.FrenteDaOrla, p.x, p.z);
            // Chuva global resgatada antes do recorte pela câmera; aqui importa a parada.
            float chuva = Mathf.Max(worldWeather.ChuvaGlobal, agora);
            if (!float.IsFinite(chuva))
            {
                ShowWorldNotice(L("Weather reading unavailable.", "Leitura do tempo indisponível."));
                return true;
            }
            bool molhado = chuva > Boletim.LimiarSeco;
            bool vigiarChegada = !molhado && crouching;
            if (molhado || vigiarChegada)
            {
                avisoDeChegadaDaChuva = vigiarChegada;
                paradaDoAvisoDeChuva = parada;
                slotDoAvisoDeChuva = CostaSlots.Atual;
                contaDoAvisoDeChuva = jobs.Account;
                proximaLeituraDaChuva = Time.unscaledTime;
                inicioDeAlivioDaChuva = float.PositiveInfinity;
            }
            int futuro = agora <= Boletim.LimiarSeco && Boletim.LeituraLocal(chuva, ChuvaNaturalDoBoletim(hora))
                ? Boletim.ProximaMudanca(hora, molhado, ChuvaNaturalDoBoletim) : -1;
            string horaTexto = futuro >= 0 ? $"{futuro / 60:00}:{futuro % 60:00}" : "";
            int fimPrevisto = !molhado && futuro >= 0 ? Boletim.FimDaChuvaPrevista(futuro, ChuvaNaturalDoBoletim) : -1;
            string fimTexto = fimPrevisto >= 0 ? $"{fimPrevisto / 60:00}:{fimPrevisto % 60:00}" : "";
            ShowWorldNotice(molhado
                ? futuro >= 0 ? L($"Rain eases around {horaTexto} · Alert on", $"Chuva alivia perto de {horaTexto} · Aviso ligado")
                    : L("Local rain · No estimate · Alert on", "Chuva local · Sem previsão · Aviso ligado")
                : vigiarChegada ? L("Dry now · Rain arrival alert on", "Tempo seco · Aviso de início de chuva ligado")
                : fimPrevisto >= 0 ? L($"Dry now · Rain est. {horaTexto}–{fimTexto}", $"Tempo seco · Chuva estimada {horaTexto}–{fimTexto}")
                : futuro >= 0 ? L($"Dry now · Rain around {horaTexto}", $"Tempo seco · Chuva perto de {horaTexto}")
                    : L("Dry now · No forecast available", "Tempo seco · Sem previsão"));
            return true;
        }

        private static float ChuvaNaturalDoBoletim(float hora) => HarborWeather.Conditions.At(hora).Rain;

        private void AtualizarBoletimDaRua()
        {
            if (paradaDoAvisoDeChuva < 0) return;
            if (player == null || !ContextoManterBoletim || !ReferenceEquals(contaDoAvisoDeChuva, jobs.Account) ||
                slotDoAvisoDeChuva != CostaSlots.Atual)
            {
                EncerrarBoletimDaRua();
                return;
            }
            if ((inMenu && pauseMenu) || overlay == FieldOverlay.Map)
            {
                inicioDeAlivioDaChuva = float.PositiveInfinity;
                return;
            }
            if (!ContextoDoBoletim) { EncerrarBoletimDaRua(); return; }
            Vector3 p = player.transform.position;
            if (Boletim.Perto(p.x,p.y,p.z,4.5f) != paradaDoAvisoDeChuva)
            {
                EncerrarBoletimDaRua();
                return;
            }
            float agora = Time.unscaledTime;
            if (agora < proximaLeituraDaChuva) return;
            proximaLeituraDaChuva = agora + .35f;
            float chuva = Mathf.Max(worldWeather.ChuvaGlobal,
                CostaClimaVisual.TemporalNaOrla(worldWeather.FrenteDaOrla,p.x,p.z));
            if (!Boletim.CondicaoDoAviso(chuva, avisoDeChegadaDaChuva))
                inicioDeAlivioDaChuva = float.PositiveInfinity;
            else if (!float.IsFinite(inicioDeAlivioDaChuva)) inicioDeAlivioDaChuva = agora;
            if (!Boletim.Avisar(chuva,inicioDeAlivioDaChuva,agora,avisoDeChegadaDaChuva)) return;
            bool chegada = avisoDeChegadaDaChuva;
            EncerrarBoletimDaRua();
            ShowWorldNotice(chegada ? L("Rain has begun at this stop.", "A chuva começou neste ponto.") :
                L("Rain has eased at this stop.", "A chuva aliviou neste ponto."));
        }

        private void EncerrarBoletimDaRua()
        {
            paradaDoAvisoDeChuva = -1;
            contaDoAvisoDeChuva = null;
            avisoDeChegadaDaChuva = false;
        }
    }
}
