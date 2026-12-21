using System.Numerics;
using CostaLivre;
using V = CostaLivre.CostaAvariaVisual;

// Executar na raiz do checkout. Lê CLV1 diretamente, sem importar malhas na Unity.
int n = 0, modelos = 0, paineis = 0, triangulos = 0;
void Check(bool ok, string teste)
{
    if (!ok) throw new InvalidDataException(teste);
    n++;
}
Check(V.Lado(-.51f, 2f) == -1 && V.Lado(.51f, 2f) == 1 &&
    V.Lado(.20f, 2f) == 0 && V.Lado(float.NaN, 2f) == 0, "zona da batida");
foreach (int lado in new[] { -1, 0, 1 })
{
    int anterior = 0;
    float brilho = 1f;
    for (int i = 0; i <= 100; i++)
    {
        float dano = i / 100f;
        int perfil = V.Perfil(dano, lado);
        Check(perfil >= anterior && perfil <= V.Variantes, "perfil progressivo");
        anterior = perfil;
        float nova = V.Emissao(dano, lado, lado * .55f);
        Check(nova <= brilho && nova > 0f, "intensidade da lanterna");
        if (lado != 0)
            Check(V.Emissao(dano, lado, -.55f * lado) == 1f, "farol oposto");
        brilho = nova;
    }
    Check(V.Perfil(0f, lado) == 0 && V.Emissao(0f, lado, .55f) == 1f, "reparação");
}
string pasta = "Assets/HarborPrototype/Resources/Harbor";
foreach (string arquivo in Directory.EnumerateFiles(pasta, "Orla*.bytes"))
{
    using var b = new BinaryReader(File.OpenRead(arquivo));
    if (b.ReadUInt32() != 0x31564C43u) continue;
    modelos++;
    int vistos = 0;
    int total = b.ReadUInt16();
    for (int i = 0; i < total; i++)
    {
        int k = b.ReadByte();
        b.BaseStream.Seek(13, SeekOrigin.Current);
        int nv = b.ReadUInt16(), ni = b.ReadInt32();
        if (k is not (13 or 14))
        {
            b.BaseStream.Seek(nv * 12 + ni * 2, SeekOrigin.Current);
            continue;
        }
        Check(nv <= 96 && ni <= 384, "friso fora do orçamento de geometrias");
        paineis++;
        vistos |= 1 << (k - 13);
        Vector3[] p = new Vector3[nv], q = new Vector3[nv];
        int[] indices = new int[ni];
        for (int j = 0; j < nv; j++)
        {
            p[j] = new Vector3(b.ReadInt16(), b.ReadInt16(), b.ReadInt16()) * .001f;
            b.BaseStream.Seek(6, SeekOrigin.Current);
        }
        for (int j = 0; j < ni; j++) indices[j] = b.ReadUInt16();
        for (int perfil = 0; perfil <= V.Variantes; perfil++)
        {
            int movidos = 0;
            for (int j = 0; j < nv; j++)
            {
                var v = V.Vinco(perfil, k == 13, p[j].X);
                var espelho = V.Vinco(perfil, k != 13, p[j].X);
                Check(v.y == espelho.y && v.z == -espelho.z, "eixo invertido");
                q[j] = p[j] + new Vector3(0f, v.y, v.z);
                Check(Vector3.Distance(q[j], p[j]) < .129f, "vinco fora de escala");
                if (q[j] != p[j]) movidos++;
            }
            Check(perfil == 0 ? movidos == 0 : movidos > 0 && movidos < nv, "deformação localizada");
            for (int j = 0; j < ni; j += 3)
            {
                int a = indices[j], c = indices[j + 1], d = indices[j + 2];
                Vector3 normal = Vector3.Cross(p[c] - p[a], p[d] - p[a]);
                Vector3 agora = Vector3.Cross(q[c] - q[a], q[d] - q[a]);
                Check(Vector3.Dot(normal, agora) > 0f, $"triângulo invertido: {arquivo} {k}/{perfil}");
                triangulos++;
            }
        }
    }
    Check(vistos == 3, "faltou friso");
}
Check(modelos >= 24 && paineis == modelos * 2, "frota incompleta");
Console.WriteLine($"{n} verificações, {modelos} CLV1, {paineis} frisos, {triangulos} triângulos nos perfis. Sem PhysX ou renderização.");

int deMalha = n;
foreach (int hz in new[] { 10, 24, 30, 45, 60, 90, 120, 144 })
foreach (float velocidade in new[] { 0f, 2f, 4f, 15f, 25f, 45f, 60f, 79.2f })
foreach (float tamanho in new[] { 1.15f, 1.86f, 2.2f, 2.48f })
{
    float trecho = velocidade / hz;
    int passos = CostaContatoDaRua.Amostras(trecho, tamanho);
    Check(passos is >= 0 and <= 8 && (trecho == 0f ? passos == 0 : trecho / passos <= tamanho + .00001f),
        "varredura continua sob diferentes taxas");
    foreach (float plano in new[] { -.01f, -.10f, -.20f, -.50f, -.75f, -.95f, -1f })
    foreach (float fracao in new[] { 0f, .1f, .75f, 1f })
    {
        var a = new CostaContatoDaRua(velocidade, trecho, fracao * trecho + CostaContatoDaRua.Margem, plano, plano);
        Check(a.Livre >= 0f && a.Saida <= velocidade && a.Livre + a.Desvio <= trecho + .00001f, "1º contato");
        Check(a.Normal == -plano * velocidade && Math.Abs(a.Livre - fracao * trecho) < .00001f, "normal real");
        float anterior = -1f;
        foreach (float posicao in new[] { 0f, .03f, .55f, .97f, 1f })
        {
            var b = new CostaContatoDaRua(a.Saida, a.Desvio, posicao * a.Desvio + CostaContatoDaRua.Margem, -.32f, -.32f);
            Check(a.Livre + b.Livre <= trecho + .00001f && b.Saida <= a.Saida, "quina sem ganho de energia");
            Check(anterior < 0f || anterior == b.Saida, "a fração não altera o atrito do segundo toque");
            anterior = b.Saida;
            var parede = new CostaContatoDaRua(a.Saida, a.Desvio, posicao * a.Desvio + CostaContatoDaRua.Margem, -1f, -1f);
            Check(parede.Saida == 0f && parede.Desvio == 0f, "parede após quina deve parar mesmo ao fim do quadro");
            Check(parede.PredominaSobre(a) == (a.Saida > a.Normal), "realimentação do contato dominante");
        }
    }
}
Check(CostaContatoDaRua.Amostras(float.NaN, 1f) == 0 &&
    new CostaContatoDaRua(float.PositiveInfinity, 1f, 2f, 0f, 1f).Saida == 0f, "entradas inválidas");
Console.WriteLine($"{n - deMalha} verificações de contato e quina de 10 a 144 Hz, sem consultas à cena.");

int deContato = n;
Check(new CostaContatoDaRua(30f, .4f, .2f, -.10f, -.10f).Normal == 3f &&
    new CostaContatoDaRua(13f, .18f, .11f, -1f, -1f)
        .PredominaSobre(new CostaContatoDaRua(30f, .4f, .2f, -.10f, -.10f)),
    "freada na parede após raspão mais veloz deve ser o impacto dominante");

foreach (float velocidade in new[] { 0f, .4f, 5f, 20f, 40f, 70f })
foreach (float alinhamento in new[] { -1f, -.75f, -.25f, -.01f, 0f, .25f })
foreach (float alvo in new[] { -192f, -72f, -25f, -10f, 0f, .1f, 12f, 35f, 100f, 190f })
{
    // A projeção do alvo separa a intensidade da batida da geometria da
    // varredura: objeto que foge não causa dano fictício nem libera passagem.
    var contato = new CostaContatoDaRua(velocidade, .2f, .11f, alinhamento, alinhamento, alvo);
    var semAlvo = new CostaContatoDaRua(velocidade, .2f, .11f, alinhamento, alinhamento);
    float esperado = Math.Clamp(-velocidade * alinhamento + alvo, 0f, 180f);
    Check(Math.Abs(contato.Normal - esperado) <= .00001f, "velocidade relativa por normal");
    Check(contato.Livre == semAlvo.Livre && contato.Saida == semAlvo.Saida && contato.Desvio == semAlvo.Desvio,
        "alvo móvel não altera o percurso permitido");
}
Check(new CostaContatoDaRua(15f, .3f, .15f, -1f, -1f, -15f).Normal == 0f &&
    new CostaContatoDaRua(15f, .3f, .15f, -1f, -1f, 15f).Normal == 30f,
    "comboio não gera carga e encontro frontal soma as duas velocidades");
Check(new CostaContatoDaRua(15f, .3f, .15f, -1f, -1f, float.NaN).Normal == 15f,
    "projeção inválida usa fallback estático");

foreach (float blindagem in new[] { .3f, .55f, .8f, 1f })
{
    float anterior = -1f;
    for (int i = 0; i <= 600; i++)
    {
        float impacto = i * .1f;
        float atual = CostaDanoVeicular.Incremento(impacto, blindagem);
        Check(float.IsFinite(atual) && atual >= anterior && atual >= 0f && atual <= .66f * blindagem + .00001f,
            "curva de dano monótona, finita e limitada pela blindagem");
        if (impacto <= 3.5f) Check(atual == 0f, "raspão abaixo do limiar");
        anterior = atual;
    }
    Check(Math.Abs(anterior - .66f * blindagem) <= .00001f, "saturação para colisão forte");
}
Check(CostaDanoVeicular.Incremento(8f, 1f) < CostaDanoVeicular.Incremento(18f, 1f) &&
    CostaDanoVeicular.Incremento(18f, .55f) < CostaDanoVeicular.Incremento(18f, 1f),
    "força e blindagem distinguem o dano");
Check(CostaDanoVeicular.Incremento(float.NaN, 1f) == 0f &&
    CostaDanoVeicular.Incremento(18f, float.PositiveInfinity) == 0f,
    "dano ignora argumentos inválidos");
foreach (int lado in new[] { -1, 1 })
{
    Check(CostaDanoVeicular.LadoDaAvaria(0, lado, 0f, .05f) == lado, "primeiro amassado localizado");
    Check(CostaDanoVeicular.LadoDaAvaria(lado, 0, .50f, .01f) == lado,
        "contato mais fraco no centro preserva o lado");
    Check(CostaDanoVeicular.LadoDaAvaria(lado, -lado, .50f, .01f) == lado,
        "contato menor no outro lado não teleporta o amassado");
    Check(CostaDanoVeicular.LadoDaAvaria(lado, -lado, .05f, .42f) == -lado,
        "nova colisão dominante passa a localizar o amassado");
}
// Casos de regressão: raspão, contato sem ponto, incêndio verdadeiro e evacuação.
for (int blindagem = 0; blindagem <= 3; blindagem++)
{
    float extrema = 36f + 5f * blindagem, grave = 25f + 2f * blindagem;
    Check(!CostaDanoVeicular.Incendeia(extrema - .01f, .4f, 0f, blindagem) &&
        !CostaDanoVeicular.Incendeia(extrema, .399f, 0f, blindagem) &&
        CostaDanoVeicular.Incendeia(extrema, .4f, 0f, blindagem),
        "incêndio extremo exige batida real e avaria");
    Check(!CostaDanoVeicular.Incendeia(grave - .01f, 1f, 1f, blindagem) &&
        !CostaDanoVeicular.Incendeia(grave, .899f, .899f, blindagem),
        "batida grave precisa atingir os dois limiares");
    Check(CostaDanoVeicular.Incendeia(grave, .9f, .1f, blindagem) &&
        CostaDanoVeicular.Incendeia(grave, .1f, .9f, blindagem),
        "lataria danificada na frente ou atrás conta igualmente");
    for (int i = 0; i <= 240; i++)
        Check(!CostaDanoVeicular.Incendeia(i / 10f, 1f, 1f, blindagem),
            "batida leve não incendia mesmo carro já amassado");
}
Check(!CostaDanoVeicular.Incendeia(float.PositiveInfinity, 1f, 1f, 0) &&
    !CostaDanoVeicular.Incendeia(39f, .9f, float.NaN, 0),
    "fogo ignora impacto ou dano inválido");
Check(!CostaDanoVeicular.ContatoConfirmado(0f, 0f) &&
      CostaDanoVeicular.ContatoConfirmado(0f, 4f) &&
      CostaDanoVeicular.ContatoConfirmado(.15f, 0f) &&
      !CostaDanoVeicular.ContatoConfirmado(float.NaN, 4f),
      "um veículo sobreposto sem ponto não recebe um impacto fantasma");
Check(CostaDanoVeicular.AvisoDeIncendioSegundos == 5f,
      "motorista tem uma janela de aviso antes da explosão");
for (int vida = 0; vida <= 200; ++vida)
{
    int dano = CostaDanoVeicular.DanoAoEvacuar(vida);
    Check(dano >= 0 && dano <= 30 && vida - dano >= Math.Min(1, vida),
        "evacuação não mata nem ressuscita ocupante");
}
Check(CostaDanoVeicular.DanoExpostoAoRedor(0f, true) == 24 &&
      CostaDanoVeicular.DanoExpostoAoRedor(9f, true) == 12 &&
      CostaDanoVeicular.DanoExpostoAoRedor(36f, true) == 0 &&
      CostaDanoVeicular.DanoExpostoAoRedor(4f, false) == 0,
      "dano externo atenua com a distância e respeita cobertura");
Console.WriteLine($"{n - deContato} verificações Dia 26: impacto relativo, dominância, dano, blindagem e zona de avaria.");
