using System;

namespace CostaLivre
{
    internal static class CostaHeistConsequences
    {
        [Serializable] internal struct Estado
        {
            public int concluidos, furtivos, forcados, falhas, rotas;
        }

        internal static Estado Aplicar(Estado anterior, int efeito)
        {
            // 4/5 = devolução discreta/acelerada; 6/7 = desvio nas duas abordagens.
            // Os bits permanecem idempotentes mesmo depois de repetir o contrato.
            if (efeito is >= 4 and <= 7)
            {
                anterior.rotas |= efeito < 6 ? 4 : 8;
                efeito = (efeito & 1) + 1;
            }
            if (efeito is 1 or 2)
            {
                anterior.concluidos = Math.Min(1000000, anterior.concluidos + 1);
                if (efeito == 1) anterior.furtivos = Math.Min(1000000, anterior.furtivos + 1);
                else anterior.forcados = Math.Min(1000000, anterior.forcados + 1);
                anterior.rotas |= 1 << (efeito - 1);
            }
            else if (efeito == 3) anterior.falhas = Math.Min(1000000, anterior.falhas + 1);
            return anterior;
        }

        internal static int Efeito(CostaHeistRun plano)
        {
            int abordagem = plano.abordagem == CostaHeistPlan.Abordagem.Furtiva ? 0 : 1;
            return plano.alvo == 3 ? 4 + 2 * plano.rota + abordagem : 1 + abordagem;
        }

        internal static int ValorDeVenda(Estado estado, int valor) => valor <= 0 ? 0 :
            (int)Math.Min(int.MaxValue, (long)valor + (estado.furtivos > 0 ? valor / 10 : 0) +
                ((estado.rotas & 4) != 0 ? valor / 20 : 0));
    }

    [Serializable]
    internal sealed class CostaHeistReceipt
    {
        public string run, beneficiario;
        public int valor, efeito;
        public bool pago;
        internal CostaHeistReceipt Copiar() => (CostaHeistReceipt)MemberwiseClone();
        internal bool Valido() => !string.IsNullOrEmpty(run) && run.Length <= 100 && !string.IsNullOrEmpty(beneficiario) &&
            beneficiario.Length <= 512 && valor is >= 0 and <= 1000000000 && efeito is >= 0 and <= 7;

        internal static bool Acrescentar(CostaHeistReceipt[] atual, CostaHeistReceipt[] pedidos, out CostaHeistReceipt[] novo)
        {
            novo = atual;
            var lista = new System.Collections.Generic.List<CostaHeistReceipt>(atual ?? Array.Empty<CostaHeistReceipt>());
            foreach (var pedido in pedidos)
            {
                if (pedido?.Valido() != true) return false;
                var previo = lista.Find(r => r.run == pedido.run && r.beneficiario == pedido.beneficiario);
                if (previo != null)
                {
                    if (previo.valor != pedido.valor || previo.efeito != pedido.efeito) return false;
                }
                else lista.Add(pedido.Copiar());
            }
            novo = lista.ToArray();
            return true;
        }
    }
}
