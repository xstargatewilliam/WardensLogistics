using System;
using System.Collections.Generic;
using SpaceCraft;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace WardensLogistics.Core
{
    /// <summary>
    /// Conversa entre os jogadores que têm o mod, por um canal de mensagens próprio na rede
    /// do jogo. Serve para três coisas:
    /// - Conferir: quem entra avisa a versão; o anfitrião avisa na tela se alguém entrou
    ///   sem o mod ou com outra versão, e o convidado é avisado se o anfitrião não tem o mod.
    /// - Igualar: o anfitrião manda as regras de inventário da partida (tamanho da pilha,
    ///   máquinas, otimizador, foguetes, modo desinstalação) e os convidados passam a usar
    ///   essas, ignorando a configuração local. Até o anfitrião responder (ou se ele não tem
    ///   o mod), o convidado não empilha: vale a regra original do jogo.
    /// - Baús buffer: a lista de buffers mora no anfitrião; convidados pedem para marcar
    ///   ou desmarcar e recebem a lista atualizada.
    /// Quem não tem o mod simplesmente ignora as mensagens.
    /// </summary>
    internal sealed class Net : MonoBehaviour
    {
        private const string Channel = "WardensLogistics";
        private const float GraceSeconds = 30f;
        private const float HelloRetrySeconds = 5f;
        private const int MaxRequestsPerWindow = 6;
        private const float RequestWindowSeconds = 3f;

        /// <summary>Regras de inventário que o anfitrião impõe na partida.</summary>
        internal sealed class Rules
        {
            public int StackSize;     // 0 = pilhas desligadas no anfitrião
            public bool Machines, Optimizer, Rockets, Uninstall;
        }

        /// <summary>Regras recebidas do anfitrião (convidado), ou null (solo, anfitrião, ou ainda sem resposta).</summary>
        public static Rules HostRules { get; private set; }
        /// <summary>Convidado: o anfitrião guarda e tira itens dos baús por ele (0.91+).</summary>
        public static bool HostServesGuests { get; private set; }

        /// <summary>Convidado numa partida online: só empilha com as regras do anfitrião.</summary>
        public static bool IsGuest
        {
            get { var nm = NetworkManager.Singleton; return nm != null && nm.IsListening && !nm.IsServer; }
        }

        /// <summary>Convidado sem regras do anfitrião: inventários seguem a regra original.</summary>
        public static bool WaitingForHost => IsGuest && HostRules == null;

        private static readonly Dictionary<ulong, Queue<float>> Requests = new Dictionary<ulong, Queue<float>>();
        private static string _lastWelcome;

        private static CustomMessagingManager _registered;
        private static bool _hostAnswered, _warnedNoHost;
        private static float _firstHelloAt = -1f, _lastHelloAt;
        private static readonly Dictionary<ulong, float> FirstSeen = new Dictionary<ulong, float>();
        private static readonly HashSet<ulong> WithMod = new HashSet<ulong>();
        private static readonly HashSet<ulong> Warned = new HashSet<ulong>();

        public static bool Online
        {
            get { var nm = NetworkManager.Singleton; return nm != null && nm.IsListening; }
        }

        /// <summary>Jogo solo ou anfitrião: este jogador é quem decide.</summary>
        public static bool IsAuthority
        {
            get { var nm = NetworkManager.Singleton; return nm == null || !nm.IsListening || nm.IsServer; }
        }

        public static void Create()
        {
            var go = new GameObject("WardensLogistics.Net");
            DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.AddComponent<Net>();
        }

        private float _next;

        private void Update()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 1f;
            try { Tick(); }
            catch (Exception e) { Plugin.Log.LogWarning("[Net] " + e.Message); }
        }

        private static void Tick()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsListening || nm.CustomMessagingManager == null)
            {
                // Só na passagem de conectado para desconectado: a verificação roda a cada
                // segundo e não pode trocar a sessão toda vez.
                if (_registered != null) Reset();
                return;
            }

            if (_registered != nm.CustomMessagingManager)
            {
                Reset();
                _registered = nm.CustomMessagingManager;
                _registered.RegisterNamedMessageHandler(Channel, OnMessage);
            }

            var loader = Managers.GetManager<PlanetLoader>();
            if (loader == null || !loader.GetIsLoaded()) return;

            if (nm.IsServer) HostTick(nm);
            else ClientTick(nm);
        }

        private static void Reset()
        {
            if (_registered != null)
            {
                try { _registered.UnregisterNamedMessageHandler(Channel); } catch { }
            }
            _registered = null;
            ResetConnection();
        }

        /// <summary>Troca de save: esquece a partida inteira, inclusive a lista de buffers.</summary>
        public static void ResetSession()
        {
            Sinalizadores.BeaconIcons.Deserialize("");
            Armazem.Buffer.Deserialize(""); // a lista do mundo anterior não vale aqui (quem hospeda recarrega a sua do arquivo)
            ResetConnection();
        }

        /// <summary>
        /// Conexão começou ou caiu: esquece só o estado da rede. A lista de buffers de quem
        /// hospeda (lida do arquivo do mundo) fica; a que veio de um anfitrião é descartada.
        /// </summary>
        private static void ResetConnection()
        {
            Armazem.Buffer.ForgetRemote();
            Sinalizadores.BeaconIcons.ForgetRemote();
            Armazem.PullFromContainers.Session++; // respostas atrasadas da partida anterior deixam de valer
            _hostAnswered = _warnedNoHost = false;
            _firstHelloAt = -1f;
            _lastWelcome = null;
            HostRules = null;
            HostServesGuests = false;
            FirstSeen.Clear();
            WithMod.Clear();
            Warned.Clear();
            Requests.Clear();
        }

        // ---------- anfitrião ----------

        private static int EffectiveStack() => Pilhas.Stacks.Enabled ? Pilhas.Stacks.StackSize : 0;


        private static void HostTick(NetworkManager nm)
        {
            foreach (var id in nm.ConnectedClientsIds)
            {
                if (id == nm.LocalClientId) continue;
                if (!FirstSeen.ContainsKey(id)) FirstSeen[id] = Time.unscaledTime;
                if (!WithMod.Contains(id) && !Warned.Contains(id) && Time.unscaledTime - FirstSeen[id] > GraceSeconds)
                {
                    Warned.Add(id);
                    Game.Notify(Text.Get("net.client_without"), null, 8f);
                    Plugin.Log.LogWarning($"[Net] Client {id} did not announce Wardens Logistics.");
                }
            }
            // Quando alguma regra muda no anfitrião (pela aba Ajustes, ou a pilha crescendo
            // com a progressão), todos os convidados recebem as regras novas.
            string welcome = Welcome();
            if (welcome != _lastWelcome)
            {
                _lastWelcome = welcome;
                foreach (var id in WithMod) Send(id, welcome);
            }
            // Convidados que saíram deixam de ser lembrados.
            var connected = new HashSet<ulong>(nm.ConnectedClientsIds);
            WithMod.RemoveWhere(id => !connected.Contains(id));
        }

        private static string Welcome() => Pure.Protocol.FormatWelcome(new Pure.Protocol.Welcome
        {
            Version = Plugin.Version,
            StackSize = EffectiveStack(),
            Machines = Plugin.StackMachines.Value,
            Optimizer = Plugin.StackOptimizer.Value,
            Rockets = Plugin.StackRockets.Value,
            Uninstall = Plugin.UninstallMode.Value,
            GuestServices = true,
        });

        /// <summary>Limite de pedidos por convidado, para um cliente com defeito não encher o disco do anfitrião.</summary>
        private static bool Allow(ulong sender)
        {
            if (!Requests.TryGetValue(sender, out var q)) Requests[sender] = q = new Queue<float>();
            return Pure.Protocol.RateAllow(q, Time.unscaledTime, RequestWindowSeconds, MaxRequestsPerWindow);
        }

        /// <summary>Manda a lista de buffers a todos os convidados com o mod.</summary>
        public static void BroadcastBuffers(string list)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsListening || !nm.IsServer) return;
            foreach (var id in WithMod) Send(id, "S|" + list);
        }

        /// <summary>Manda os ícones dos sinalizadores a todos os convidados com o mod.</summary>
        public static void BroadcastBeaconIcons(string list)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsListening || !nm.IsServer) return;
            foreach (var id in WithMod) Send(id, "J|" + list);
        }

        // ---------- convidado ----------

        private static void ClientTick(NetworkManager nm)
        {
            if (_hostAnswered) return;
            float now = Time.unscaledTime;
            if (_firstHelloAt < 0f) _firstHelloAt = now;
            // Reenvia a apresentação até o anfitrião responder (a primeira pode chegar antes
            // de ele estar pronto para ouvir o canal do mod).
            if (now - _lastHelloAt >= HelloRetrySeconds && now - _firstHelloAt <= GraceSeconds)
            {
                _lastHelloAt = now;
                // Versão, formato das regras e se as pilhas carregaram inteiras neste computador.
                Send(NetworkManager.ServerClientId, $"H|{Plugin.Version}|P{Pure.Protocol.Current}|{(Plugin.ModuleOk(Plugin.ModuleStacks) ? "1" : "0")}");
            }
            if (!_warnedNoHost && now - _firstHelloAt > GraceSeconds)
            {
                _warnedNoHost = true;
                Game.Notify(Text.Get("net.host_without"), null, 8f);
            }
        }

        /// <summary>Convidado pede ao anfitrião para marcar ou desmarcar um baú como buffer.</summary>
        public static void RequestBuffer(int inventoryId, bool on)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsListening || nm.IsServer) return;
            Send(NetworkManager.ServerClientId, $"B|{inventoryId}|{(on ? 1 : 0)}");
        }

        /// <summary>Convidado pede ao anfitrião para guardar a mochila dele nos baús próximos.</summary>
        public static void RequestQuickStore()
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsListening || nm.IsServer) return;
            Send(NetworkManager.ServerClientId, "K");
        }

        /// <summary>Anfitrião responde a um convidado (só para quem tem o mod).</summary>
        public static void SendToGuest(ulong guest, string message)
        {
            if (WithMod.Contains(guest)) Send(guest, message);
        }

        /// <summary>Convidado conhecido, com o mod.</summary>
        public static bool GuestHasMod(ulong guest) => WithMod.Contains(guest);

        /// <summary>Convidado pede ao anfitrião para trocar o ícone de um sinalizador.</summary>
        public static void RequestBeaconIcon(string request)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsListening || nm.IsServer) return;
            Send(NetworkManager.ServerClientId, request);
        }

        // ---------- mensagens ----------

        private static void Send(ulong to, string message)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || nm.CustomMessagingManager == null) return;
            using (var writer = new FastBufferWriter(FastBufferWriter.GetWriteSize(message), Allocator.Temp))
            {
                writer.WriteValueSafe(message);
                nm.CustomMessagingManager.SendNamedMessage(Channel, to, writer, NetworkDelivery.ReliableFragmentedSequenced);
            }
        }

        private static void OnMessage(ulong sender, FastBufferReader reader)
        {
            try
            {
                reader.ReadValueSafe(out string message);
                if (string.IsNullOrEmpty(message)) return;
                var p = message.Split('|');
                var nm = NetworkManager.Singleton;
                bool server = nm != null && nm.IsServer;
                switch (p[0])
                {
                    case "H" when server: // convidado se apresenta
                        if (!Allow(sender)) break;
                        bool first = WithMod.Add(sender);
                        if (first && p.Length > 1 && p[1] != Plugin.Version)
                            Game.Notify(Text.Get("net.version_mismatch", p[1], Plugin.Version), null, 8f);
                        if (first && p.Length > 3 && p[3] == "0")
                            Game.Notify(Text.Get("net.guest_broken"), null, 8f);
                        Send(sender, Welcome());
                        Send(sender, "S|" + Armazem.Buffer.Serialize());
                        Send(sender, "J|" + Sinalizadores.BeaconIcons.Serialize());
                        break;
                    case "W" when !server && sender == NetworkManager.ServerClientId: // anfitrião responde
                    {
                        if (!Pure.Protocol.TryParseWelcome(message, Pilhas.Stacks.MaxStackSize, out var w)) break;
                        bool firstAnswer = !_hostAnswered;
                        _hostAnswered = true;
                        if (!w.Compatible)
                        {
                            // Sem regras do anfitrião, o convidado não empilha: regra original do jogo.
                            HostRules = null;
                            if (firstAnswer)
                            {
                                Game.Notify(Text.Get("net.incompatible", w.Version, Plugin.Version), null, 10f);
                                Send(NetworkManager.ServerClientId, $"R|{Plugin.Version}"); // o anfitrião fica sabendo
                            }
                            Plugin.Log.LogWarning($"[Net] Host rules not compatible (host {w.Version}, protocol {w.Protocol}, stack {w.StackSize}). Stacking off for this guest.");
                            break;
                        }
                        HostServesGuests = w.GuestServices;
                        HostRules = new Rules { StackSize = w.StackSize, Machines = w.Machines, Optimizer = w.Optimizer, Rockets = w.Rockets, Uninstall = w.Uninstall };
                        if (firstAnswer && w.Version != Plugin.Version)
                            Game.Notify(Text.Get("net.version_mismatch", Plugin.Version, w.Version), null, 8f);
                        break;
                    }
                    case "B" when server: // convidado marca/desmarca buffer
                    {
                        // Só de quem se apresentou, dentro do limite de pedidos, para um baú que existe.
                        // Aceito ou recusado, o convidado recebe a lista oficial de volta.
                        if (!WithMod.Contains(sender) || !Allow(sender)) break; // acima do limite: nem responde
                        int inv = 0;
                        bool bufferOn = false;
                        bool accepted = Pure.Protocol.TryParseBufferRequest(message, out inv, out bufferOn)
                            && InventoriesHandler.Instance != null && InventoriesHandler.Instance.GetInventoryById(inv) is Inventory inventory
                            && ContainerIndex.Find(inventory) != null;
                        if (accepted) Armazem.Buffer.Set(inv, bufferOn); // Set já envia a lista a todos
                        if (!accepted || !Armazem.Buffer.LastSetChanged) Send(sender, "S|" + Armazem.Buffer.Serialize());
                        break;
                    }
                    case "R" when server: // convidado não aceitou as regras
                        if (WithMod.Contains(sender) && Allow(sender))
                            Game.Notify(Text.Get("net.guest_rejected", p.Length > 1 ? p[1] : "?"), null, 8f);
                        break;
                    case "K" when server: // convidado aperta K: o anfitrião guarda a mochila dele
                        if (!WithMod.Contains(sender) || !Allow(sender)) break;
                        Armazem.QuickStore.RunForGuest(sender);
                        break;
                    case "k" when !server && sender == NetworkManager.ServerClientId: // resultado do K
                        Armazem.QuickStore.ShowHostResult(message);
                        break;
                    case "I" when server: // convidado troca o ícone de um sinalizador
                    {
                        if (!WithMod.Contains(sender) || !Allow(sender)) break;
                        bool ok = Pure.BeaconIconsFormat.TryParseRequest(message, out var at, out var iconId)
                            && Sinalizadores.BeaconIcons.ValidRequest(at, iconId);
                        if (ok) Sinalizadores.BeaconIcons.Set(at, iconId); // Set já envia a lista a todos
                        if (!ok || !Sinalizadores.BeaconIcons.LastSetChanged) Send(sender, "J|" + Sinalizadores.BeaconIcons.Serialize());
                        break;
                    }
                    case "J" when !server && sender == NetworkManager.ServerClientId: // ícones dos sinalizadores
                        Sinalizadores.BeaconIcons.ReceiveFromHost(message.Length > 2 ? message.Substring(2) : "");
                        break;
                    case "S" when !server && sender == NetworkManager.ServerClientId: // lista de buffers do anfitrião
                        Armazem.Buffer.ReceiveFromHost(p.Length > 1 ? p[1] : "");
                        break;
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Net] message: " + e.Message); }
        }
    }
}
