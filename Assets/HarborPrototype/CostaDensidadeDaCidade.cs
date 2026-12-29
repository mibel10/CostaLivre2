using System;
using System.Collections.Generic;

namespace CostaLivre
{
    internal static class CostaDensidadeDaCidade
    {
        internal const int PerfisOriginais = 64, PerfisExtras = 96;
        internal static int PedestresOriginais(bool mobile, bool xbox) => mobile ? 26 : xbox ? 42 : 64;
        internal static int CarrosOriginais(bool mobile, bool xbox) => mobile ? 20 : xbox ? 30 : 46;
        internal static int Pedestres(bool mobile, bool xbox) => mobile ? 44 : xbox ? 74 : 112;
        internal static int Carros(bool mobile, bool xbox) => mobile ? 34 : xbox ? 52 : 76;

        // Automático conserva exatamente o comportamento anterior.
        // Base só desativa a população adicional; Cheia ainda respeita
        // a memória, o perfil leve e o controle de pressão de Folego.
        internal static bool ExtrasPermitidos(int modo,int preset,bool perfilLeve,bool memoriaPressionada)
        {
            if(perfilLeve||memoriaPressionada||modo==1)return false;
            return modo==2||preset>0;
        }

        internal enum EtapaDeFluxo { Carro, Ocorrencia, Semaforo, Rede, Resgate, Finalizar }

        // A sequência mantém todos os slots de rede e locais na ordem de
        // construção existente; só muda o limite entre quadros do loading.
        internal static IEnumerable<(EtapaDeFluxo Etapa,int Indice,float Fracao)> Preparacao(
            int carrosOriginais,int ocorrencias)
        {
            if (carrosOriginais<0 || ocorrencias<0) throw new ArgumentOutOfRangeException();
            int total=carrosOriginais+ocorrencias+4, feito=0;
            for (int i=0;i<carrosOriginais;i++) yield return (EtapaDeFluxo.Carro,i,++feito/(float)total);
            for (int i=0;i<ocorrencias;i++) yield return (EtapaDeFluxo.Ocorrencia,i,++feito/(float)total);
            yield return (EtapaDeFluxo.Semaforo,0,++feito/(float)total);
            yield return (EtapaDeFluxo.Rede,0,++feito/(float)total);
            yield return (EtapaDeFluxo.Resgate,0,++feito/(float)total);
            yield return (EtapaDeFluxo.Finalizar,0,1f);
        }

        // O extra some da meta sob carga/memória. O dono atual de um corpo
        // visível não é expulso: o pool recicla apenas fora das duas câmeras.
        internal static int Folego(int antigo, int teto, bool permitido,
            float pressao, bool dupla, bool chuvaForte)
        {
            if (!permitido || teto <= antigo || !float.IsFinite(pressao) || pressao >= .48f) return antigo;
            float fator = Math.Clamp(1f - Math.Max(0f, pressao - .10f) / .38f, 0f, 1f);
            if (dupla) fator *= .45f;
            if (chuvaForte) fator *= .66f;
            return antigo + (int)Math.Floor((teto - antigo) * fator);
        }
    }
}
