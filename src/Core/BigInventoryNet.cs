using System;
using System.Collections.Generic;
using HarmonyLib;
using SpaceCraft;
using Unity.Netcode;

namespace WardensLogistics.Core
{
    /// <summary>
    /// Inventários enormes (pilhas de 250 em baús grandes) e a rede do jogo.
    ///
    /// O jogo manda o conteúdo de um inventário numa mensagem de no máximo 64 KB: dois números
    /// por item, então cabem cerca de 8000 itens. Acima disso a mensagem estoura e a cadeia do
    /// jogo para (carregamento infinito do save). O anfitrião manda essa mensagem até para si
    /// mesmo, ao carregar o mundo, e do lado dele o conteúdo nem é lido (ele já tem o inventário).
    /// - Para o próprio anfitrião: a mensagem vai sem a lista (a lista é ignorada mesmo).
    /// - Para um convidado: a lista vai cortada no limite, com aviso no log. O convidado vê só
    ///   parte de um baú gigante, mas o jogo não trava. Os itens continuam todos no anfitrião.
    /// </summary>
    internal static class BigInventoryNet
    {
        /// <summary>Itens que cabem numa mensagem (com folga para o cabeçalho).</summary>
        public const int MaxItemsPerMessage = 7900;
        private static readonly int[] Empty = new int[0];
        private static readonly HashSet<int> Warned = new HashSet<int>();

        [HarmonyPatch(typeof(InventoriesHandler), "RetrieveInventoryClientRpc")]
        private static class Retrieve
        {
            private static void Prefix(int inventoryId, ref int[] content, ref int[] contentIds, ClientRpcParams clientRpcParams)
            {
                try { Fit(inventoryId, ref content, ref contentIds, clientRpcParams); }
                catch (Exception e) { Plugin.Log.LogWarning("[Net] big inventory: " + e.Message); }
            }
        }

        [HarmonyPatch(typeof(InventoriesHandler), "DirtyInventoryClientRpc")]
        private static class Dirty
        {
            private static void Prefix(int inventoryId, ref int[] content, ref int[] contentIds, ClientRpcParams clientRpcParams)
            {
                try { Fit(inventoryId, ref content, ref contentIds, clientRpcParams); }
                catch (Exception e) { Plugin.Log.LogWarning("[Net] big inventory: " + e.Message); }
            }
        }

        private static void Fit(int inventoryId, ref int[] content, ref int[] contentIds, ClientRpcParams p)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsServer) return;
            if (OnlyLocal(p, nm.LocalClientId))
            {
                // Do lado do anfitrião a lista não é usada: o inventário já está na memória dele.
                content = Empty;
                contentIds = Empty;
                return;
            }
            int n = Math.Max(content?.Length ?? 0, contentIds?.Length ?? 0);
            if (n <= MaxItemsPerMessage) return;
            content = Cut(content);
            contentIds = Cut(contentIds);
            if (Warned.Add(inventoryId))
                Plugin.Log.LogWarning($"[Net] Inventory {inventoryId} has {n} items, more than one network message can carry. " +
                    $"Guests see the first {MaxItemsPerMessage}; all items stay on the host.");
        }

        private static int[] Cut(int[] list)
        {
            if (list == null || list.Length <= MaxItemsPerMessage) return list;
            var cut = new int[MaxItemsPerMessage];
            Array.Copy(list, cut, MaxItemsPerMessage);
            return cut;
        }

        /// <summary>A mensagem vai só para o próprio anfitrião (nenhum convidado na lista).</summary>
        private static bool OnlyLocal(ClientRpcParams p, ulong local)
        {
            var send = p.Send;
            if (send.TargetClientIdsNativeArray.HasValue)
            {
                var ids = send.TargetClientIdsNativeArray.Value;
                if (!ids.IsCreated || ids.Length == 0) return false;
                for (int i = 0; i < ids.Length; i++) if (ids[i] != local) return false;
                return true;
            }
            if (send.TargetClientIds != null)
            {
                int count = 0;
                foreach (var id in send.TargetClientIds) { if (id != local) return false; count++; }
                return count > 0;
            }
            return false; // sem lista = todos os jogadores
        }
    }
}
