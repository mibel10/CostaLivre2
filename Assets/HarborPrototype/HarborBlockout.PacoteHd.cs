using System;
using System.Collections.Generic;
using UnityEngine;
using Grupo = CostaLivre.CostaPacoteHd.Grupo;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        private CostaPacoteHd pacoteHd;
        private CostaPacoteHd PacoteHd => pacoteHd ??= new();
        private readonly Dictionary<(Color, Finish), Material> paletaHd = new();
        private bool ConstruindoCarroHd;
        private readonly bool plataformaComHd = CostaPacoteHd.Plataforma;

        // Não alterar a paleta das roupas, NPCs ou frota distante.
        internal readonly struct EscopoHd : IDisposable
        {
            private readonly HarborBlockout arte;
            private readonly bool anterior;
            internal EscopoHd(HarborBlockout arte, bool ativo)
            {
                this.arte = arte;
                anterior = arte.ConstruindoCarroHd;
                arte.ConstruindoCarroHd = ativo;
            }

            public void Dispose() => arte.ConstruindoCarroHd = anterior;
        }

        internal EscopoHd EscopoDoCarroHd(bool ativo) => new(this, ativo && plataformaComHd);

        private static Grupo GrupoDoAcabamento(Finish finish) => finish switch
        {
            Finish.Paint => Grupo.Pintura,
            Finish.Rubber => Grupo.Borracha,
            Finish.Couro => Grupo.Couro,
            _ => Grupo.Nenhum
        };

        private Grupo GrupoDaSuperficie(string nome, Vector3 centro, string superficie)
        {
            if (!plataformaComHd) return Grupo.Nenhum;
            if (nome == "Calçadão da linha 02" && superficie == "ExposedPaving") return Grupo.Calcada;
            if (nome == "Workshop pad" && superficie == "Concrete") return Grupo.PisoGaragem;
            if (superficie == "Steel" && nome is ("Workshop roof" or "Lift post" or "Workshop bench"))
                return Grupo.MetalGaragem;
            if (superficie == "Concrete" && nome is ("Workshop back wall" or "Workshop side wall"))
                return Grupo.Fachada;
            if (superficie == "Concrete" && nome == "Commercial block" &&
                centro.x >= 18f && centro.x <= 67f && centro.z >= 30f && centro.z <= 80f)
                return Grupo.Fachada;
            // Solo original da área costeira de Santa Luz, não o da rodovia
            // ou das três cidades restantes. Colisores/meshes não mudam.
            if (superficie == "Asphalt" && nome == "City ground" && centro.x == -37f && centro.z == 95f)
                return Grupo.Asfalto;
            return Grupo.Nenhum;
        }

        internal bool PacoteHdAtivo => pacoteHd?.Status == CostaPacoteHd.Estado.Ligado;

        internal void MontarPisoDaVitrineHd(Transform palco)
        {
            // O palco é só da câmera da vitrine: sem colisores, sem spawn
            // adicional e sem iluminação nos renderers do mundo aberto.
            var basePiso = Part(palco, PrimitiveType.Cylinder, "Vitrine HD · piso polido",
                new(0, -.09f, 0), new(7.7f, .085f, 7.7f), new(.56f,.58f,.61f));
            basePiso.GetComponent<Renderer>().sharedMaterial = Surface("Concrete",
                new(.56f,.58f,.61f), new(2.65f,2.65f), Grupo.PisoGaragem);
            var moldura = Part(palco, PrimitiveType.Cylinder, "Vitrine HD · aro de aço",
                new(0, -.21f, 0), new(7.93f, .13f, 7.93f), new(.71f,.72f,.74f));
            moldura.GetComponent<Renderer>().sharedMaterial = Surface("Steel", new(.71f,.72f,.74f),
                new(3.1f,1f), Grupo.MetalGaragem);
        }

        internal void AtualizarPacoteHd(HarborMenu menu, bool pausado)
        {
            if (menu == null) return;
            if (pacoteHd == null)
            {
                AtualizarPacoteUltra(menu, pausado);
                return;
            }
            var anterior = pacoteHd.Status;
            pacoteHd.Atualizar(menu.PacoteHdPedido, menu.PacoteHdPermitido, pausado);
            if (anterior == CostaPacoteHd.Estado.Ligado && pacoteHd.Status != anterior)
            {
                AmostraMicrorelevo? amostra = null;
                foreach (var entry in surfaces)
                    if (entry.Key.Item4 != Grupo.Nenhum)
                        ApplySurfaceDetail(entry.Key.Item1, entry.Value, ref amostra);
                SetSurfaceWetness(wetness);
            }
            menu.PacoteHdEstado = pacoteHd.Status;
            AtualizarPacoteUltra(menu, pausado);
        }
    }
}
