using UnityEngine;
using UnityEngine.Rendering;
using Regras = CostaLivre.CostaSantaLuzEventoRegras;

namespace CostaLivre
{
    // Cenário local; props não acrescentam colisão, metas, luz em tempo real
    // ou entidades de rede. Um povoamento limitado, um único farol reutilizado.
    internal sealed class CostaSantaLuzEventos
    {
        private const int QuantidadeDeEventos = 3;
        private static readonly Color Creme = new(.96f, .90f, .64f);
        private static readonly Color Ferro = new(.10f, .18f, .22f);
        private static readonly Color Goiaba = new(.88f, .26f, .26f);
        private static readonly Color Verde = new(.18f, .70f, .54f);
        private static readonly Color Ambar = new(1f, .65f, .24f);
        private static readonly Color Aqua = new(.34f, .89f, .88f);

        private readonly Transform raiz;
        private readonly GameObject[] grupos = new GameObject[QuantidadeDeEventos + 1];
        private readonly GameObject[] lanternas = new GameObject[3];
        private readonly HarborBlockout arte;
        private readonly CostaWorldBeacon farol;
        private TipoSantaLuzEvento emCena;
        private int ultimoSinal = -1, etapaDoFarol = -1;
        private TipoSantaLuzEvento tipoDoFarol;
        private static TipoSantaLuzEvento eventoDoDesvio;
        private static int donoDoDesvio, quadroDoDesvio;

        internal CostaSantaLuzEventos(Transform pai, HarborBlockout arte)
        {
            this.arte = arte;
            raiz = new GameObject("Santa Luz Viva · eventos locais").transform;
            raiz.SetParent(pai, false);
            farol = new CostaWorldBeacon(raiz, Aqua);
        }

        internal void Aquecer(TipoSantaLuzEvento tipo)
        {
            int i = (int)tipo;
            if (i < 1 || i > QuantidadeDeEventos || grupos[i] != null) return;
            GameObject grupo = new(NomeDaPlaca(tipo));
            grupo.SetActive(false);
            grupo.transform.SetParent(raiz, false);
            grupos[i] = grupo;
            var centro = Posicao(tipo, 0);
            if (tipo == TipoSantaLuzEvento.Feira) MontarFeira(grupo.transform, centro);
            else if (tipo == TipoSantaLuzEvento.Volta) MontarLargada(grupo.transform, centro);
            else MontarVigilia(grupo.transform, centro);
        }

        internal static Vector3 Posicao(TipoSantaLuzEvento tipo, int etapa)
        {
            var p = Regras.Em(tipo, etapa);
            return new(p.X, p.Y, p.Z);
        }

        private static string NomeDaPlaca(TipoSantaLuzEvento tipo) => tipo switch
        {
            TipoSantaLuzEvento.Feira => "FEIRA DA ORLA",
            TipoSantaLuzEvento.Volta => "VOLTA DE SANTA LUZ",
            _ => "VIGÍLIA DA ORLA"
        };

        private void MontarFeira(Transform pai, Vector3 centro)
        {
            // Fecha só a banca; o eixo da calçada e o ponto de coleta real
            // não mudam (nenhum colisor, nenhum novo endereço comercial).
            Vector3 banca = centro + new Vector3(1.92f, 0, 1.25f);
            Caixa(pai, banca + Vector3.up * 2.16f, new(1.85f, .18f, 2.6f), Goiaba);
            Caixa(pai, banca + Vector3.up * .56f, new(.72f, 1.12f, 1.58f), Ferro);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                Caixa(pai, banca + new Vector3(0, 1.05f, lado * 1.07f), new(.085f, 2.1f, .085f), Creme);
                Caixa(pai, banca + new Vector3(-.23f, 1.22f, lado * .43f), new(.44f, .23f, .39f),
                    lado < 0 ? Verde : Ambar);
            }
            Placa(pai, TipoSantaLuzEvento.Feira, banca + new Vector3(-.53f, 1.87f, 0), 90f, .21f);
            for (int i = 1; i < Regras.Total(TipoSantaLuzEvento.Feira); i++)
            {
                Vector3 t = Posicao(TipoSantaLuzEvento.Feira, i) + new Vector3(1.40f, 0, .75f);
                Caixa(pai, t + Vector3.up * .31f, new(.62f, .62f, .72f), Ferro);
                Caixa(pai, t + Vector3.up * .68f, new(.69f, .13f, .78f), i == 2 ? Verde : Goiaba);
                Caixa(pai, t + Vector3.up * .85f, new(.31f, .20f, .39f), Creme);
            }
        }

        private void MontarLargada(Transform pai, Vector3 centro)
        {
            var placa = centro + new Vector3(-.85f, 1.26f, -3.55f);
            Caixa(pai, placa - Vector3.up * .57f, new(.08f, 1.12f, .085f), Ferro);
            Caixa(pai, placa, new(3.00f, .39f, .10f), Ferro);
            Placa(pai, TipoSantaLuzEvento.Volta, placa + Vector3.forward * .06f, 180f, .18f);
            for (int i = -1; i <= 1; i++)
                Caixa(pai, centro + new Vector3(0f, 0f, i * .94f), new(.26f, .027f, .68f),
                    i == 0 ? Creme : Aqua);
        }

        private void MontarVigilia(Transform pai, Vector3 centro)
        {
            var placa = centro + new Vector3(0, 1.26f, 1.11f);
            Caixa(pai, placa - Vector3.up * .5f, new(.08f, 1f, .09f), Ferro);
            Caixa(pai, placa, new(2.38f, .37f, .085f), Ferro);
            Placa(pai, TipoSantaLuzEvento.Vigilia, placa + Vector3.back * .051f, 0f, .19f);
            for (int i = 0; i < lanternas.Length; ++i)
            {
                Vector3 p = Posicao(TipoSantaLuzEvento.Vigilia, i + 1) + Vector3.forward * .95f;
                Caixa(pai, p + Vector3.up * .55f, new(.09f, 1.1f, .09f), Ferro);
                Caixa(pai, p + Vector3.up * 1.19f, new(.27f, .22f, .27f), Ferro);
                lanternas[i] = Caixa(pai, p + Vector3.up * 1.19f, new(.21f, .15f, .29f), Ambar);
                lanternas[i].SetActive(false);
            }
        }

        private GameObject Caixa(Transform pai, Vector3 p, Vector3 dimensoes, Color cor)
        {
            GameObject prop = arte.Part(pai, PrimitiveType.Cube, "Adereço da festa", p, dimensoes, cor);
            var r = prop.GetComponent<Renderer>();
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            return prop;
        }

        private void Placa(Transform pai, TipoSantaLuzEvento tipo, Vector3 p, float giro, float escala)
        {
            TextMesh placa = arte.Sign(NomeDaPlaca(tipo), p, escala, Creme, giro);
            if (placa != null) placa.transform.SetParent(pai, true);
        }

        internal void AtualizarCenario(TipoSantaLuzEvento tipo, Vector3 observador, int sinais)
        {
            if (tipo != TipoSantaLuzEvento.Nenhum)
            {
                var centro = Posicao(tipo, 0);
                float dx = centro.x - observador.x, dz = centro.z - observador.z;
                if (dx * dx + dz * dz > Regras.RaioDecoracao * Regras.RaioDecoracao)
                    tipo = TipoSantaLuzEvento.Nenhum;
            }
            if (emCena != tipo)
            {
                if (emCena != TipoSantaLuzEvento.Nenhum) grupos[(int)emCena].SetActive(false);
                emCena = tipo;
                if (emCena != TipoSantaLuzEvento.Nenhum)
                {
                    Aquecer(emCena);
                    grupos[(int)emCena].SetActive(true);
                }
                ultimoSinal = -1;
            }
            if (emCena == TipoSantaLuzEvento.Vigilia && ultimoSinal != sinais)
            {
                ultimoSinal = sinais;
                for (int i = 0; i < lanternas.Length; i++)
                    lanternas[i].SetActive(i < sinais);
            }
        }

        internal void AtualizarFarol(TipoSantaLuzEvento tipo, int etapa, bool visivel)
        {
            if (!visivel || tipo == TipoSantaLuzEvento.Nenhum)
            {
                farol?.Set(null);
                etapaDoFarol = -1;
                return;
            }
            if (tipoDoFarol != tipo || etapaDoFarol != etapa)
            {
                tipoDoFarol = tipo;
                etapaDoFarol = etapa;
                farol.Set(Posicao(tipo, etapa), etapa > 0 ? Regras.RaioDoAlvo(tipo) : 0f);
            }
            farol.Update(Time.unscaledTime);
        }

        // A frota só consulta uma vez por observador; posições das vias
        // são resolvidas pelo grafo de tráfego, não pelo estado desta prova.
        internal void PublicarDesvio(TipoSantaLuzEvento tipo)
        {
            donoDoDesvio = raiz.GetInstanceID();
            quadroDoDesvio = Time.frameCount;
            eventoDoDesvio = tipo;
        }

        private static bool EstadoDesteQuadro
        {
            get
            {
                int idade = unchecked(Time.frameCount - quadroDoDesvio);
                return donoDoDesvio != 0 && idade >= 0 && idade <= 2;
            }
        }

        internal static bool TentarObterPontoDaFeira(out Vector3 centro)
        {
            centro = default;
            if (!EstadoDesteQuadro || eventoDoDesvio != TipoSantaLuzEvento.Feira) return false;
            centro = Posicao(TipoSantaLuzEvento.Feira, 0);
            return true;
        }

        internal static bool TentarObterDesvio(Vector3 posicao, out Vector3 centro, out float raio)
        {
            centro = default;
            raio = 0f;
            if (!EstadoDesteQuadro || Regras.DistanciaDesvio(eventoDoDesvio) <= 0f)
                return false;
            Vector3 c = eventoDoDesvio == TipoSantaLuzEvento.Volta ? new(0f, 0f, 123f) : Posicao(eventoDoDesvio, 0);
            float dx = posicao.x - c.x, dz = posicao.z - c.z;
            if (!(dx * dx + dz * dz <= Regras.AlcanceDesvio * Regras.AlcanceDesvio)) return false;
            centro = c;
            raio = Regras.DistanciaDesvio(eventoDoDesvio);
            return true;
        }

        internal void Release()
        {
            if (raiz != null && donoDoDesvio == raiz.GetInstanceID())
            {
                donoDoDesvio = 0;
                eventoDoDesvio = TipoSantaLuzEvento.Nenhum;
            }
            farol?.Dispose();
            if (raiz != null) Object.Destroy(raiz.gameObject);
        }
    }
}
