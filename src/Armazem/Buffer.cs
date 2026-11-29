using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using SpaceCraft;
using UnityEngine;
using WardensLogistics.Pilhas;

namespace WardensLogistics.Armazem
{
    /// <summary>
    /// Baú buffer: pede os itens configurados como pedido e, ao mesmo tempo, oferece esses
    /// mesmos itens a quem pede. O jogo não deixa um item ser pedido e oferecido pelo mesmo
    /// baú, então a oferta extra só existe enquanto o gerente de logística faz a conta. Um
    /// buffer nunca enche outro buffer (sem pingue-pongue). Use prioridade baixa no buffer
    /// para que os baús de pedido "de verdade" sejam atendidos primeiro.
    ///
    /// A marca de buffer fica numa lista à parte (não no nome do baú): guardada num arquivo
    /// por save em quem hospeda, e enviada aos convidados. Baús marcados pela versão antiga,
    /// com "[Buffer]" no nome, entram na lista sozinhos.
    /// </summary>
    internal static class Buffer
    {
        private static readonly Dictionary<LogisticEntity, HashSet<Group>> Union = new Dictionary<LogisticEntity, HashSet<Group>>();
        private static int _unionFrame = -1;
        private static float _lastSync;

        private static readonly HashSet<int> Marked = new HashSet<int>();
        private static string _save;

        public static bool Enabled => Plugin.BufferEnabled.Value && Core.Progress.Unlocked(Core.Progress.Feature.Logistics);

        public static bool HasTag(string name) =>
            !string.IsNullOrEmpty(name) && name.IndexOf(ContainerTools.BufferTag, System.StringComparison.OrdinalIgnoreCase) >= 0;

        public static string StripTag(string name)
        {
            int i = name.IndexOf(ContainerTools.BufferTag, System.StringComparison.OrdinalIgnoreCase);
            return i < 0 ? name : (name.Remove(i, ContainerTools.BufferTag.Length)).Trim();
        }

        /// <summary>A última marcação mudou algo (senão a lista não foi reenviada a ninguém).</summary>
        public static bool LastSetChanged { get; private set; }

        /// <summary>O baú está marcado como buffer (independe de a função estar liberada).</summary>
        public static bool IsMarked(int inventoryId) => Marked.Contains(inventoryId);

        public static bool IsBuffer(LogisticEntity entity)
        {
            if (!Enabled || entity == null || !entity.HasDemandGroups()) return false;
            var wo = entity.GetWorldObject();
            if (wo == null) return false;
            if (Marked.Contains(wo.GetLinkedInventoryId())) return true;
            if (HasTag(wo.GetText())) { Set(wo.GetLinkedInventoryId(), true); return true; } // marca antiga, pelo nome
            return false;
        }

        public static bool IsBuffer(Inventory inventory) => inventory != null && IsBuffer(inventory.GetLogisticEntity());

        /// <summary>Marca ou desmarca. Convidado: pede ao anfitrião (e já mostra o resultado esperado).</summary>
        public static void Set(int inventoryId, bool on)
        {
            if (inventoryId <= 0) return;
            // Convidado não muda a própria lista: pede ao anfitrião e espera a lista oficial
            // de volta. Se o pedido for recusado, nada muda na tela dele.
            if (!Core.Net.IsAuthority) { Core.Net.RequestBuffer(inventoryId, on); return; }
            bool changed = on ? Marked.Add(inventoryId) : Marked.Remove(inventoryId);
            LastSetChanged = changed;
            if (!changed) return;
            Save();
            Core.Net.BroadcastBuffers(Serialize());
        }

        public static string Serialize() => Core.Pure.Protocol.FormatIdList(Marked);

        public static void Deserialize(string list)
        {
            Marked.Clear();
            Marked.UnionWith(Core.Pure.Protocol.ParseIdList(list));
            _remote = false;
        }

        /// <summary>A lista atual veio de um anfitrião (convidado), não do arquivo deste mundo.</summary>
        private static bool _remote;

        public static void ReceiveFromHost(string list)
        {
            Deserialize(list);
            _remote = true;
        }

        /// <summary>Conexão trocada: descarta só a lista que veio de um anfitrião.</summary>
        public static void ForgetRemote()
        {
            if (!_remote) return;
            Marked.Clear();
            _remote = false;
        }

        private static float _lastPrune;

        /// <summary>
        /// Tira da lista baús que não existem mais (desmontados). Só depois de o mundo estar
        /// carregado há um tempo, para não apagar baús que ainda estão surgindo.
        /// </summary>
        private static void PruneMissing()
        {
            if (!Core.Net.IsAuthority || Marked.Count == 0 || Time.time - _lastPrune < 60f) return;
            _lastPrune = Time.time;
            var handler = InventoriesHandler.Instance;
            if (handler == null) return;
            int removed = Marked.RemoveWhere(id => handler.GetInventoryById(id) == null);
            if (removed == 0) return;
            Save();
            Core.Net.BroadcastBuffers(Serialize());
        }

        /// <summary>Chamado ao carregar um mundo: lê a lista do save (só quem hospeda guarda).</summary>
        public static void OnWorldLoaded(string save)
        {
            _save = save;
            _lastPrune = Time.time; // espera um minuto antes da primeira limpeza
            if (!Core.Net.IsAuthority) return; // convidado: a lista vem do anfitrião
            Marked.Clear();
            try
            {
                var text = Core.WorldId.Read("buffers", _save, Core.Files.IsIntList);
                if (text != null) Deserialize(text);
            }
            catch (System.Exception e) { Plugin.Log.LogWarning("[Buffer] " + e.Message); }
        }


        private static void Save()
        {
            try { Core.WorldId.Write("buffers", _save, Serialize(), Core.Files.IsIntList); }
            catch (System.Exception e) { Plugin.Log.LogWarning("[Buffer] " + e.Message); }
        }

        /// <summary>Durante a conta da logística, o buffer também oferece o que pede.</summary>
        [HarmonyPatch(typeof(LogisticEntity), nameof(LogisticEntity.GetSupplyGroups))]
        private static class SupplyPatch
        {
            private static void Postfix(LogisticEntity __instance, ref HashSet<Group> __result)
            {
                if (!LogisticsPatches.InScope || !IsBuffer(__instance)) return;
                if (IsBuffer(LogisticsPatches.CurrentDemand)) return; // buffer não abastece buffer
                if (_unionFrame != Time.frameCount) { Union.Clear(); _unionFrame = Time.frameCount; }
                if (!Union.TryGetValue(__instance, out var set))
                {
                    set = new HashSet<Group>();
                    if (__result != null) set.UnionWith(__result);
                    set.UnionWith(__instance.GetDemandGroups());
                    Union[__instance] = set;
                }
                __result = set;
            }
        }

        /// <summary>
        /// O jogo só põe na lista de fornecedores quem tem oferta configurada. A cada poucos
        /// segundos, os buffers entram nessa lista (e saem quando deixam de ser buffer).
        /// </summary>
        public static void Sync(List<Inventory> demand, List<Inventory> supply)
        {
            if (Time.time - _lastSync < 2f || demand == null || supply == null) return;
            _lastSync = Time.time;
            PruneMissing();
            foreach (var inv in demand)
                if (IsBuffer(inv) && !supply.Contains(inv)) supply.Add(inv);
            for (int i = supply.Count - 1; i >= 0; i--)
            {
                var inv = supply[i];
                var e = inv?.GetLogisticEntity();
                if (e != null && !e.HasSupplyGroups() && !IsBuffer(e)) supply.RemoveAt(i);
            }
        }
    }
}
