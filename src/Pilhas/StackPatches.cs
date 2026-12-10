using System;
using System.Collections.Generic;
using HarmonyLib;
using SpaceCraft;
using UnityEngine;

namespace WardensLogistics.Pilhas
{
    /// <summary>
    /// Pontos onde o jogo decide capacidade de inventário. Implementação própria; a lista
    /// de pontos que precisam de atenção foi levantada estudando o CheatInventoryStacking
    /// do akarnokd (Apache 2.0) e o código do jogo.
    /// </summary>
    internal static class StackPatches
    {
        // Tipo do item que está entrando, para o "está cheio?" saber se a pilha dele tem espaço.
        [ThreadStatic] private static string _incomingKey;
        [ThreadStatic] private static bool _hasIncoming;

        /// <summary>
        /// Inventory.AddItemInInventory chama IsFull() sem dizer qual item está entrando.
        /// Guardamos o tipo aqui para o IsFull logo em seguida.
        /// </summary>
        [HarmonyPatch(typeof(Inventory), "AddItemInInventory")]
        private static class AddItemInInventoryPatch
        {
            private static void Prefix(WorldObject worldObject)
            {
                if (worldObject == null || worldObject.GetGroup() == null) return;
                _incomingKey = Stacks.Key(worldObject);
                _hasIncoming = true;
            }

            private static void Finalizer() => _hasIncoming = false;
        }

        /// <summary>
        /// Pegar um item do chão e minerar perguntam "a mochila está cheia?" antes de dizer
        /// qual item vai entrar. Sem isso, com todos os espaços ocupados, o jogo recusava
        /// (ou, ao terminar de minerar, descartava) um item que cabia numa pilha que já existe.
        /// </summary>
        private static void Expect(WorldObject wo, Group group = null)
        {
            string key = wo != null && wo.GetGroup() != null ? Stacks.Key(wo)
                       : group != null && !Stacks.VariableIdentity(group) ? group.GetId() : null;
            _incomingKey = key;
            _hasIncoming = key != null;
        }

        [HarmonyPatch(typeof(ActionGrabable), nameof(ActionGrabable.OnAction))]
        private static class GrabExpects
        {
            private static void Prefix(ActionGrabable __instance)
            {
                var woa = __instance.GetComponentInParent<WorldObjectAssociated>();
                var net = __instance.GetComponentInParent<GroupNetworkContainer>();
                Expect(woa != null ? woa.GetWorldObject() : null, net != null ? net.GetGroup() : null);
            }

            private static void Finalizer() => _hasIncoming = false;
        }

        [HarmonyPatch(typeof(ActionMinable), nameof(ActionMinable.OnAction))]
        private static class MineStartExpects
        {
            private static void Prefix(ActionMinable __instance)
            {
                var woa = __instance.GetComponent<WorldObjectAssociated>();
                Expect(woa != null ? woa.GetWorldObject() : null);
            }

            private static void Finalizer() => _hasIncoming = false;
        }

        /// <summary>Fim da mineração (corrotina FinishMining): com a mochila "cheia", o jogo descarta o item.</summary>
        [HarmonyPatch]
        private static class MineFinishExpects
        {
            private static System.Reflection.MethodBase TargetMethod() =>
                AccessTools.EnumeratorMoveNext(AccessTools.Method(typeof(ActionMinable), "FinishMining"));

            private static void Prefix(object __instance)
            {
                var mine = Traverse.Create(__instance).Field("<>4__this").GetValue<ActionMinable>();
                var woa = mine != null ? mine.GetComponent<WorldObjectAssociated>() : null;
                Expect(woa != null ? woa.GetWorldObject() : null);
            }

            private static void Finalizer() => _hasIncoming = false;
        }

        [HarmonyPatch(typeof(Inventory), nameof(Inventory.IsFull))]
        private static class IsFullPatch
        {
            private static bool Prefix(Inventory __instance, ref bool __result, List<WorldObject> ____worldObjectsInInventory, int ____inventorySize, int ____inventoryId)
            {
                string incoming = _hasIncoming ? _incomingKey : LogisticsPatches.DroneItemKey;
                _hasIncoming = false;
                if (____inventoryId == LogisticsPatches.DockingInventory && ____inventoryId > 0) { __result = false; return false; } // drone voltando sempre entra
                if (!Stacks.CanStack(____inventoryId)) return true; // regra original do jogo

                int count = ____worldObjectsInInventory.Count;
                if (count < ____inventorySize) { __result = false; return false; }               // cabe até sem pilhas
                if (Stacks.UninstallMode) { __result = true; return false; }                     // modo desinstalação: regra original
                if (count >= (long)____inventorySize * Stacks.StackSize) { __result = true; return false; } // todas as pilhas cheias

                // Com um item específico: cheio se ele abriria uma pilha além dos espaços.
                // Sem item: cheio se não há espaço para uma pilha nova.
                if (incoming != null)
                {
                    __result = Stacks.SlotsUsedCached(____inventoryId, ____worldObjectsInInventory, incoming) > ____inventorySize;
                    return false;
                }
                int used = Stacks.SlotsUsedCached(____inventoryId, ____worldObjectsInInventory);
                bool noFreeSlot = used >= ____inventorySize;
                // Na logística, um baú de pedido sem espaço livre ainda não está cheio se a
                // pilha de algum item pedido tem espaço (mas acima da capacidade, está cheio).
                if (noFreeSlot && used == ____inventorySize && LogisticsPatches.InScope)
                {
                    var entity = __instance.GetLogisticEntity();
                    if (entity != null && Stacks.MaxPartialRoom(____inventoryId, entity.GetDemandGroups()) > 0) noFreeSlot = false;
                }
                __result = noFreeSlot;
                return false;
            }
        }

        /// <summary>
        /// A contagem de pilhas de cada inventário é guardada para não recontar baús enormes a
        /// cada pergunta. Qualquer mudança no conteúdo (entrar, sair, reordenar) apaga essa
        /// contagem, então trocar um item por outro no mesmo instante não deixa a conta velha.
        /// </summary>
        [HarmonyPatch]
        private static class InvalidateOnChange
        {
            private static IEnumerable<System.Reflection.MethodBase> TargetMethods()
            {
                yield return AccessTools.Method(typeof(Inventory), nameof(Inventory.AddItem));
                yield return AccessTools.Method(typeof(Inventory), nameof(Inventory.RemoveItem));
                yield return AccessTools.Method(typeof(Inventory), nameof(Inventory.RemoveItems), new[] { typeof(System.Collections.ObjectModel.ReadOnlyCollection<WorldObject>) });
                yield return AccessTools.Method(typeof(Inventory), nameof(Inventory.RemoveItems), new[] { typeof(List<Group>) });
                yield return AccessTools.Method(typeof(Inventory), nameof(Inventory.AutoSort));
            }

            private static void Postfix(int ____inventoryId)
            {
                // Roda em toda entrada e saída de item do jogo: nunca pode lançar exceção.
                try { Stacks.Invalidate(____inventoryId); }
                catch (Exception e) { Plugin.Debug("[Stacks] invalidate: " + e.Message); }
            }
        }

        /// <summary>
        /// No convidado, o jogo só traz o inventário de um baú ou máquina quando ele é aberto,
        /// e não passa pelo ponto onde o anfitrião registra os inventários. Sem isto, o
        /// convidado via baús sem pilhas (e só depois de alguns segundos, na segunda abertura).
        /// Registramos o inventário antes de a janela ser desenhada.
        /// </summary>
        [HarmonyPatch(typeof(ActionOpenable), "OpenInventories")]
        private static class RegisterOnOpenPatch
        {
            private static void Prefix(ActionOpenable __instance, Inventory objectInventory)
            {
                if (__instance == null || objectInventory == null) return;
                var woa = __instance.GetComponentInParent<WorldObjectAssociated>();
                var root = woa != null ? woa.gameObject : __instance.gameObject;
                if (Core.ContainerIndex.IsStorageRoot(root)) Stacks.Register(objectInventory);
                else Stacks.TryRegisterMachine(root, objectInventory);
            }
        }

        /// <summary>
        /// Mochila de cada jogador. O anfitrião decide se um item cabe na mochila de um
        /// convidado; para isso, as mochilas de todos os jogadores (não só a de quem está
        /// jogando nesta máquina) são registradas como empilháveis quando o jogo as liga.
        /// </summary>
        [HarmonyPatch(typeof(PlayerBackpack), nameof(PlayerBackpack.SetInventory))]
        private static class PlayerBackpackPatch
        {
            private static void Postfix(Inventory _playerInventory) => Stacks.RegisterBackpack(_playerInventory);
        }

        /// <summary>Antes de carregar um save, esquece os inventários do mundo anterior.</summary>
        [HarmonyPatch(typeof(SavedDataHandler), nameof(SavedDataHandler.LoadSavedData))]
        private static class ResetOnLoad
        {
            private static void Prefix()
            {
                Stacks.ResetAll();
                Core.Net.ResetSession();
            }
        }

        /// <summary>
        /// Quando a mochila diminui (troca de equipamento), o jogo solta no chão o que passou
        /// do novo tamanho. Com pilhas, só sai o que não cabe nas pilhas.
        /// </summary>
        [HarmonyPatch(typeof(Inventory), nameof(Inventory.DropObjectsIfNotEnoughSpace))]
        private static class DropExcessPatch
        {
            private static bool Prefix(ref List<WorldObject> __result, int ____inventoryId, List<WorldObject> ____worldObjectsInInventory,
                int ____inventorySize, Vector3 dropPosition, bool removeOnly)
            {
                if (!Stacks.CanStack(____inventoryId)) return true;
                var dropped = new List<WorldObject>();
                // Conta as pilhas uma vez e já sabe quantos itens do fim precisam sair (sem recontar a cada item).
                var keys = new List<string>(____worldObjectsInInventory.Count);
                foreach (var item in ____worldObjectsInInventory) keys.Add(item != null ? Stacks.Key(item) : null);
                int toDrop = Core.Pure.StackMath.DropUntilFits(keys, Stacks.StackSize, ____inventorySize);
                for (int i = 0; i < toDrop && ____worldObjectsInInventory.Count > 0; i++)
                {
                    int last = ____worldObjectsInInventory.Count - 1;
                    var wo = ____worldObjectsInInventory[last];
                    ____worldObjectsInInventory.RemoveAt(last);
                    dropped.Add(wo);
                    if (!removeOnly && wo != null) WorldObjectsHandler.Instance.DropOnFloor(wo, dropPosition);
                }
                Stacks.Invalidate(____inventoryId);
                __result = dropped;
                return false;
            }
        }

        /// <summary>
        /// Ao carregar o save, o jogo separa a lista de itens de cada inventário com limite de
        /// 8000 partes; o que passasse disso seria perdido. Com pilhas de 250, um baú grande
        /// passa fácil desse número. Refazemos a leitura sem limite (vale com ou sem pilhas).
        /// </summary>
        [HarmonyPatch(typeof(JsonablesHelper), nameof(JsonablesHelper.JsonableToInventory))]
        private static class LoadInventoryPatch
        {
            private static bool Prefix(ref Inventory __result, JsonableInventory jsonableInventory, Dictionary<int, WorldObject> objectMap)
            {
                var items = new List<WorldObject>();
                int invalid = 0, duplicated = 0;
                HashSet<int> seen = null;
                if (!string.IsNullOrEmpty(jsonableInventory.woIds))
                {
                    var parts = jsonableInventory.woIds.Split(',');
                    seen = new HashSet<int>();
                    foreach (var part in parts)
                    {
                        if (part.Length == 0) continue;
                        if (int.TryParse(part, out int id) && objectMap.TryGetValue(id, out var wo))
                        {
                            items.Add(wo); // mesmo comportamento do jogo: nada é "consertado" aqui
                            if (!seen.Add(id)) duplicated++;
                        }
                        else invalid++;
                    }
                }
                // Diagnóstico (sem mudar nada no save): referências que não existem ou repetidas.
                if (invalid > 0 || duplicated > 0)
                    Plugin.Log.LogWarning($"[Save] Inventory {jsonableInventory.id}: {items.Count} item(s) loaded, " +
                        $"{invalid} reference(s) to missing objects ignored, {duplicated} repeated. (The base game does the same; reported for diagnosis.)");
                __result = new Inventory(jsonableInventory.id, jsonableInventory.size, items,
                    GroupsHandler.GetGroupsViaString(jsonableInventory.supplyGrps, new HashSet<Group>()) as HashSet<Group>,
                    GroupsHandler.GetGroupsViaString(jsonableInventory.demandGrps, new HashSet<Group>()) as HashSet<Group>,
                    jsonableInventory.priority);
                return false;
            }
        }

        /// <summary>Registra baús e máquinas assim que o jogo liga o inventário ao objeto (em todos os jogadores).</summary>
        [HarmonyPatch(typeof(InventoryAssociated), nameof(InventoryAssociated.SetInventory))]
        private static class RegisterContainerPatch
        {
            private static void Postfix(InventoryAssociated __instance, Inventory inventory)
            {
                if (inventory == null || __instance == null) return;
                try // roda no carregamento e na construção do jogo: nunca deixa um erro escapar
                {
                    if (Core.ContainerIndex.IsStorage(__instance)) { Stacks.Register(inventory); return; }
                    var woa = __instance.GetComponentInParent<WorldObjectAssociated>();
                    Stacks.TryRegisterMachine(woa != null ? woa.gameObject : __instance.gameObject, inventory);
                }
                catch (Exception e) { Plugin.Log.LogWarning("[Stacks] register: " + e.Message); }
            }
        }

        /// <summary>
        /// O desintegrador tem um segundo inventário (a saída) e os foguetes de troca ligam o
        /// inventário por outro componente.
        /// Registramos a saída quando o jogo a entrega, inclusive para os outros jogadores
        /// (para a tela mostrar as pilhas).
        /// </summary>
        [HarmonyPatch(typeof(InventoryAssociatedProxy), nameof(InventoryAssociatedProxy.GetInventory))]
        private static class ProxyInventoryPatch
        {
            private static void Prefix(InventoryAssociatedProxy __instance, ref Action<Inventory, WorldObject> callback)
            {
                if (__instance == null) return;
                Action<Inventory> register = null;
                var machine = __instance.GetComponentInParent<MachineDisintegrator>();
                if (machine != null && machine.secondInventoryAssociatedProxy == __instance) register = Stacks.RegisterMachine;
                else if (__instance.GetComponent<MachineRocketBackAndForth>() != null) register = Stacks.RegisterRocket;
                if (register == null) return;
                var original = callback;
                callback = (inv, wo) =>
                {
                    register(inv);
                    original?.Invoke(inv, wo);
                };
            }
        }

        /// <summary>
        /// O desintegrador confere o espaço livre da saída contando itens (tamanho − itens).
        /// Com pilhas, o espaço livre é tamanho − pilhas ocupadas. Mesma lógica do jogo, com
        /// essa conta trocada; conservadora (supõe que cada ingrediente abre uma pilha nova).
        /// </summary>
        [HarmonyPatch(typeof(MachineDisintegrator), "TryToDesintegrateAnObjectInInventory")]
        private static class DisintegratorCapacityPatch
        {
            private static bool Prefix(MachineDisintegrator __instance, Inventory ____firstIventory, Inventory ____secondInventory)
            {
                if (____firstIventory == null || ____secondInventory == null) return true;
                int giveXIngredientsBack = __instance.giveXIngredientsBack;
                Stacks.RegisterMachine(____secondInventory);
                // Modo desinstalação: a conta do jogo (espaços físicos) é a certa.
                if (!Stacks.CanStack(____secondInventory) || Stacks.UninstallMode) return true;
                if (____secondInventory.IsFull()) return false;

                var output = ____secondInventory.GetInsideWorldObjects();
                int free = ____secondInventory.GetSize() - Stacks.SlotsUsed(output);
                var input = ____firstIventory.GetInsideWorldObjects();
                for (int i = 0; i < input.Count; i++)
                {
                    var wo = input[i];
                    var recipe = wo?.GetGroup()?.GetRecipe();
                    if (recipe == null) continue;
                    var ingredients = recipe.GetIngredientsGroupInRecipe();
                    if (ingredients.Count <= 0 || free < Mathf.Min(giveXIngredientsBack, ingredients.Count)) continue;

                    var pool = new List<Group>(ingredients);
                    InventoriesHandler.Instance.RemoveItemFromInventory(wo, ____firstIventory, true);
                    for (int j = 0; j < giveXIngredientsBack && pool.Count > 0; j++)
                    {
                        int index = UnityEngine.Random.Range(0, pool.Count);
                        InventoriesHandler.Instance.AddItemToInventory(pool[index], ____secondInventory);
                        pool.RemoveAt(index);
                    }
                    break;
                }
                return false;
            }
        }
    }
}
