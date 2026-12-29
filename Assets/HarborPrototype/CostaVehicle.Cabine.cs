using UnityEngine;
using UnityEngine.Rendering;

namespace CostaLivre
{
    internal sealed partial class HarborBlockout
    {
        internal Material VidroProximoDoTrafego() =>
            SolidMaterial(new Color(.13f, .22f, .25f, .31f), Finish.VidroTransparente);
    }

    internal sealed partial class CostaVehicle
    {
        private Material vidroDistante, vidroProximo;
        private bool trafegoVisivel;
        private ShadowCastingMode sombraOriginal;
        private bool recebeSombra;
        private bool portasDaOrla;
        private Vector4 janelas = Vector4.zero;
        private static readonly int JanelasDaPorta = Shader.PropertyToID("_CostaJanelas");

        private void RecolherJanela(int indice, float abertura)
        {
            if (!portasDaOrla || glassRenderers == null) return;
            float baixa = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(.02f, .46f, abertura));
            if (janelas[indice] == baixa) return;
            janelas[indice] = baixa;
            foreach (var vidro in glassRenderers)
            {
                if (vidro == null) continue;
                vidro.GetPropertyBlock(paintBlock);
                paintBlock.SetVector(JanelasDaPorta, janelas);
                vidro.SetPropertyBlock(paintBlock);
            }
            paintBlock.Clear();
        }

        private string ModeloDoPainel => style switch
        {
            Style.Vento => "Vento",
            Style.Kombi => "Kombi",
            Style.Sedan or Style.Compact or Style.Duna or Style.Samba or Style.Brasa or Style.Vila or Style.Serra => "Popular",
            Style.Lince => "Vento",
            _ => null
        };

        private void MontarConsole(HarborBlockout art)
        {
            if (IsSportsBody)
            {
                Color carbono = new(.075f, .082f, .092f);
                art.MontarConsoleEsportivo(shell, carbono);
                Part(art, shell, PrimitiveType.Cube, "Coluna de direção",
                    steeringPivot.localPosition + Vector3.forward * .14f,
                    new(.11f, .10f, .30f), carbono);
                return;
            }
            var modelo = ModeloDoPainel;
            if (modelo == null) return;
            var pecas = art.ConsultarAtelie("CabinesDaRua", modelo);
            if (pecas == null) return;
            // Duas malhas compartilhadas, sem colisores, luzes ou atualização por frame.
            Vector3 centro = steeringPivot.localPosition;
            centro.x = 0;
            foreach (var peca in pecas)
            {
                Transform parte = art.InstalarPeca(shell, peca, Color.white);
                parte.localPosition += centro;
                var r = parte.GetComponent<Renderer>();
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
        }

        private Vector3 CentroDoBanco(int lado)
        {
            Vector3 p = RaizNoBanco(lado == 1 ? 1 : 0);
            p.y += CabineBaixa ? .346f : .365f;
            p.z += CabineBaixa ? .226f : .127f;
            return p;
        }

        // Centro em metros das maçanetas CLV1, antes da rotação da porta.
        private Vector3 MacanetaLocal(int lado)
        {
            (float x, float y) = style switch
            {
                Style.Arraia => (1.021f, .677f), Style.Compact => (.982f, .76f),
                Style.Executive => (.992f, .76f), Style.Super => (1.005f, .719f),
                Style.Track => (1.021f, .697f), Style.Kombi => (.986f, .76f),
                Style.Voluta => (.990f, .725f), Style.Vertice => (1.025f, .703f),
                Style.Vento => (1.024f, .724f), Style.Duna => (1.023f, .76f),
                Style.Samba => (.986f, .76f), Style.Furia => (1.009f, .710f),
                Style.Corvo => (1.019f, .702f), Style.Falcao => (1.007f, .727f),
                Style.Lince => (.994f, .744f), Style.Brasa => (.987f, .760f),
                Style.Vila => (.997f, .756f), Style.Serra or Style.Picape => (1.024f, .772f),
                Style.Conversivel => (.998f, .722f), Style.Muscle => (1.006f, .736f),
                _ => (.993f, .76f)
            };
            return new Vector3(lado * x, y, -.2695f) - doors[DoorIndex(lado)].localPosition;
        }
        internal bool CabineBaixa => IsSportsBody || style == Style.Samba;
        internal Quaternion RotacaoCabine => shell.rotation;
        internal Quaternion RotacaoMoto => shell.rotation * Quaternion.Euler(11f, 0f, 0f);

        // Apenas a apresentação acompanha a suspensão. Não altere GetSeatLocalOffset:
        // ele faz parte do posicionamento autoritativo da sessão.
        private Vector3 RaizNoBanco(int lugar) => Servico21(style) ? GetSeatLocalOffset(lugar) - Vector3.up * .84f : new(lugar == 1 ? .43f : -.43f,
            style == Style.Kombi ? .55f : style == Style.Duna || style == Style.Serra ? .30f : CabineBaixa ? .01f : .08f,
            style == Style.Kombi ? 1.19f : IsSportsBody ? .10f : .055f);

        // Uma amostra da rotação da suspensão serve tanto para centralizar
        // a pessoa como para orientá-la. Não altera offsets/protocolo.
        internal (Vector3 Posicao,Quaternion Rotacao) PoseOcupanteDaMoto(int lugar)
        {
            Quaternion rumo=RotacaoMoto;
            return (shell.TransformPoint(GetSeatLocalOffset(lugar))-rumo*Vector3.up*.94f,rumo);
        }

        internal Vector3 RaizOcupante(int lugar)
        {
            if (IsBike)
                return PoseOcupanteDaMoto(lugar).Posicao;
            if (lugar >= 2)
                return Root.TransformPoint(GetSeatLocalOffset(lugar)) - Vector3.up * .94f;
            return shell.TransformPoint(RaizNoBanco(lugar));
        }

        private void AncorarReflexo(Renderer peca, string nome)
        {
            // Use a mesma amostra para a pintura, portas e para-choques atravessando
            // a fronteira entre duas sondas. Não promova reflexos antes desativados.
            if (nome is "Sculpted body" or "Door skin" or "Deformable front trim" or
                        "Deformable rear trim" or "Roof" or "Roof ivory" or "Body stripe" or
                        "Glass cabin" or "Swept glazing" or "Glazing" or "Windshield")
            {
                if (peca.reflectionProbeUsage == ReflectionProbeUsage.Off) return;
                peca.reflectionProbeUsage = ReflectionProbeUsage.BlendProbesAndSkybox;
                peca.probeAnchor = shell;
            }
        }

        private void PrepararVidroDoTrafego(HarborBlockout art, bool trafego)
        {
            if (!trafego || glassRenderers.Length == 0 || IsBike) return;
            vidroDistante = glassRenderers[0].sharedMaterial;
            sombraOriginal = glassRenderers[0].shadowCastingMode;
            recebeSombra = glassRenderers[0].receiveShadows;
            vidroProximo = art.VidroProximoDoTrafego();
        }

        internal void VerCabineDoTrafego(bool perto)
        {
            if (trafegoVisivel == perto || vidroProximo == null) return;
            trafegoVisivel = perto;
            foreach (var vidro in glassRenderers)
            {
                if (vidro == null) continue;
                vidro.sharedMaterial = perto ? vidroProximo : vidroDistante;
                vidro.shadowCastingMode = perto ? ShadowCastingMode.Off : sombraOriginal;
                vidro.receiveShadows = !perto && recebeSombra;
            }
        }
    }
}
