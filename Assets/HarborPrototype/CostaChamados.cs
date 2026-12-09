using System;

namespace CostaLivre
{
    internal sealed class CostaChamados
    {
        internal enum Tipo { Entrega, Resgate, Perseguicao, Investigacao, Corrida, Protecao }
        internal enum Resposta { Nenhuma, ConsumiuAcao, MudouEtapa, Pagamento, Falhou }
        internal Tipo Trabalho { get; private set; }
        internal int Etapa { get; private set; }
        internal bool Ativo { get; private set; }
        internal bool Pagar { get; private set; }
        internal float Segundos { get; private set; }
        internal float RotaMovel { get; private set; }
        internal float Protegido { get; private set; }
        internal bool Perigo => Trabalho == Tipo.Protecao && Ativo && !Pagar && RotaMovel is > .34f and < .43f;
        internal bool Volante => Trabalho is Tipo.Resgate or Tipo.Perseguicao or Tipo.Corrida;
        internal bool Movel => Trabalho is Tipo.Perseguicao or Tipo.Protecao;
        internal int TotalDePontos => Trabalho is Tipo.Corrida or Tipo.Investigacao ? 3 : 2;
        private float manter;
        internal static int Proximo(int anterior, uint semente, int deslocamento) =>
            (Math.Max(0, anterior + 1) + (int)(semente % 5) + deslocamento) % 6;

        internal void Iniciar(Tipo tipo, float metros)
        {
            Trabalho = tipo;
            Ativo = true;
            Pagar = false;
            Etapa = 0;
            manter = RotaMovel = 0;
            Protegido = 1;
            Segundos = tipo switch
            {
                Tipo.Perseguicao => Math.Clamp(32f + metros * .12f, 40f, 65f),
                Tipo.Corrida => Math.Clamp(20f + metros * .32f, 33f, 72f),
                _ => Math.Clamp(54f + metros * .50f, 70f, 135f)
            };
        }

        internal Resposta Passar(float dt, float distancia, bool mesmoMotorista, float velocidade, bool usar)
        {
            if (!Ativo || !float.IsFinite(dt) || !float.IsFinite(distancia) || !float.IsFinite(velocidade))
                return Resposta.Nenhuma;
            if (Pagar) return Resposta.Pagamento;
            dt = Math.Clamp(dt, 0, .25f);
            Segundos = Math.Max(0, Segundos - dt);
            if (Segundos == 0) { Cancelar(); return Resposta.Falhou; }
            if (Trabalho == Tipo.Perseguicao)
            {
                RotaMovel = Math.Clamp(RotaMovel + dt / 24f, 0, 1);
                manter = mesmoMotorista && distancia <= 9 && velocidade <= 15 ? manter + dt : Math.Max(0, manter - dt * 1.5f);
                if (manter >= 2.1f) return Concluir();
                if (RotaMovel >= 1) { Cancelar(); return Resposta.Falhou; }
                return Resposta.Nenhuma;
            }
            if (Trabalho == Tipo.Protecao)
            {
                if (Perigo)
                {
                    if (distancia <= 4.2f && usar) { RotaMovel = .44f; return Resposta.ConsumiuAcao; }
                    Protegido -= dt / (distancia < 7f ? 17f : 7f);
                }
                else if (distancia <= 6.5f) RotaMovel = Math.Clamp(RotaMovel + dt / 32f, 0, 1);
                else if (distancia > 15f) Protegido -= dt / 21f;
                if (Protegido <= 0) { Cancelar(); return Resposta.Falhou; }
                return RotaMovel >= 1 ? Concluir() : Resposta.Nenhuma;
            }
            if (distancia > (Trabalho == Tipo.Corrida ? 6f : 3.5f)) return Resposta.Nenhuma;
            if (Volante && (!mesmoMotorista || Trabalho != Tipo.Corrida && velocidade > 1.8f))
                return Resposta.Nenhuma;
            if (Trabalho != Tipo.Corrida && !usar) return Resposta.Nenhuma;
            if (++Etapa == TotalDePontos) return Concluir();
            return Resposta.MudouEtapa;
        }

        private Resposta Concluir()
        {
            Pagar = true;
            return Resposta.Pagamento;
        }

        internal int Premio(int distancia) => Math.Clamp(160 + distancia * 2 + (int)Trabalho * 18 + (int)Segundos, 180, 800);
        internal void Cancelar() { Ativo = Pagar = false; }
    }
}
