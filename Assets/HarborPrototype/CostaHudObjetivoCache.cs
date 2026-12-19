namespace CostaLivre
{
    // Os números só mudam em segundos ou checkpoints. O IMGUI pede a
    // mesma frase várias vezes sem mudança de estado.
    internal struct CostaHudObjetivoCache
    {
        internal enum Modo { Ar, Carga, Parkour, Votacao }
        private (Modo, string, int, int, bool) chave;
        private string texto;

        internal string Texto(Modo modo, int n, bool pt, string nome = null, int total = 0)
        {
            var atual = (modo, nome, n, total, pt);
            if (texto != null && chave == atual) return texto;
            chave = atual;
            texto = modo switch
            {
                Modo.Ar => pt ? $"Ar {n} s · Pular sobe · Rolar desce" : $"Air {n}s · Jump up · Roll down",
                Modo.Carga => pt ? $"Carga valiosa · {nome ?? "Recolher"} · {n}s" : $"Valuable cargo · {nome ?? "Collect"} · {n}s",
                Modo.Parkour => $"{nome} · {n}/{total}",
                _ => pt ? $"Caos · Vote em Multiplayer ({n}s)" : $"Chaos · Vote in Multiplayer ({n}s)"
            };
            return texto;
        }
    }
}
