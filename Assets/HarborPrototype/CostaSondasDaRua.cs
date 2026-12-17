using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    // Duas sondas, não uma por quadra. Uma publica um cubo inteiro enquanto
    // a outra captura as seis faces em quadros distintos. Nunca revelar o alvo
    // em elaboração; as sondas estáticas continuam cobrindo rua, oficina e orla.
    internal sealed class CostaSondasDaRua
    {
        private static readonly Vector3[] Pontos =
        {
            new(0, 0, 2), new(-60, 0, 37), new(-10, 0, 42), new(-108, 0, 88),
            new(-50, 0, 97), new(40, 0, 107), new(64, 0, 55), new(0, 0, 265), new(0, 0, 495), new(0, 0, 721)
        };
        private static readonly Vector3 Volume = new(107, 37, 107);
        private readonly ReflectionProbe[] par = new ReflectionProbe[2];
        private int perfil, publica = -1, quadra = -1, pendente = -1, id, idReserva;
        private float verificar, proxima, renovar, limite, luzAtual, luzPendente;
        private bool restaurarQualidade, indisponivel;

        internal static bool PedeCaptura(int preset, int pressao) => preset >= 3 && pressao < 4;

        internal static int Orcamento(int preset, int pressao, int maximo, bool permitido) =>
            !permitido || maximo < 64 || !PedeCaptura(preset, pressao) ? 0 :
            preset >= 4 && pressao < 2 && maximo >= 128 ? 128 : 64;

        internal static int Escolher(Vector3 olho, int anterior)
        {
            float melhor = float.PositiveInfinity;
            int resultado = -1;
            for (int i = 0; i < Pontos.Length; i++)
            {
                Vector3 d = olho - Pontos[i] - Vector3.up * 2.4f;
                // O raio esférico anterior aceitava câmeras fora da caixa, até
                // 22 m após a fachada. Dar preferência ao volume atual no limite.
                if (Mathf.Abs(d.x) >= Volume.x * .5f || Mathf.Abs(d.z) >= Volume.z * .5f ||
                    Mathf.Abs(d.y) >= Volume.y * .5f) continue;
                float custo = d.sqrMagnitude - (i == anterior ? 400f : 0f);
                if (custo < melhor) { resultado = i; melhor = custo; }
            }
            return resultado;
        }

        internal bool Atualizar(Transform raiz, Vector3 olho, int alvo, float luz, bool clarao)
        {
            if (indisponivel) return false;
            try
            {
                if (alvo != perfil)
                {
                    // Não reutilizar render targets ainda na fila do driver após
                    // mudança do atlas, nem reter memória no modo econômico.
                    Liberar();
                    if (alvo > 0)
                    {
                        restaurarQualidade = !QualitySettings.realtimeReflectionProbes;
                        if (restaurarQualidade) QualitySettings.realtimeReflectionProbes = true;
                        perfil = alvo;
                        Criar(raiz);
                    }
                }
                if (perfil == 0) return false;
                // Um relâmpago pode atingir só uma face entre duas sondagens.
                if (clarao && pendente >= 0) luzPendente = float.NegativeInfinity;
                float agora = Time.unscaledTime;
                if (agora >= verificar)
                {
                    verificar = agora + .25f;
                    Avancar(raiz.InverseTransformPoint(olho), agora, luz, clarao);
                }
                return publica >= 0;
            }
            catch (System.Exception erro)
            {
                Falhar(erro.GetType().Name);
                return false;
            }
        }

        private void Avancar(Vector3 olho, float agora, float luz, bool clarao)
        {
            int destino = Escolher(olho, quadra);
            if (destino < 0 && publica >= 0)
            {
                par[publica].enabled = false;
                publica = quadra = -1;
            }
            int reserva = publica == 0 ? 1 : 0;
            if (pendente >= 0)
            {
                var sonda = par[idReserva];
                if (!sonda.IsFinishedRendering(id))
                {
                    if (agora > limite) Falhar("tempo de captura excedido");
                    return;
                }
                if (sonda.texture == null) { Falhar("sem textura"); return; }
                if (pendente == destino && !clarao && Mathf.Abs(luzPendente - luz) < .22f)
                {
                    if (publica >= 0) par[publica].enabled = false;
                    publica = idReserva;
                    quadra = pendente;
                    luzAtual = luzPendente;
                    sonda.size = Volume;
                    sonda.blendDistance = 12f;
                    sonda.importance = 3;
                    renovar = agora + (perfil == 128 ? 12f : 20f);
                }
                else sonda.enabled = false;
                pendente = -1;
                return;
            }
            if (destino < 0 || clarao || agora < proxima) return;
            if (destino == quadra && agora < renovar && Mathf.Abs(luz - luzAtual) < .16f) return;
            var escrita = par[reserva];
            escrita.transform.localPosition = Pontos[destino] + Vector3.up * 2.4f;
            escrita.resolution = perfil;
            escrita.size = Vector3.one * .01f;
            // O peso de influência da URP divide a distância à face da caixa
            // por este valor. Mesmo no volume de espera, nunca usar divisor 0.
            escrita.blendDistance = .005f;
            escrita.importance = -1;
            escrita.enabled = true;
            id = escrita.RenderProbe();
            if (id < 0) { Falhar("captura recusada"); return; }
            idReserva = reserva;
            pendente = destino;
            luzPendente = luz;
            proxima = agora + 3f;
            limite = agora + 6f;
        }

        private void Criar(Transform raiz)
        {
            for (int i = 0; i < par.Length; i++)
            {
                var ancora = new GameObject("Costa · Reflexo de rua " + i);
                ancora.SetActive(false);
                ancora.transform.SetParent(raiz, false);
                var sonda = ancora.AddComponent<ReflectionProbe>();
                par[i] = sonda;
                sonda.enabled = false;
                sonda.mode = ReflectionProbeMode.Realtime;
                sonda.refreshMode = ReflectionProbeRefreshMode.ViaScripting;
                sonda.timeSlicingMode = ReflectionProbeTimeSlicingMode.IndividualFaces;
                sonda.boxProjection = true;
                sonda.hdr = true;
                sonda.nearClipPlane = .2f;
                sonda.farClipPlane = 85;
                sonda.shadowDistance = 0f;
                ancora.SetActive(true);
            }
        }

        private void Falhar(string motivo)
        {
            indisponivel = true;
            Liberar();
            Debug.LogWarning("Costa: preservando sondas locais (" + motivo + ").");
        }

        private void Desativar()
        {
            foreach (var sonda in par) if (sonda != null) sonda.enabled = false;
            publica = quadra = pendente = -1;
            verificar = proxima = renovar = 0f;
            perfil = 0;
            if (restaurarQualidade) QualitySettings.realtimeReflectionProbes = false;
            restaurarQualidade = false;
        }

        internal void Liberar()
        {
            Desativar();
            for (int i = 0; i < par.Length; i++)
            {
                if (par[i] != null) Object.Destroy(par[i].gameObject);
                par[i] = null;
            }
        }
    }
}
