using System;

namespace CostaLivre
{
    internal static class CostaTreinoDeTelhados
    {
        internal static bool Escolher(bool livre,bool agachado,bool rotaDeTelhados) =>
            livre && agachado && rotaDeTelhados;

        internal static bool PodeContinuar(bool treino,bool dentro,float tempo,float limite) =>
            dentro && (treino || float.IsFinite(tempo) && tempo >= 0f && tempo < limite);

        internal static bool ContaParaRecorde(bool treino,bool ultimoPortao) =>
            !treino && ultimoPortao;
    }
}
