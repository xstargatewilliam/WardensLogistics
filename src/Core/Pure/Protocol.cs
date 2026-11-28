using System.Collections.Generic;

namespace WardensLogistics.Core.Pure
{
    /// <summary>
    /// Formato das mensagens trocadas entre jogadores com o mod, sem nada da rede do jogo.
    /// Testado em tests/; usado por Core/Net.cs.
    /// </summary>
    public static class Protocol
    {
        public sealed class Welcome
        {
            public string Version;
            public int StackSize;   // 0 = pilhas desligadas no anfitrião
            public bool Machines = true, Optimizer = true, Rockets = true, Uninstall;
        }

        private static string Flag(bool b) => b ? "1" : "0";

        public static string FormatWelcome(Welcome w) =>
            $"W|{w.Version}|{w.StackSize}|{Flag(w.Machines)}|{Flag(w.Optimizer)}|{Flag(w.Rockets)}|{Flag(w.Uninstall)}";

        /// <summary>Lê a resposta do anfitrião. Versões antigas mandavam só versão e pilha: o resto fica no padrão.</summary>
        public static bool TryParseWelcome(string message, int maxStack, out Welcome w)
        {
            w = null;
            if (string.IsNullOrEmpty(message)) return false;
            var p = message.Split('|');
            if (p.Length < 3 || p[0] != "W" || !int.TryParse(p[2], out int stack) || stack < 0) return false;
            w = new Welcome
            {
                Version = p[1],
                StackSize = stack > maxStack ? maxStack : stack,
                Machines = p.Length <= 3 || p[3] == "1",
                Optimizer = p.Length <= 4 || p[4] == "1",
                Rockets = p.Length <= 5 || p[5] == "1",
                Uninstall = p.Length > 6 && p[6] == "1",
            };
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
