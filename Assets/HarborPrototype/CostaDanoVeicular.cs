using System;

namespace CostaLivre
{
    internal static class CostaDanoVeicular
    {
        // Preserva o teto por colisão, mas dá mais peso às batidas fortes.
        // A curvatura evita amassado de carro inteiro após alguns toques leves.
        internal static float Incremento(float intensidade, float fatorBlindagem)
        {
            if (!float.IsFinite(intensidade) || !float.IsFinite(fatorBlindagem) ||
                intensidade <= 3.5f || fatorBlindagem <= 0f) return 0f;
            float t = Math.Clamp((intensidade - 3.5f) / (27f - 3.5f), 0f, 1f);
            return .66f * Math.Min(1f, fatorBlindagem) * t * (.54f + .46f * t);
        }

        internal static int LadoDaAvaria(int existente, int novo, float danoAnterior, float incremento)
        {
            existente = Math.Clamp(existente, -1, 1);
            novo = Math.Clamp(novo, -1, 1);
            if (!(incremento > 0f) || !float.IsFinite(incremento) || !float.IsFinite(danoAnterior))
                return existente;
            // Impactos sem lado (por exemplo, pouso) não apagam um vinco
            // localizado a menos que dominem a avaria já visível.
            float minimo = danoAnterior * (novo == 0 ? .66f : .42f);
            return incremento >= minimo ? novo : existente;
        }

        internal enum TipoDeAvaria { Nenhuma,Frente,Tras,Ambas,Pneu,Vidro }

        // O HUD mostra o que de fato mudou, não inventa a causa de uma avaria.
        // Um carro encontrado já danificado ou uma troca de motorista é base,
        // não ocorrência nova. Limiar de 5 pontos evita spam de raspadas.
        internal struct AvariaObservada
        {
            private bool valido;
            private float frente,tras;
            private int pneus,vidros;
            internal (TipoDeAvaria Tipo,int Frente,int Tras) Ler(float f,float t,int p,int v)
            {
                if(!float.IsFinite(f)||!float.IsFinite(t)||f<0f||f>1f||t<0f||t>1f||
                    (uint)p>15u||(uint)v>15u)
                {
                    this=default;return default;
                }
                int df=valido?(int)MathF.Round(Math.Max(0f,f-frente)*100f):0;
                int dt=valido?(int)MathF.Round(Math.Max(0f,t-tras)*100f):0;
                bool pneu=valido&&(p&~pneus)!=0,vidro=valido&&(v&~vidros)!=0;
                valido=true;frente=f;tras=t;pneus=p;vidros=v;
                TipoDeAvaria tipo=pneu?TipoDeAvaria.Pneu:vidro?TipoDeAvaria.Vidro:
                    df>=5&&dt>=5?TipoDeAvaria.Ambas:df>=5?TipoDeAvaria.Frente:dt>=5?TipoDeAvaria.Tras:TipoDeAvaria.Nenhuma;
                return (tipo,df,dt);
            }
        }

        // Primeiro estado de uma fatia não é evento de explosão. O destroço
        // segue visível e fumegando; somente transição observada toca efeito.
        // A existência do efeito é distinta do estado de dano. Uma
        // reconstrução visual não pode consumir combustível nem repetir explosão.
        internal static bool ReporVisualDoIncendio(bool fogo,bool destroco,bool existe,bool ativo)=>
            (fogo||destroco)&&(!existe||!ativo);

        internal static bool ExplosaoAoApresentar(bool destroco,bool historico,bool jaApresentada)=>
            destroco&&!historico&&!jaApresentada;

        internal static bool PainelDeFuligem(string nome)=>nome is
            "Sculpted body" or "Wedge body" or "Roof" or "Swept roof" or "Roof ivory" or
            "Door skin" or "Tank and fairing" or "Deformable front trim" or "Deformable rear trim" or "Body stripe";

        internal const float AvisoDeIncendioSegundos = 5f;
        internal const int MaxDanoAoEvacuar = 30;

        // Zero significa relógio não observado (réplica online, ou valor
        // inválido). Nunca mostrar um prazo inventado a quem precisa sair.
        internal static int SegundosDeAviso(float restante, bool local) =>
            local && float.IsFinite(restante) && restante > 0f
                ? (int)Math.Ceiling(Math.Min(restante, AvisoDeIncendioSegundos)) : 0;

        // A origem visual do incêndio acompanha a extremidade mais avariada
        // do modelo fictício. Nenhum colisor ou intensidade muda.
        internal static float PosicaoVisualDoIncendio(bool moto,float frente,float tras)
        {
            if(moto)return .21f;
            if(!float.IsFinite(frente)||!float.IsFinite(tras))return 0f;
            return .8f*Math.Clamp((Math.Clamp(frente,0f,1f)-Math.Clamp(tras,0f,1f))*2f,-1f,1f);
        }

        // A fumaça de vans e veículos altos não fica escondida dentro da
        // cabine. O emissor de chamas permanece na posição da avaria.
        internal static float AlturaLocalDaFumaca(bool moto,float alturaDaCarroceria)
        {
            if(moto||!float.IsFinite(alturaDaCarroceria))return .34f;
            return Math.Clamp(alturaDaCarroceria-1.21f+.10f,.34f,2.5f);
        }

        // Apenas aparência fictícia do carro. Depois da perda total, a
        // fumaça fica mais visível e a chama diminui dentro do mesmo orçamento.
        internal static (int Limite, float Taxa, float Minimo, float Maximo) VisualDoIncendio(bool destroco, bool fumaca) =>
            fumaca ? (12, destroco ? 10f : 7f, destroco ? .42f : .36f, destroco ? .74f : .65f)
                   : (18, destroco ? 10f : 17f, .34f, .72f);

        // Regra comum de dano fictício: a primeira exposição de uma cabine
        // intacta quebra o vidro em vez de retirar vida ao ocupante.
        internal static bool CabineProtegePrimeiroImpacto(bool veiculo,bool moto,bool destroco,int vidro)=>
            veiculo&&!moto&&!destroco&&(vidro&7)==0;

        // O botão de saída continua explícito. Em perigo prevalece sobre
        // ações concorrentes do mesmo botão, sem auto-desembarcar nem
        // roubar entrada de controle suspenso ou animação já em andamento.
        internal static bool PriorizarSaidaDeIncendio(bool emChamas,bool controleAtivo,
            bool animacao,bool dedicado,bool contexto)=>emChamas&&controleAtivo&&!animacao&&(dedicado||contexto);

        internal static int DanoAoEvacuar(int vida) =>
            vida <= 1 ? 0 : Math.Min(MaxDanoAoEvacuar, vida - 1);

        // Amostra a proteção antes de avançar toda a frota. Uma cabine
        // destruída neste tick não torna a vítima exposta a outro destroço
        // só porque este ocupa um índice posterior na lista de carros.
        internal static bool ExpostoNoInicioDoTick(bool emVeiculo, bool moto) =>
            !emVeiculo || moto;

        internal static bool IncendioVizinhoAvisavel(float distancia2,float altura)=>
            float.IsFinite(distancia2)&&float.IsFinite(altura)&&distancia2>=0f&&distancia2<=100f&&Math.Abs(altura)<=3f;

        // Vários destroços podem mudar no mesmo frame. Use o maior impacto,
        // não a ordem dos índices da frota, e não replique a exposição após evacuar.
        internal static int MaiorDanoColateral(int acumulado,int novo)=>Math.Clamp(Math.Max(acumulado,novo),0,24);
        internal static int DanoColateralFinal(bool evacuou,int acumulado)=>evacuou?0:Math.Clamp(acumulado,0,24);

        internal static int DanoExpostoAoRedor(float distancia2, bool linhaLivre)
        {
            if (!linhaLivre || !(distancia2 >= 0f && distancia2 < 36f)) return 0;
            return (int)Math.Ceiling(24f * (1f - (float)Math.Sqrt(distancia2) / 6f));
        }

        // BoxCast já sobreposto pode devolver ponto zero mesmo com uma normal
        // oposta ao movimento. Ainda bloqueia o carro, mas não prova impacto.
        internal static bool ContatoConfirmado(float distancia, float pontoAoQuadrado) =>
            float.IsFinite(distancia) && float.IsFinite(pontoAoQuadrado) &&
            (distancia > .00001f || distancia >= 0f && pontoAoQuadrado >= .000001f);

        internal static bool Incendeia(float velocidadeNormal, float frente, float tras, int blindagem)
        {
            if (!float.IsFinite(velocidadeNormal) || !float.IsFinite(frente) || !float.IsFinite(tras))
                return false;
            blindagem = Math.Clamp(blindagem, 0, 3);
            float dano = Math.Max(frente, tras);
            return velocidadeNormal >= 36f + blindagem * 5f && dano >= .40f ||
                velocidadeNormal >= 25f + blindagem * 2f && dano >= .90f;
        }
    }
    internal enum FonteDanoSolo
    {
        Desconhecida,Seguranca,Invasao,Animal,Evacuacao,ExplosaoVizinha,
        Campanha,Patrulha,Bairro,Atropelamento,Moto,Queda,Prisao,Contrato
    }

    // Registra somente a perda efetiva de vida. Alterações de perfil,
    // tratamento e reinício não são dano. Não grava dados pessoais nem save.
    internal struct CostaUltimoDanoSolo
    {
        internal FonteDanoSolo Fonte{get;private set;}
        internal int Pontos{get;private set;}
        internal double Quando{get;private set;}
        internal int Aplicar(int vida,int dano,FonteDanoSolo fonte,double agora)
        {
            if(vida<=0||dano<=0)return Math.Max(0,vida);
            int perda=Math.Min(vida,dano);
            Fonte=fonte;Pontos=perda;Quando=agora;
            return vida-perda;
        }
        internal bool Recente(double agora,double prazo=3d)=>Pontos>0&&
            double.IsFinite(agora)&&double.IsFinite(Quando)&&agora>=Quando&&agora-Quando<=prazo;
        internal void Limpar()=>this=default;
    }
}
