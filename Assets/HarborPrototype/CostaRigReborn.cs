using System;
using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    // Esqueleto de controle sobre a hierarquia genérica do Walker. Uma planta por
    // tipo de modelo, um molde de repouso por Art, só referências à instância por
    // ator. Nenhum Transform extra e nenhuma busca durante a avaliação do grafo.
    internal sealed class CostaRigReborn
    {
        private readonly struct Junta
        {
            internal readonly string Nome;
            internal readonly int Pai;
            internal readonly bool Essencial;
            internal Junta(string nome, int pai, bool essencial) =>
                (Nome, Pai, Essencial) = (nome, pai, essencial);
        }

        private static readonly Dictionary<string, int> chaves = new(56, StringComparer.Ordinal);
        private static readonly Junta[] planta = CriarPlanta();

        private static Junta[] CriarPlanta()
        {
            var juntas = new List<Junta>(56);
            int Adicionar(string nome, int pai, bool essencial = true)
            {
                int i = juntas.Count;
                juntas.Add(new Junta(nome, pai, essencial));
                chaves.Add(nome, i);
                return i;
            }
            int baseDoCorpo = Adicionar("hips", Adicionar("skeleton", -1));
            int peito = Adicionar("chest", Adicionar("spine1", Adicionar("spine", baseDoCorpo)));
            int cabeca = Adicionar("head", Adicionar("neck", peito));
            Adicionar("jaw", cabeca, false);
            foreach (var lado in new[] { "_L", "_R" })
            {
                Adicionar("eye" + lado, cabeca, false);
                int ombro = Adicionar("shoulder" + lado, peito);
                int braco = Adicionar("upperarm" + lado, ombro);
                int mao = Adicionar("hand" + lado, Adicionar("forearm" + lado, braco));
                foreach (var dedo in new[] { "index", "middle", "ring", "pinky", "thumb" })
                {
                    int pai = mao;
                    for (int n = 1; n <= 3; n++)
                        pai = Adicionar(dedo + "_0" + n + lado, pai, false);
                }
                int coxa = Adicionar("thigh" + lado, baseDoCorpo);
                int pe = Adicionar("foot" + lado, Adicionar("calf" + lado, coxa));
                Adicionar("toe" + lado, pe);
            }
            return juntas.ToArray();
        }

        // Cada junta é resolvida sob o pai contratado, inclusive em modelos
        // inativos. Um acessório homônimo nunca pode substituir a mão ou o pé.
        private static Transform[] Resolver(Transform modelo, out string ausente)
        {
            var objetos = new Transform[planta.Length];
            for (int i = 0; i < planta.Length; ++i)
            {
                Junta junta = planta[i];
                Transform pai = junta.Pai < 0 ? modelo : objetos[junta.Pai];
                Transform osso = pai == null ? null : pai.Find(junta.Nome);
                if (osso == null && junta.Essencial)
                {
                    ausente = junta.Nome;
                    return null;
                }
                objetos[i] = osso;
            }
            ausente = null;
            return objetos;
        }

        // As peças CLM2 são autoradas em metros no espaço do corpo em repouso.
        // Compor localmente evita cancelar duas translações de mundo distantes
        // e preserva a escala do FBX, inclusive ao montar uma roupa após Animate.
        internal sealed class Molde
        {
            private readonly Pose baseVisual;
            private readonly Vector3 escala;
            private readonly Matrix4x4[] encaixes = new Matrix4x4[planta.Length];
            private readonly Pose[] repouso = new Pose[planta.Length];

            internal Molde(Transform modelo, Transform[] objetos)
            {
                var bases = new Matrix4x4[planta.Length];
                baseVisual = new Pose(modelo.localPosition, modelo.localRotation);
                escala = modelo.localScale;
                Matrix4x4 origem = Matrix4x4.TRS(baseVisual.position, baseVisual.rotation, escala);
                for (int i = 0; i < planta.Length; ++i)
                {
                    Transform t = objetos[i];
                    if (t == null) continue;
                    int pai = planta[i].Pai;
                    repouso[i] = new Pose(t.localPosition, t.localRotation);
                    bases[i] = (pai < 0 ? origem : bases[pai]) * Matrix4x4.TRS(
                        repouso[i].position, repouso[i].rotation, t.localScale);
                    encaixes[i] = bases[i].inverse;
                }
            }

            internal Matrix4x4 Encaixe(int indice) => encaixes[indice];
            internal void Repor(Transform modelo, Transform[] objetos)
            {
                modelo.SetLocalPositionAndRotation(baseVisual.position, baseVisual.rotation);
                modelo.localScale = escala;
                for (int i = 0; i < objetos.Length; ++i)
                    if (objetos[i] != null)
                        objetos[i].SetLocalPositionAndRotation(repouso[i].position, repouso[i].rotation);
            }
        }

        private readonly Transform[] instancias;
        private readonly Transform modelo, lombar, torax, peito;
        private readonly Molde molde;

        internal CostaRigReborn(Transform modelo, Transform corpo, ref Molde compartilhado)
        {
            this.modelo = modelo;
            instancias = Resolver(modelo, out string ausente);
            if (instancias == null)
                throw new InvalidOperationException($"Walker sem a junta {ausente} na cadeia esperada.");

            lombar = this["spine"];
            torax = this["spine1"];
            peito = this["chest"];

            // Só a representação visual muda de orientação: não mover controller,
            // câmera, raiz de rede nem caminhos dos clipes no Animator.
            Vector3 direcao = (this["toe_L"].position - this["foot_L"].position) +
                (this["toe_R"].position - this["foot_R"].position);
            if (Vector3.Dot(direcao, corpo.forward) < 0f)
                modelo.localRotation *= Quaternion.Euler(0f, 180f, 0f);
            molde = compartilhado ??= new Molde(modelo, instancias);
        }

        internal Transform this[string nome] => instancias[chaves[nome]];

        internal Matrix4x4 Encaixe(Transform osso)
        {
            if (osso == null || !chaves.TryGetValue(osso.name, out int i) || instancias[i] != osso)
                throw new ArgumentException("Encaixe fora do rig deste ator.", nameof(osso));
            return molde.Encaixe(i);
        }

        internal Vector3 Origem(Transform osso) => Encaixe(osso).inverse.MultiplyPoint3x4(Vector3.zero);

        internal void Fixar(Transform suporte, Transform osso, Vector3 ponto)
        {
            Matrix4x4 encaixe = Encaixe(osso);
            suporte.SetParent(osso, false);
            suporte.SetLocalPositionAndRotation(encaixe.MultiplyPoint3x4(ponto), encaixe.rotation);
            suporte.localScale = encaixe.lossyScale;
        }

        // Controle aditivo depois da amostra. Repartir a flexão entre as
        // vértebras em vez de girar o tórax inteiro sobre um ponto. O alvo
        // angular do peito continua exato, inclusive nas poses já inclinadas;
        // a bacia, as pernas e a raiz de gameplay ficam livres para o apoio.
        internal void Inclinar(Quaternion giro)
        {
            Quaternion alvo = giro * peito.rotation;
            Quaternion parte = Quaternion.Slerp(Quaternion.identity, giro, .24f);
            lombar.rotation = parte * lombar.rotation;
            torax.rotation = parte * torax.rotation;
            peito.rotation = alvo;
        }

        internal void Repor() => molde.Repor(modelo, instancias);

        // Não use o índice ou o primeiro Transform global de mesmo nome. A origem
        // deve pertencer à cadeia do prefab e a ordem do buffer é a da pele, não
        // a do Walker. Recusar a pele inteira em vez de misturar dois esqueletos.
        internal bool Retarget(Transform fonte, Transform raiz, Transform[] origem,
            out Transform raizAlvo, out Transform[] alvos)
        {
            raizAlvo = null;
            alvos = null;
            if (fonte == null || raiz == null || origem == null || origem.Length == 0) return false;
            Transform[] referencia = Resolver(fonte, out _);
            if (referencia == null) return false;
            Transform Destino(Transform osso)
            {
                if (osso == fonte) return modelo;
                if (osso == null || !chaves.TryGetValue(osso.name, out int i) || referencia[i] != osso)
                    return null;
                return instancias[i];
            }
            Transform topo = Destino(raiz);
            if (topo == null) return false;
            var ligacoes = new Transform[origem.Length];
            for (int i = 0; i < origem.Length; i++)
            {
                ligacoes[i] = Destino(origem[i]);
                if (ligacoes[i] == null) return false;
            }
            raizAlvo = topo;
            alvos = ligacoes;
            return true;
        }
    }
}
