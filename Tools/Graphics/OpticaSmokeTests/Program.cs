using System;
using static CostaLivre.CostaOpticaPerfil;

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
Console.WriteLine($"{testes} verificações do perfil óptico. Renderização no Unity não foi exercitada.");
static bool amostra(int n) => n is 1 or 2 or 4 or 8 or 12;
