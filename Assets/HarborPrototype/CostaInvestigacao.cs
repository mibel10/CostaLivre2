using System;
using UnityEngine;
using static CostaLivre.CostaText;

namespace CostaLivre
{
    internal static class CostaInvestigacao
    {
        internal static readonly Vector3 Arquivo = new(30, 0, 50);
        private static readonly Vector3[] Pistas = { new(76, 0, 53), new(-37, 0, 54) };
        private static readonly Vector3[] Testemunhas = { new(149, 0, 64), new(46, 0, 46), new(43, 0, 100), new(-29, 0, 47) };

        [Serializable]
        internal struct Caderno { public int caso, etapa, escolhas; }

        internal static Caderno Validar(Caderno caderno)
        {
            if (caderno.caso is < 0 or > 2 || caderno.etapa is < 0 or > 3 ||
                (caderno.caso == 2 && caderno.etapa != 0))
                return default;
            caderno.escolhas &= 0b1111;
            return caderno;
        }

        [Serializable]
        internal struct Noticia { public int tipo; public string nome; public long momento; }

        internal static string Caso(int caso) => caso == 0 ? L("The missing cargo", "A carga desaparecida") :
            L("Lights over the lookout", "Luzes no mirante");

        internal static string NoticiaDaSala(Noticia n) => n.tipo switch
        {
            1 => L($"{n.nome} returned a keepsake box", $"{n.nome} devolveu a caixa do naufrágio"),
            2 => L($"{n.nome} opened a shop", $"{n.nome} abriu um comércio"),
            3 => L($"{n.nome} closed an investigation", $"{n.nome} encerrou uma investigação"),
            4 => L($"{n.nome} finished a championship stage", $"{n.nome} terminou uma etapa do campeonato"),
            5 => L($"{n.nome} completed a concert", $"{n.nome} concluiu um show"),
            _ => ""
        };

        internal static Vector3 Alvo(Caderno c) => c.etapa switch
        {
            1 => Pistas[c.caso],
            2 => Testemunhas[c.caso * 2 + (c.escolhas >> (c.caso * 2) & 1)],
            _ => Arquivo
        };

        internal static bool Avancar(ref Caderno c, int escolha, Vector3 onde)
        {
            if (c.caso is < 0 or >= 2 || c.etapa is < 0 or > 3 || !CostaSede.Perto(onde, Alvo(c)))
                return false;
            if (c.etapa is 1 or 2)
            {
                if (escolha is < 0 or > 1)
                    return false;
                if (escolha == 1)
                    c.escolhas |= 1 << (c.caso * 2 + c.etapa - 1);
            }
            else if (escolha != 0)
                return false;
            if (c.etapa == 3)
            {
                c.caso++;
                c.etapa = 0;
            }
            else
                c.etapa++;
            return true;
        }

        internal static bool ProtegeFonte(Caderno c, int caso) => (c.escolhas & (2 << (caso * 2))) != 0;

        internal static HarborCharacter[] Montar(HarborBlockout arte, Transform pai)
        {
            var testemunhas = new HarborCharacter[Testemunhas.Length];
            arte.Sign("ARQUIVO DA ORLA", Arquivo + new Vector3(0, 2.77f, -.389f), .148f, HarborBlockout.Mint);
            for (int i = 0; i < Pistas.Length; i++)
            {
                arte.Box("Maleta de evidências", Pistas[i] + Vector3.up * .19f, new(.53f,.38f,.36f), HarborBlockout.Amber, bake: false);
                for (int j = 0; j < 2; j++)
                {
                    var morador = arte.Person("Testemunha", pai, Testemunhas[2 * i + j] + Vector3.forward,
                        j == 0 ? HarborBlockout.Mint : HarborBlockout.Amber);
                    arte.VestirCena(morador, (2 * i + j) switch
                    {
                        0 => "Estafeta", 1 => "Faroleiro", 2 => "Arquivo", _ => "Passeio"
                    }, j == 0 ? HarborBlockout.Mint : HarborBlockout.Amber);
                    morador.Root.rotation = Quaternion.Euler(0, 180, 0);
                    morador.Animate(HarborCharacter.Motion.Idle, snap: true);
                    testemunhas[2 * i + j] = morador;
                }
            }
            return testemunhas;
        }
    }
}
