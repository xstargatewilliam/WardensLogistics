using System.Linq;
using System;
using System.Collections.Generic;
using System.Text;
using SpaceCraft;
using UnityEngine;
using Object = UnityEngine.Object;

namespace WardensLogistics.Core
{
    internal sealed class ContainerEntry
    {
        public Component Owner; // InventoryAssociated, ou o proxy de rede (convidado)
        public Inventory Inventory;
        public WorldObject WorldObject;
        public Vector3 Position;
        public string NameLower;
        public string DisplayName; // nome dado pelo jogador, como digitado
        public float DistanceSqr; // preenchido por Nearby()
        /// <summary>
        /// Convidado: cópia do conteúdo recebida do anfitrião (pode estar desatualizada).
        /// Serve para consultar (estoque, busca), nunca para tirar ou guardar itens.
        /// </summary>
        public bool Snapshot;
    }

    /// <summary>
    /// O Núcleo da suíte: uma lista única de baús, compartilhada por todos os módulos.
    /// Os mods atuais varrem o mapa inteiro a cada uso (o Craft From Containers, a cada
    /// checagem de ingredientes). Aqui a varredura acontece no máximo a cada
    /// IndexRefreshSeconds, e o restante só lê a lista em memória.
    ///
    /// Um "baú" é reconhecido pelo comportamento, não pelo nome interno, para que baús
    /// de outros mods (ex.: Containers Plus) entrem automaticamente:
    /// - tem inventário (InventoryAssociated, direto ou via InventoryAssociatedProxy de rede) e abre a janela de baú (ActionOpenable, tipo Container);
    /// - não é uma das máquinas que o próprio jogo liga a um inventário (mesma lista de
    ///   InventoryAssociated.SetInventory: gerador, cultivador, autocrafter, drones...);
    /// - foi construído pelo jogador (baús que vieram com o mapa ficam de fora por padrão).
    /// </summary>
    internal static class ContainerIndex
    {
        // Componentes que o jogo trata como "máquina com inventário" (InventoryAssociated.SetInventory).
        /// <summary>
        /// Mecanismos do mapa (construções "neutras", como os reatores e portas da DLC tóxica) que
        /// disparam quando o inventário fica exatamente cheio: quantidade de itens = espaços.
        /// Nunca são baús nem empilham; senão um espaço aceitaria vários itens e o evento nunca
        /// dispararia.
        /// </summary>
        public static readonly Type[] Mechanisms =
        {
            typeof(InventoryEventIfFull), typeof(InventoryHideIfFull), typeof(InventorySpawnNetworkObjectIfFull),
            typeof(InventoryStartGameEvent), typeof(InventoryLockContent),
        };

        private static readonly Type[] MachineTypes = new[]
        {
            typeof(MachineGrowerBase), typeof(MachineGenerator), typeof(MachineConvertRecipe),
            typeof(MachineAutoCrafter), typeof(MachineDroneStation), typeof(MachineRocketBackAndForth),
            typeof(MachineDestructInventoryIfFull), typeof(MachineOptimizer), typeof(MachineDisintegrator),
            typeof(WorldUnitGenerationViaInventory), typeof(WorldUnitMultiplierViaInventory),
        }.Concat(Mechanisms).ToArray();


        private enum Verdict { Ok, NoInventoryId, NotOpenableAsContainer, IsMachine, NoWorldObject, FromMap, NoInventory, IsBackpack }

        private static readonly List<ContainerEntry> Entries = new List<ContainerEntry>();
        private static readonly List<ContainerEntry> NearbyBuffer = new List<ContainerEntry>();
        private static float _lastRefresh = float.NegativeInfinity;

        /// <summary>Força nova varredura na próxima consulta.</summary>
        public static void Invalidate() => _lastRefresh = float.NegativeInfinity;

        /// <summary>
        /// Baús dentro do raio informado, do mais perto para o mais longe.
        /// A lista devolvida é reaproveitada: copie se for guardar.
        /// </summary>
        public static List<ContainerEntry> Nearby(float radius)
        {
            var pos = Game.PlayerPosition;
            if (pos == null) { NearbyBuffer.Clear(); return NearbyBuffer; }
            return NearbyAt(pos.Value, radius, includeSnapshot: false);
        }

        /// <summary>
        /// Baús perto de um ponto, do mais perto para o mais longe. O anfitrião usa com a
        /// posição de um convidado. Cópias do convidado (Snapshot) só entram quando pedido:
        /// servem para mostrar o que existe, nunca para tirar ou guardar itens.
        /// A lista devolvida é reaproveitada pela próxima chamada.
        /// </summary>
        public static List<ContainerEntry> NearbyAt(Vector3 pos, float radius, bool includeSnapshot)
        {
            NearbyBuffer.Clear();
            EnsureFresh();
            float rangeSqr = radius * radius;
            for (int i = 0; i < Entries.Count; i++)
            {
                var e = Entries[i];
                if (e.Owner == null || e.Inventory == null) continue; // destruído desde a varredura
                if (e.Snapshot && !includeSnapshot) continue;
                e.DistanceSqr = (e.Position - pos).sqrMagnitude;
                if (e.DistanceSqr <= rangeSqr) NearbyBuffer.Add(e);
            }
            NearbyBuffer.Sort((a, b) => a.DistanceSqr.CompareTo(b.DistanceSqr));
            return NearbyBuffer;
        }

        /// <summary>
        /// Todos os baús do índice (sem limite de raio), do mais perto para o mais longe.
        /// Devolve uma lista nova.
        /// </summary>
        public static List<ContainerEntry> All()
        {
            var result = new List<ContainerEntry>();
            var pos = Game.PlayerPosition;
            EnsureFresh();
            foreach (var e in Entries)
            {
                if (e.Owner == null || e.Inventory == null) continue;
                e.DistanceSqr = pos == null ? 0f : (e.Position - pos.Value).sqrMagnitude;
                result.Add(e);
            }
            result.Sort((a, b) => a.DistanceSqr.CompareTo(b.DistanceSqr));
            return result;
        }

        /// <summary>Entrada do índice para um inventário (null se não for um baú do índice).</summary>
        public static ContainerEntry Find(Inventory inventory)
        {
            if (inventory == null) return null;
            EnsureFresh();
            foreach (var e in Entries)
                if (e.Inventory == inventory) return e;
            return null;
        }

        private static void EnsureFresh()
        {
            if (Time.unscaledTime - _lastRefresh < Plugin.RefreshSeconds.Value) return;
            Refresh();
        }

        private static void Refresh()
        {
            _lastRefresh = Time.unscaledTime;
            Entries.Clear();
            if (InventoriesHandler.Instance == null) return;

            var backpack = Game.Backpack;
            var all = Object.FindObjectsByType<InventoryAssociated>(FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                var owner = all[i];
                if (owner == null) continue;
                try
                {
                    if (Evaluate(owner, backpack, out var entry) == Verdict.Ok)
                    {
                        Entries.Add(entry);
                        Pilhas.Stacks.Register(entry.Inventory);
                    }
                }
                catch (System.Exception e)
                {
                    // Um objeto ainda montando (recém-construído) não pode derrubar a varredura,
                    // que roda dentro de fluxos do jogo como a construção.
                    Plugin.Debug("[Core] skipped an inventory: " + e.Message);
                }
            }
            // Convidado: baús construídos podem ter só o proxy de rede, sem InventoryAssociated.
            if (Net.IsGuest)
            {
                var seen = new HashSet<Inventory>();
                foreach (var e in Entries) seen.Add(e.Inventory);
                foreach (var proxy in Object.FindObjectsByType<InventoryAssociatedProxy>(FindObjectsSortMode.None))
                {
                    if (proxy == null || proxy.GetComponent<InventoryAssociated>() != null) continue;
                    try
                    {
                        if (Evaluate(proxy, backpack, out var entry) == Verdict.Ok && seen.Add(entry.Inventory))
                            Entries.Add(entry);
                    }
                    catch (System.Exception e) { Plugin.Debug("[Core] skipped a proxy: " + e.Message); }
                }
            }
            Plugin.Debug($"[Core] Index refreshed: {Entries.Count} containers out of {all.Length} inventories.");
        }

        private static Verdict Evaluate(Component owner, Inventory backpack, out ContainerEntry entry)
        {
            entry = null;
            var woa = owner.GetComponentInParent<WorldObjectAssociated>();
            if (woa == null) woa = owner.GetComponentInChildren<WorldObjectAssociated>();
            var root = woa != null ? woa.gameObject : owner.gameObject;

            if (!OpensAsContainer(root)) return Verdict.NotOpenableAsContainer;
            if (MachineOn(root) != null) return Verdict.IsMachine;

            var proxy = MainProxy(owner, root);
            var wo = woa != null ? woa.GetWorldObject() : null;
            if (wo == null && proxy != null) wo = GameFields.ProxyWorldObject(proxy); // convidado
            if (wo == null) return Verdict.NoWorldObject;
            if (!Plugin.IncludeWorldContainers.Value && WorldObjectsIdHandler.IsWorldObjectFromScene(wo.GetId()))
                return Verdict.FromMap;

            // Baús construídos usam InventoryAssociatedProxy (componente de rede). O id pode
            // estar no InventoryAssociated ou, como faz o próprio proxy, no inventário ligado
            // ao WorldObject (GetLinkedInventoryId).
            int id = owner is InventoryAssociated ia ? ia.GetInventoryId() : -1;
            if (id < 0) id = wo.GetLinkedInventoryId();
            // Convidado: o jogo guarda o id só no proxy de rede, depois de pedir ao anfitrião.
            if (id <= 0 && proxy != null) id = GameFields.ProxyInventoryId(proxy);
            if (id <= 0) return Verdict.NoInventoryId;
            var inventory = InventoriesHandler.Instance.GetInventoryById(id);
            if (inventory == null) return Verdict.NoInventory;
            if (inventory == backpack) return Verdict.IsBackpack;

            var text = root.GetComponentInChildren<WorldObjectText>(true);
            string name = Game.TextOf(text);
            entry = new ContainerEntry
            {
                Owner = owner,
                Inventory = inventory,
                WorldObject = wo,
                Position = owner.transform.position,
                NameLower = string.IsNullOrEmpty(name) ? "" : name.ToLowerInvariant(),
                DisplayName = name ?? "",
                Snapshot = Net.IsGuest,
            };
            return Verdict.Ok;
        }

        /// <summary>Proxy de rede do inventário principal do objeto (não o de saída de máquinas).</summary>
        private static InventoryAssociatedProxy MainProxy(Component owner, GameObject root)
        {
            var own = owner.GetComponent<InventoryAssociatedProxy>();
            if (own != null && GameFields.ProxySecondaryIndex(own) < 0) return own;
            foreach (var p in root.GetComponentsInChildren<InventoryAssociatedProxy>(true))
                if (p != null && GameFields.ProxySecondaryIndex(p) < 0) return p;
            return null;
        }

        private static float _nextNearbyRequest;

        /// <summary>
        /// Convidado: pede ao anfitrião o conteúdo dos baús perto do jogador, no máximo a cada
        /// poucos segundos. Mantém a cópia em dia enquanto o menu de construção está aberto.
        /// </summary>
        public static void RequestNearbyFromHost(float radius, float everySeconds)
        {
            if (!Net.IsGuest || Time.unscaledTime < _nextNearbyRequest) return;
            _nextNearbyRequest = Time.unscaledTime + everySeconds;
            var pos = Game.PlayerPosition;
            if (pos == null) return;
            float rangeSqr = radius * radius;
            foreach (var proxy in Object.FindObjectsByType<InventoryAssociatedProxy>(FindObjectsSortMode.None))
            {
                try
                {
                    if (proxy == null || GameFields.ProxySecondaryIndex(proxy) >= 0) continue;
                    if ((proxy.transform.position - pos.Value).sqrMagnitude > rangeSqr) continue;
                    var woa = proxy.GetComponentInParent<WorldObjectAssociated>();
                    var root = woa != null ? woa.gameObject : proxy.gameObject;
                    if (!IsStorageRoot(root)) continue;
                    proxy.GetInventory((inv, wo) => Invalidate());
                }
                catch (Exception e) { Plugin.Debug("[Core] nearby from host: " + e.Message); }
            }
        }

        /// <summary>
        /// Convidado: pede ao anfitrião o conteúdo de todos os baús construídos, do mesmo
        /// jeito que o jogo faz ao abrir um baú. Chega uma cópia de cada um (não fica
        /// sincronizada). Devolve quantos pedidos foram feitos.
        /// </summary>
        public static int RequestAllFromHost(Action onArrived)
        {
            if (!Net.IsGuest) return 0;
            int asked = 0;
            foreach (var proxy in Object.FindObjectsByType<InventoryAssociatedProxy>(FindObjectsSortMode.None))
            {
                try
                {
                    if (proxy == null || GameFields.ProxySecondaryIndex(proxy) >= 0) continue;
                    var woa = proxy.GetComponentInParent<WorldObjectAssociated>();
                    var root = woa != null ? woa.gameObject : proxy.gameObject;
                    if (!IsStorageRoot(root)) continue;
                    proxy.GetInventory((inv, wo) => { Invalidate(); onArrived?.Invoke(); });
                    asked++;
                }
                catch (Exception e) { Plugin.Debug("[Core] request from host: " + e.Message); }
            }
            Invalidate();
            return asked;
        }

        /// <summary>Se o objeto dono deste inventário é um baú (abre como baú e não é máquina).</summary>
        public static bool IsStorage(InventoryAssociated owner)
        {
            if (owner == null) return false;
            var woa = owner.GetComponentInParent<WorldObjectAssociated>();
            if (woa == null) woa = owner.GetComponentInChildren<WorldObjectAssociated>();
            var root = woa != null ? woa.gameObject : owner.gameObject;
            return OpensAsContainer(root) && MachineOn(root) == null && MachineOn(owner.gameObject) == null;
        }

        /// <summary>Mesma regra de IsStorage, a partir do objeto raiz (quem tem o WorldObjectAssociated).</summary>
        public static bool IsStorageRoot(GameObject root) => root != null && OpensAsContainer(root) && MachineOn(root) == null;

        private static bool OpensAsContainer(GameObject root)
        {
            foreach (var openable in root.GetComponentsInChildren<ActionOpenable>(true))
                if (openable.uiType == DataConfig.UiType.Container) return true;
            return false;
        }

        private static string MachineOn(GameObject root)
        {
            // O componente da máquina pode estar abaixo do objeto (o comum) ou acima dele: na
            // estação de drones, ele fica no objeto pai de quem tem o WorldObjectAssociated.
            foreach (var t in MachineTypes)
                if (root.GetComponentInChildren(t, true) != null || root.GetComponentInParent(t, true) != null) return t.Name;
            return null;
        }

        /// <summary>
        /// Escreve no LogOutput.log por que cada inventário perto do jogador entrou ou não no índice.
        /// Chamado quando um módulo não encontra baús, para facilitar o diagnóstico em testes.
        /// </summary>
        public static void LogDiagnostics()
        {
            var pos = Game.PlayerPosition;
            if (pos == null || InventoriesHandler.Instance == null) return;
            var backpack = Game.Backpack;
            float radius = Plugin.StoreRadius + 10f;

            var sb = new StringBuilder();
            sb.AppendLine($"[Core] Diagnostics: inventories within {radius:0} m of the player:");
            int count = 0;
            foreach (var owner in Object.FindObjectsByType<InventoryAssociated>(FindObjectsSortMode.None))
            {
                if (owner == null) continue;
                float d = Vector3.Distance(owner.transform.position, pos.Value);
                if (d > radius) continue;
                count++;
                var verdict = Evaluate(owner, backpack, out _);
                var woa = owner.GetComponentInParent<WorldObjectAssociated>();
                if (woa == null) woa = owner.GetComponentInChildren<WorldObjectAssociated>();
                var root = woa != null ? woa.gameObject : owner.gameObject;
                var wo = woa != null ? woa.GetWorldObject() : null;
                var openables = root.GetComponentsInChildren<ActionOpenable>(true);
                var ui = new List<string>();
                foreach (var o in openables) ui.Add(o.uiType.ToString());
                sb.AppendLine($"  - {owner.gameObject.name} | {d:0.0} m | verdict={verdict} | invId={owner.GetInventoryId()} " +
                              $"| group={(wo != null && wo.GetGroup() != null ? wo.GetGroup().GetId() : "?")} | woId={(wo != null ? wo.GetId().ToString() : "?")} " +
                              $"| openables=[{string.Join(",", ui)}] | machine={MachineOn(root) ?? "-"} | root={root.name}");
            }
            if (count == 0) sb.AppendLine("  (none)");
            Plugin.Log.LogWarning(sb.ToString());
        }
    }
}
