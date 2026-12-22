using System.Collections.Generic;
using UnityEngine;

namespace CostaLivre
{
    // Uma unidade = um metro. A mesma referência da cápsula de HarborRun define
    // as proporções arquitetônicas; a altura do avatar animado pode variar.
    internal static class CostaEscalaHumana
    {
        internal const float Altura = 1.80f;
        internal const float Parapeito = Altura * .60f;
        internal const float VaoDaPorta = Altura + .32f;
        internal const float SobToldo = Altura + .72f;
        internal const float Assento = Altura * .25f;
    }

    internal sealed partial class CostaCity
    {
        private static readonly Color Brisa = new(.158f,.445f,.446f);
        private static readonly Color PedraDaSerra = new(.234f,.359f,.313f);
        private static readonly Color SerraDistante = new(.349f,.465f,.501f);

        // Percurso: pórtico do porto → clube e boteco → arquivo no hospital →
        // varandas dos quiosques da entrega. As interações e os pontos de retorno
        // continuam sendo os de CostaSede, CostaInvestigacao e CostaEntregaOrla.
        private IEnumerable<float> CenografiaDaOrla()
        {
            bool leve = RuaLeve;
            EntradaDoPorto(leve);
            yield return .08f;
            foreach (float etapa in AbrirOrlaDoPorto(leve))
                yield return .08f + .14f * etapa;
            PatioDoClube(leve);
            CoberturaDoBoteco(leve);
            yield return .27f;
            HospitalDaOrla(leve);
            yield return .42f;
            MercadoDaEntrega(leve);
            yield return .55f;
            LimitesDeSantaLuz(leve);
            HorizonteDaCosta(leve);
            yield return .71f;
            float anterior = HighwayStart;
            for (int i = 0; i < Districts.Length; i++)
            {
                Rect area = Districts[i].Area;
                // Taludes dos dois lados da estrada. O pé nunca entra na faixa
                // transitável; os cortes terminam antes dos bairros seguintes.
                float z = area.yMin;
                float extensao = z-anterior;
                art.Serra(new(HighwayArea.xMin,0,anterior), -90, extensao, 66, 12, 3+i, PedraDaSerra, leve, cabo: true);
                art.Serra(new(HighwayArea.xMax,0,z), 90, extensao, 71, 7, 5+i, Musgo, leve, cabo: true, janelaParaOMar: true);
                SinalizarVistaDaRodovia(anterior, z, i, leve);
                art.Serra(new(area.xMin-.04f,0,z), -90, area.height, 59, 17+3*i, i*1.73f, PedraDaSerra, leve);
                // O cais de Calado vê o mar; os demais bairros têm uma faixa
                // de restinga baixa entre o muro e a lâmina d'água.
                if (i != RegiaoCalado)
                    art.Serra(new(area.xMax+.04f,0,area.yMax), 90, area.height, 31, 6, 2+i, Musgo, leve);
                anterior = area.yMax;
                yield return .75f + .08f*i;
            }
            art.Serra(new(-182,0,HighwayEnd+.04f), 0, 272, 89, 26, 8, PedraDaSerra, leve);
            yield return 1f;
        }

        private void HorizonteDaCosta(bool leve)
        {
            // Silhuetas agrupadas por bairro, sem física, moradores ou luzes em tempo real.
            for (int i = 0; i < Districts.Length; i++)
            {
                float z = Districts[i].Center;
                // Maciços distintos separam os bairros mesmo vistos de longe.
                var (altura, fase) = i switch
                {
                    0 => (32f, 4.1f),
                    1 => (41f, 6.4f),
                    _ => (39f, 3.5f)
                };
                art.Serra(new(278, 0, z + 124), 90, 242, 105, altura, fase,
                    SerraDistante, leve, cabo: true);
                art.SilhuetaDoBairro(i, z, Color.Lerp(PedraDaSerra, SerraDistante, .35f + .2f*i), leve);
            }
            // Galeria além do limite norte, com o asfalto desaparecendo na sombra.
            float fim = HighwayEnd;
            Color sombra = new(.06f, .09f, .105f);
            art.BatchDecoration(new(HighwayX, -.15f, fim + 6), new(18, .28f, 12), sombra);
            art.BatchDecoration(new(HighwayX, 3.4f, fim + 4), new(17, 7, .3f), sombra);
            art.BatchDecoration(new(HighwayX, 7, fim + 2), new(21, 2, 5), PedraDaSerra);
            for (int lado = -1; lado <= 1; lado += 2)
            {
                art.BatchDecoration(new(HighwayX + lado * 9, 3, fim + 2), new(2, 6, 5), PedraDaSerra);
                art.NeonTrim(new(HighwayX + lado * 6, 5.88f, fim + .54f), new(1,.10f,.22f), Brass);
            }
            // A cancela sobre o limite físico sinaliza por que o túnel não é transitável.
            art.BatchDecoration(new(HighwayX, 1, fim), new(16,.36f,.26f), LinenSign);
            for (int faixa = -7; faixa <= 7; faixa += 2)
                art.BatchDecoration(new(HighwayX + faixa, 1, fim - .14f), new(.84f,.36f,.05f), Argila);
            art.LetrasDoCais("COSTA", new(HighwayX, 7, fim - .53f), .85f, LinenSign, leve: leve);
        }

        private void GuardaCorpo(Vector3 p, Vector3 medida)
        {
            bool lateral = medida.z > medida.x;
            float extensao = Mathf.Max(medida.x, medida.z);
            bool tunel = !lateral && Mathf.Abs(p.z - HighwayEnd) < .05f;
            bool cais = lateral ? p.x > 0 && p.z <= Districts[RegiaoCalado].Center : p.z == 22;
            bool sul = p.z < 0;
            if (!lateral)
                foreach (var distrito in Districts)
                    if (Mathf.Abs(distrito.Area.yMin - p.z) < .05f) sul = true;
            Vector3 eixo = lateral ? Vector3.forward : Vector3.right;
            Vector3 lado = lateral ? Vector3.right * (p.x > HighwayX ? 1 : -1) : Vector3.forward * (sul ? -1 : 1);
            Vector3 Medida(float comprimento, float altura, float largura) =>
                lateral ? new(largura, altura, comprimento) : new(comprimento, altura, largura);
            void Trecho(float inicio, float fim)
            {
                int partes = Mathf.CeilToInt((fim-inicio) / 12f);
                float passo = (fim-inicio) / partes;
                for (int i = 0; i < partes; i++)
                {
                    Vector3 centro = p + eixo * (inicio + (i + .5f) * passo);
                    // O avental fica sob o nível da rua e cobre o pé enterrado
                    // da serra. Não prolongar a terra por cima do mar navegável.
                    if (!cais)
                    {
                        const float profundidade = 16f;
                        art.Box("Avental do guarda-corpo", centro + lado * (profundidade * .5f - .06f) - Vector3.up * .25f,
                            Medida(passo + .04f, .44f, profundidade), Musgo, bake: false);
                    }
                    // Solo do lado interno, sem cobrir água ou atravessar a abertura do portal.
                    if (!cais)
                        art.ImprimirRua(HarborBlockout.Marca.Contato, centro - lado * .22f,
                            passo + .07f, .64f, lateral ? 90f : 0f);
                    art.BatchDecoration(centro + Vector3.up*.21f, Medida(passo,.46f,.37f), Pavement);
                    art.BatchDecoration(centro + Vector3.up*CostaLugares.MiranteDaMare.BarraDoGuardaY,
                        Medida(passo,CostaLugares.MiranteDaMare.BarraDoGuardaAltura,.18f), cais ? Brisa : Stone);
                    for (int j = -1; j <= 1; j+=2)
                        art.BatchDecoration(centro + eixo * (passo*.25f*j) + Vector3.up*.69f,
                            Medida(.14f,.54f,.14f), Stone);
                }
            }
            p.y = 0;
            if (tunel)
            {
                Trecho(-extensao*.5f, HighwayX-p.x-8);
                Trecho(HighwayX-p.x+8, extensao*.5f);
            }
            else Trecho(-extensao*.5f, extensao*.5f);
        }

        private void LimitesDeSantaLuz(bool leve)
        {
            art.Serra(new(-152.04f,0,-67), -90, 235, 49, 15, .65f, PedraDaSerra, leve);
            // Abre a encosta visual no Alto da Maré: a serra é decorativa
            // e não deve atravessar as novas lajes ou a subida de pedestres.
            art.Serra(new(25,0,-64.04f), 180, 76, 57, 13, 3.9f, PedraDaSerra, leve);
            art.Serra(new(-142f,0,-64.04f), 180, 38, 57, 13, 5.2f, PedraDaSerra, leve);
            art.Serra(new(-51f,0,-77f), 180, 91, 52, 16, 4.45f, PedraDaSerra, leve);
            // Contrafortes na saída da cidade. O vão do viaduto fica livre.
            art.Serra(new(-176,0,HighwayStart+.05f), 0, 121, 31, 8, 1.7f, Musgo, leve);
            art.Serra(new(12,0,HighwayStart+.05f), 0, 66, 31, 6, 4.1f, PedraDaSerra, leve);
            // Segunda linha mais azul e alta: mantém paralaxe vista da roda
            // gigante. Dividida em trechos para a câmera recusar os distantes.
            for (int i=0; i<4; i++)
            {
                float x = i < 2 ? -179 : -142;
                art.Serra(new(x,0,-128 + 250*i), -90, 274, 118, 41 + 4*i, 8.6f+i, SerraDistante, leve);
            }
            art.Serra(new(102,0,-100), 180, 320, 128, 42, 2.87f, SerraDistante, leve);
            // Pés submersos antes da borda da lâmina d’água (x=218), além da ilha (x≤179).
            art.Serra(new(211,0,184), 90, 154, 47, 14, 2.3f, SerraDistante, leve, cabo:true);
            art.Serra(new(212,0,373), 90, 96, 72, 21, 9.6f, SerraDistante, leve, cabo:true);
        }

        private void EntradaDoPorto(bool leve)
        {
            // A calçada da Rua do Mercado ocupa z=22,30..24,50. A pintura
            // termina antes dela: a guia não deve engolir os últimos traços.
            const float z = 21.64f;
            art.PinturaDoPorto(0,19.98f,.12f,1.04f,Brass);
            art.PinturaDoPorto(0,21.55f,.12f,1.04f,LinenSign);
            for (int lado=-1; lado<=1; lado+=2)
            {
                art.PinturaDoPorto(lado*4.36f,19.77f,.105f,4.86f,Brass);
                for (int i=0; i<5; i++)
                    art.PinturaDoPorto(lado*4.97f,17.71f+i*1.02f,.79f,.245f,Brass,lado*28f);

                float x = lado*5.92f;
                // Os pilares conservam os eixos e as bases originais. A canelura
                // escura corre pelos dois lados; as faixas de latão não flutuam.
                art.Box("Base do pórtico",new(x,.39f,z),new(.56f,.78f,.56f),LinenSign,true);
                art.BatchDecoration(new(x,.84f,z),new(.51f,.12f,.51f),Brass);
                art.Box("Pilar do pórtico",new(x,2.78f,z),new(.38f,3.76f,.38f),Brisa,true);
                if (!leve)
                    art.BatchDecoration(new(x,2.78f,z),new(.155f,3.76f,.42f),Marinho);
                art.BatchDecoration(new(x,4.76f,z),new(.55f,.20f,.52f),Brass);
            }

            // Coroamento escalonado e frisos projetados. O vão continua acima
            // de 4,85 m. A luz vem da mesma superfície emissiva do Parque Mirante.
            const float eixo = 5.45f;
            art.BatchDecoration(new(0,eixo,z),new(12.43f,1.18f,.34f),Marinho);
            art.BatchDecoration(new(0,6.078f,z),new(12.67f,.076f,.44f),Brass);
            art.BatchDecoration(new(0,6.54f,z),new(3.04f,.848f,.34f),Marinho);
            art.BatchDecoration(new(0,7.10f,z),new(2.06f,.272f,.34f),Marinho);
            art.BatchDecoration(new(0,7.278f,z),new(2.18f,.084f,.44f),Brass);
            if (!leve)
                art.BatchDecoration(new(0,4.925f,z),new(12.52f,.072f,.422f),Brisa);
            art.LetrasDoCais("SANTA LUZ",new(0,eixo,z-.194f),.77f,NeonGold,portico:true,leve:leve);
            art.LetrasDoCais("PORTO",new(0,eixo,z+.194f),.80f,NeonGold,180,portico:true,leve:leve);
        }

        private void PatioDoClube(bool leve)
        {
            Vector3 clube = CostaSede.Clube;
            // As venezianas ladeiam a entrada real e a faixa da sede.
            void P(float x, float y, float z, float l, float h, float p, Color tinta, bool fino=false)
                => art.BatchDecoration(clube + new Vector3(x,y,z),new(l,h,p),tinta,fine:fino);
            for (int s=-1;s<=1;s+=2)
            {
                P(s*2.36f,1.38f,2.398f,2.14f,1.24f,.08f,Glass);
                P(s*2.36f,.743f,2.34f,2.35f,.094f,.24f,LinenSign);
                // Caixilho art déco: parte baixa livre e latão sob os montantes altos.
                for (int borda = -1; borda <= 1; borda += 2)
                    P(s * 2.36f + borda * .90f, 1.38f, 2.329f, .077f, 1.23f, .117f, Brisa);
                P(s * 2.36f, 1.432f, 2.317f, 1.86f, .062f, .116f, Brass);
                if (!leve)
                    for (int coluna = -1; coluna <= 1; coluna += 2)
                        P(s * 2.36f + coluna * .45f, 1.724f, 2.329f, .077f, .535f, .117f, Brisa);
                P(s*3.79f,1.48f,2.34f,.235f,2.96f,.25f,Brisa);
                // Barrotes sustentam o beiral sem obstruir o terraço ou a faixa personalizável.
                P(s*3.79f,2.855f,1.98f,.144f,.143f,1.24f,Marinho);
                P(s*3.85f,2.11f,4.34f,.43f,1.96f,3.42f,Brisa);
            }
            P(0,3.106f,3.79f,8.37f,.155f,5.25f,Stone);
            P(0,3.051f,1.158f,8.38f,.254f,.118f,Marinho);
            P(0,3.112f,1.087f,8.24f,.036f,.028f,Brass);
            // Pátio central em madeira e pergolado assimétrico, visíveis dos andares do hospital.
            P(0,3.199f,4.2f,7.74f,.035f,3.63f,Argila);
            for (int s=-1;s<=1;s+=2)
            {
                P(s*3.97f,3.372f,4.18f,.14f,.41f,4.15f,LinenSign);
                P(0,3.372f,4.18f+2.01f*s,7.9f,.41f,.14f,LinenSign);
                for (int j=-1;j<=1;j+=2)
                    P(-2.08f+s*1.37f,4.183f,4.2f+j*1.28f,.113f,1.95f,.113f,Marinho);
                P(-2.08f,5.128f,4.2f+s*1.28f,3.1f,.14f,.144f,Marinho);
            }
            int ripas = leve ? 5 : 9;
            for(int i=0;i<ripas;i++)
                P(-3.46f + 2.76f*i/(ripas-1),5.236f,4.2f,.205f,.095f,3.21f,Stone);
            P(2.66f,3.474f,4.7f,1.78f,.518f,.75f,Stone);
            P(2.66f,3.833f,4.7f,1.65f,.26f,.61f,Musgo);
            if (!leve)
            {
                art.Restinga(clube + new Vector3(2.08f,3.921f,4.7f),2);
                art.Restinga(clube + new Vector3(3.01f,3.921f,4.7f),1);
            }
        }

        private void CoberturaDoBoteco(bool leve)
        {
            Vector3 bar = CostaSede.Boteco;
            float teto = CostaEscalaHumana.SobToldo + .10f;
            art.MarcarAbrigo(bar + new Vector3(0,teto+.088f,1.959f),6.45f,1.88f);
            art.MarcarAbrigo(CostaSede.Clube + new Vector3(0,3.106f,3.79f),8.37f,5.25f);
            // Estrutura pousada nas pontas do balcão publicado, não nas áreas de jogo.
            for (int s=-1; s<=1; s+=2)
            {
                float altura = teto-1.015f;
                art.BatchDecoration(bar + new Vector3(s*2.495f,1.015f+altura*.5f,2.26f),new(.12f,altura,.127f),Marinho);
                art.BatchDecoration(bar + new Vector3(s*2.495f,teto,1.95f),new(.14f,.13f,1.78f),Marinho);
            }
            art.BatchDecoration(bar + new Vector3(0,2.307f,2.048f),new(6.14f,.551f,.153f),Marinho);
            art.BatchDecoration(bar + new Vector3(0,teto+.088f,1.959f),new(6.45f,.105f,1.88f),Argila);
            art.BatchDecoration(bar + new Vector3(0,teto+.016f,1.01f),new(6.48f,.208f,.09f),LinenSign);
            for(int i=-4; i<=4; i++)
                art.BatchDecoration(bar + new Vector3(.693f*i,teto+.015f,1.01f),new(.367f,.22f,.12f),Terracotta);
            if (!leve)
                for(int i=-6;i<=6;i++)
                    art.BatchDecoration(bar + new Vector3(.485f*i,teto+.148f,1.959f),new(.081f,.038f,1.84f),Terracotta);
            // Elemento alto visto acima do balcão, alinhado ao ponto de interação real.
            art.BatchDecoration(bar + new Vector3(0,teto+.631f,1.926f),new(3.49f,1.015f,.197f),Brisa);
            art.LetrasDoCais("ORLA",bar + new Vector3(0,teto+.64f,1.805f),.644f,LinenSign);
            // Fundos desenhados também para quem retorna do hospital.
            art.LetrasDoCais("BAR",bar + new Vector3(0,teto+.64f,2.047f),.646f,LinenSign,180);
        }

        private void HospitalDaOrla(bool leve)
        {
            CostaInteriorPlan h = CostaInteriorPlan.Hospital;
            float profundidade = h.Depth;
            float z = h.Front + profundidade*.5f;
            art.BatchDecoration(CostaInvestigacao.Arquivo + new Vector3(0,2.77f,-.28f),
                new(4.27f,.545f,.169f),Marinho);
            // Lajes legíveis do lado de fora, alinhadas aos andares reais. A
            // cobertura continua livre para o elevador, o segredo e o jogador.
            for (int lado=-1;lado<=1;lado+=2)
            {
                float x = lado < 0 ? h.Left : h.Right;
                for (int andar=1;andar<=h.Levels;andar++)
                {
                    float y = h.Y(andar)-.097f;
                    art.BatchDecoration(new(x+lado*.107f,y,z),new(.26f,.202f,profundidade),Brisa);
                    if (andar == h.Levels) continue;
                    art.BatchDecoration(new(x+lado*.026f,y+1.54f,z),new(.081f,1.25f,profundidade-2.32f),Glass);
                    art.BatchDecoration(new(x+lado*.14f,y+2.19f,z),new(.38f,.11f,profundidade-2.02f),Stone);
                }
                int paineis = leve ? 4 : 7;
                for (int i=0;i<=paineis;i++)
                {
                    float zz = h.Front + 1.21f + (profundidade-2.42f)*i/paineis;
                    // Cantos espessos e montantes rasos deixam a faixa de vidro legível.
                    float ressalto = i == 0 || i == paineis ? .40f : i % 2 == 0 ? .24f : .17f;
                    art.BatchDecoration(new(x + lado * (ressalto * .5f - .017f), (h.Height + 3.3f) * .5f, zz),
                        new(ressalto, h.Height - 3.3f, .15f), Stone);
                }
                art.BatchDecoration(new(x+lado*.037f,.515f,z),new(.12f,1.03f,profundidade),Brisa);
            }
            for(int andar=1; andar<h.Levels; andar++)
            {
                float y = h.Y(andar) + 1.41f;
                art.BatchDecoration(new(h.Entry.x,y,h.Back+.027f),new(h.Width-2.18f,1.18f,.093f),Glass);
                art.BatchDecoration(new(h.Entry.x,y+.649f,h.Back+.14f),new(h.Width-1.82f,.127f,.36f),Brisa);
                for(int i=-3;i<=3;i++)
                    art.BatchDecoration(new(h.Entry.x+i*2.721f,y,h.Back+.092f),new(.158f,1.23f,.23f),Stone);
            }
            // Listras sob a marquise, sobre o piso da entrada e não no asfalto.
            for (int s=-1;s<=1;s+=2)
                for (int j=0;j<4;j++)
                    art.BatchDecoration(new(h.Entry.x+s*(2.48f+.48f*j),.079f,h.Front-1.63f),
                        new(.208f,.014f,1.64f),Brisa);
        }

        private void MercadoDaEntrega(bool leve)
        {
            for (int i=2; i<=5; i++)
            {
                Vector3 p = CostaEntregaOrla.PontosSeguros[i];
                Color tinta = i%2 == 0 ? Brisa : Argila;
                // A superfície jogável (incluindo a borda frontal) não muda:
                // o relevo fica nas faces laterais dos quiosques.
                for (int s=-1; s<=1; s+=2)
                {
                    float x = p.x+s*3.51f;
                    art.BatchDecoration(new(x,p.y*.49f,p.z),new(.035f,.84f*p.y,3.74f),tinta);
                    art.BatchDecoration(new(x+s*.023f,p.y*.49f,p.z),new(.046f,.69f*p.y,2.44f),Marinho);
                    int linhas = leve ? 2 : 4;
                    for (int j=0;j<linhas;j++)
                        art.BatchDecoration(new(x+s*.054f,p.y*(.24f+.5f*j/(linhas-1)),p.z),
                            new(.045f,.047f,2.37f),Zinco);
                }
            }
            // Os letreiros antigos ganham suporte sem deslocar o destino, a
            // encomenda, o abrigo nem bloquear a aproximação do duelo.
            var marquise = CostaEntregaOrla.Marquise;
            var coleta = CostaEntregaOrla.Coleta + new Vector3(0,1.45f,.68f);
            art.BatchDecoration(coleta,new(1.98f,.393f,.109f),Marinho);
            for(int s=-1; s<=1; s+=2)
                art.BatchDecoration(new(coleta.x+s*.795f,(marquise.y+coleta.y)*.5f,coleta.z),
                    new(.046f,marquise.y-coleta.y,.056f),Zinco);
            var placa = CostaEntregaOrla.Destino + new Vector3(0,1.5f,.881f);
            art.BatchDecoration(placa,new(2.48f,.44f,.115f),Marinho);
            for(int s=-1; s<=1; s+=2)
                art.Box("Apoio da placa de entrega",placa+new Vector3(s*1.08f,-.71f,0),new(.073f,1.42f,.073f),Zinco,true);
            // A primeira saliência apoia a seta pelo fundo, nas costas da placa.
            var seta = CostaEntregaOrla.PontosSeguros[2] + new Vector3(-2.25f,.51f,-2.165f);
            art.BatchDecoration(seta,new(2.28f,.404f,.12f),Marinho);
            art.BatchDecoration(seta+new Vector3(0,-.315f,.101f),new(.11f,.64f,.116f),Zinco);
        }

        // Vidro quebrável (-.1475..-.0925), cortina de tecido, expositor e
        // fundo de loja, todos dentro do vão sobre o peitoril de 44 cm.
        // A entrada, o claro da folha deslizante e o volume interno ficam livres.
        private void MontarVitrine(CostaInteriorPlan plano, float x, float vao, int lado)
        {
            if (plano == null || plano.Opens == plano.Closes) return;
            float z = plano.Front;
            float largura = vao*.76f;
            float folga = plano.Door == CostaInteriorPlan.EntranceDoor.Slide ?
                Mathf.Max(0, plano.DoorSpan*.5f + .12f - vao*.12f) : 0;
            largura -= folga+.025f;
            x += lado*folga*.5f;
            if (largura < 1) return;

            var persiana = art.Box("Persiana de horário • " + plano.Purpose,
                new(x,1.644f,z-.061f),new(largura,1.325f,.032f),
                Marinho, bake:false,finish:HarborBlockout.Finish.Tecido);
            VenueLighting.RegistrarVitrine(plano,persiana);
            art.BatchDecoration(new(x,2.347f,z-.046f),new(largura,.112f,.078f),Zinco);
            art.BatchDecoration(new(x,.975f,z+.061f),new(largura,.076f,.212f),Marinho);
            bool cafe = plano.Purpose == CostaInteriorPlan.Use.Restaurant;
            bool tela = plano.Entry == Electronics || plano.Purpose == CostaInteriorPlan.Use.Office;
            bool joias = plano.Entry == Jeweler;
            bool leve = RuaLeve;
            int quantidade = leve ? 2 : Mathf.Clamp((int)(largura / 1.04f), 2, 5);
            float modulo = largura / quantidade;
            // Os objetos ficam fora da linha das colunas. Peças altas ficam
            // nos extremos, mantendo a vista do interior através do vidro.
            for(int i=0;i<quantidade;i++)
            {
                float px = x + modulo*(i+.5f)-largura*.5f;
                float baseH = (i+(lado<0?1:0))%2==0 ? .135f : .225f;
                float topo = 1.013f + baseH;
                float pedestal = Mathf.Min(.76f,modulo*.74f);
                art.BatchDecoration(new(px,1.013f+baseH*.5f,z+.092f),new(pedestal,baseH,.19f),
                    cafe ? Argila : Stone);
                if (tela)
                {
                    art.BatchDecoration(new(px,topo+.06f,z+.104f),new(.091f,.134f,.059f),Marinho);
                    // Alterna widescreen e ultrawide; cada tela cabe no próprio vão.
                    bool larga = (i & 1) != 0;
                    float larguraDaTela = Mathf.Min(modulo * .74f, larga ? .75f : .68f);
                    float alturaDaTela = larguraDaTela * (larga ? 9f / 21f : 9f / 16f);
                    float centroDaTela = topo + .119f + alturaDaTela * .5f;
                    art.BatchDecoration(new(px, centroDaTela, z + .104f), new(larguraDaTela, alturaDaTela, .069f), Marinho);
                    art.BatchDecoration(new(px, centroDaTela, z + .062f),
                        new(larguraDaTela * .91f, alturaDaTela * .88f, .019f), larga ? Brisa : Glass);
                }
                else if (joias)
                {
                    art.BatchDecoration(new(px,topo+.06f,z+.087f),new(.35f,.122f,.158f),Marinho);
                    art.BatchDecoration(new(px,topo+.171f,z+.087f),new(.25f,.106f,.149f),Brass);
                    art.BatchDecoration(new(px,topo+.33f,z+.14f),new(.35f,.28f,.073f),Marinho);
                }
                else
                {
                    int volumes = cafe ? 3 : 2;
                    for (int j=0;j<volumes;j++)
                    {
                        float h = .196f + .107f*((i+j)%3);
                        float centro = px + .18f*(j-(volumes-1)*.5f);
                        art.BatchDecoration(new(centro,topo+h*.5f,z+.093f),new(.15f,h,.13f),
                            j==0 ? Terracotta : j==1 ? Brisa : Brass);
                        if (!leve)
                            art.BatchDecoration(new(centro,topo+h*.635f,z+.024f),new(.136f,.072f,.017f),LinenSign,fine:true);
                    }
                }
            }
        }

        // Composição por quadra, não por quadro. As fachadas comerciais
        // ganham quatro ritmos de construção, independentemente da sua tinta.
        internal static int PartidoDaQuadra(Vector3 centro, int bairro)
        {
            int corredor = Mathf.FloorToInt((centro.x + 152f) / (bairro < 0 ? 43f : 32f));
            int face = Mathf.FloorToInt((centro.z + 17f) / (bairro < 0 ? 47f : 68f));
            return (corredor + 3*face + bairro + 1) & 3;
        }

        private void ComporEdificio(Vector3 centro, float largura, float fundo, float altura, int bairro, bool leve)
        {
            int partido = PartidoDaQuadra(centro,bairro);
            float frente = centro.z - fundo*.5f;
            float baseAlta = Mathf.Min(altura - .65f, 4.04f);
            float h = altura-baseAlta;
            Color tinta = bairro switch { 0 => AzulCalado, 1 => Zinco, 2 => Brisa, _ => partido<2 ? Argila : Brisa };
            // Onde o bairro já recebeu pórtico, toldo e neon, os novos relevos
            // aparecem nas empenas cegas em vez de tapar o letreiro existente.
            for(int s=-1; s<=1;s+=2)
            {
                float x = centro.x + s*(largura*.5f+.039f);
                if (partido == 0)
                {
                    int nervuras = leve ? 2 : 4;
                    for (int i=0;i<nervuras;i++)
                        art.BatchDecoration(new(x,baseAlta+h*.5f,frente+fundo*(.17f+.66f*i/(nervuras-1))),
                            new(.21f,h,.24f),tinta);
                }
                else if (partido == 1)
                {
                    for(int i=0;i<(leve?1:2);i++)
                        art.BatchDecoration(new(x,altura-.43f-i*.34f,centro.z),new(.32f,.137f,fundo+.08f),Stone);
                }
                else if (partido == 2)
                {
                    art.BatchDecoration(new(x,baseAlta+h*.5f,frente+fundo*.7f),new(.134f,h,fundo*.31f),tinta);
                    if (!leve)
                        for(int j=0;j<4;j++)
                            art.BatchDecoration(new(x+s*.089f,baseAlta+h*.5f,frente+fundo*(.6f+.066f*j)),
                                new(.07f,h,.08f),LinenSign);
                }
                else
                {
                    int andares = Mathf.Max(1,Mathf.FloorToInt(h/CostaInteriorPlan.Rise));
                    for(int j=0; j<andares; j+=leve?2:1)
                    {
                        float y=baseAlta+h*(j+.5f)/andares;
                        art.BatchDecoration(new(x,y,centro.z),new(.116f,1.06f,fundo*.64f),Glass);
                        art.BatchDecoration(new(x+s*.079f,y+.55f,centro.z),new(.276f,.116f,fundo*.7f),Stone);
                    }
                }
            }
            if (bairro == -1)
            {
                // As abas laterais emolduram, sem cruzar as venezianas da sacada.
                for(int s=-1;s<=1;s+=2)
                    art.BatchDecoration(new(centro.x+s*(largura*.5f-.187f),baseAlta+h*.5f,frente-.049f),
                        new(.217f,h,.143f),tinta);
                art.BatchDecoration(new(centro.x,altura-.136f,frente-.102f),new(largura,.16f,.271f),tinta);
            }
            // Recinto de serviço ou pátio ventilado no terço de trás. Reserva
            // o centro para os itens de Santa Luz (incluindo a torre d'água).
            if (centro.x == -140 && centro.z == 65) return;
            float piso = altura+.28f;
            float borda = centro.z+fundo*.5f-.22f;
            float centroX = centro.x+largura*.19f;
            float comprimento = Mathf.Min(4.14f,largura*.46f);
            art.BatchDecoration(new(centro.x,piso+.176f,borda),new(largura,.371f,.204f),Stone);
            if (partido is 0 or 2)
            {
                float alturaDoPoco = partido==0 ? 1.42f : 1.96f;
                art.BatchDecoration(new(centroX,piso+alturaDoPoco*.5f,borda-1.204f),
                    new(comprimento,alturaDoPoco,1.809f),tinta);
                art.BatchDecoration(new(centroX,piso+alturaDoPoco,borda-1.204f),new(comprimento+.28f,.135f,2.1f),Stone);
                if (!leve)
                    for (int j=0;j<3;j++)
                        art.BatchDecoration(new(centroX,piso+alturaDoPoco*.42f+j*.148f,borda-2.141f),
                            new(comprimento*.67f,.069f,.109f),Marinho);
            }
            else
            {
                art.BatchDecoration(new(centroX,piso+.022f,borda-1.42f),new(comprimento,.058f,2.37f),Argila);
                for (int s=-1; s<=1; s+=2)
                {
                    art.BatchDecoration(new(centroX+(comprimento*.5f-.11f)*s,piso+.23f,borda-1.42f),
                        new(.226f,.41f,2.366f),Stone);
                    art.BatchDecoration(new(centroX+(comprimento*.5f-.11f)*s,piso+.495f,borda-1.42f),
                        new(.19f,.15f,2.31f),Musgo);
                }
            }
        }

        // Uma vista em degraus: tecido baixo de Maré Baixa, dois marcos
        // enquadrando a chegada da rodovia, declive até o parque. Só a fileira
        // sem acesso na z=158 muda, nunca os telhados de missões e parkour.
        internal static float PerfilDaAvenida(int lote)
        {
            int andares = lote switch
            {
                0 => 2,
                2 => 3,
                3 => 4,
                5 => 5,
                8 => 6,
                9 => 4,
                10 => 3,
                _ => 2
            };
            return andares*CostaInteriorPlan.Rise + .75f;
        }

        private void PortalDaRodovia(string nome, float z, Color tinta, bool volta=false)
        {
            const float altura = 5.52f;
            for (int s=-1; s<=1; s+=2)
            {
                float x = HighwayX + 9.53f*s;
                // Peças sólidas registradas no NavMesh antes de FinishDecoration.
                // A saia mais larga acaba a 66 cm e não vira um muro entre as pistas.
                const float basePilar = .66f;
                art.Box("Pilar rodoviário",new(x,(altura+basePilar)*.5f,z),
                    new(.214f,altura-basePilar,.235f),Zinco,solid:true);
                art.Box("Sapata rodoviária",new(x,basePilar*.5f,z),
                    new(.462f,basePilar,.461f),Pavement,solid:true);
                art.BatchDecoration(new(x,altura-.24f,z),new(.519f,.255f,.413f),Marinho);
            }
            art.BatchDecoration(new(HighwayX,altura,z),new(19.4f,.269f,.244f),Zinco);
            art.BatchDecoration(new(HighwayX,altura+.073f,z),new(8.84f,.94f,.311f),Marinho);
            art.BatchDecoration(new(HighwayX,altura-.413f,z),new(9.18f,.086f,.352f),tinta);
            art.Sign(nome,new(HighwayX,altura+.051f,z+(volta ? .182f : -.182f)),.28f,LinenSign,volta?180:0);
        }

        // Canteiros deliberadamente na borda *interna* da calçada; existe
        // faixa contínua para pedestre entre a guia e a terra. O hash visual
        // varia copa e inclinação, não a distância à pista.
        private static readonly float[] SombraDoMercado = { -146,-139,-132,-115,-109,-105,-97,-91,-86 };
        private readonly struct Roseta
        {
            internal readonly Vector2 Pe;
            internal readonly float Giro;
            internal readonly Vector3 Porte;

            internal Roseta(Vector2 pe, float giro, Vector3 porte) => (Pe,Giro,Porte) = (pe,giro,porte);
        }
        private readonly struct CanteiroCosteiro
        {
            internal readonly float Z, GiroDaCopa, PorteDaCopa, InclinacaoDaCopa;
            internal readonly Roseta Frente, Fundo;

            internal CanteiroCosteiro(float z, float giro, float porte, float inclinacao, Roseta frente, Roseta fundo) =>
                (Z,GiroDaCopa,PorteDaCopa,InclinacaoDaCopa,Frente,Fundo) = (z,giro,porte,inclinacao,frente,fundo);
        }
        private static readonly CanteiroCosteiro[] CanteirosDaOrla =
        {
            // Alternar coroas fechadas e abertas na chegada da Linha 02.
            new(38.5f, -16f, .90f, -8f,
                new(new(.09f,-.49f),23f,new(.81f,1.18f,.77f)),
                new(new(-.13f,.52f),192f,new(.63f,.78f,.71f))),
            new(44f, 23f, 1.12f, 8.5f,
                new(new(.048f,-.54f),118f,new(.98f,.83f,1.09f)),
                new(new(.12f,.56f),42f,new(.82f,1.08f,.76f))),
            new(53f, 45f, .96f, -5f,
                new(new(.14f,-.51f),254f,new(.76f,1.23f,.83f)),
                new(new(-.12f,.55f),339f,new(.71f,.89f,.79f))),
            new(60.6f, -25f, 1.07f, 7f,
                new(new(-.05f,-.51f),162f,new(.96f,.87f,1.15f)),
                new(new(.09f,.60f),286f,new(.75f,.95f,.80f))),
            new(67.1f, 18f, .935f, -7.5f,
                new(new(.06f,-.56f),312f,new(.84f,1.13f,.92f)),
                new(new(-.125f,.52f),71f,new(.74f,.79f,.86f))),
        };
        private static readonly float[] ArvoresOeste = { 95.2f,108.7f,114.1f,128.6f };
        private static readonly float[] ArvoresLeste = { 95.8f,117.6f,129f,133.3f,138.1f };

        // Trechos sem pista contínua: o bloco oeste do reservatório,
        // a antiga transversa sob os lotes e a praça da roda-gigante.
        // Mapa, passagens e pintura usam o mesmo recorte, sem mover destinos.
        private static bool PintarTravessa(float x, float z)
        {
            if (z == 76f) return x >= -128f;
            if (z != 123f) return true;
            return x >= -128 && x <= -79 || x >= -30 && x <= 18;
        }

        private void PlantarJuntoAoMercado()
        {
            for (int i=0; i<SombraDoMercado.Length; i++)
            {
                Vector3 p = new(SombraDoMercado[i],0,37.15f);
                // Os dois trechos deixam a avenida -123 e suas esquinas livres.
                art.BatchDecoration(p+Vector3.up*.042f,new(2.28f,.084f,1.58f),Pavement);
                art.BatchDecoration(p+Vector3.up*.084f,new(2.04f,.043f,1.35f),Musgo);
                Tree(p + Vector3.up*.089f);
            }
            for(int i=0;i<CanteirosDaOrla.Length;i++)
            {
                var canteiro = CanteirosDaOrla[i];
                Vector3 p = new(24.45f,.10f,canteiro.Z);
                const float meioDaTerra = .085f, espessuraDaTerra = .025f;
                art.BatchDecoration(p+Vector3.up*.037f,new(.91f,.088f,2.04f),Stone);
                art.BatchDecoration(p+Vector3.up*meioDaTerra,new(.763f,espessuraDaTerra,1.878f),Musgo);
                Palm(p + Vector3.up*.083f,litoral:true,
                    canteiro.GiroDaCopa,canteiro.PorteDaCopa,canteiro.InclinacaoDaCopa);
                Plantar(canteiro.Frente,i);
                if (!RuaLeve)
                    Plantar(canteiro.Fundo,i+1);

                void Plantar(Roseta roseta, int variante) =>
                    art.Restinga(p+new Vector3(roseta.Pe.x,meioDaTerra+espessuraDaTerra*.5f,roseta.Pe.y),
                        variante,roseta.Giro,roseta.Porte);
            }
        }

        private void PlantarNoParque(int lado)
        {
            var fileira = lado < 0 ? ArvoresOeste : ArvoresLeste;
            float x = lado < 0 ? 31.24f : 61.42f;
            foreach(float z in fileira)
                Tree(new(x,.043f,z));
        }

        private void ApoiosDoDeck(Color madeira)
        {
            foreach(float z in new[]{276.48f,279.95f})
            {
                float y = .21f + CostaEscalaHumana.Assento;
                // O tampo bloqueia a passagem; os pés não precisam de três contatos.
                art.Box("Banco do mirante",new(56.3f,y-.054f,z),new(1.86f,.108f,.46f),madeira,true);
                for(int lado=-1; lado<=1; lado+=2)
                    art.BatchDecoration(new(56.3f+lado*.727f,.38f,z),new(.104f,.357f,.389f),Marinho);
            }
            for(int s=-1; s<=1; s+=2)
                art.Box("Suporte da placa do mirante",new(53.32f+s*1.415f,1.245f,280.771f),
                    new(.107f,2.1f,.102f),madeira,true);
        }
    }
}

