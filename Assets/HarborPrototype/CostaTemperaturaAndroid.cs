using System;
using UnityEngine;

namespace CostaLivre
{
    internal sealed class CostaTemperaturaAndroid : IDisposable
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        private AndroidJavaObject energia;
        private bool semApi;

        // PowerManager#getCurrentThermalStatus, Android API 29+. Não precisa
        // de permissões e retorna o nível do SO, não graus Celsius.
        internal int Ler()
        {
            try
            {
                if (semApi)
                    return -1;
                if (energia == null)
                {
                    using var versao = new AndroidJavaClass("android.os.Build$VERSION");
                    if (versao.GetStatic<int>("SDK_INT") < 29)
                    {
                        semApi = true;
                        return -1;
                    }
                    using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    using var atividade = unity.GetStatic<AndroidJavaObject>("currentActivity");
                    energia = atividade?.Call<AndroidJavaObject>("getSystemService", "power");
                }
                return energia?.Call<int>("getCurrentThermalStatus") ?? -1;
            }
            catch (AndroidJavaException)
            {
                // Invalida só a referência. A próxima leitura programada
                // tenta obter outra, inclusive após voltar do fundo.
                energia?.Dispose();
                energia = null;
                return -1;
            }
        }
        public void Dispose() { energia?.Dispose(); energia = null; }
#else
        internal int Ler() => -1;
        public void Dispose() { }
#endif
    }
}
