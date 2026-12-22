using System;
using System.Collections.Generic;

namespace CostaLivre
{
    // Cronômetro de progresso, não um tempo total de mapa. Perder o foco/
    // suspender invalida a amostra; uma nova operação começa sem dívida.
    internal struct CostaPrazoDaCidade
    {
        private object atual;
        private double ultimaMudanca;
        private float ultimoProgresso;

        internal void Reiniciar() => this = default;

        internal bool Excedeu(object operacao, float progresso, double agora, double limite)
        {
            if (operacao == null || !double.IsFinite(agora))
            {
                Reiniciar();
                return false;
            }
            if (!ReferenceEquals(atual, operacao) || agora < ultimaMudanca ||
                float.IsFinite(progresso) && progresso > ultimoProgresso + .001f)
            {
                atual = operacao;
                ultimoProgresso = float.IsFinite(progresso) ? progresso : 0f;
                ultimaMudanca = agora;
            }
            return agora - ultimaMudanca >= limite;
        }
    }

    // Avança sempre na thread principal. A própria rotina controla os dois
    // enumeradores: exceções de uma corrotina filha não chegavam ao controlador da cena.
    internal sealed class CostaPreparacaoDaCidade : IDisposable
    {
        private readonly IEnumerator<object> texturas;
        private readonly IEnumerator<float> montagem;
        private bool emTexturas = true, fechado;
        internal Exception Falha { get; private set; }
        internal float Fracao { get; private set; }

        internal CostaPreparacaoDaCidade(IEnumerator<object> texturas, IEnumerator<float> montagem)
        {
            this.texturas = texturas;
            this.montagem = montagem;
        }

        internal bool Avancar(out object espera)
        {
            espera = null;
            if (fechado) return false;
            try
            {
                if (emTexturas && texturas.MoveNext())
                {
                    espera = texturas.Current;
                    return true;
                }
                emTexturas = false;
                if (montagem.MoveNext())
                {
                    // Pesos das etapas emitidas pelo mundo; nunca um ETA.
                    float fracao = montagem.Current;
                    if (float.IsFinite(fracao))
                        Fracao = Math.Max(Fracao, Math.Min(1f, fracao));
                    return true;
                }
            }
            catch (Exception erro)
            {
                Falha = erro;
            }
            Dispose();
            return false;
        }

        public void Dispose()
        {
            if (fechado) return;
            fechado = true;
            try { texturas.Dispose(); } catch (Exception erro) { Falha ??= erro; }
            try { montagem.Dispose(); } catch (Exception erro) { Falha ??= erro; }
        }
    }
    // Registro local, limitado e de leitura simples no Device Portal.
    // Não inclui coordenadas, conta, nome de usuário ou conteúdo de save.
    internal sealed class CostaRastroDeCarga
    {
        internal const string Arquivo="CL2-arranque-xbox.txt",Anterior="CL2-arranque-xbox-anterior.txt";
        private const int MaxBytes=12288,MaxEtapas=40;
        private static readonly System.Text.Encoding Utf8=new System.Text.UTF8Encoding(false);
        private string caminho;
        private int etapas,bytesEscritos;
        internal string UltimaEtapaAnterior{get;private set;}="";
        internal bool Disponivel=>caminho!=null;

        internal CostaRastroDeCarga(string pasta)
        {
            try
            {
                if(string.IsNullOrWhiteSpace(pasta))return;
                System.IO.Directory.CreateDirectory(pasta);
                string atual=System.IO.Path.Combine(pasta,Arquivo);
                if(System.IO.File.Exists(atual))
                {
                    // Nunca processe um arquivo desproporcional, mesmo se foi
                    // modificado externamente. Copie só o conteúdo lido.
                    using var stream=System.IO.File.OpenRead(atual);
                    if(stream.Length>0&&stream.Length<=MaxBytes)
                    {
                        byte[] dados=new byte[(int)stream.Length];
                        int total=0,lido;
                        while(total<dados.Length&&(lido=stream.Read(dados,total,dados.Length-total))>0)total+=lido;
                        if(total==dados.Length)
                        {
                            string texto=Utf8.GetString(dados);
                            string[] linhas=texto.Split('\n');
                            for(int j=linhas.Length-1;j>=0;j--)
                            {
                                string linha=Limpar(linhas[j]);
                                if(linha.Length==0||!linha.StartsWith("[",StringComparison.Ordinal))continue;
                                UltimaEtapaAnterior=linha;break;
                            }
                            System.IO.File.WriteAllBytes(System.IO.Path.Combine(pasta,Anterior),dados);
                        }
                    }
                }
                System.IO.File.WriteAllText(atual,"Costa Livre 2 · Etapas locais do arranque Xbox\n",Utf8);
                caminho=atual;bytesEscritos=64;
            }
            catch(Exception erro) when(FalhaDeArquivo(erro)){caminho=null;}
        }

        internal static string Limpar(string texto)
        {
            if(string.IsNullOrEmpty(texto))return "";
            int tamanho=Math.Min(texto.Length,160);
            Span<char> caracteres=stackalloc char[tamanho];
            int total=0;
            for(int i=0;i<tamanho;i++)
            {
                char c=texto[i];
                if(!char.IsControl(c))caracteres[total++]=c;
            }
            return new string(caracteres[..total]).Trim();
        }

        internal bool Registrar(string etapa,double segundos)
        {
            if(caminho==null||etapas>=MaxEtapas)return false;
            string texto=Limpar(etapa);
            if(texto.Length==0||!double.IsFinite(segundos)||segundos<0d)return false;
            string linha="["+segundos.ToString("0.000",System.Globalization.CultureInfo.InvariantCulture)+"s] "+texto+"\n";
            int tamanho=Utf8.GetByteCount(linha);
            if(bytesEscritos+tamanho>MaxBytes)return false;
            try
            {
                System.IO.File.AppendAllText(caminho,linha,Utf8);
                bytesEscritos+=tamanho;etapas++;
                return true;
            }
            catch(Exception erro) when(FalhaDeArquivo(erro)){caminho=null;return false;}
        }

        private static bool FalhaDeArquivo(Exception erro)=>erro is System.IO.IOException or UnauthorizedAccessException or
            ArgumentException or NotSupportedException or System.Security.SecurityException;
    }
}
