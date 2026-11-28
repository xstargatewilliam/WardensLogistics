using HarmonyLib;
using SpaceCraft;

namespace WardensLogistics.Core
{
    /// <summary>
    /// Proteção do save quando a leitura própria dos inventários não carregou (jogo atualizado).
    /// Nesse caso o jogo volta a cortar a lista de itens de um inventário em 8000 partes: um
    /// inventário maior chega à memória com 7999 itens e o resto fica só no arquivo. Enquanto
    /// algum inventário estiver nesse limite, o mod impede que o jogo salve (inclusive o
    /// salvamento automático), para o arquivo em disco continuar inteiro até o mod ser
    /// atualizado. Sem inventários nesse limite, nada foi perdido e o jogo salva normalmente.
    /// Fica fora do módulo de pilhas de propósito: precisa funcionar justamente quando ele falha.
    /// </summary>
    [HarmonyPatch(typeof(SavedDataHandler), nameof(SavedDataHandler.SaveWorldData))]
    internal static class SaveGuard
    {
        private const int VanillaSplitLimit = 7999;
        private static float _lastNotice = float.NegativeInfinity;

        public static bool Unsafe()
        {
            if (Plugin.ModuleOk(Plugin.ModuleSave) || Plugin.AllowUnsafeSaves.Value) return false;
            var all = InventoriesHandler.Instance != null ? InventoriesHandler.Instance.GetAllInventories() : null;
            if (all == null) return true; // não dá para conferir: melhor não salvar
            foreach (var inv in all.Values)
                if (inv != null && inv.GetInsideWorldObjects().Count >= VanillaSplitLimit) return true;
            return false;
        }

        private static bool Prefix()
        {
            bool block;
            try { block = Unsafe(); }
            catch (System.Exception e) { Plugin.Log.LogWarning("[SaveGuard] " + e.Message); return true; }
            if (!block) return true;
            Plugin.Log.LogError("[SaveGuard] Save blocked: an inventory is at the base game's 8000-item load limit and the mod's loader is not active.");
            if (UnityEngine.Time.unscaledTime - _lastNotice > 60f)
            {
                _lastNotice = UnityEngine.Time.unscaledTime;
                Game.Notify(Text.Get("save.blocked"), null, 15f);
            }
            return false;
        }
    }
}
