using System.Collections.Generic;
using UnityEngine;
using Grupo = CostaLivre.CostaPacoteUltra.Grupo;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        private CostaPacoteUltra pacoteUltra;
        private CostaPacoteUltra PacoteUltra => pacoteUltra ??= new();
        private readonly Dictionary<(Color, Grupo), Material> paletaUltra = new();

        internal bool PacoteUltraAtivo => pacoteUltra?.Status == CostaPacoteUltra.Estado.Ligado;

        // Use nos objetos opcionais. Compartilhado por cena, sem alteração dos
        // materiais de tráfego, roupas ou dos grupos registrados pelo Pacote HD.
        internal Material MaterialDeCenaUltra(Color cor, Grupo grupo)
        {
            var chave = (cor, grupo);
            if (paletaUltra.TryGetValue(chave, out var m)) return m;
            m = NovaSuperficie(responseTemplate);
            m.name = "Cena Ultra · " + grupo;
            m.color = cor;
            m.SetFloat("_Metallic", 0f);
            m.SetFloat("_Smoothness", 1f);
            m.SetFloat("_BumpScale", grupo == Grupo.Couro ? .55f : .78f);
            paletaUltra.Add(chave, m);
            RegistrarMaterialUltra(m, grupo);
            return m;
        }

        // Use apenas com materiais que não pertençam ao pacote de 2K.
        internal void RegistrarMaterialUltra(Material material, Grupo grupo)
        {
            if (CostaPacoteUltra.Plataforma) PacoteUltra.Registrar(material, grupo);
        }

        private void AtualizarPacoteUltra(HarborMenu menu, bool pausado)
        {
            var anterior = pacoteUltra?.Status ?? CostaPacoteUltra.Estado.Desligado;
            if (pacoteUltra != null || menu.PacoteUltraPedido)
                PacoteUltra.Atualizar(menu.PacoteUltraPedido, menu.PacoteUltraPermitido,
                    pausado && pacoteHd?.Status != CostaPacoteHd.Estado.Carregando);
            if (anterior != (pacoteUltra?.Status ?? CostaPacoteUltra.Estado.Desligado) &&
                (anterior == CostaPacoteUltra.Estado.Ligado || PacoteUltraAtivo))
            {
                AmostraMicrorelevo? amostra = null;
                foreach (var entry in surfaces)
                    if (entry.Key.Item4 == CostaPacoteHd.Grupo.Nenhum &&
                        entry.Key.Item1 is ("Asphalt" or "LadrilhoInterno"))
                        ApplySurfaceDetail(entry.Key.Item1, entry.Value, ref amostra);
                SetSurfaceWetness(wetness, forcar: true);
            }
            menu.PacoteUltraEstado = pacoteUltra?.Status ?? CostaPacoteUltra.Estado.Desligado;
            menu.PacoteUltraMapas = pacoteUltra?.MapasProntos ?? 0;
        }

        private void LiberarPacoteUltra()
        {
            pacoteUltra?.Encerrar();
            foreach (var m in paletaUltra.Values) Object.Destroy(m);
            paletaUltra.Clear();
        }
    }
}
