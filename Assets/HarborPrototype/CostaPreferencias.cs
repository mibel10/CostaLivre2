using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace CostaLivre
{
    internal sealed class CostaPreferencias
    {
        [Serializable] private sealed class Valor
        {
            public string chave, texto;
            public int tipo, inteiro;
            public float numero;
        }

        [Serializable] private sealed class Dados
        {
            public int versao = 1;
            public Valor[] valores;
        }

        private const int Removido = 0, Inteiro = 1, Decimal = 2, Texto = 3;
        private static CostaPreferencias instancia;
        private static CostaPreferencias Atual => instancia ??= new CostaPreferencias();
        private readonly CostaArquivoTransacional arquivo;
        private readonly Dictionary<string, Valor> valores;
        private bool alterado, bloqueado;
        private float proximaGravacao;
        private Task<CostaArquivoTransacional.Gravacao> gravacao;

        private CostaPreferencias(bool avisar = true)
        {
            arquivo = new CostaArquivoTransacional(Path.Combine(Application.persistentDataPath, "CostaPreferencias-v1"));
            valores = arquivo.Ler(Ler);
            bloqueado = arquivo.LeituraInsegura || (valores == null && arquivo.EncontrouGeracao);
            valores ??= new Dictionary<string, Valor>(StringComparer.Ordinal);
            if (bloqueado && avisar)
                Debug.LogWarning("Preferências somente nesta sessão. Os arquivos foram preservados.");
        }

        // A sessão pode usar opções locais provisórias. Para migrar saldo e
        // inventário, reler em uma instância separada sem trocar essas opções
        // nem reativar sua gravação ao reabrir o slot na mesma execução.
        internal static CostaPreferencias FonteParaMigracao()
        {
            var fonte = Atual;
            if (fonte.bloqueado) fonte = new CostaPreferencias(avisar: false);
            return fonte.bloqueado ? null : fonte;
        }

        private static Dictionary<string, Valor> Ler(byte[] bytes)
        {
            try
            {
                Dados dados = JsonUtility.FromJson<Dados>(Encoding.UTF8.GetString(bytes));
                if (dados?.versao != 1 || dados.valores == null || dados.valores.Length > 8192)
                    return null;
                var resultado = new Dictionary<string, Valor>(dados.valores.Length, StringComparer.Ordinal);
                foreach (Valor valor in dados.valores)
                    if (valor == null || string.IsNullOrEmpty(valor.chave) || valor.tipo is < Removido or > Texto ||
                        valor.tipo == Decimal && !float.IsFinite(valor.numero) || !resultado.TryAdd(valor.chave, valor))
                        return null;
                return resultado;
            }
            catch (ArgumentException) { return null; }
        }

        internal static bool HasKey(string chave) => Atual.valores.TryGetValue(chave, out Valor valor)
            ? valor.tipo != Removido : PlayerPrefs.HasKey(chave);

        internal static int GetInt(string chave, int padrao = 0) => Atual.LerInt(chave, padrao);

        internal int LerInt(string chave, int padrao = 0)
        {
            if (valores.TryGetValue(chave, out Valor valor))
                return valor.tipo == Inteiro ? valor.inteiro : padrao;
            int anterior = PlayerPrefs.GetInt(chave, padrao);
            if (ReferenceEquals(this, instancia) && PlayerPrefs.HasKey(chave))
                SetInt(chave, anterior);
            return anterior;
        }

        internal static float GetFloat(string chave, float padrao = 0f)
        {
            if (Atual.valores.TryGetValue(chave, out Valor valor))
                return valor.tipo == Decimal ? valor.numero : padrao;
            float anterior = PlayerPrefs.GetFloat(chave, padrao);
            if (!float.IsFinite(anterior))
                return padrao;
            if (PlayerPrefs.HasKey(chave))
                SetFloat(chave, anterior);
            return anterior;
        }

        internal static string GetString(string chave, string padrao = "") => Atual.LerString(chave, padrao);

        internal string LerString(string chave, string padrao = "")
        {
            if (valores.TryGetValue(chave, out Valor valor))
                return valor.tipo == Texto ? valor.texto ?? "" : padrao;
            string anterior = PlayerPrefs.GetString(chave, padrao);
            if (ReferenceEquals(this, instancia) && PlayerPrefs.HasKey(chave))
                SetString(chave, anterior);
            return anterior;
        }

        internal static void SetInt(string chave, int valor)
        {
            if (!Atual.valores.TryGetValue(chave, out Valor atual) || atual.tipo != Inteiro || atual.inteiro != valor)
                Atual.Alterar(new Valor { chave = chave, tipo = Inteiro, inteiro = valor });
        }

        internal static void SetFloat(string chave, float valor)
        {
            if (float.IsFinite(valor) &&
                (!Atual.valores.TryGetValue(chave, out Valor atual) || atual.tipo != Decimal || atual.numero != valor))
                Atual.Alterar(new Valor { chave = chave, tipo = Decimal, numero = valor });
        }

        internal static void SetString(string chave, string valor)
        {
            if (!Atual.valores.TryGetValue(chave, out Valor atual) || atual.tipo != Texto || atual.texto != valor)
                Atual.Alterar(new Valor { chave = chave, tipo = Texto, texto = valor });
        }

        internal static void DeleteKey(string chave)
        {
            if (HasKey(chave))
                Atual.Alterar(new Valor { chave = chave, tipo = Removido });
        }

        private void Alterar(Valor valor)
        {
            valores[valor.chave] = valor;
            if (!alterado)
                proximaGravacao = Time.realtimeSinceStartup + 2f;
            alterado = true;
        }

        internal static bool SomenteNestaSessao => Atual.bloqueado;
        internal static void Save() => Atual.Tick(false);
        internal static void Atualizar(bool interrompendo = false) => instancia?.Tick(interrompendo);

        private static CostaArquivoTransacional.Gravacao Resultado(Task<CostaArquivoTransacional.Gravacao> escrita)
        {
            if (escrita.Status == TaskStatus.RanToCompletion) return escrita.Result;
            // Observar a exceção sem mostrar caminho de save. Uma tarefa que
            // falhou antes de devolver diagnóstico não prova ausência de commit.
            _ = escrita.Exception;
            return CostaArquivoTransacional.Gravacao.PublicacaoIndeterminada;
        }

        private void Tick(bool interrompendo)
        {
            if (bloqueado)
                return;
            if (gravacao?.IsCompleted == true)
            {
                var resultado = Resultado(gravacao);
                gravacao = null;
                if (resultado != CostaArquivoTransacional.Gravacao.Confirmada)
                {
                    alterado = true;
                    if (CostaArquivoTransacional.ExigeReleitura(resultado))
                    {
                        bloqueado = true;
                        Debug.LogWarning("Preferências somente nesta sessão. A base ou publicação precisa ser relida.");
                        return;
                    }
                    proximaGravacao = Time.realtimeSinceStartup + 6f;
                    Debug.LogWarning("Não foi possível gravar as preferências de Costa Livre.");
                }
            }
            if (!alterado || !interrompendo && (gravacao != null || Time.realtimeSinceStartup < proximaGravacao))
                return;
            var itens = new Valor[valores.Count];
            valores.Values.CopyTo(itens, 0);
            byte[] bytes = Encoding.UTF8.GetBytes(JsonUtility.ToJson(new Dados { valores = itens }));
            alterado = false;
            gravacao = gravacao == null ? Task.Run(() => arquivo.GravarComDiagnostico(bytes))
                : gravacao.ContinueWith(anterior =>
                {
                    var resultado = Resultado(anterior);
                    return CostaArquivoTransacional.ExigeReleitura(resultado)
                        ? resultado : arquivo.GravarComDiagnostico(bytes);
                }, TaskScheduler.Default);
        }

        internal static void Encerrar()
        {
            if (instancia == null)
                return;
            instancia.Tick(true);
            // A cena pode ser trocada ou o sistema pode suspender o app;
            // não transformar uma exceção de tarefa em falha na interface.
            try { instancia.gravacao?.Wait(250); }
            catch (AggregateException) { }
            if (instancia.gravacao?.IsCompleted == true) instancia.Tick(false);
        }
    }
}
