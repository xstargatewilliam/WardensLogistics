using System.Linq;
using System.Collections.Generic;
using System.Text;
using SpaceCraft;
using UnityEngine;
using WardensLogistics.Core;

namespace WardensLogistics.Pilhas
{
    /// <summary>
    /// Regras do empilhamento. Cada item continua sendo um objeto individual dentro do
    /// inventário, como no jogo original: o empilhamento é só uma regra de contagem de
    /// espaços. Por isso o save não muda de formato e desinstalar o mod não apaga itens
    /// (o que passar da capacidade original fica no inventário até ser retirado).
    ///
    /// Espaços ocupados = soma, para cada tipo de item, de ceil(quantidade / tamanho da pilha).
    /// Um item cabe se a pilha do tipo dele ainda tem espaço ou se sobra um espaço livre.
    ///
    /// Empilham: a mochila do jogador, os baús (fase 1) e as máquinas que só guardam o
    /// que produzem ou consomem (fase 2). Não empilham: equipamento, sequenciador de DNA,
    /// cultivadores (o espaço é da semente), colheitas que aparecem no mundo (cada item é
    /// uma planta física), estações de drones (mais drones por estação seria trapaça).
    /// Foguetes de troca e de troca interplanetária empilham (fase 4).
    /// </summary>
    internal static class Stacks
    {
        private static readonly HashSet<int> StackableInventories = new HashSet<int>();
        private static readonly HashSet<int> MachineInventories = new HashSet<int>();
        private static readonly HashSet<int> OptimizerInventories = new HashSet<int>();

        /// <summary>Máquinas cujo inventário pode empilhar.</summary>
        private static readonly System.Type[] StackableMachines =
        {
            typeof(MachineGenerator), typeof(MachineAutoCrafter), typeof(MachineConvertRecipe),
            typeof(MachineDisintegrator), typeof(MachineDestructInventoryIfFull),
        };

        /// <summary>Componentes que tornam o inventário especial: nunca empilha.</summary>
        private static readonly System.Type[] NeverStack = new[]
        {
            typeof(MachineGrowerBase), typeof(MachineDroneStation),
        }.Concat(Core.ContainerIndex.Mechanisms).ToArray();
        private static readonly HashSet<int> RocketInventories = new HashSet<int>();

        private static readonly HashSet<int> PlayerBackpacks = new HashSet<int>();

        /// <summary>
        /// Inventários que nunca empilham, marcados pelo próprio jogo (estações de drones).
        /// Vale mais que qualquer outro registro: antes, uma estação podia ser confundida com
        /// baú (o componente da estação fica no objeto pai) e passar a guardar drones a mais.
        /// </summary>
        private static readonly HashSet<int> Forbidden = new HashSet<int>();

        public static void Forbid(Inventory inventory)
        {
            if (inventory == null) return;
            Forbidden.Add(inventory.GetId());
            StackableInventories.Remove(inventory.GetId());
            MachineInventories.Remove(inventory.GetId());
        }

        /// <summary>Mochila de qualquer jogador (registrada quando o jogo a liga ao jogador).</summary>
        public static void RegisterBackpack(Inventory inventory)
        {
            if (inventory == null) return;
            PlayerBackpacks.Add(inventory.GetId());
            StackableInventories.Add(inventory.GetId());
        }

        public static bool IsRocketOrBackpack(int inventoryId) =>
            RocketInventories.Contains(inventoryId) || PlayerBackpacks.Contains(inventoryId) || inventoryId == BackpackId();

        public static void RegisterRocket(Inventory inventory)
        {
            if (inventory != null) RocketInventories.Add(inventory.GetId());
        }
        private static int _backpackId = -1;
        private static int _backpackFrame = -1;

        /// <summary>Maior pilha aceita. Cada item continua sendo um objeto do jogo, então pilhas enormes pesam no save.</summary>
        public const int MaxStackSize = 1000;

        /// <summary>
        /// Pilhas ligadas. Convidado em multiplayer só empilha depois que o anfitrião
        /// confirmou que tem o mod e mandou as regras da partida; até lá (ou se o anfitrião
        /// não tem o mod) vale a regra original do jogo.
        /// </summary>
        public static bool Enabled
        {
            get
            {
                if (!Plugin.ModuleOk(Plugin.ModuleStacks)) return false; // alguma peça das pilhas não carregou: regra original
                var rules = Core.Net.HostRules;
                if (rules != null) return rules.StackSize > 1;
                if (Core.Net.IsGuest) return false; // convidado sem regras do anfitrião: regra original
                return Plugin.StackEnabled.Value && StackSize > 1;
            }
        }

        public static int StackSize
        {
            get
            {
                var rules = Core.Net.HostRules;
                if (rules != null) return Mathf.Clamp(rules.StackSize, 1, MaxStackSize);
                return Core.Progress.StackSize(Mathf.Clamp(Plugin.StackSize.Value, 1, MaxStackSize));
            }
        }

        private static bool StackMachines => Core.Net.HostRules?.Machines ?? Plugin.StackMachines.Value;
        private static bool StackOptimizer => Core.Net.HostRules?.Optimizer ?? Plugin.StackOptimizer.Value;
        /// <summary>Regra efetiva dos foguetes (a do anfitrião, em multiplayer).</summary>
        public static bool StackRockets => Core.Net.HostRules?.Rockets ?? Plugin.StackRockets.Value;

        /// <summary>
        /// Modo desinstalação: nada novo entra num inventário que já passou da capacidade
        /// original; o jogador esvazia o excesso com calma e depois remove o mod.
        /// </summary>
        public static bool UninstallMode => Core.Net.HostRules?.Uninstall ?? Plugin.UninstallMode.Value;

        /// <summary>
        /// Esquece tudo o que foi registrado (chamado antes de carregar um save): ids de
        /// inventário de um mundo não valem para outro.
        /// </summary>
        public static void ResetAll()
        {
            StackableInventories.Clear();
            MachineInventories.Clear();
            OptimizerInventories.Clear();
            RocketInventories.Clear();
            PlayerBackpacks.Clear();
            Forbidden.Clear();
            Generators.Clear();
            Snapshots.Clear();
            _backpackId = -1;
            _backpackFrame = -1;
        }

        public static bool IsMachine(int id) => MachineInventories.Contains(id);
        public static bool IsOptimizer(int id) => OptimizerInventories.Contains(id);
        public static bool IsRocket(int id) => RocketInventories.Contains(id);

        /// <summary>Espaços ocupados com outro tamanho de pilha (para avaliar uma mudança de configuração).</summary>
        public static int SlotsUsedWith(IList<WorldObject> items, int stackSize)
        {
            var keys = new List<string>(items.Count);
            foreach (var wo in items) if (wo != null) keys.Add(Key(wo));
            return Core.Pure.StackMath.Slots(keys, stackSize);
        }

        /// <summary>O conteúdo do inventário mudou: a contagem guardada deixa de valer.</summary>
        public static void Invalidate(int inventoryId)
        {
            Snapshots.Remove(inventoryId);
            LogisticsPatches.Forget(inventoryId); // o filtro de "itens que ainda cabem" também
        }

        /// <summary>Máquinas que produzem itens (para o alerta de "máquina cheia"): inventário -> objeto.</summary>
        public static readonly Dictionary<int, GameObject> Generators = new Dictionary<int, GameObject>();

        /// <summary>Marca um inventário como empilhável (baús são registrados ao surgir no mundo).</summary>
        public static void Register(Inventory inventory)
        {
            if (inventory != null && !Forbidden.Contains(inventory.GetId())) StackableInventories.Add(inventory.GetId());
        }

        public static void RegisterMachine(Inventory inventory)
        {
            if (inventory != null) MachineInventories.Add(inventory.GetId());
        }

        /// <summary>
        /// Classifica o inventário de uma máquina pelo objeto dono. Devolve true se ele foi
        /// registrado (máquina ou otimizador).
        /// </summary>
        public static bool TryRegisterMachine(GameObject root, Inventory inventory)
        {
            if (root == null || inventory == null) return false;
            if (root.GetComponentInChildren<MachineGenerator>(true) != null) Generators[inventory.GetId()] = root;
            foreach (var t in NeverStack)
                if (root.GetComponentInChildren(t, true) != null || root.GetComponentInParent(t, true) != null) return false;
            if (root.GetComponentInChildren<MachineRocketBackAndForth>(true) != null)
            {
                RocketInventories.Add(inventory.GetId());
                return true;
            }
            if (root.GetComponentInChildren<MachineOptimizer>(true) != null)
            {
                OptimizerInventories.Add(inventory.GetId());
                return true;
            }
            foreach (var t in StackableMachines)
                if (root.GetComponentInChildren(t, true) != null)
                {
                    MachineInventories.Add(inventory.GetId());
                    return true;
                }
            return false;
        }

        public static bool CanStack(int inventoryId)
        {
            if (!Enabled || Forbidden.Contains(inventoryId)) return false;
            if (StackableInventories.Contains(inventoryId)) return true;
            if (MachineInventories.Contains(inventoryId)) return StackMachines;
            if (OptimizerInventories.Contains(inventoryId)) return StackOptimizer;
            if (RocketInventories.Contains(inventoryId)) return StackRockets;
            return inventoryId == BackpackId();
        }

        public static bool CanStack(Inventory inventory) => inventory != null && CanStack(inventory.GetId());

        private static int BackpackId()
        {
            if (_backpackFrame != Time.frameCount)
            {
                _backpackFrame = Time.frameCount;
                var backpack = Game.Backpack;
                _backpackId = backpack != null ? backpack.GetId() : -1;
            }
            return _backpackId;
        }

        /// <summary>
        /// Identidade da pilha. Itens empilham pelo tipo; características genéticas,
        /// sequências de DNA e plantas de projeto só empilham com cópias idênticas,
        /// para não misturar genética nem projetos diferentes.
        /// </summary>
        public static string Key(WorldObject wo)
        {
            var group = wo.GetGroup();
            if (group == null) return "";
            string id = group.GetId();
            switch (id)
            {
                case "GeneticTrait":
                    return id + "|" + Trait(wo);
                case "DNASequence":
                {
                    var sb = new StringBuilder(id);
                    var inv = InventoriesHandler.Instance != null ? InventoriesHandler.Instance.GetInventoryById(wo.GetLinkedInventoryId()) : null;
                    // Sem os traços carregados não dá para saber se duas sequências são iguais:
                    // a sequência fica sozinha (identidade pelo próprio id) até eles aparecerem.
                    if (inv == null) return id + "#" + wo.GetId();
                    {
                        var traits = new List<string>();
                        foreach (var t in inv.GetInsideWorldObjects()) if (t != null) traits.Add(Trait(t));
                        traits.Sort(System.StringComparer.Ordinal);
                        foreach (var t in traits) sb.Append('|').Append(t);
                    }
                    return sb.ToString();
                }
                default:
                {
                    var linked = wo.GetLinkedGroups();
                    if (linked != null && linked.Count > 0 && id.StartsWith("Blueprint"))
                        return id + "|" + linked[0].GetId();
                    return id;
                }
            }
        }

        /// <summary>Tipos cuja pilha depende de cada cópia (ver Key): DNA, características e projetos.</summary>
        public static bool VariableIdentity(Group g)
        {
            string id = g?.GetId();
            return id != null && (id == "GeneticTrait" || id == "DNASequence" || id.StartsWith("Blueprint"));
        }

        public static bool AnyVariableIdentity(IEnumerable<Group> groups)
        {
            if (groups == null) return false;
            foreach (var g in groups) if (VariableIdentity(g)) return true;
            return false;
        }

        private static string Trait(WorldObject wo)
        {
            var c = wo.GetColor();
            return $"{(int)wo.GetGeneticTraitType()}:{wo.GetGeneticTraitValue()}:{ColorUtility.ToHtmlStringRGBA(c)}";
        }

        /// <summary>Espaços ocupados por uma lista de itens, considerando um item extra opcional.</summary>
        public static int SlotsUsed(IList<WorldObject> items, string extraKey = null)
        {
            int size = StackSize;
            var counts = new Dictionary<string, int>();
            int slots = 0;
            for (int i = 0; i < items.Count; i++)
            {
                var wo = items[i];
                if (wo == null) continue;
                Count(counts, Key(wo), size, ref slots);
            }
            if (extraKey != null) Count(counts, extraKey, size, ref slots);
            return slots;
        }

        private sealed class Snapshot
        {
            public int Frame = -1;
            public int ItemCount = -1;
            public int Slots;
            public readonly Dictionary<string, int> Counts = new Dictionary<string, int>();
        }

        private static readonly Dictionary<int, Snapshot> Snapshots = new Dictionary<int, Snapshot>();

        /// <summary>
        /// Igual a SlotsUsed, mas reaproveita a contagem do inventário dentro do mesmo quadro
        /// enquanto a quantidade de itens não muda. Os drones perguntam "está cheio?" muitas
        /// vezes por segundo; sem isso, cada pergunta recontaria baús de milhares de itens.
        /// </summary>
        public static int SlotsUsedCached(int inventoryId, IList<WorldObject> items, string extraKey = null)
        {
            if (!Snapshots.TryGetValue(inventoryId, out var snap)) Snapshots[inventoryId] = snap = new Snapshot();
            if (snap.Frame != Time.frameCount || snap.ItemCount != items.Count)
            {
                snap.Frame = Time.frameCount;
                snap.ItemCount = items.Count;
                snap.Counts.Clear();
                snap.Slots = 0;
                int size = StackSize;
                for (int i = 0; i < items.Count; i++)
                    if (items[i] != null) Count(snap.Counts, Key(items[i]), size, ref snap.Slots);
            }
            if (extraKey == null) return snap.Slots;
            snap.Counts.TryGetValue(extraKey, out int n);
            return n % StackSize == 0 ? snap.Slots + 1 : snap.Slots;
        }

        /// <summary>Menor espaço restante nas pilhas abertas dos tipos dados (0 se algum não tem pilha aberta).</summary>
        public static int PartialRoom(int inventoryId, IEnumerable<Group> groups)
        {
            if (groups == null || !Snapshots.TryGetValue(inventoryId, out var snap)) return 0;
            int size = StackSize;
            int min = int.MaxValue;
            foreach (var g in groups)
            {
                if (g == null) continue;
                snap.Counts.TryGetValue(g.GetId(), out int n);
                int room = Core.Pure.StackMath.Room(n, size);
                if (room < min) min = room;
            }
            return min == int.MaxValue ? 0 : min;
        }

        /// <summary>Maior espaço restante nas pilhas abertas dos tipos dados.</summary>
        public static int MaxPartialRoom(int inventoryId, IEnumerable<Group> groups)
        {
            if (groups == null || !Snapshots.TryGetValue(inventoryId, out var snap)) return 0;
            int size = StackSize;
            int max = 0;
            foreach (var g in groups)
            {
                if (g == null) continue;
                snap.Counts.TryGetValue(g.GetId(), out int n);
                int room = Core.Pure.StackMath.Room(n, size);
                if (room > max) max = room;
            }
            return max;
        }

        private static void Count(Dictionary<string, int> counts, string key, int size, ref int slots)
        {
            if (Core.Pure.StackMath.Add(counts, key, size)) slots++; // este item abre uma pilha nova
        }

        /// <summary>
        /// Agrupa os itens em pilhas para exibição: um representante por pilha, na ordem
        /// em que cada tipo apareceu, e a quantidade de cada pilha.
        /// </summary>
        public static void BuildDisplay(IList<WorldObject> items, List<WorldObject> representatives, List<int> amounts)
        {
            representatives.Clear();
            amounts.Clear();
            int size = StackSize;
            var open = new Dictionary<string, int>(); // chave -> índice da pilha aberta
            for (int i = 0; i < items.Count; i++)
            {
                var wo = items[i];
                if (wo == null) continue;
                string key = Key(wo);
                if (open.TryGetValue(key, out int idx) && amounts[idx] < size)
                {
                    amounts[idx]++;
                    continue;
                }
                open[key] = representatives.Count;
                representatives.Add(wo);
                amounts.Add(1);
            }
        }

        /// <summary>Os itens da mesma pilha que o representante clicado (até uma pilha).</summary>
        public static List<WorldObject> StackOf(Inventory inventory, WorldObject representative)
        {
            var result = new List<WorldObject>();
            var items = inventory.GetInsideWorldObjects();
            string key = Key(representative);
            int size = StackSize;

            // Descobre em qual pilha (1ª, 2ª...) do tipo o representante está. Se ele já não
            // está no inventário (outro jogador tirou antes de a tela atualizar), devolve
            // vazio: melhor não mover nada do que mover a pilha errada.
            int position = 0, stackIndex = -1;
            foreach (var wo in items)
            {
                if (wo == null || Key(wo) != key) continue;
                if (wo == representative) { stackIndex = position / size; break; }
                position++;
            }
            if (stackIndex < 0) return result;
            position = 0;
            foreach (var wo in items)
            {
                if (wo == null || Key(wo) != key) continue;
                if (position / size == stackIndex) result.Add(wo);
                position++;
            }
            return result;
        }
    }

    /// <summary>
    /// Planeja quantos itens cabem num inventário sem esperar o servidor: as transferências
    /// do jogo são assíncronas, então guardar vários itens seguidos precisa contar o que
    /// já foi enviado. Calcula as pilhas uma vez e depois atualiza a cada item.
    /// </summary>
    internal sealed class CapacityPlanner
    {
        private readonly Inventory _inventory;
        private readonly bool _stacks;
        private readonly int _size;
        private readonly int _stackSize;
        private readonly Dictionary<string, int> _counts = new Dictionary<string, int>();
        private int _slots;
        private int _items;

        public CapacityPlanner(Inventory inventory)
        {
            _inventory = inventory;
            _size = inventory.GetSize();
            _stacks = Stacks.CanStack(inventory);
            _stackSize = Stacks.StackSize;
            foreach (var wo in inventory.GetInsideWorldObjects())
            {
                if (wo == null) continue;
                _items++;
                if (_stacks) Add(Stacks.Key(wo));
            }
        }

        public bool HasRoom => _stacks && !(Stacks.UninstallMode && _items >= _size)
            ? (_slots < _size || (_slots == _size && HasPartialStack())) // acima da capacidade: não cabe nada
            : _items < _size;

        /// <summary>Se o item cabe, reserva o espaço e devolve true.</summary>
        public bool TryReserve(WorldObject wo)
        {
            if (!_stacks)
            {
                if (_items >= _size) return false;
                _items++;
                return true;
            }
            if (Stacks.UninstallMode && _items >= _size) return false;
            string key = Stacks.Key(wo);
            _counts.TryGetValue(key, out int n);
            if (n % _stackSize == 0 && _slots >= _size) return false;
            if (_slots > _size) return false; // acima da capacidade: nem nas pilhas abertas
            Add(key);
            _items++;
            return true;
        }

        private void Add(string key)
        {
            _counts.TryGetValue(key, out int n);
            if (n % _stackSize == 0) _slots++;
            _counts[key] = n + 1;
        }

        private bool HasPartialStack()
        {
            foreach (var n in _counts.Values)
                if (n % _stackSize != 0) return true;
            return false;
        }
    }
}
