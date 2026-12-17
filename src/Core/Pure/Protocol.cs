using System;
using System.Collections.Generic;

namespace WardensLogistics.Core.Pure
{
    /// <summary>
    /// Formato das mensagens trocadas entre jogadores com o mod, sem nada da rede do jogo.
    /// Testado em tests/; usado por Core/Net.cs.
    /// </summary>
    public static class Protocol
    {
        /// <summary>
        /// Versão do formato das regras. Sobe quando o significado de alguma regra muda; um
        /// convidado só aceita regras de um formato que ele entende. (1 = 0.11.0 e 0.11.1,
        /// sem número na mensagem; 2 = 0.11.2 em diante.)
        /// </summary>
        public const int Current = 2;

        public sealed class Welcome
        {
            public string Version;
            public int Protocol = Current;
            /// <summary>false se o convidado não consegue seguir estas regras com segurança.</summary>
            public bool Compatible = true;
            public int StackSize;   // 0 = pilhas desligadas no anfitrião
            public bool Machines = true, Optimizer = true, Rockets = true, Uninstall;
            /// <summary>O anfitrião faz pelos convidados o trabalho com baús (guardar rápido, materiais dos baús).</summary>
            public bool GuestServices;
        }

        private static string Flag(bool b) => b ? "1" : "0";

        public static string FormatWelcome(Welcome w) =>
            $"W|{w.Version}|{w.StackSize}|{Flag(w.Machines)}|{Flag(w.Optimizer)}|{Flag(w.Rockets)}|{Flag(w.Uninstall)}|P{w.Protocol}|G{Flag(w.GuestServices)}";

        /// <summary>Lê a resposta do anfitrião. Versões antigas mandavam só versão e pilha: o resto fica no padrão.</summary>
        public static bool TryParseWelcome(string message, int maxStack, out Welcome w)
        {
            w = null;
            if (string.IsNullOrEmpty(message)) return false;
            var p = message.Split('|');
            if (p.Length < 3 || p[0] != "W" || !int.TryParse(p[2], out int stack) || stack < 0) return false;
            int protocol = 1;
            if (p.Length > 7 && p[7].StartsWith("P") && int.TryParse(p[7].Substring(1), out int pv)) protocol = pv;
            // Campos de liga/desliga só aceitam "0" ou "1"; versão só com caracteres comuns.
            bool flagsOk = true;
            for (int i = 3; i < p.Length && i <= 6; i++) if (p[i] != "0" && p[i] != "1") flagsOk = false;
            if (!ValidVersion(p[1])) return false;
            w = new Welcome
            {
                Version = p[1],
                Protocol = protocol,
                // Pilha maior do que este convidado aceita, ou formato mais novo do que ele
                // entende: as regras não seriam as mesmas dos dois lados.
                Compatible = flagsOk && stack <= maxStack && protocol >= 1 && protocol <= Current,
                StackSize = stack,
                Machines = p.Length <= 3 || p[3] == "1",
                Optimizer = p.Length <= 4 || p[4] == "1",
                Rockets = p.Length <= 5 || p[5] == "1",
                Uninstall = p.Length > 6 && p[6] == "1",
                // Campo novo (0.91): versões antigas do anfitrião não mandam, então fica desligado.
                GuestServices = p.Length > 8 && p[8] == "G1",
            };
            return true;
        }

        // ---------- guardar rápido feito pelo anfitrião para um convidado ----------

        /// <summary>Resultado: "k|motivo|recusados|id:n,id:n". Motivo: "-" guardou, "n" nada combina, "c" nenhum baú perto.</summary>
        public static string FormatStoreResult(char reason, int refused, IEnumerable<KeyValuePair<string, int>> stored)
        {
            var parts = new List<string>();
            foreach (var pair in stored)
                if (BeaconIconsFormat.ValidId(pair.Key) && pair.Value > 0) parts.Add(pair.Key + ":" + pair.Value);
            return "k|" + reason + "|" + Math.Max(0, refused) + "|" + string.Join(",", parts);
        }

        public static bool TryParseStoreResult(string message, out char reason, out int refused, out List<KeyValuePair<string, int>> stored)
        {
            reason = 'n';
            refused = 0;
            stored = new List<KeyValuePair<string, int>>();
            if (string.IsNullOrEmpty(message)) return false;
            var p = message.Split('|');
            if (p.Length != 4 || p[0] != "k" || p[1].Length != 1 || "-nc".IndexOf(p[1][0]) < 0) return false;
            if (!int.TryParse(p[2], out refused) || refused < 0) return false;
            reason = p[1][0];
            if (p[3].Length == 0) return true;
            foreach (var part in p[3].Split(','))
            {
                var kv = part.Split(':');
                if (kv.Length != 2 || !BeaconIconsFormat.ValidId(kv[0]) || !int.TryParse(kv[1], out int n) || n <= 0) return false;
                stored.Add(new KeyValuePair<string, int>(kv[0], n));
            }
            return true;
        }

        /// <summary>Versão no formato "0.11.4" (dígitos, letras, ponto e hífen; até 20 caracteres).</summary>
        public static bool ValidVersion(string v)
        {
            if (string.IsNullOrEmpty(v) || v.Length > 20) return false;
            foreach (char c in v)
                if (!(char.IsLetterOrDigit(c) || c == '.' || c == '-')) return false;
            return true;
        }

        /// <summary>Pedido de buffer: "B|id|0 ou 1". Devolve false se mal formado.</summary>
        public static bool TryParseBufferRequest(string message, out int inventoryId, out bool on)
        {
            inventoryId = 0;
            on = false;
            if (string.IsNullOrEmpty(message)) return false;
            var p = message.Split('|');
            if (p.Length != 3 || p[0] != "B" || !int.TryParse(p[1], out inventoryId) || inventoryId <= 0) return false;
            if (p[2] != "0" && p[2] != "1") return false;
            on = p[2] == "1";
            return true;
        }

        public static string FormatIdList(IEnumerable<int> ids) => string.Join(",", ids);

        /// <summary>Lista "1,2,3" (vazia vale). Entradas inválidas são ignoradas.</summary>
        public static HashSet<int> ParseIdList(string text)
        {
            var set = new HashSet<int>();
            foreach (var part in (text ?? "").Split(','))
                if (int.TryParse(part.Trim(), out int id) && id > 0) set.Add(id);
            return set;
        }

        /// <summary>
        /// Limite de pedidos por janela de tempo (por convidado). Devolve true se o pedido
        /// pode passar; a fila guarda os instantes dos últimos pedidos.
        /// </summary>
        public static bool RateAllow(Queue<float> recent, float now, float window, int max)
        {
            while (recent.Count > 0 && now - recent.Peek() > window) recent.Dequeue();
            if (recent.Count >= max) return false;
            recent.Enqueue(now);
            return true;
        }

        /// <summary>
        /// Câmera do timelapse: "x;y;z;qx;qy;qz;qw;fov". Válida se tudo é número finito, a
        /// rotação é um quaternion de comprimento perto de 1 e o campo de visão está entre 1 e 179.
        /// </summary>
        public static bool TryParseCamera(string text, out float[] values)
        {
            values = null;
            var p = (text ?? "").Trim().Split(';');
            if (p.Length < 8) return false;
            var v = new float[8];
            for (int i = 0; i < 8; i++)
            {
                if (!float.TryParse(p[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out v[i])) return false;
                if (float.IsNaN(v[i]) || float.IsInfinity(v[i])) return false;
            }
            double len = System.Math.Sqrt(v[3] * v[3] + v[4] * v[4] + v[5] * v[5] + v[6] * v[6]);
            if (len < 0.9 || len > 1.1) return false;
            for (int i = 3; i < 7; i++) v[i] = (float)(v[i] / len); // normaliza
            if (v[7] < 1f || v[7] > 179f) return false;
            if (System.Math.Abs(v[0]) > 1e6 || System.Math.Abs(v[1]) > 1e6 || System.Math.Abs(v[2]) > 1e6) return false;
            values = v;
            return true;
        }

        /// <summary>Maior número no começo dos nomes de arquivo ("00012_...png" → 12).</summary>
        public static int HighestLeadingNumber(IEnumerable<string> fileNamesWithoutExtension)
        {
            int max = 0;
            foreach (var name in fileNamesWithoutExtension)
            {
                int end = 0;
                while (end < name.Length && char.IsDigit(name[end])) end++;
                if (end > 0 && end < 10 && int.TryParse(name.Substring(0, end), out int n) && n > max) max = n;
            }
            return max;
        }
    }
}
