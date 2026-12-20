using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    public sealed partial class HarborRun
    {
        private CostaShowroomUltra showroomUltra;
        private Func<int,CostaVehicle> consultaVitrineUltra;
        private CostaVehicle acabamentoUltraP1, acabamentoUltraP2;
        private bool acabamentoUltraVisto;
        private string avisoShowroomUltraP2;
        private float tempoShowroomUltraP2;

        private CostaVehicle ModeloDaVitrineUltra(int indice) =>
            cars != null && (uint)indice < (uint)cars.Length ? cars[indice] : null;

        private void AtualizarShowroomUltra()
        {
            bool ativo = harbor.PacoteUltraAtivo && worldReady && !blockingWorldLoad;
            if (!ativo && !acabamentoUltraVisto) return;
            acabamentoUltraVisto = ativo;
            CostaVehicle p1 = ativo ? car : null;
            CostaVehicle p2 = ativo ? carroP2 : null;
            if (acabamentoUltraP1 != p1 && acabamentoUltraP1 != p2)
                acabamentoUltraP1?.DefinirCabineUltra(harbor,false);
            if (acabamentoUltraP2 != acabamentoUltraP1 && acabamentoUltraP2 != p1 && acabamentoUltraP2 != p2)
                acabamentoUltraP2?.DefinirCabineUltra(harbor,false);
            acabamentoUltraP1 = p1;
            acabamentoUltraP2 = p2;
            p1?.DefinirCabineUltra(harbor,true);
            if (p2 != p1) p2?.DefinirCabineUltra(harbor,true);
            workshopModel?.DefinirCabineUltra(harbor,ativo);
            vitrineDaCapa?.DefinirCabineUltra(harbor,ativo);

            if (!ativo)
            {
                LiberarVitrineUltra();
                return;
            }

            float raio = showroomUltra is { Montado:true } ? 52f : 38f;
            bool perto = enteredRun && (player != null && CostaShowroomUltra.Perto(player.transform.position,raio)
                || secondPlayer != null && CostaShowroomUltra.Perto(secondPlayer.transform.position,raio));
            if (perto && showroomUltra == null)
            {
                showroomUltra = new CostaShowroomUltra(harbor,transform);
                consultaVitrineUltra ??= ModeloDaVitrineUltra;
            }
            showroomUltra?.Atualizar(perto,true,Time.deltaTime,consultaVitrineUltra);
        }

        private void LiberarVitrineUltra()
        {
            showroomUltra?.Liberar();
            showroomUltra = null;
            avisoShowroomUltraP2 = null;
        }

        private bool UsarShowroomUltra(bool segundo = false)
        {
            if (showroomUltra is not { Montado:true } || !harbor.PacoteUltraAtivo) return false;
            CharacterController pessoa = segundo ? secondPlayer : player;
            if (pessoa == null || (segundo ? carroP2 != null : car != null || EstouNaLancha)) return false;
            var acao = CostaShowroomUltra.NoPainel(pessoa.transform.position);
            string resultado = showroomUltra.Usar(acao,consultaVitrineUltra);
            if (resultado == null) return false;
            if (segundo)
            {
                avisoShowroomUltraP2 = resultado;
                tempoShowroomUltraP2 = Time.unscaledTime + 2.75f;
            }
            else ShowWorldNotice(resultado);
            return true;
        }

        private string PromptShowroomUltra(Vector3 posicao, string atalho)
        {
            if (showroomUltra is not { Montado:true } || !harbor.PacoteUltraAtivo) return null;
            var acao = CostaShowroomUltra.NoPainel(posicao);
            return acao == CostaShowroomUltra.Comando.Nenhum ? null :
                textoConducao.Acao(atalho,showroomUltra.Texto(acao));
        }

        private bool MostrarShowroomUltraP2(Rect vista, Vector3 posicao)
        {
            string texto = avisoShowroomUltraP2 != null && Time.unscaledTime < tempoShowroomUltraP2
                ? avisoShowroomUltraP2 : carroP2 == null ? PromptShowroomUltra(posicao,"X") : null;
            if (texto == null) return false;
            DesenharDicaDeSaqueLocal(vista,texto);
            return true;
        }
    }
}
