using System;
using System.Collections.Generic;
using WardensLogistics.Core;
using SpaceCraft;

namespace WardensLogistics.Armazem
{
    /// <summary>
    /// Guardar rápido: une o Quick Store (aedenthorn) e o Container Auto Deposit (jamarir)
    /// numa tecla só.
    /// - Nenhuma janela aberta: cada item da mochila vai para o baú próximo mais perto
    ///   que já tenha o mesmo item ou cujo nome combine com ele.
    /// - Janela de um baú aberta: deposita nesse baú só os itens que combinam com ele.
    ///
    /// Diferenças em relação aos mods originais:
    /// - usa a transferência oficial do jogo (sincroniza em multiplayer);
    /// - reconhece qualquer baú do índice, inclusive de outros mods;
    /// - respeita restrições de item do baú e conta o espaço livre durante a operação;
    /// - o depósito no baú aberto não bloqueia a entrada de itens em outros inventários
    ///   (o Container Auto Deposit fazia isso com uma trava global).
    /// </summary>
    internal static class QuickStore
    {
        private sealed class Target
        {
            public Inventory Inventory;
            public string NameLower;
            public Pilhas.CapacityPlanner Room; // espaço livre, contando pilhas e o que já foi enviado
            public readonly HashSet<Group> Planned = new HashSet<Group>();
        }

        /// <summary>Guarda nos baús próximos (nenhuma janela aberta).</summary>
        public static void RunNearby()
        {
            var containers = ContainerIndex.Nearby(Plugin.StoreRadius);
            if (containers.Count == 0)
            {
                // Diz a que distância está o baú mais perto, para separar "fora do alcance" de "nenhum baú".
                var all = ContainerIndex.All();
                if (all.Count > 0)
                    Game.Notify(Text.Get("store.out_of_range", Plugin.StoreRadius.ToString("0"),
                        UnityEngine.Mathf.Sqrt(all[0].DistanceSqr).ToString("0")));
                else
                {
                    Game.Notify(Text.Get("store.no_containers"));
                    ContainerIndex.LogDiagnostics();
                }
                return;
            }

            var targets = new List<Target>(containers.Count);
            foreach (var c in containers)
                targets.Add(new Target { Inventory = c.Inventory, NameLower = c.NameLower, Room = new Pilhas.CapacityPlanner(c.Inventory) });

            StoreInto(targets, "store.nothing");
        }

        /// <summary>Deposita no baú que está aberto na tela só o que combina com ele.</summary>
        public static void RunIntoOpenContainer(Inventory container)
        {
            if (container == null || container == Game.Backpack) return;

            var entry = ContainerIndex.Find(container);
            var target = new Target
            {
                Inventory = container,
                NameLower = entry != null ? entry.NameLower : "",
                Room = new Pilhas.CapacityPlanner(container),
            };

            StoreInto(new List<Target> { target }, "deposit.nothing");
        }

        /// <summary>
        /// Conta as respostas do servidor. O aviso na tela só sai quando todas chegaram, e
        /// mostra o que de fato foi guardado (e quantos itens o servidor recusou, se algum).
        /// </summary>
        private sealed class Batch
        {
            public int Pending;
            public int Refused;
            public bool Sealed;
            public bool Expired; // passou do tempo limite: respostas tardias só vão para o log
            public string EmptyKey;
            public readonly Dictionary<Group, int> Confirmed = new Dictionary<Group, int>();

            public void Done(Group group, bool ok)
            {
                Pending--;
                if (ok)
                {
                    Confirmed.TryGetValue(group, out int n);
                    Confirmed[group] = n + 1;
                }
                else Refused++;
                TryFinish();
            }

            public void TryFinish()
            {
                if (Expired)
                {
                    if (Pending <= 0) Plugin.Debug($"[QuickStore] Late replies for an expired batch: {Confirmed.Count} type(s) stored, {Refused} refused.");
                    return;
                }
                if (!Sealed || Pending > 0) return;
                Sealed = false; // só uma vez
                Report(Confirmed, EmptyKey);
                if (Refused > 0) Game.Notify(Text.Get("store.refused", Refused));
                Plugin.Debug($"[QuickStore] Stored {Confirmed.Count} item type(s); {Refused} refused by the server.");
            }
        }

        private static Batch _running;
        private static float _runningSince;
        private const float BatchTimeout = 8f;

        /// <summary>
        /// Só uma leva por vez: apertar K de novo antes de o servidor responder não envia os
        /// mesmos itens outra vez. Se alguma resposta nunca chegar (queda de conexão), a leva
        /// é dada como encerrada depois de alguns segundos.
        /// </summary>
        /// <summary>Chamado a cada quadro: encerra a leva que passou do tempo limite mesmo sem nova tecla.</summary>
        public static void Tick()
        {
            if (_running != null) Busy();
        }

        private static bool Busy()
        {
            if (_running == null) return false;
            if (_running.Pending <= 0 || UnityEngine.Time.unscaledTime - _runningSince > BatchTimeout)
            {
                if (_running.Pending > 0)
                {
                    _running.Expired = true;
                    Game.Notify(Text.Get("store.timeout"));
                }
                _running = null;
                return false;
            }
            return true;
        }

        private static void StoreInto(List<Target> targets, string emptyKey)
        {
            if (Busy()) { Game.Notify(Text.Get("store.busy")); return; }
            var batch = new Batch { EmptyKey = emptyKey };
            var backpack = Game.Backpack;
            var handler = InventoriesHandler.Instance;
            if (backpack == null || handler == null) return;

            var excluded = ParseExcluded(Plugin.QuickStoreExcluded.Value);

            // Copia da mochila: a transferência é assíncrona e o inventário só muda
            // quando o servidor responde. Por isso o espaço livre e o conteúdo novo
            // de cada baú são contados à parte (Room / Planned), já considerando as pilhas.
            foreach (var item in new List<WorldObject>(backpack.GetInsideWorldObjects()))
            {
                var group = item?.GetGroup();
                if (group == null || excluded.Contains(group.GetId())) continue;
                string itemName = Readable.GetGroupName(group).ToLowerInvariant();

                foreach (var t in targets)
                {
                    if (!Matches(t, group, itemName)) continue;
                    if (!t.Inventory.GetIsAuthorized(item)) continue;
                    if (!t.Room.TryReserve(item)) continue;

                    batch.Pending++;
                    var g = group;
                    handler.TransferItem(backpack, t.Inventory, item, ok => batch.Done(g, ok));
                    t.Planned.Add(group);
                    break;
                }
            }
            batch.Sealed = true;
            if (batch.Pending > 0) { _running = batch; _runningSince = UnityEngine.Time.unscaledTime; }
            batch.TryFinish(); // nada enviado: avisa na hora
        }

        private static void Report(Dictionary<Group, int> stored, string emptyKey)
        {
            if (stored.Count == 0)
            {
                Game.Notify(Text.Get(emptyKey));
                return;
            }
            foreach (var pair in stored)
                Game.Notify(Text.Get("store.item", Readable.GetGroupName(pair.Key), pair.Value), pair.Key.GetImage());
        }

        private static bool Matches(Target t, Group group, string itemName)
        {
            if (Plugin.QuickStoreMatchExisting.Value && (t.Planned.Contains(group) || t.Inventory.ContainGroup(group)))
                return true;
            if (Plugin.QuickStoreMatchName.Value && t.NameLower.Length > 0 && t.NameLower.Contains(itemName))
                return true;
            return false;
        }

        private static HashSet<string> ParseExcluded(string value)
        {
            var set = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(value)) return set;
            foreach (var part in value.Split(','))
            {
                var id = part.Trim();
                if (id.Length > 0) set.Add(id);
            }
            return set;
        }
    }
}
