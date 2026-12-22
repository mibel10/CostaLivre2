using System;
using System.IO;
using System.Text;

namespace CostaLivre
{
    internal static class CostaExportacaoBenchmark
    {
        internal static string Resumo(bool pt,bool completa,int amostras,double segundos,double fps,double pior1,
            double p95,double p99,int travas,double pico,string versao,string plataforma,string cpu,string gpu,
            int largura,int altura,int preset,int escalaMin,int escalaMax,int alvo=0,int noAlvo=-1,int em60=-1)
        {
            if(amostras<=0||!double.IsFinite(segundos)||segundos<=0)return null;
            string N(double valor)=>double.IsFinite(valor)&&valor>=0?
                valor.ToString("0.0",System.Globalization.CultureInfo.InvariantCulture):"N/D";
            string Limpar(string texto)=>string.IsNullOrWhiteSpace(texto)?"N/D":
                texto.Replace('\r',' ').Replace('\n',' ').Trim();
            var sb=new StringBuilder();
            sb.Append("Costa Livre 2 ").Append(Limpar(versao)).Append(" · ").AppendLine(completa?
                (pt?"medição completa":"complete benchmark"):(pt?"medição parcial":"partial benchmark"));
            sb.Append(N(segundos)).Append(" s · ").Append(amostras).AppendLine(pt?" quadros":" frames");
            if(completa)sb.Append("FPS ").Append(N(fps)).Append(" · 1% low ").Append(N(pior1))
                .Append(" · P95 ").Append(N(p95)).Append(" ms · P99 ").Append(N(p99)).AppendLine(" ms");
            else sb.AppendLine(pt?"Sem FPS comparável de 30 s.":"No comparable 30 s FPS.");
            double alvoPercent=CostaAmostraDesempenho.PercentualNoOrcamento(noAlvo,amostras);
            double sessentaPercent=CostaAmostraDesempenho.PercentualNoOrcamento(em60,amostras);
            if(sessentaPercent>=0)
            {
                sb.Append(pt?"Quadros ≤16,7 ms (60 FPS): ":"Frames ≤16.7 ms (60 FPS): ").Append(N(sessentaPercent)).Append('%');
                if(alvo>0&&alvo!=60&&alvoPercent>=0)
                    sb.Append(pt?" · Dentro do alvo ":" · Within ").Append(alvo).Append(" FPS: ").Append(N(alvoPercent)).Append('%');
                sb.AppendLine();
            }
            sb.Append("≥50 ms: ").Append(Math.Max(0,travas)).Append(" · ").Append(pt?"pico ":"peak ").Append(N(pico)).AppendLine(" ms");
            sb.Append(Limpar(plataforma)).Append(" · ").Append(largura).Append('x').Append(altura)
                .Append(" · ").Append(pt?"perfil ":"preset ").Append(preset).Append(" · ")
                .Append(pt?"escala ":"scale ").Append(escalaMin).Append('%').Append('–').Append(escalaMax).AppendLine("%");
            sb.Append("CPU: ").AppendLine(Limpar(cpu)).Append("GPU: ").Append(Limpar(gpu));
            // Não inclui posição, pasta, GUID, conta, sessão ou IDs pessoais.
            return sb.ToString();
        }

        // Diferença entre janelas completas observadas. Não é uma estimativa
        // de ganho causal: nem o mesmo preset garante o mesmo percurso/carga.
        internal static string Comparacao(bool pt,double antes,double depois,bool mesmoPerfil,bool longa=false)
        {
            if(!double.IsFinite(antes)||!double.IsFinite(depois)||antes<=0d||depois<=0d)return "";
            double delta=depois-antes;
            // Não mostrar "-0,0" quando os dois números ficam iguais na
            // precisão escolhida; o texto continua sendo a diferença numérica.
            if(Math.Abs(delta)<.05d)delta=0d;
            string perfil=mesmoPerfil?(pt?"perfil e modo iguais":"same settings/mode"):
                (pt?"condições diferentes":"different conditions");
            string valores=$"{antes:0.0} → {depois:0.0} FPS ({delta:+0.0;-0.0;0.0})";
            return valores+" · "+perfil+(longa?(pt?" · Diferença observada; o percurso pode variar.":" · Observed difference; the route may vary."):"");
        }

        // O diagnóstico só ganha extensão JSON depois de completamente escrito.
        // Temporário e destino ficam na mesma pasta para que o rename não copie dados.
        internal static bool Publicar(string caminho, string json) => Publicar(caminho, json, File.Move);

        internal static bool Publicar(string caminho, string json, Action<string, string> concluir)
        {
            if(string.IsNullOrWhiteSpace(caminho)||string.IsNullOrWhiteSpace(json)||concluir==null)return false;
            string temporario = caminho + "." + Guid.NewGuid().ToString("N") + ".partial";
            bool criou = false;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(caminho)));
                using (var arquivo = new FileStream(temporario, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    criou = true;
                    using var texto = new StreamWriter(arquivo, new UTF8Encoding(false));
                    texto.Write(json);
                    texto.Flush();
                    arquivo.Flush();
                }
                concluir(temporario, caminho);
                return true;
            }
            catch (Exception erro) when (ErroDeArquivo(erro))
            {
                return false;
            }
            finally
            {
                if (criou)
                    try { File.Delete(temporario); }
                    catch (Exception erro) when (ErroDeArquivo(erro)) { }
            }
        }

        private static bool ErroDeArquivo(Exception erro) =>
            erro is IOException or UnauthorizedAccessException or NotSupportedException or ArgumentException or System.Security.SecurityException;
    }
}
