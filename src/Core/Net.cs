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
    /// - Igualar: o anfitrião manda o tamanho de pilha que vale na partida e os convidados
    ///   passam a usar esse (quem manda nos inventários é sempre o anfitrião).
    /// - Baús buffer: a lista de buffers mora no anfitrião; convidados pedem para marcar
    ///   ou desmarcar e recebem a lista atualizada.
    /// Quem não tem o mod simplesmente ignora as mensagens.
    /// </summary>
    internal sealed class Net : MonoBehaviour
    {
        private const string Channel = "WardensLogistics";
        private const float GraceSeconds = 30f;

        private static CustomMessagingManager _registered;
        private static bool _helloSent, _hostAnswered, _warnedNoHost;
        private static float _helloAt;
        private static int _lastBroadcastStack = int.MinValue;
        private static readonly Dictionary<ulong, float> FirstSeen = new Dictionary<ulong, float>();
        private static readonly HashSet<ulong> WithMod = new HashSet<ulong>();
        private static readonly HashSet<ulong> Warned = new HashSet<ulong>();

        /// <summary>Tamanho de pilha ditado pelo anfitrião (-1: não se aplica; 0: pilhas desligadas).</summary>
        public static int HostStack { get; private set; } = -1;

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
            if (nm == null || !nm.IsListening || nm.CustomMessagingManager == null) { Reset(); return; }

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
            _registered = null;
            _helloSent = _hostAnswered = _warnedNoHost = false;
            _lastBroadcastStack = int.MinValue;
            HostStack = -1;
            FirstSeen.Clear();
            WithMod.Clear();
            Warned.Clear();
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
            int stack = EffectiveStack();
            if (stack != _lastBroadcastStack)
            {
                _lastBroadcastStack = stack;
                foreach (var id in WithMod) Send(id, Welcome());
            }
        }

        private static string Welcome() => $"W|{Plugin.Version}|{EffectiveStack()}";

        /// <summary>Manda a lista de buffers a todos os convidados com o mod.</summary>
        public static void BroadcastBuffers(string list)
        {
            var nm = NetworkManager.Singleton;
            if (nm == null || !nm.IsListening || !nm.IsServer) return;
            foreach (var id in WithMod) Send(id, "S|" + list);
        }

        // ---------- convidado ----------

        private static void ClientTick(NetworkManager nm)
        {
            if (!_helloSent)
            {
                _helloSent = true;
                _helloAt = Time.unscaledTime;
                Send(NetworkManager.ServerClientId, $"H|{Plugin.Version}");
                return;
            }
            if (!_hostAnswered && !_warnedNoHost && Time.unscaledTime - _helloAt > GraceSeconds)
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
                        WithMod.Add(sender);
                        if (p.Length > 1 && p[1] != Plugin.Version)
                            Game.Notify(Text.Get("net.version_mismatch", p[1], Plugin.Version), null, 8f);
                        Send(sender, Welcome());
                        Send(sender, "S|" + Armazem.Buffer.Serialize());
                        break;
                    case "W" when !server: // anfitrião responde
                        _hostAnswered = true;
                        if (p.Length > 2 && int.TryParse(p[2], out int stack)) HostStack = stack;
                        if (p.Length > 1 && p[1] != Plugin.Version)
                            Game.Notify(Text.Get("net.version_mismatch", Plugin.Version, p[1]), null, 8f);
                        break;
                    case "B" when server: // convidado marca/desmarca buffer
                        if (p.Length > 2 && int.TryParse(p[1], out int inv))
                            Armazem.Buffer.Set(inv, p[2] == "1");
                        break;
                    case "S" when !server: // lista de buffers do anfitrião
                        Armazem.Buffer.Deserialize(p.Length > 1 ? p[1] : "");
                        break;
                }
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Net] message: " + e.Message); }
        }
    }
}
