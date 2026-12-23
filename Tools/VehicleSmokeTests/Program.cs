using CostaLivre;
using C = CostaLivre.CostaConducao;

// Dados de produção para o ensaio geométrico no Blender, sem dependência de Unity.
if (args is ["--posturas", var arquivoDoEnsaio])
{
    using var saida = new StreamWriter(arquivoDoEnsaio);
    foreach (var modelo in new[] { "Carro", "StreetBike", "Cruiser", "Barra" })
    foreach (var roda in new[] { -35, -33, -28, -20, -14, -8, 0, 8, 14, 20, 28, 33, 35 })
    foreach (var carga in modelo == "Carro" ? new[] { -4f, 0f, 4f } : new[] { 0f })
    {
        var p = new CostaPoseDoPiloto(roda,carga,0f,10f,modelo != "Carro",modelo == "Cruiser",modelo != "Barra");
        saida.WriteLine(FormattableString.Invariant($"{modelo} {roda} {p.Flexao} {p.Giro} {p.Ombros}"));
    }
    return;
}

int checks = 0;
void Check(bool ok, string name)
{
    if (!ok) throw new Exception(name);
    ++checks;
}

foreach (int hz in new[] { 15, 30, 45, 60, 90, 120, 144 })
{
    float dt = 1f / hz;
    foreach (float duracao in new[] { .04f, .56f, .80f })
    {
        float restante = duracao, area = 0;
        for (int passo = 0; passo < hz; ++passo)
        {
            float k = C.ConsumirImpulso(ref restante, duracao, dt);
            Check(k is >= 0 and <= 1, "impulso limitado");
            area += k * dt;
        }
        Check(restante == 0f && Math.Abs(area - duracao / 3f) < .00001f, "impulso por tempo, não por quadro");
    }
    foreach (float rigidez in new[] { .8f, 1f, 1.39f })
    {
        float curso = 0f, v = 0f;
        for (int i = 0; i < hz * 2; ++i)
        {
            CostaMolaNumerica.Avancar(ref curso, ref v, i < hz ? .37f : 0f,
                i == hz ? .32f : dt, 115f * rigidez, 15f);
            Check(curso is >= -.19f and <= .25f && float.IsFinite(v), "amortecedor sem instabilidade");
        }
        Check(Math.Abs(curso) < .005f, "suspensão volta ao repouso");
    }
}
foreach (float giro in new[] { 0f, 10f, 45f, 91f, 145f })
foreach (float lateral in new[] { 3f, 8f, 12f })
for (int kmh = 0; kmh <= 300; kmh++)
{
    float velocidade = kmh / 3.6f;
    float saida = C.LimitarCurva(giro, velocidade, lateral, false);
    Check(saida >= 0 && saida <= giro && C.LimitarCurva(-giro, velocidade, lateral, false) == -saida, "esterço simétrico");
    Check(C.LimitarCurva(giro, velocidade, lateral, true) == giro, "derrapagem deliberada");
    if (kmh < 36) Check(saida == giro, "manobra em baixa");
    if (kmh > 130 && giro > 45f) Check(saida < giro, "proteção em alta");
    Check(C.IntervaloDoPiso(velocidade, true) >= C.IntervaloDoPiso(velocidade, false), "limite móvel");
}
foreach (float forca in new[] { -34f, -15f, 12f, 29f })
{
    float frente = C.Transferencia(1f, forca, 1f), tras = C.Transferencia(-1f, forca, 1f);
    Check(frente == -tras && Math.Abs(frente) <= .074f, "transferência por eixo");
    Check(Math.Sign(C.Arfagem(2f * (tras - frente), forca)) == -Math.Sign(forca), "nariz inclina no sentido correto");
    Check(C.ReservaLateral(forca, true, false) < C.ReservaLateral(0f, false, false), "frenagem consome reserva");
}
Check(C.Tracao(0f, .5f, .9f) == 1f && C.Tracao(19f, .5f, 1f) < C.Tracao(19f, 1f, 1f), "reserva de aceleração e piso");
Check(C.PerdaEmDeriva(22f, 1f, 1f) > C.PerdaEmDeriva(8f, 1f, 1f), "freio de mão dissipa energia");
foreach (float percurso in new[] { .001f, .05f, .45f, 4f, 28f })
foreach (float fracao in new[] { 0f, .03f, .5f, .9f, 1f })
{
    float contato = percurso * fracao, anterior = 1f;
    for (int n = 0; n <= 100; n++)
    {
        float incidencia = n / 100f, k = C.RetencaoNaParede(-incidencia);
        float restante = C.DesvioRestante(percurso, contato, k);
        Check(k >= 0 && k <= anterior && k == C.RetencaoNaParede(incidencia), "energia e simetria na parede");
        Check(contato + restante <= percurso + .00001f && restante >= 0f, "percurso não aumenta");
        if (n == 100 || fracao == 1) Check(restante == 0, "pare ou consuma o curso");
        if (n == 0 && fracao == 0) Check(restante == percurso, "deslize desde a parede");
        anterior = k;
    }
}
foreach (bool forte in new[] { false, true })
{
    byte anterior = 255;
    for (int i = 0; i < 20 * 60; i++)
    {
        float t = i / 60f;
        byte v = C.MarcaDoPneu(t, forte);
        Check(v <= anterior && (t < (forte ? 18f : 10f) || v == 0), "desaparecimento progressivo da marca");
        anterior = v;
    }
    Check(C.MarcaDoPneu(-1f, forte) == 0 && C.MarcaDoPneu(float.NaN, forte) == 0,
        "marca fora de validade");
    Check(C.MarcaDoPneu(1f, forte, 1f) == C.MarcaDoPneu(1f, forte) &&
        C.MarcaDoPneu(1f, forte, 0f) < C.MarcaDoPneu(1f, forte, .5f) &&
        C.MarcaDoPneu(1f, forte, .5f) < C.MarcaDoPneu(1f, forte, 1f) &&
        C.MarcaDoPneu(forte ? 18f : 10f, forte, 1f) == 0,
        "marca contínua compatível e monotônica");
}
foreach (float dt in new[] { .04f, .075f, .09f, .12f, .16f })
foreach (float speed in new[] { 5f, 15f, 41f, 60f, 77f })
{
    float normal = dt * speed;
    Check(C.EmendarPneu(dt, normal * normal, speed) && !C.EmendarPneu(dt, 80f * 80f, speed),
        "curva válida sem linha após teleporte");
}
Check(!C.EmendarPneu(.2f, 1f, 50f) && !C.EmendarPneu(.05f, 0f, 10f) &&
    !C.EmendarPneu(.11f, float.NaN, 12f), "marca após interrupção ou sem distância");
void VerificarAro(float raio, float face, bool direita)
{
    var (p, f) = CostaAroDistante.Perfil(raio, face, direita);
    Check(p.Length == 50 && f.Length == 192, "limite de geometria do aro");
    System.Numerics.Vector3 P(int i) => new(p[i].X, p[i].Y, p[i].Z);
    for (int k = 0; k < f.Length; k += 3)
    {
        var a = P(f[k]); var b = P(f[k+1]); var c = P(f[k+2]);
        var n = System.Numerics.Vector3.Cross(b-a, c-a);
        Check((direita ? 1 : -1) * (k % 12 == 9 ? -1 : 1) * n.X > 1e-6f, "frente e verso, sem degenerados");
    }
    for (int i = 17; i <= 32; ++i)
        Check(P(i) == P(i + 17) && MathF.Abs(p[i].Y*p[i].Y+p[i].Z*p[i].Z-raio*raio) < .000001f,
            "contorno sem fresta no verso");
}
foreach (bool direita in new[] { true, false })
    foreach (float raio in new[] { .121f, .197f, .222f, .235f, .247f, .33f })
        VerificarAro(raio, direita ? .01f : -.01f, direita);
Check(CostaAroDistante.Perfil(float.NaN, 0, true).Pontos == null &&
    CostaAroDistante.Perfil(.3f, float.NegativeInfinity, true).Pontos == null, "aro inválido");
void VerificarFundo(float esquerda, float direita)
{
    const float interno = .197f;
    var (p, t) = CostaAroDistante.Fundo(esquerda, direita, interno);
    Check(t.Length / 3 + CostaAroDistante.TriangulosDeLiga == 64, "miolo dentro do orçamento do aro");
    for (int i = 0; i < t.Length; i += 3)
    {
        var a = p[t[i]]; var b = p[t[i+1]]; var c = p[t[i+2]];
        Check(b.X == c.X && b.X == (a.X < 0f ? esquerda : direita), "fundo encosta na lateral");
        float x = b.Y*c.Z - b.Z*c.Y;
        float dy = b.Y-c.Y, dz = b.Z-c.Z;
        Check(a.X*x > 0f && x*x > interno*interno*(dy*dy + dz*dz), "orientação e apótema sem fresta");
    }
}
VerificarFundo(-.119f, .118f);
VerificarFundo(-.118f, .119f);
Check(CostaAroDistante.Fundo(float.NaN, .118f, .197f).Pontos == null &&
    CostaAroDistante.Fundo(-.119f, .118f, .35f).Pontos == null, "fora do perfil usa aro padrão");
if (args.Length != 0)
{
    // Aceita o caminho dos recursos originais, sem depender do editor.
    var arquivos = Directory.GetFiles(args[0], "Orla*.bytes");
    var nomes = new HashSet<string>(arquivos.Select(Path.GetFileNameWithoutExtension), StringComparer.Ordinal);
    Check(nomes.Count >= 38 && nomes.Count % 2 == 0, "catálogo com pelo menos 19 carrocerias completas");
    foreach (string nome in nomes)
        Check(nomes.Contains(nome.EndsWith("Lite", StringComparison.Ordinal) ? nome[..^4] : nome + "Lite"),
            "carroceria tem versão pareada: " + nome);
    int antes = 0, depois = 0;
    foreach (string arquivo in arquivos)
    {
        using var r = new BinaryReader(File.OpenRead(arquivo));
        Check(r.ReadUInt32() == 0x31564C43, "CLV1");
        int pecas = r.ReadUInt16(), ligas = 0, portas = 0;
        for (int i = 0; i < pecas; ++i)
        {
            int tipo = r.ReadByte(), pai = r.ReadByte();
            if (tipo == 8 && pai is 1 or 2) portas |= 1 << (pai - 1);
            r.BaseStream.Position += 12;
            int v = r.ReadUInt16(), t = r.ReadInt32();
            if (tipo is 11 or 12) antes += t/3;
            if (tipo == 11)
            {
                bool direita = pai == 4;
                float face = direita ? -1 : 1, r2 = 0;
                var perfil = Path.GetFileName(arquivo) == "OrlaSedanLite.bytes" ? new (float y, float z)[v] : null;
                for (int j = 0; j < v; j++)
                {
                    float x = r.ReadInt16()*.001f, y = r.ReadInt16()*.001f, z = r.ReadInt16()*.001f;
                    r.BaseStream.Position += 6;
                    face = direita ? Math.Max(face, x) : Math.Min(face, x);
                    r2 = Math.Max(r2, y*y+z*z);
                    if (perfil != null) perfil[j] = (y, z);
                }
                if (perfil != null)
                {
                    int frente = 0;
                    for (int j = 0; j < t; j += 3)
                    {
                        var a = perfil[r.ReadUInt16()]; var b = perfil[r.ReadUInt16()]; var c = perfil[r.ReadUInt16()];
                        if (CostaAroDistante.Frente(b.y-a.y, b.z-a.z, c.y-a.y, c.z-a.z, direita)) frente++;
                    }
                    Check(frente == CostaAroDistante.TriangulosDeLiga, "cinco raios do sedã de trânsito");
                    t = 0; // índices já lidos
                }
                VerificarAro(MathF.Sqrt(r2), face, direita);
                ligas++; depois += 64;
            }
            else r.BaseStream.Position += v * 12;
            r.BaseStream.Position += t * 2;
        }
        Check(portas == 3, "dois pivôs de portas por modelo, inclusive Lite");
        Check(ligas == 2 && r.BaseStream.Position == r.BaseStream.Length, "duas faces do catálogo");
    }
    Check(depois < antes, "simplificação real dos aros e discos");
    Console.WriteLine($"Catálogo: {arquivos.Length} arquivos; aros+discos, 2 lados/arquivo: {antes} para {depois} triângulos no LOD distante.");
}
foreach (float raio in new[] { .8f, 2f, 3f })
foreach (float angulo in new[] { -180f, -30f, -6f, 0f, .5f, 6f, 30f, 180f })
for (int i = -10; i <= 10; ++i)
{
    double a = i / 10d * angulo * Math.PI / 360d;
    double x = raio * (Math.Cos(a) - 1), z = raio * Math.Sin(a);
    Check(Math.Sqrt(x * x + z * z) <= C.MargemDeGiro(raio, angulo) + 1e-6, "canto dentro da varredura angular");
}
Check(C.VelocidadeDeContato(-20, -20) == 0 && C.VelocidadeDeContato(4, -2) == 0, "sem dano afastando");
Check(C.VelocidadeDeContato(-20, -10) == 10 && C.VelocidadeDeContato(-20, 10) == 30, "fechamento relativo");
Check(C.VelocidadeDeContato(float.NaN, 1) == 0 && C.VelocidadeDeContato(0, 500) == 180, "contato limitado");
Check(C.PrazoDeEscolta(0) == 45 && C.PrazoDeEscolta(100) == 67 && C.PrazoDeEscolta(10000) == 420, "prazo por rota");
foreach (float maxima in new[] { 15f, 35f, 60f })
{
    float[] limites = { maxima, .75f * maxima, .45f * maxima, .20f * maxima, 10f / 3.6f };
    for (int i = 0; i <= 4; ++i)
        Check(Math.Abs(C.LimiteAvariado(maxima, i) - limites[i]) < .0001f, "limite real por pneu");
}
foreach (bool moto in new[] { false, true })
foreach (bool retirada in new[] { false, true })
{
    float banco = 0f;
    for (int i = 0; i <= 1000; ++i)
    {
        float t = i / 1000f;
        var p = CostaCoreografiaVeicular.Entrar(t, moto, retirada);
        Check(p.Banco >= banco && p.Banco <= 1f, "entrada sem recuo");
        banco = p.Banco;
        Check(p.PeInterno >= p.PeExterno && p.PeExterno >= 0f && p.PeInterno <= 1f, "pé do passeio por último");
        Check(p.ApoioInterno >= p.ApoioExterno && p.Macaneta * p.ApoioExterno == 0f, "não segurar porta e volante com a mesma mão");
        if (moto)
            Check(p.Macaneta == 0f && p.Porta == 0f && p.RecuarPe(true,true) == 0f, "selim sem porta");
        else if (p.Banco > .06f && p.Banco < .94f)
            Check(p.Porta > .98f, "travessia com porta aberta");
        if (retirada) Check(p.Macaneta == 0f, "não puxar a maçaneta novamente");
        if (t >= .95f)
            Check(p.Banco == 1f && p.Giro == 1f && p.PeExterno == 1f && p.ApoioExterno == 1f &&
                p.Flexao == 0f && p.LevantarPe(false,moto) == 0f, "chegada sem salto ao controle do veículo");
    }
}
Check(CostaCoreografiaVeicular.Entrar(.63f,true,false).LevantarPe(false,true) > .6f, "arco sobre o selim");
foreach (bool moto in new[] { false, true })
{
    float banco = 1f;
    for (int i = 0; i <= 1000; ++i)
    {
        float t = i / 1000f;
        var p = CostaCoreografiaVeicular.Sair(t, moto);
        Check(p.Banco <= banco && p.Banco >= 0f, "desembarque sem recuo");
        banco = p.Banco;
        Check(p.PeExterno <= p.PeInterno && p.PeExterno >= 0f && p.PeInterno <= 1f, "apoiar o pé externo primeiro");
        Check(p.Macaneta * p.ApoioExterno == 0f && p.ApoioInterno >= p.ApoioExterno, "soltar a mão externa antes");
        if (!moto && p.Banco > .06f && p.Banco < .94f) Check(p.Porta > .98f, "vão livre na saída");
        if (t == 0f)
            Check(p.Banco == 1f && p.Giro == 1f && p.ApoioExterno == 1f && p.Flexao == 0f && p.Porta == 0f,
                "sair sem pular do banco");
        if (t >= .98f)
            Check(p.Banco == 0f && p.Giro == 0f && p.Porta == 0f && p.Flexao == 0f && p.PeInterno == 0f &&
                p.Quadril == 0f && p.ApoioInterno == 0f, "destino liberado e sem contato");
    }
}
Check(CostaCoreografiaVeicular.VirarParaRua(.76f) == 0f &&
    CostaCoreografiaVeicular.VirarParaRua(1f) == 1f, "retomar o rumo da rua");
var porta = new CostaAberturaDaPorta();
Check(porta.Compor(10,.96f) == .96f && porta.Compor(10,0f) == .96f && porta.Compor(11,.2f) == .2f &&
    porta.Compor(11,.74f) == .74f && porta.Compor(12,0f) == 0f, "duas saídas, ambas as ordens e fechamento");
foreach (bool moto in new[] { false, true })
foreach (float angulo in new[] { 0f, 7f, 19f, 33f, 45f, float.NaN, float.NegativeInfinity })
foreach (float velocidade in new[] { -7f, 0f, 8f, 60f, float.NaN })
foreach (float carga in new[] { -8f, 0f, 3f, 8f, float.PositiveInfinity })
{
    var a = new CostaPoseDoPiloto(angulo,carga,7f,velocidade,moto,false,true);
    var b = new CostaPoseDoPiloto(-angulo,carga,-7f,velocidade,moto,false,true);
    Check(a.Ombros == -b.Ombros && a.Giro == -b.Giro && a.Horizonte == -b.Horizonte &&
        a.Olhar == -b.Olhar, "inclinação e olhar acompanham a direção, não o comando local");
    Check(a.Pressao is >= .85f and <= 1f && a.Flexao is >= -.66f and <= 42f &&
        a.Pedal is >= -1f and <= 1f, "poses de controle limitadas");
    if (moto) Check(a.Pedal == 0f && a.Flexao >= 21f, "abraçar guidão sem mover pedaleira");
    else if (velocidade > 0f && carga > 0f && float.IsFinite(carga))
        Check(a.Pedal > 0f && a.Flexao > 0f, "pé e tronco em frenagem");
}

// Lote 2 AAA — Ideias 3, 4 e 5: CostaTermicaFreio, CostaBackfireEscapamento, CostaIgnicaoVeicular e CostaRecuperacaoFisica
CostaTermicaFreio termica = default;
for (int i = 0; i < 90; i++) termica.Avancar(1f / 60f, 34f, 1f, esportivo: true);
Check(termica.Calor > .5f && termica.Brilho > .1f && termica.Brilho <= 1f, "disco de freio aquece e brilha em alta velocidade");
float calorQuente = termica.Calor;
for (int i = 0; i < 120; i++) termica.Avancar(1f / 60f, 10f, 0f, esportivo: true);
Check(termica.Calor < calorQuente, "disco de freio resfria ao soltar freio");
termica.Avancar(1f / 60f, float.NaN, 1f, true);
Check(termica.Calor == 0f && termica.Brilho == 0f, "térmica de freio ignora NaN");

CostaBackfireEscapamento bf = default;
Check(!bf.Avancar(1f / 60f, 30f, 1f, true), "primeira amostra de backfire não dispara");
Check(bf.Avancar(1f / 60f, 30f, 0f, true) && bf.Pulso == 1f, "backfire dispara ao soltar acelerador em esportivo");
Check(!bf.Avancar(1f / 60f, 30f, 1f, true) && !bf.Avancar(1f / 60f, 30f, 0f, true), "backfire respeita cooldown mínimo");
for (int i = 0; i < 60; i++) bf.Avancar(1f / 60f, 30f, 1f, true);
Check(bf.Avancar(1f / 60f, 30f, 0f, true), "backfire volta a disparar após cooldown");

CostaIgnicaoVeicular ign = default;
ign.Iniciar();
Check(ign.Ligando && ign.IntensidadeFarois < .6f, "ignição inicia com queda de tensão nos faróis");
bool concluiuIgn = false;
for (int i = 0; i < 40; i++) concluiuIgn |= ign.Avancar(1f / 60f);
Check(concluiuIgn && !ign.Ligando && ign.IntensidadeFarois == 1f, "ignição conclui e acende faróis plenamente");

CostaRecuperacaoFisica rec = default;
rec.IniciarImpacto(1f);
Check(rec.Ativo && rec.NoChao && !rec.Levantando, "impacto coloca personagem no chão");
for (int i = 0; i < 40; i++) rec.Avancar(1f / 60f);
Check(rec.Levantando && !rec.NoChao, "após tempo no chão inicia levantamento");
for (int i = 0; i < 50; i++) rec.Avancar(1f / 60f);
Check(!rec.Ativo, "recuperação encerra limpa");
Check(rec.AvaliarQueda(3.5f) && rec.RolamentoAtivo && Math.Abs(rec.FatorAmortecimentoQueda - .55f) < .001f,
    "queda média ativa rolamento com amortecimento");
Check(!rec.AvaliarQueda(1.2f) && !rec.AvaliarQueda(8f), "quedas baixas ou extremas não ativam rolamento");

Console.WriteLine($"{checks} verificações de condução em C# puro, sem PhysX.");
