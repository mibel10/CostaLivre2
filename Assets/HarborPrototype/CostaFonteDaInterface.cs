using System;
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
using UnityEngine;

namespace CostaLivre
{
    internal static class CostaFonteDaInterface
    {
        private static bool verificada;
        private static Font compat;
        private static Font padrao;
        private static GUISkin skinCompat;

        // Argumento explícito para comparar a renderização sem mudar preferências ou saves.
        internal static Font Compatibilidade()
        {
            if (verificada) return compat;
            verificada = true;
            bool forcada = Array.Exists(Environment.GetCommandLineArgs(),
                arg => string.Equals(arg, "-costa-font-compat", StringComparison.OrdinalIgnoreCase));
            if (!forcada && !RodandoNoWine()) return null;
            compat = Resources.Load<Font>("Harbor/CostaCompat");
            if (compat == null || !compat.HasCharacter('A') || !compat.HasCharacter('ã'))
            {
                compat = null;
                Debug.LogWarning("[CostaFont] Fonte empacotada indisponível. Mantendo a fonte da Unity.");
            }
            else
                Debug.Log("[CostaFont] Fonte embutida ativa para menu, HUD e placas.");
            return compat;
        }

        internal static Font Fonte()
        {
            Font fonte = Compatibilidade();
            if (fonte != null) return fonte;
            if (padrao == null) padrao = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            return padrao;
        }

        // Só dentro de OnGUI. O clone mantém os estilos sem alterar a skin compartilhada.
        internal static GUISkin SkinDeCompatibilidade(GUISkin atual)
        {
            Font fonte = Compatibilidade();
            if (atual == null || fonte == null) return null;
            if (skinCompat == null)
            {
                skinCompat = UnityEngine.Object.Instantiate(atual);
                skinCompat.hideFlags = HideFlags.HideAndDontSave;
                skinCompat.font = fonte;
            }
            return skinCompat;
        }

        private static bool RodandoNoWine()
        {
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
            try
            {
                IntPtr ntdll = GetModuleHandle("ntdll.dll");
                // Só consultamos se existe no módulo do processo; não executamos o símbolo.
                return ntdll != IntPtr.Zero && GetProcAddress(ntdll, "wine_get_version") != IntPtr.Zero;
            }
            catch (DllNotFoundException) { return false; }
            catch (EntryPointNotFoundException) { return false; }
#else
            return false;
#endif
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        [DllImport("kernel32.dll", EntryPoint = "GetModuleHandleW", ExactSpelling = true, CharSet = CharSet.Unicode)]
        private static extern IntPtr GetModuleHandle(string module);

        [DllImport("kernel32.dll", ExactSpelling = true, CharSet = CharSet.Ansi)]
        private static extern IntPtr GetProcAddress(IntPtr module, string name);
#endif
    }
}
