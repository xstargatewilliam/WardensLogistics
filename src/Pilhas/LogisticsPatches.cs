using System;
using System.Collections.Generic;
using System.Reflection;
using HarmonyLib;
using SpaceCraft;

namespace WardensLogistics.Pilhas
{
    /// <summary>
    /// Pilhas fase 3: a logística de drones. O jogo calcula quantas entregas um baú de
    /// pedido ainda aceita como "tamanho − itens − entregas a caminho". Com pilhas, um baú
    /// de 30 espaços parava de receber ao chegar em 30 itens. Enquanto o gerente de
    /// logística faz essa conta, o tamanho do inventário passa a valer
    /// "itens + quantos ainda cabem", e "está cheio?" considera os itens que o baú pede.
    /// Tudo isso roda só no servidor (quem hospeda), como a logística do jogo.
    /// </summary>
    internal static class LogisticsPatches
    {
        [ThreadStatic] private static int _scope;
        [ThreadStatic] private static string _droneItemKey;
        [ThreadStatic] private static Drone _rescueDrone;
        [ThreadStatic] private static WorldObject _rescueItem;

        /// <summary>Dentro da conta da logística.</summary>
        public static bool InScope => _scope > 0;

        /// <summary>
        /// Roda uma análise com as mesmas regras que os drones usam (capacidade por pilha,
        /// buffer oferecendo o que pede). Usado pelo Raio-x, para o diagnóstico não divergir.
        /// </summary>
        public static T WithLogisticsRules<T>(Func<T> analysis)
        {
            _scope++;
            var demand = CurrentDemand;
            CurrentDemand = null; // nenhum baú de pedido "atual": buffers contam como fornecedores
            try { return analysis(); }
            finally { _scope--; CurrentDemand = demand; }
        }

        /// <summary>Baú de pedido que a logística está atendendo agora (para o buffer).</summary>
        public static Inventory CurrentDemand { get; private set; }


        /// <summary>
        /// Mecanismos do mapa que disparam com o inventário exatamente cheio (reator de fusão e
        /// portas da DLC tóxica, por exemplo): nunca empilham. Marcados quando o jogo liga o
        /// inventário a eles (a primeira chamada de OnInventoryModified), venha o baú de onde vier.
        /// </summary>
        [HarmonyPatch]
        private static class MechanismsNeverStack
        {
            private static System.Collections.Generic.IEnumerable<System.Reflection.MethodBase> TargetMethods()
            {
                foreach (var t in Core.ContainerIndex.Mechanisms)
                {
                    var m = AccessTools.Method(t, "OnInventoryModified");
                    if (m != null) yield return m;
                }
            }

            private static void Prefix(object __instance)
            {
                var inv = Traverse.Create(__instance).Field("_inventory").GetValue<Inventory>();
                if (inv != null && Stacks.CanStack(inv)) Plugin.Log.LogInfo($"[Stacks] {__instance.GetType().Name}: inventory {inv.GetId()} no longer stacks (map mechanism).");
                Stacks.Forbid(inv);
            }
        }

        /// <summary>Estação de drones: nunca empilha (marcada quando o jogo liga o inventário a ela).</summary>
        [HarmonyPatch(typeof(MachineDroneStation), nameof(MachineDroneStation.SetDroneStationInventory))]
        private static class DroneStationNeverStacks
        {
            private static void Postfix(Inventory inventory) => Stacks.Forbid(inventory);
        }

        /// <summary>Inventário da estação recebendo um drone que volta (ou -1).</summary>
        [ThreadStatic] private static int _docking;
        public static int DockingInventory => _docking;

        /// <summary>
        /// Drone voltando para uma estação cheia sempre entra. No jogo original isso só
        /// acontece quando uma estação é destruída com drones fora; com a 0.11.12 ou anterior,
        /// também quando uma estação foi tratada como baú e guardou drones a mais. Sem isto,
        /// esses drones ficam parados no ar em volta da estação para sempre (e pesam no jogo).
        /// Não cria drones: só deixa os que já existem descansarem.
        /// </summary>
        [HarmonyPatch(typeof(MachineDroneStation), nameof(MachineDroneStation.ReturnDroneToStation))]
        private static class DroneAlwaysDocks
        {
            private static void Prefix(MachineDroneStation __instance)
            {
                var inv = __instance != null ? __instance.GetDroneStationInventory() : null;
                _docking = inv != null ? inv.GetId() : -1;
            }

            private static void Finalizer() => _docking = -1;
        }

        /// <summary>Item que um drone carrega procurando onde entregar (ou null).</summary>
        public static string DroneItemKey => _droneItemKey;

        /// <summary>Tamanho "virtual" usado só dentro da conta da logística.</summary>
        [HarmonyPatch(typeof(Inventory), nameof(Inventory.GetSize))]
        private static class SizePatch
        {
            private static void Postfix(Inventory __instance, int ____inventorySize, ref int __result)
            {
                if (_scope <= 0) return;
                CurrentDemand = __instance; // o jogo pede o tamanho do baú de pedido antes de procurar fornecedores
                if (!Stacks.CanStack(__instance) || Stacks.UninstallMode) return; // modo desinstalação: conta original
                var entity = __instance.GetLogisticEntity();
                var groups = entity != null ? RoomyGroups(__instance, ____inventorySize, entity.GetDemandGroups()) : null;
                var items = __instance.GetInsideWorldObjects();
                int free = ____inventorySize - Stacks.SlotsUsedCached(__instance.GetId(), items);
                int minPartial = Stacks.PartialRoom(__instance.GetId(), groups);
                // Itens que só empilham com cópias idênticas (DNA, características, projetos): cada
                // um pode precisar de um espaço só dele, então a conta fica no pior caso.
                int capacity = entity != null && Stacks.AnyVariableIdentity(entity.GetDemandGroups())
                    ? items.Count + System.Math.Max(0, free)
                    : items.Count + Core.Pure.StackMath.SafeDemandCapacity(free, groups != null ? groups.Count : 0, Stacks.StackSize, minPartial);
                if (capacity > __result) __result = capacity;
            }
        }

        /// <summary>
        /// Itens pedidos que ainda cabem no baú. Sem espaço livre, só cabem os tipos com pilha
        /// aberta incompleta: um baú com ferro 100/250 e titânio 250/250 continua recebendo
        /// ferro (até 150) e deixa de pedir titânio. Assim a conta da logística não zera por
        /// causa de um item cheio, nem promete espaço que não existe.
        /// </summary>
        private static HashSet<Group> RoomyGroups(Inventory inventory, int realSize, HashSet<Group> groups)
        {
            if (groups == null || groups.Count == 0) return groups;
            var items = inventory.GetInsideWorldObjects();
            int used = Stacks.SlotsUsedCached(inventory.GetId(), items);
            if (used < realSize) return groups;           // há espaço para pilha nova
            if (used > realSize) return new HashSet<Group>(); // acima da capacidade: nada cabe
            if (_roomyFrame != UnityEngine.Time.frameCount) { Roomy.Clear(); _roomyFrame = UnityEngine.Time.frameCount; }
            if (Roomy.TryGetValue(inventory.GetId(), out var cached)) return cached;
            var result = new HashSet<Group>();
            foreach (var g in groups)
                if (g != null && Stacks.PartialRoom(inventory.GetId(), new[] { g }) > 0) result.Add(g);
            Roomy[inventory.GetId()] = result;
            return result;
        }

        private static readonly Dictionary<int, HashSet<Group>> Roomy = new Dictionary<int, HashSet<Group>>();

        public static void Forget(int inventoryId) => Roomy.Remove(inventoryId);

        /// <summary>Itens pedidos que ainda cabem neste baú (para o Raio-x: pares baú + item).</summary>
        public static HashSet<Group> DemandGroupsWithRoom(Inventory inventory)
        {
            var entity = inventory?.GetLogisticEntity();
            if (entity == null) return new HashSet<Group>();
            var groups = entity.GetDemandGroups();
            if (!Stacks.CanStack(inventory) || Stacks.UninstallMode)
                return inventory.GetInsideWorldObjects().Count < Core.GameFields.InventorySize(inventory) ? groups : new HashSet<Group>();
            return RoomyGroups(inventory, Core.GameFields.InventorySize(inventory), groups);
        }
        private static int _roomyFrame = -1;

        /// <summary>
        /// Enquanto a logística procura entregas para um baú de pedido sem espaço livre, ele só
        /// "pede" os itens que ainda cabem nas pilhas abertas (ver RoomyGroups).
        /// </summary>
        [HarmonyPatch(typeof(LogisticEntity), nameof(LogisticEntity.GetDemandGroups))]
        private static class DemandGroupsPatch
        {
            private static void Postfix(LogisticEntity __instance, ref HashSet<Group> __result)
            {
                if (_scope <= 0 || CurrentDemand == null || __result == null || __result.Count == 0) return;
                if (!Stacks.CanStack(CurrentDemand) || Stacks.UninstallMode) return;
                if (CurrentDemand.GetLogisticEntity() != __instance) return;
                __result = RoomyGroups(CurrentDemand, Core.GameFields.InventorySize(CurrentDemand), __result);
            }
        }


        [HarmonyPatch]
        private static class SetTasksPatch
        {
            private static MethodBase TargetMethod() =>
                AccessTools.EnumeratorMoveNext(AccessTools.Method(typeof(LogisticManager), "SetLogisticTasks"));

            private static void Prefix()
            {
                _scope++;
                var manager = Managers.GetManager<LogisticManager>();
                if (manager != null) Armazem.Buffer.Sync(Core.GameFields.Demands(manager), Core.GameFields.Supplies(manager));
            }
            private static void Finalizer() { if (_scope > 0) _scope--; CurrentDemand = null; }
        }

        [HarmonyPatch(typeof(LogisticManager), nameof(LogisticManager.SetInventoryStatusInLogistics))]
        private static class StatusPatch
        {
            private static void Prefix() => _scope++;
            private static void Finalizer() { if (_scope > 0) _scope--; }
        }

        [HarmonyPatch(typeof(LogisticManager), "AddNewDemandInventory")]
        private static class AddDemandPatch
        {
            private static void Prefix() => _scope++;
            private static void Finalizer() { if (_scope > 0) _scope--; }
        }

        /// <summary>
        /// Um drone com item sem destino procura outro baú de pedido; se não acha, o jogo
        /// destrói o item. Dizemos ao "está cheio?" qual item é, para que um baú com pilha
        /// aberta desse item conte como destino.
        /// </summary>
        [HarmonyPatch(typeof(LogisticManager), "FindDemandForDroneOrDestroyContent")]
        private static class DroneRedirectPatch
        {
            private static void Prefix(Drone drone)
            {
                var items = drone != null && drone.GetDroneInventory() != null ? drone.GetDroneInventory().GetInsideWorldObjects() : null;
                _droneItemKey = items != null && items.Count > 0 && items[0] != null ? Stacks.Key(items[0]) : null;
                _rescueDrone = drone;
                _rescueItem = items != null && items.Count > 0 ? items[0] : null;
            }

            private static void Finalizer() { _droneItemKey = null; _rescueDrone = null; _rescueItem = null; }
        }

        /// <summary>
        /// Quando o drone não acha nenhum baú de pedido, o jogo destrói o item que ele
        /// carrega. Antes disso, tentamos devolver: primeiro a um baú que oferece esse item,
        /// depois a qualquer baú do jogador que já tenha esse item ou tenha espaço. Só se
        /// nada disso existir o item é destruído, como no jogo original.
        /// </summary>
        [HarmonyPatch(typeof(WorldObjectsHandler), nameof(WorldObjectsHandler.DestroyWorldObject), new[] { typeof(WorldObject), typeof(bool) })]
        private static class DroneRescuePatch
        {
            private static bool Prefix(WorldObject worldObject)
            {
                if (_rescueItem == null || worldObject != _rescueItem || _rescueDrone == null) return true;
                if (!Plugin.DroneRescue.Value) return true;
                var drone = _rescueDrone;
                var item = _rescueItem;
                _rescueItem = null; // uma tentativa só
                try
                {
                    var target = FindReturnPlace(drone, item);
                    if (target == null) return true;
                    var droneInventory = drone.GetDroneInventory();
                    // Se a devolução falhar (o baú encheu nesse meio-tempo), o item é destruído
                    // como no jogo original, para o drone não ficar preso carregando-o.
                    InventoriesHandler.Instance.TransferItem(droneInventory, target, item, ok =>
                    {
                        if (ok)
                        {
                            if (Plugin.DebugLog.Value) Plugin.Log.LogInfo($"[Drone] Returned {item.GetGroup()?.GetId()} to inventory {target.GetId()} instead of destroying it.");
                            return;
                        }
                        if (droneInventory != null && droneInventory.GetInsideWorldObjects().Contains(item))
                            WorldObjectsHandler.Instance.DestroyWorldObject(item); // _rescueItem já é null: não entra de novo aqui
                    });
                    return false;
                }
                catch (Exception e)
                {
                    Plugin.Log.LogWarning("[Drone] rescue: " + e.Message);
                    return true;
                }
            }

            private static Inventory FindReturnPlace(Drone drone, WorldObject item)
            {
                var group = item.GetGroup();
                var manager = Managers.GetManager<LogisticManager>();
                if (group == null || manager == null) return null;
                int planet = drone.GetDronePlanetHash();
                string key = Stacks.Key(item);

                // 1. Um baú que oferece este item.
                foreach (var inv in Core.GameFields.Supplies(manager))
                {
                    var e = inv?.GetLogisticEntity();
                    if (e == null || e.GetPlanetHash() != planet || !e.GetSupplyGroups().Contains(group)) continue;
                    if (Fits(inv, item, key)) return inv;
                }
                // 2. Qualquer baú do jogador (no planeta carregado) que já tenha o item; depois, um com espaço.
                var loader = Managers.GetManager<PlanetLoader>();
                if (loader?.GetCurrentPlanetData() == null || loader.GetCurrentPlanetData().GetPlanetHash() != planet) return null;
                Inventory withRoom = null;
                foreach (var c in Core.ContainerIndex.All())
                {
                    var inv = c.Inventory;
                    if (inv == null || !Fits(inv, item, key)) continue;
                    foreach (var wo in inv.GetInsideWorldObjects())
                        if (wo != null && wo.GetGroup() == group) return inv;
                    if (withRoom == null) withRoom = inv;
                }
                return withRoom;
            }


            private static bool Fits(Inventory inv, WorldObject item, string key)
            {
                if (!inv.GetIsAuthorized(item)) return false;
                var items = inv.GetInsideWorldObjects();
                int size = Core.GameFields.InventorySize(inv); // o tamanho real, não o "virtual" da conta da logística
                if (items.Count < size) return true;
                if (!Stacks.CanStack(inv) || Stacks.UninstallMode) return false;
                return Stacks.SlotsUsed(items, key) <= size;
            }
        }
    }
}
