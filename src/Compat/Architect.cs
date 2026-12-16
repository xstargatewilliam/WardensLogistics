using System;
using System.Reflection;
using HarmonyLib;

namespace WardensLogistics.Compat
{
    /// <summary>
    /// Compatibilidade com o ARCHITECT (Davemuziek). Ele tem um vigia que, se o jogo diz que há
    /// uma janela aberta mas a janela do jogo não está ativa por mais de meio segundo, fecha
    /// todas as janelas para destravar. A Central do Wardens é uma janela do mod (não do jogo),
    /// então o vigia a fechava em um segundo. Enquanto a Central está aberta, o contador do
    /// vigia volta a zero a cada quadro. Sem o ARCHITECT instalado, nada acontece.
    /// </summary>
    internal static class Architect
    {
        private static bool _looked;
        private static PropertyInfo _instance;
        private static FieldInfo _desyncSince;

        public static void KeepWindowOpen()
        {
            if (!_looked)
            {
                _looked = true;
                try
                {
                    var type = AccessTools.TypeByName("ARCHITECT.UI.ControllerConfigUi");
                    if (type != null)
                    {
                        _instance = AccessTools.Property(type, "Instance");
                        _desyncSince = AccessTools.Field(type, "_uiDesyncSince");
                        if (_instance != null && _desyncSince != null)
                            Plugin.Log.LogInfo("[Compat] ARCHITECT found: keeping the Warden Hub open with it.");
                    }
                }
                catch (Exception e) { Plugin.Debug("[Compat] ARCHITECT: " + e.Message); }
            }
            if (_instance == null || _desyncSince == null) return;
            try
            {
                var ui = _instance.GetValue(null, null);
                if (ui != null) _desyncSince.SetValue(ui, -1f);
            }
            catch (Exception e)
            {
                Plugin.Debug("[Compat] ARCHITECT: " + e.Message);
                _instance = null; // não insiste a cada quadro se a versão dele mudou
            }
        }
    }
}
