using System.Collections.Generic;
using UnityEngine;
using Piso = CostaLivre.CostaAcousticScene.Floor;

namespace CostaLivre
{
    internal sealed partial class CostaCity
    {
        // Só existem duas vias interrompidas antes do limite norte: a rua
        // da Casa Mirante e a que dá acesso aos terraços de parkour. O mapa
        // e a sinalização usam o mesmo traçado, sem mover essas construções.
        internal static float FimDaAvenida(float x) => x == -79 ? 132f : x == 67 ? 122f : 166f;

        internal static bool TrechoDaTravessa(float z, int trecho, out float inicio, out float fim)
        {
            inicio = trecho == 0 ? -150 : Avenues[trecho - 1];
            fim = trecho == Avenues.Length ? 77 : Avenues[trecho];
            return PintarTravessa((inicio + fim) * .5f, z);
        }

        private IEnumerable<float> SistemaViario(CostaWorldBuildSlice fatia)
        {
            Rect loja = new(GunShop.x - 6f, GunShop.z - 2f, 12f, 11f);
            foreach (float x in Avenues)
            {
                for (int q = 0; q < CrossStreets.Length; q++)
                {
                    if (fatia.Exhausted) { yield return .07f; fatia.BeginFrame(); }
                    float z = CrossStreets[q];
                    float fim = Mathf.Min(FimDaAvenida(x),
                        q + 1 < CrossStreets.Length ? CrossStreets[q + 1] - 6.7f : 165f);
                    float poste = x - (x == HighwayX ? 6 : 5.8f);
                    for (int lado = -1; lado <= 1; lado += 2)
                    {
                        float local = z + 23.5f + lado * 6.5f;
                        if (local < fim && !PontoNoRetangulo(poste, local, loja))
                            Lamp(new(poste,.1f,local), Vector3.right);
                        float inicio = z + 6.7f;
                        if (inicio >= fim) continue;
                        float largura = x == HighwayX ? 2.7f : 2.4f;
                        // O trecho da porta é entregue ao piso do estabelecimento.
                        if (x == 18 && lado < 0 && q == 0)
                        {
                            Passeio(true,x,lado,inicio,loja.yMin,largura);
                            inicio = loja.yMax;
                        }
                        float fimDoLado = fim;
                        if (x == -123 && lado > 0 && q == 0)
                            fimDoLado = CostaInteriorPlan.Cafe.z - 2f;
                        if (x == HighwayX && lado > 0 && q == 2)
                            fimDoLado = 153.5f;
                        Passeio(true,x,lado,inicio,fimDoLado,largura);
                    }
                    Sinalizacao(true,x,z,fim);
                }
            }
            foreach (float z in CrossStreets)
            {
                for (int t = 0; t <= Avenues.Length; t++)
                {
                    if (fatia.Exhausted) { yield return .12f; fatia.BeginFrame(); }
                    if (!TrechoDaTravessa(z,t,out float de,out float ate)) continue;
                    // As esquinas transversais terminam no alinhamento interno
                    // das guias. A leste nunca cruzar a avenida de x=67.
                    float esquerda = t == 0 ? de : de + 4.6f;
                    float direita = t == Avenues.Length ? ate : ate - 4.6f;
                    for (int lado = -1; lado <= 1; lado += 2)
                    {
                        if (z == 29 && lado < 0 && esquerda < 0 && direita > 0)
                        {
                            // Desembocadura do cais. A faixa de rodagem
                            // segue até o cruzamento, não por baixo da guia.
                            Passeio(false,z,lado,esquerda,-4.6f,2.2f);
                            Passeio(false,z,lado,4.6f,direita,2.2f);
                        }
                        else if (z == 76 && lado < 0 && t == 1)
                            Passeio(false,z,lado,-106.95f,direita,2.2f); // fundos do café
                        else if (z == 76 && lado < 0 && t == 2)
                            Passeio(false,z,lado,esquerda,direita,1.45f); // hotel: saída de serviço
                        else
                            Passeio(false,z,lado,esquerda,direita,2.2f);
                    }
                    Sinalizacao(false,z,de,ate - 6.7f);
                }
            }
        }

        private void Passeio(bool avenida, float eixo, int lado, float inicio, float fim, float largura)
        {
            if (fim <= inicio) return;
            float borda = avenida ? 4.6f : 4.5f;
            Vector3 Pos(float s, float h, float recuo) => avenida ?
                new(eixo + lado * (borda + recuo),h,s) : new(s,h,eixo + lado * (borda + recuo));
            Vector3 Escala(float l, float h, float p) => avenida ? new(p,h,l) : new(l,h,p);
            float meio = (inicio + fim) * .5f;
            float extensao = fim - inicio;
            Vector3 centro = Pos(meio,.05f,largura * .5f);
            Color cor = PavimentoLocal(centro.x,centro.z);
            // Divisão <= 22 m: o lote acompanha a malha de renderização em vez de
            // manter uma única peça de 48 m ativa dos dois lados do cruzamento.
            int n = Mathf.CeilToInt(extensao / 22f);
            float passo = extensao / n;
            // Na chegada a Santa Luz, um filete largo identifica o primeiro quarteirão.
            bool chegada = avenida && eixo == -30f && inicio < 40f;
            for (int i = 0; i < n; i++)
            {
                float s = inicio + (i + .5f) * passo;
                var piso = art.Box("Passeio de Santa Luz",Pos(s,.05f,largura*.5f),
                    Escala(passo,.10f,largura),cor,false,"ExposedPaving",
                    avenida ? new(2,passo*.43f) : new(passo*.43f,1.5f));
                art.MarkFootFloor(piso,Piso.Stone);
                art.BatchDecoration(Pos(s,.054f,-.05f),Escala(passo,.108f,.10f),Zinco);
                // Junta longitudinal de pedra escura. Todas as incrustações
                // são quads no lote da quadra, sem colisão contra os pneus.
                Vector3 linha = Escala(passo,0,chegada ? .25f : .095f);
                art.MosaicoUrbano(Pos(s,.106f,chegada ? .23f : .25f),linha.x,linha.z,Marinho);
                // Sarjeta escura junto ao meio-fio na pista para transição real asfalto → guia.
                Vector3 sarjeta = Escala(passo, 0, .34f);
                art.MosaicoUrbano(Pos(s, .005f, -.25f), sarjeta.x, sarjeta.z, new Color(.14f, .15f, .16f));
                // Grelha de bueiro periódica nas avenidas (sem colisor).
                if (avenida && (i % 2 == 0) && passo > 4f)
                {
                    art.MosaicoUrbano(Pos(s, .008f, -.27f), .42f, .86f, Zinco);
                    for (int g = -1; g <= 1; g++)
                        art.MosaicoUrbano(Pos(s + g * .22f, .010f, -.27f), .32f, .10f, new Color(.06f, .065f, .075f));
                }
            }
            if (avenida && (eixo == 18f || eixo == 67f))
                MosaicoDasAvenidas(eixo,lado,inicio,fim,largura,RuaLeve);
            if (extensao < 3.4f) return;
            for (int ponta = -1; ponta <= 1; ponta += 2)
            {
                float s = meio + ponta * (extensao*.5f - .57f);
                Vector3 peca = Escala(.46f,0,largura - .65f);
                art.MosaicoUrbano(Pos(s,.106f,largura*.5f+.06f),peca.x,peca.z,Brass);
                if (RuaLeve) continue;
                Vector3 friso = Escala(.045f,0,largura - .87f);
                for (int f = -1; f <= 1; f++)
                    art.MosaicoUrbano(Pos(s + f*.13f,.11f,largura*.5f+.06f),friso.x,friso.z,Stone);
                // Balizadores urbanos (bollards) nas esquinas das avenidas principais.
                if (avenida && extensao > 10f)
                {
                    Vector3 bollard = Pos(s, .46f, .32f);
                    art.BatchDecoration(bollard, new(.14f, .72f, .14f), Marinho, fine: true);
                    art.BatchDecoration(bollard + Vector3.up * .34f, new(.16f, .07f, .16f), Brass, fine: true);
                }
            }
        }

        private void Sinalizacao(bool avenida, float eixo, float cruzamento, float fim)
        {
            float de = cruzamento + 9.3f, ate = fim - 2.6f;
            if (de >= ate) return;
            void Tinta(float s, float afastamento, float extensao, float largura, Color cor)
            {
                if (!avenida && eixo == 29 && s > -6 && s < 6) return;
                if (avenida) art.PinturaDoPorto(eixo + afastamento,s,largura,extensao,cor);
                else art.PinturaDoPorto(s,eixo + afastamento,extensao,largura,cor);
            }
            int trechos = Mathf.Max(1,Mathf.FloorToInt((ate-de)/5.4f));
            float espaco = (ate - de) / trechos;
            for (int i = 0; i < trechos; i++)
                Tinta(de+(i+.5f)*espaco,0,Mathf.Min(2.67f,espaco*.55f),.125f,Brass);

            // Marcas laterais curtas anunciam a travessia. Não fechar o
            // acesso à oficina, nem transformar a sinaleira em faixa contínua.
            for (int lado = -1; lado <= 1; lado += 2)
            {
                float ponta = lado < 0 ? de : ate;
                Tinta(ponta,4.18f*lado,2.12f,.10f,LinenSign);
                if (avenida && eixo == HighwayX)
                    Tinta(ponta,2.18f*lado,.246f,3.62f,LinenSign);
            }
        }

        private void Travessias()
        {
            // O cruzamento da Linha 02 tem fases e cotas próprias em CalcadaDaOrla.
            foreach (float x in Avenues)
                for (int q = 0; q < CrossStreets.Length; q++)
                {
                    float z = CrossStreets[q];
                    if (x == 18 && z == 29 || x == 67 && z == 123) continue;
                    bool sinal = (x == -30 && z == 76) || (z == 123 && (x == 18 || x == -79));
                    int sentido = z == 123 ? -1 : 1;
                    for (int l = -1; l <= 1; l += 2)
                        for (int passo = 0; passo < 9; passo++)
                        {
                            var (i, ordem) = CostaOrlaPorto.TracoDaFaixa(passo, 4, (int)(x + z) + l);
                            if ((sinal || l == sentido) && z + l*7.15f < FimDaAvenida(x))
                                art.FaixaDePedestres(x + i*.98f,z + l*7.15f,.55f,1.7f,LinenSign,ordem);
                            if (sinal && PintarTravessa(x + l*8,z))
                                art.FaixaDePedestres(x + l*7.15f,z + i*.98f,1.7f,.55f,LinenSign,ordem);
                        }
                }
        }
    }

    internal sealed partial class HarborBlockout
    {
        // Recorte é o quad de pintura já usado no cais. Sem objeto por peça.
        internal void MosaicoUrbano(Vector3 centro, float largura, float fundo, Color cor, float giro = 0) =>
            modulosUrbanos.Add((centro, Recorte(Marca.Tinta),
                Matrix4x4.TRS(centro,Quaternion.Euler(0,giro,0),new Vector3(largura,1,fundo)),
                SolidMaterial(cor, Finish.Standard)));
    }
}
