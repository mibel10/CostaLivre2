using System;
using static CostaLivre.CostaOpticaPerfil;
using static CostaLivre.CostaClimaVisual;

int testes = 0;
void Check(bool ok, string id)
{
    testes++;
    if (!ok) throw new InvalidOperationException(id);
}
var todos = Efeitos.Pocas | Efeitos.Vidros | Efeitos.Calor | Efeitos.Agua;
Efeitos P(bool ativo=true, bool desktop=true, bool inteira=true, int sm=50, int ram=8192,
    int vram=4096, int preset=4, int pressao=0, bool agua=true, bool poca=true, bool vidro=true, bool calor=true)
    => Escolher(ativo, desktop, inteira, sm, ram, vram, preset, pressao, agua, poca, vidro, calor);

Check(P() == todos, "Ultra desktop saudável");
Check(P(preset: 3) == (Efeitos.Agua | Efeitos.Vidros), "Alto sem o novo SSR ou calor");
Check(P(pressao: 1) == (Efeitos.Agua | Efeitos.Vidros), "Pressão leve elimina SSR e calor");
foreach (var p in new[] { P(ativo:false), P(desktop:false), P(inteira:false), P(sm:44),
    P(ram:4096), P(vram:2999), P(pressao:2), P(preset:2),
    P(agua:false, poca:false, vidro:false, calor:false) })
    Check(p == Efeitos.Nenhum, "Fallback sem leitura da câmera");
for (int i=0; i<16; i++)
    Check(P(agua:(i&8)!=0, poca:(i&1)!=0, vidro:(i&2)!=0, calor:(i&4)!=0) == (Efeitos)i,
        $"Máscara de recursos independente {i}");
Check(CostaProxima(25,1,-61) && CostaProxima(178,45,60) && CostaProxima(50,2,270), "Principais praias e ilha");
Check(!CostaProxima(127,9,550) && !CostaProxima(25,48,-61) && !CostaProxima(25,-2,-61), "Longe ou fora da altura óptica");
Check(PocaProxima(63,3,116) && PocaProxima(-18,4,75) && !PocaProxima(-18,40,75) &&
    !PocaProxima(-90,3,-32), "Somente próximas a poças existentes");
for (int q=0; q<4; q++)
    for (int p=0; p<7; p++)
    {
        int alto = NitidezDaPista(q, p, false), leve = NitidezDaPista(q, p, true);
        Check(amostra(alto) && amostra(leve) && leve <= alto && leve <= 2,
            $"Amostras limitadas por perfil q={q}, p={p}");
        if (p>0)
            Check(alto <= NitidezDaPista(q,p-1,false) && leve <= NitidezDaPista(q,p-1,true),
                "Aumento de pressão não piora custo");
        if (q>0)
            Check(alto >= NitidezDaPista(q-1,p,false) && leve >= NitidezDaPista(q-1,p,true),
                "Nível de textura só aumenta ou mantém a nitidez");
    }
// Percorrer as bordas em passos de 1 cm. Além dos limites absolutos,
// procurar saltos em travessias de carro e órbitas da câmera de foto.
void Travessia(Func<float, float> curva, float inicio, float fim, float maximoPorCm, string id)
{
    Check(curva(inicio) == 1f && curva(fim) == 0f, id);
    float anterior = curva(inicio);
    int passos = (int)MathF.Ceiling(MathF.Abs(fim - inicio) * 100f);
    for (int i = 1; i <= passos; ++i)
    {
        float atual = curva(inicio + (fim - inicio) * i / passos);
        Check(atual >= 0f && atual <= anterior && anterior - atual <= maximoPorCm, id);
        anterior = atual;
    }
}
Check(Miragem(1f, 0f, .45f, 0f) > .45f && Miragem(1f, 0f, .57f, 0f) < .01f &&
    Miragem(1f, 0f, .58f, 0f) == 0f, "calor extinto antes de desligar a miragem");
Travessia(d => PesoDaBruma(d*d, true), 83f, 115f, .00053f, "marina");
Travessia(d => PesoDaBruma(d*d, false), 63f, 95f, .00053f, "túnel");
Travessia(x => PesoDoAsfalto(x, 0f, 1f), 14f, 19f, .0031f, "pista leste");
Travessia(z => PesoDoAsfalto(0f, z, 1f), -13f, -18f, .0031f, "pista sul");
Travessia(y => PesoDoAsfalto(0f, 0f, y), 2.5f, 5f, .0042f, "pista vista de cima");
Travessia(d => PesoDoEscape(d*d, -d, 2f), 2.5f, 1.5f, .016f, "cabine");
Travessia(d => PesoDoEscape(d*d, -d, 2f), 12f, 16f, .004f, "câmera distante");
Travessia(x => PesoDoEscape(16f, x, 2f), -1.5f, -.30f, .013f, "câmera lateral");
Travessia(y => PesoDoEscape(16f, -3f, y), 4.5f, 6f, .011f, "câmera alta");
Check(PesoDoAsfalto(-16.5f, 15.5f, 1f) == .5f &&
    PesoDoAsfalto(-19f, 17f, 1f) == 0 && PesoDoAsfalto(0, 18f, 1f) == 0, "cantos da laje");
foreach (float invalido in new[]{float.NaN, float.PositiveInfinity, float.NegativeInfinity})
    Check(PesoDaBruma(invalido, false) == 0f && PesoDoAsfalto(invalido, 0, 1) == 0f &&
        PesoDoEscape(16f, invalido, 1f) == 0f, "câmera inválida");
float acumulado = 0f;
long antes = GC.GetAllocatedBytesForCurrentThread();
for (int i = 0; i < 60000; i++)
{
    float d = (i % 1200) * .1f;
    acumulado += PesoDaBruma(d*d, (i & 1) == 0) + PesoDoAsfalto(d, 0f, 1f) + PesoDoEscape(d*d, -d, 2f);
}
long alocados = GC.GetAllocatedBytesForCurrentThread() - antes;
Check(alocados == 0 && acumulado > 0f, "pesos ópticos sem alocação gerenciada");
Console.WriteLine($"Óptica costeira: 60000 amostras de três pesos; {alocados} B alocados.");
Console.WriteLine($"{testes} verificações do perfil óptico. Renderização no Unity não foi exercitada.");
static bool amostra(int n) => n is 1 or 2 or 4 or 8 or 12;
