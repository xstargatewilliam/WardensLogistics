using System;
using System.Collections.Generic;
using HarmonyLib;
using WardensLogistics.Core;
using SpaceCraft;
using UnityEngine;

namespace WardensLogistics.Armazem
{
    /// <summary>
    /// Construir e craftar usando ingredientes dos baús próximos (sucessor do Craft From Containers).
    ///
    /// Disponibilidade: quando o jogo pergunta se a mochila tem os ingredientes,
    /// completamos a resposta com o que existe nos baús do índice. A contagem fica em
    /// cache por frame, então o menu de construção não refaz a varredura a cada checagem.
    ///
    /// Consumo: quando o jogo vai remover ingredientes da mochila, removemos dos baús
    /// o que faltar, pela função oficial de remoção (que sincroniza em multiplayer),
    /// e passamos ao jogo só o que a mochila realmente tem. O servidor aceita
    /// remoções parciais, então o fluxo de construção continua normal.
    /// </summary>
    internal static class PullFromContainers
    {
        private static string Ids(List<Group> groups)
        {
            var ids = new List<string>(groups.Count);
            foreach (var g in groups) ids.Add(g == null ? "null" : g.GetId());
            return string.Join(",", ids);
        }

        [ThreadStatic] private static int _guard;
        private static int _countsFrame = -1;
        private static readonly Dictionary<Group, int> Counts = new Dictionary<Group, int>();

        private static bool Active => Plugin.PullEnabled.Value && Plugin.ModuleOk(Plugin.ModulePull) && _guard == 0 && !Game.FreeCraft && Progress.Unlocked(Progress.Feature.Pull);

        public static void Toggle()
        {
            Plugin.PullEnabled.Value = !Plugin.PullEnabled.Value;
            Game.Notify(Text.Get(Plugin.PullEnabled.Value ? "pull.on" : "pull.off"));
        }

        private static Dictionary<Group, int> NearbyCounts()
        {
            if (_countsFrame == Time.frameCount) return Counts;
            _countsFrame = Time.frameCount;
            Counts.Clear();
            foreach (var c in ContainerIndex.Nearby(Plugin.PullRadius))
            {
                foreach (var wo in c.Inventory.GetInsideWorldObjects())
                {
                    var g = wo?.GetGroup();
                    if (g == null) continue;
                    Counts.TryGetValue(g, out int n);
                    Counts[g] = n + 1;
                }
            }
            return Counts;
        }

        [HarmonyPatch(typeof(Inventory), nameof(Inventory.ItemsContainsStatus))]
        private static class Availability
        {
            private static void Postfix(Inventory __instance, List<bool> __result, List<Group> groups)
            {
                // Roda dentro do menu de construção do jogo: um erro aqui não pode escapar.
                try { Apply(__instance, __result, groups); }
                catch (Exception e) { Plugin.Log.LogWarning("[Pull] availability: " + e.Message); }
            }

            private static void Apply(Inventory __instance, List<bool> __result, List<Group> groups)
            {
                if (!Active || __result == null || groups == null || !__result.Contains(false)) return;
                if (__instance != Game.Backpack) return;

                var available = NearbyCounts();
                if (available.Count == 0) return;

                var used = new Dictionary<Group, int>();
                for (int i = 0; i < __result.Count && i < groups.Count; i++)
                {
                    if (__result[i]) continue;
                    var g = groups[i];
                    if (g == null || !available.TryGetValue(g, out int have)) continue;
                    used.TryGetValue(g, out int u);
                    if (u >= have) continue;
                    __result[i] = true;
                    used[g] = u + 1;
                }
            }
        }

        /// <summary>
        /// Tira os itens de um baú. O jogo (como no original) não espera essa resposta para
        /// construir, então se o servidor recusar (outro jogador pegou o item no meio do
        /// caminho), a construção já aconteceu: o mod cobra a diferença procurando o mesmo
        /// item em outro baú próximo e, por último, na mochila. Assim nada sai de graça.
        /// </summary>
        /// <summary>Muda a cada save carregado: respostas atrasadas de outro mundo são ignoradas.</summary>
        internal static int Session;

        private sealed class Operation
        {
            public int Session;
            public List<ContainerEntry> Containers;
            public Inventory Backpack;
        }

        private static void RemoveFromContainer(Operation op, Inventory source, List<WorldObject> items, bool destroy, int retriesLeft)
        {
            int invId = source.GetId();
            var groups = new List<Group>(items.Count);
            foreach (var wo in items) groups.Add(wo.GetGroup());
            InventoriesHandler.Instance.RemoveItemsFromInventory(items.AsReadOnly(), source, destroy, displayInformation: true, ok =>
            {
                if (Trace.On) Plugin.Log.LogInfo($"[Pull] Server reply for container {invId} ({items.Count} item(s)): success={ok} | {Trace.State()}");
                if (!ok) Compensate(op, groups, destroy, retriesLeft);
            });
        }

        private static void Compensate(Operation op, List<Group> groups, bool destroy, int retriesLeft)
        {
            if (op.Session != Session) return; // outro save: não mexe em nada
            try
            {
                var plan = new Dictionary<Inventory, List<WorldObject>>();
                var taken = new HashSet<WorldObject>();
                var missing = new List<Group>();
                var containers = retriesLeft > 0 ? op.Containers : new List<ContainerEntry>();
                foreach (var g in groups)
                {
                    WorldObject found = null;
                    Inventory source = null;
                    foreach (var c in containers)
                    {
                        foreach (var wo in c.Inventory.GetInsideWorldObjects())
                            if (wo != null && wo.GetGroup() == g && !taken.Contains(wo)) { found = wo; break; }
                        if (found != null) { source = c.Inventory; break; }
                    }
                    if (found == null) { missing.Add(g); continue; }
                    taken.Add(found);
                    if (!plan.TryGetValue(source, out var list)) plan[source] = list = new List<WorldObject>();
                    list.Add(found);
                }
                _guard++;
                try
                {
                    foreach (var pair in plan) RemoveFromContainer(op, pair.Key, pair.Value, destroy, retriesLeft - 1);
                    // O que não está em nenhum baú sai da mochila de quem construiu (o servidor tira o que houver).
                    if (missing.Count > 0 && op.Backpack != null)
                        InventoriesHandler.Instance.RemoveItemsFromInventory(missing, op.Backpack, destroy, displayInformation: true,
                            ok => Plugin.Log.LogWarning($"[Pull] Charged {missing.Count} missing ingredient(s) to the backpack: success={ok}. " +
                                "If something was not found anywhere, the build already happened (the base game does not wait for the removal either)."));
                }
                finally { _guard--; }
                Plugin.Log.LogWarning($"[Pull] A container refused the removal (someone took the items first). Charged {taken.Count} from other containers, {missing.Count} from the backpack.");
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Pull] compensate: " + e.Message); }
        }

        [HarmonyPatch(typeof(InventoriesHandler), nameof(InventoriesHandler.RemoveItemsFromInventory),
            new[] { typeof(List<Group>), typeof(Inventory), typeof(bool), typeof(bool), typeof(Action<bool>) })]
        private static class Consumption
        {
            private static void Prefix(ref List<Group> groups, Inventory inventory, bool destroy)
            {
                // Roda dentro da resposta de rede da construção: se escapar um erro daqui, o jogo
                // perde o fio das respostas e para de construir até reiniciar. Na dúvida, o jogo
                // segue sozinho (tira da mochila o que houver).
                try { Take(ref groups, inventory, destroy); }
                catch (Exception e) { Plugin.Log.LogError("[Pull] consumption failed, the game removes from the backpack instead: " + e); }
            }

            private static void Take(ref List<Group> groups, Inventory inventory, bool destroy)
            {
                if (!Active || groups == null || groups.Count == 0 || inventory == null) return;
                if (inventory != Game.Backpack) return;

                List<bool> inBackpack;
                _guard++;
                try { inBackpack = inventory.ItemsContainsStatus(groups); }
                finally { _guard--; }
                if (Trace.On)
                    Plugin.Log.LogInfo($"[Pull] Remove request: [{Ids(groups)}] inBackpack=[{string.Join(",", inBackpack)}] | {Trace.State()}");
                if (!inBackpack.Contains(false)) return;

                var keep = new List<Group>(groups.Count);
                var plan = new Dictionary<Inventory, List<WorldObject>>();
                var taken = new HashSet<WorldObject>();
                var containers = ContainerIndex.Nearby(Plugin.PullRadius);

                for (int i = 0; i < groups.Count; i++)
                {
                    var g = groups[i];
                    if (inBackpack[i]) { keep.Add(g); continue; }

                    WorldObject found = null;
                    Inventory source = null;
                    foreach (var c in containers)
                    {
                        foreach (var wo in c.Inventory.GetInsideWorldObjects())
                        {
                            if (wo != null && wo.GetGroup() == g && !taken.Contains(wo)) { found = wo; break; }
                        }
                        if (found != null) { source = c.Inventory; break; }
                    }

                    if (found == null) { keep.Add(g); continue; } // nada nos baús: o jogo segue como faria
                    taken.Add(found);
                    if (!plan.TryGetValue(source, out var list)) plan[source] = list = new List<WorldObject>();
                    list.Add(found);
                }

                if (plan.Count == 0) return;

                _guard++;
                try
                {
                    // A compensação, se precisar, só usa os baús que estavam ao alcance na hora da
                    // construção e só vale nesta mesma sessão de jogo.
                    // Cópia: a lista de Nearby() é reaproveitada pela próxima consulta.
                    var op = new Operation { Session = Session, Containers = new List<ContainerEntry>(containers), Backpack = inventory };
                    foreach (var pair in plan)
                        RemoveFromContainer(op, pair.Key, pair.Value, destroy, retriesLeft: 2);
                }
                finally { _guard--; }

                // Nova lista (nunca alterar a original: pode ser a lista da própria receita).
                groups = keep;
                Plugin.Debug($"[Pull] Took {taken.Count} ingredient(s) from {plan.Count} container(s); backpack keeps [{Ids(keep)}] | {Trace.State()}");
            }
        }
    }
}
