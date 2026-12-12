using UnityEngine;

namespace CostaLivre
{
    internal readonly struct CostaRespostaArma
    {
        private static readonly CostaRespostaArma[] perfis =
        {
            new(1.5f, .48f, .14f, .045f, new(.105f, .105f, .20f), new(1f, .77f, .36f), .019f, .42f, 123f, .32f),
            new(3.5f, 1.10f, .24f, .078f, new(.20f, .17f, .29f), new(1f, .54f, .25f), .034f, .48f, 72f, .55f),
            new(1.2f, .32f, .095f, .031f, new(.082f, .082f, .23f), new(1f, .84f, .52f), .015f, .37f, 160f, .20f),
            new(2f, .73f, .17f, .051f, new(.119f, .106f, .30f), new(1f, .68f, .30f), .023f, .45f, 108f, .42f),
            new(4f, 1.35f, .30f, .062f, new(.11f, .11f, .38f), new(.87f, .87f, 1f), .020f, .48f, 88f, .68f),
            new(1.5f, .21f, .13f, 0f, Vector3.zero, Color.clear, 0f, .42f, 0f, 0f)
        };

        internal readonly float RecuoDeMira, RecuoVisual, Recuperacao, DuracaoClarao;
        internal readonly Vector3 EscalaClarao;
        internal readonly Color Cor;
        internal readonly float LarguraRastro, Volume, Tom, Cauda;

        private CostaRespostaArma(float mira, float recuo, float recuperacao, float duracao, Vector3 escala,
            Color cor, float largura, float volume, float tom, float cauda)
        {
            RecuoDeMira = mira;
            RecuoVisual = recuo;
            Recuperacao = recuperacao;
            DuracaoClarao = duracao;
            EscalaClarao = escala;
            Cor = cor;
            LarguraRastro = largura;
            Volume = volume;
            Tom = tom;
            Cauda = cauda;
        }

        internal static CostaRespostaArma Para(int slot) =>
            slot >= 0 && slot < perfis.Length ? perfis[slot] : default;

        internal void AplicarClarao(Transform clarao, Renderer renderer, MaterialPropertyBlock corDoClarao)
        {
            clarao.localScale = EscalaClarao;
            corDoClarao.SetColor(BaseColor, Cor);
            renderer.SetPropertyBlock(corDoClarao);
        }

        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
    }

    // The same pitch is used by the rendered camera, crosshair and next shot.
    // Base look angle is never overwritten by firing.
    internal struct CostaRecuoDeCamera
    {
        private float inicio, duracao, graus;

        internal void Disparar(float intensidade, float recuperacao, bool mirando, float agora)
        {
            float restante = Amostrar(agora);
            graus = Mathf.Clamp(restante * .60f + intensidade * (mirando ? .55f : .78f), 0f, 4.8f);
            inicio = agora;
            duracao = Mathf.Clamp(recuperacao * 1.5f, .12f, .46f);
        }

        internal float Amostrar(float agora)
        {
            if (duracao <= 0f || agora >= inicio + duracao)
                return 0f;
            float restante = 1f - Mathf.Clamp01((agora - inicio) / duracao);
            return graus * restante * restante;
        }
    }

    internal struct CostaRecuoVisual
    {
        private float inicio, duracao;
        private Vector3 impulso;

        internal void Disparar(CostaRespostaArma perfil, float agora, bool mirando, bool esquerda)
        {
            Vector3 restante = Amostrar(agora);
            float forca = perfil.RecuoVisual * (mirando ? .72f : 1f);
            impulso = Vector3.ClampMagnitude(restante * .54f +
                new Vector3(-forca, 0f, (esquerda ? -1 : 1) * forca * .28f), 1.7f);
            inicio = agora;
            duracao = perfil.Recuperacao;
        }

        internal Vector3 Amostrar(float agora)
        {
            if (duracao <= 0f || agora >= inicio + duracao)
                return Vector3.zero;
            float retorno = 1f - Mathf.Clamp01((agora - inicio) / duracao);
            return impulso * (retorno * retorno);
        }
    }
}
