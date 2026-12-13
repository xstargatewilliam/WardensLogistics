using System.Collections.Generic;
using HarmonyLib;
using SpaceCraft;

namespace WardensLogistics.Core
{
    /// <summary>
    /// Todos os campos privados do jogo que o mod lê, num lugar só. Cada acesso é preparado
    /// com proteção: se uma atualização do jogo renomear um campo, o acesso fica vazio (em vez
    /// de derrubar a classe inteira que o usa) e Validate() desliga o módulo que depende dele.
    /// Nenhuma outra classe do mod guarda acesso por reflexão em inicializador estático.
    /// </summary>
    internal static class GameFields
    {
        private static readonly List<string> Missing = new List<string>();

        private static AccessTools.FieldRef<T, F> Try<T, F>(string name)
        {
            try { return AccessTools.FieldRefAccess<T, F>(name); }
            catch (System.Exception)
            {
                Missing.Add(typeof(T).Name + "." + name);
                return null;
            }
        }

        private static readonly AccessTools.FieldRef<Inventory, int> InventorySizeRef = Try<Inventory, int>("_inventorySize");
        private static readonly AccessTools.FieldRef<LogisticManager, List<Inventory>> DemandsRef = Try<LogisticManager, List<Inventory>>("_demandInventories");
        private static readonly AccessTools.FieldRef<LogisticManager, List<Inventory>> SuppliesRef = Try<LogisticManager, List<Inventory>>("_supplyInventories");
        private static readonly AccessTools.FieldRef<LogisticManager, HashSet<Drone>> FleetRef = Try<LogisticManager, HashSet<Drone>>("_droneFleet");
        private static readonly AccessTools.FieldRef<LogisticManager, HashSet<MachineDroneStation>> StationsRef = Try<LogisticManager, HashSet<MachineDroneStation>>("_allDroneStations");
        private static readonly AccessTools.FieldRef<InventoryAssociatedProxy, int> ProxyIdRef = Try<InventoryAssociatedProxy, int>("_inventoryId");
        private static readonly AccessTools.FieldRef<InventoryAssociatedProxy, int> ProxySecondaryRef = Try<InventoryAssociatedProxy, int>("_secondaryInventoryIndex");
        private static readonly AccessTools.FieldRef<InventoryAssociatedProxy, WorldObject> ProxyWorldObjectRef = Try<InventoryAssociatedProxy, WorldObject>("_worldObject");
        private static readonly AccessTools.FieldRef<InventoriesHandler, object> QueueRef = Try<InventoriesHandler, object>("_callbackAddOrRemoveQueue");

        /// <summary>Tamanho real do inventário (fora da conta "virtual" da logística).</summary>
        public static int InventorySize(Inventory inv) => InventorySizeRef != null ? InventorySizeRef(inv) : inv.GetSize();

        public static List<Inventory> Demands(LogisticManager lm) => DemandsRef != null ? DemandsRef(lm) : new List<Inventory>();
        public static List<Inventory> Supplies(LogisticManager lm) => SuppliesRef != null ? SuppliesRef(lm) : new List<Inventory>();
        public static HashSet<Drone> Fleet(LogisticManager lm) => FleetRef != null ? FleetRef(lm) : new HashSet<Drone>();
        public static HashSet<MachineDroneStation> Stations(LogisticManager lm) => StationsRef != null ? StationsRef(lm) : new HashSet<MachineDroneStation>();
        /// <summary>
        /// Id do inventário guardado no proxy de rede. No convidado é o único lugar com esse
        /// número (o jogo o recebe do anfitrião ao abrir o baú). -1 se ainda não pediu.
        /// </summary>
        public static int ProxyInventoryId(InventoryAssociatedProxy p) => ProxyIdRef != null ? ProxyIdRef(p) : -1;
        /// <summary>Índice do inventário secundário (-1 = inventário principal do objeto).</summary>
        public static int ProxySecondaryIndex(InventoryAssociatedProxy p) => ProxySecondaryRef != null ? ProxySecondaryRef(p) : -1;
        public static WorldObject ProxyWorldObject(InventoryAssociatedProxy p) => ProxyWorldObjectRef != null ? ProxyWorldObjectRef(p) : null;
        public static object CallbackQueue(InventoriesHandler h) => QueueRef != null ? QueueRef(h) : null;

        public static bool LogisticsAvailable => DemandsRef != null && SuppliesRef != null && FleetRef != null && StationsRef != null;

        /// <summary>Chamado ao iniciar: desliga os módulos cujos campos sumiram.</summary>
        public static void Validate()
        {
            if (Missing.Count == 0) return;
            Plugin.Log.LogError("Game fields not found (game update?): " + string.Join(", ", Missing));
            if (InventorySizeRef == null) Plugin.BrokenModules.Add(Plugin.ModuleStacks);
            if (DemandsRef == null || SuppliesRef == null) Plugin.BrokenModules.Add(Plugin.ModuleStacks); // drones respeitando pilhas
            foreach (var m in Missing) Plugin.PatchFailures.Add("field " + m);
        }
    }
}
