using System;

namespace CostaLivre
{
    // Velocidade de saída alimenta o próximo quadro. Deslocamento é a integral, não
    // v(final) * dt: a área da aceleração não cresce quando a taxa de quadros cai.
    internal static class CostaLocomocao
    {
        internal readonly struct Passo
        {
            internal readonly float X, Z, Vx, Vz;
            internal Passo(float x, float z, float vx, float vz) => (X, Z, Vx, Vz) = (x, z, vx, vz);
        }

        internal static Passo Integrar(float vx, float vz, float alvoX, float alvoZ, float limite,
            float aceleracao, float dt, bool noPiso, bool freando, bool preciso)
        {
            if (!(limite > 0f && dt >= 0f && aceleracao > 0f) ||
                !float.IsFinite(vx + vz + alvoX + alvoZ + limite + aceleracao + dt)) return default;
            Limitar(ref vx, ref vz, limite);
            Limitar(ref alvoX, ref alvoZ, limite);
            float dx = alvoX - vx, dz = alvoZ - vz;
            float erro = MathF.Sqrt(dx * dx + dz * dz);
            if (dt <= 0f) return new Passo(0, 0, vx, vz);
            if (erro < .0001f) return new Passo(alvoX * dt, alvoZ * dt, alvoX, alvoZ);

            // O controle solta e inverte mais rápido do que acelera. A curva
            // serializada governa a fase limitada, inclusive no modo cooperativo.
            float resposta = !noPiso ? 6f : freando ? 25f : preciso ? 21f : 17f;
            if (noPiso)
                aceleracao = Math.Min(60f, aceleracao * (freando ? 1.18f : 1.10f));
            float linear = Math.Clamp(erro / aceleracao - 1f / resposta, 0f, dt);
            float residual = erro - aceleracao * linear;
            float fracao = (float)Math.Exp(-resposta * (dt - linear));
            float area = (erro - aceleracao * linear * .5f) * linear + residual * (1f - fracao) / resposta;
            float porPercorrer = Math.Clamp(area / erro, 0f, dt);
            float porCorrigir = Math.Clamp(residual * fracao / erro, 0f, 1f);
            vx = alvoX - dx * porCorrigir;
            vz = alvoZ - dz * porCorrigir;
            if (noPiso && alvoX == 0f && alvoZ == 0f && vx * vx + vz * vz < .0064f)
                vx = vz = 0f;
            return new Passo(alvoX * dt - dx * porPercorrer, alvoZ * dt - dz * porPercorrer, vx, vz);
        }

        // No solo, soltar a corrida não deve transformar todo o excesso de
        // velocidade em um tranco no mesmo quadro. O teto nunca concede
        // velocidade adicional: só deixa o integrador consumir a que já havia.
        internal static float TetoDaTransicao(float ritmo, float corrida, float atual, bool permitirInercia)
        {
            if (!permitirInercia || !float.IsFinite(corrida) || !float.IsFinite(atual))
                return ritmo;
            return Math.Max(ritmo, Math.Min(corrida, atual));
        }

        private static void Limitar(ref float x, ref float z, float teto)
        {
            float quadrado = x * x + z * z;
            if (quadrado <= teto * teto) return;
            float fator = teto / MathF.Sqrt(quadrado);
            x *= fator;
            z *= fator;
        }

        // Se uma parede ou outro competidor limitou o caminho, não armazene
        // impulso na direção bloqueada. A comparação usa a posição após Move.
        internal static bool Livre(float dx, float dz, float realX, float realZ)
        {
            float ex = dx - realX, ez = dz - realZ;
            return ex * ex + ez * ez <= 1e-8f + .0004f * (dx * dx + dz * dz);
        }

        // Integração balística sem o viés de Euler. A velocidade permanece em m/s;
        // o salto no Caos só muda a gravidade, nunca o teto de velocidade horizontal.
        internal static float Queda(ref float velocidade, float gravidade, float dt)
        {
            float deslocamento = (velocidade - .5f * gravidade * dt) * dt;
            velocidade -= gravidade * dt;
            return deslocamento;
        }

        internal static int Trechos(float distancia) =>
            Math.Clamp((int)Math.Ceiling(distancia / .29f), 1, 16);

        internal static bool Descer(float altura, float normalY, float limite) =>
            altura > .008f && altura <= limite && normalY >= .71f;

        internal static bool PodePular(float agora, float expira, float ultimoApoio, bool apoiado, bool bloqueado)
            => !bloqueado && agora < expira && (apoiado ||
                (ultimoApoio >= 0f && agora >= ultimoApoio && agora - ultimoApoio <= CostaFeelConfig.CoyoteTimeSegundos));

        internal struct SaltoLocal
        {
            private float pedido, apoio;
            private bool houveApoio;

            internal bool Consumir(float agora, bool pressionado, bool apoiado)
            {
                if (pressionado) pedido = agora + CostaFeelConfig.JumpBufferSegundos;
                if (apoiado)
                {
                    apoio = agora;
                    houveApoio = true;
                }
                if (!PodePular(agora, pedido, houveApoio ? apoio : -1f, apoiado, false)) return false;
                this = default;
                return true;
            }
        }

        internal struct Corrida
        {
            private bool automatica, recuperar;

            internal bool Ler(bool botao, bool analogico, float intensidade2, float folego)
            {
                if (!analogico || intensidade2 < .70f * .70f) automatica = false;
                else if (intensidade2 >= .91f * .91f) automatica = true;
                // Segurar o botão ao esgotar fôlego antes alternava entre
                // correr e parar assim que a primeira fração fosse recuperada.
                if (!automatica && !botao || folego >= 1.25f) recuperar = false;
                else if (folego <= 0f) recuperar = true;
                return !recuperar && (botao || automatica);
            }
        }

        // Toque de teclado iniciado e solto dentro da mesma atualização do Input
        // System. Não manter comandos antigos para o próximo quadro ou após pausa.
        internal struct Pulso
        {
            private float x, z;
            private int quadro;

            internal void Registrar(int frame, float lateral, float frente) =>
                (quadro, x, z) = (frame, lateral, frente);

            internal (float X, float Z) Ler(int frame, float lateral, float frente, bool toque)
            {
                if (!toque && quadro == frame && lateral == 0f && frente == 0f)
                    (lateral, frente) = (x, z);
                this = default;
                return float.IsFinite(lateral + frente) ? (lateral, frente) : default;
            }
        }
    }
}
