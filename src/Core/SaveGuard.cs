using HarmonyLib;
using SpaceCraft;

namespace WardensLogistics.Core
{
    /// <summary>
    /// Proteção do save quando a leitura própria dos inventários não carregou (jogo atualizado).
    /// Nesse caso o jogo volta a cortar a lista de itens de um inventário em 8000 partes: um
    /// inventário maior chega à memória com 7999 itens e o resto fica só no arquivo.
    /// - Ao abrir um mundo, os inventários são conferidos uma vez (Pure/SaveIntegrity). Se algum
    ///   chegou no limite, o mundo fica marcado como suspeito até outro mundo ser aberto: tirar
    ///   itens depois não libera o salvamento, porque o que sumiu continua só no arquivo.
    /// - Sem conferência, ou se ela der erro, o salvamento também fica bloqueado.
    /// - AllowUnsafeSaves (só no arquivo .cfg) libera de propósito, para recuperar.
    /// Fica fora do módulo de pilhas de propósito: precisa funcionar justamente quando ele falha.
    /// </summary>
    internal static class SaveGuard
    {
        internal static readonly Pure.SaveIntegrity Integrity = new Pure.SaveIntegrity();
        private static float _lastNotice = float.NegativeInfinity;

        private static bool LoaderOk => Plugin.ModuleOk(Plugin.ModuleSave);

        /// <summary>Confere os inventários agora (só importa sem a leitura do mod).</summary>
        public static void Check()
        {
            if (LoaderOk || Integrity.Current == Pure.SaveIntegrity.State.Suspect) return;
            try
            {
                var all = InventoriesHandler.Instance != null ? InventoriesHandler.Instance.GetAllInventories() : null;
                if (all == null) return; // ainda não dá: continua "não conferido" (bloqueado)
                int largest = 0;
                foreach (var inv in all.Values)
                    if (inv != null && inv.GetInsideWorldObjects().Count > largest) largest = inv.GetInsideWorldObjects().Count;
                Integrity.Observe(largest);
            }
            catch (System.Exception e)
            {
                Integrity.Failed();
                Plugin.Log.LogWarning("[SaveGuard] check failed, saving stays blocked: " + e.Message);
            }
        }

        public static bool Unsafe()
        {
            if (LoaderOk) return false;
            Check();
            return Integrity.ShouldBlock(LoaderOk, Plugin.AllowUnsafeSaves.Value);
        }

        [HarmonyPatch(typeof(SavedDataHandler), nameof(SavedDataHandler.SaveWorldData))]
        private static class BlockSave
        {
            private static bool Prefix()
            {
                bool block;
                try { block = Unsafe(); }
                catch (System.Exception e)
                {
                    Plugin.Log.LogWarning("[SaveGuard] " + e.Message);
                    block = !LoaderOk && !Plugin.AllowUnsafeSaves.Value; // na dúvida, sem a leitura do mod, não salva
                }
                if (!block) return true;
                Plugin.Log.LogError("[SaveGuard] Save blocked: the mod's inventory loader is not active and this world may have been cut at the base game's 8000-item load limit.");
                if (UnityEngine.Time.unscaledTime - _lastNotice > 60f)
                {
                    _lastNotice = UnityEngine.Time.unscaledTime;
                    Game.Notify(Text.Get("save.blocked"), null, 15f);
                }
                return false;
            }
        }

        /// <summary>Outro save vai abrir: a conferência começa de novo.</summary>
        [HarmonyPatch(typeof(SavedDataHandler), nameof(SavedDataHandler.LoadSavedData))]
        private static class ResetOnLoad
        {
            private static void Prefix() => Integrity.Reset();
        }

        /// <summary>Logo depois de o jogo montar o mundo, antes de o jogador mexer em qualquer coisa.</summary>
        [HarmonyPatch(typeof(PlanetLoader), "HandleDataAfterLoad")]
        private static class CheckAfterLoad
        {
            private static void Postfix() => Check();
        }

        /// <summary>A proteção está instalada no salvamento do jogo? (sem ela, o aviso ao abrir o mundo é outro)</summary>
        public static bool Installed()
        {
            try
            {
                var info = Harmony.GetPatchInfo(AccessTools.Method(typeof(SavedDataHandler), nameof(SavedDataHandler.SaveWorldData)));
                if (info == null) return false;
                foreach (var p in info.Prefixes) if (p.owner == Plugin.Guid) return true;
            }
            catch { }
            return false;
        }
    }
}
