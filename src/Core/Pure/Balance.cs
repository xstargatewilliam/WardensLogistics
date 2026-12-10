using System;
using System.Collections.Generic;

namespace WardensLogistics.Core.Pure
{
    /// <summary>
    /// Equilíbrio da terraformação, sem nada do jogo (testado em tests/).
    /// O índice de terraformação é a soma crua de oxigênio + calor + pressão + biomassa,
    /// então as velocidades (por segundo) se comparam direto, mesmo com unidades diferentes.
    /// A sugestão leva todas as medidas ao ritmo da mais rápida, de uma vez.
    /// </summary>
    public static class Balance
    {
        public struct Pace
        {
            public double Rate;        // quanto sobe por segundo agora
            public double PerBuilding; // quanto cada construção a mais soma por segundo (0: nada liberado)
        }

        public struct Result
        {
            public int Leader;         // índice da medida mais rápida (-1: nenhuma anda)
            public int[] Extra;        // construções a mais em cada medida (0: já está no ritmo)
            public bool Balanced;      // todas dentro da tolerância
        }

        /// <summary>Teto das sugestões: acima disso a meta é inviável no ritmo atual (a tela mostra "999+").</summary>
        public const int MaxSuggestion = 999;

        /// <summary>Arredonda para cima, sem estourar: NaN, infinito ou valores enormes viram o teto.</summary>
        public static int SafeCeil(double x)
        {
            if (double.IsNaN(x) || double.IsInfinity(x) || x >= MaxSuggestion) return MaxSuggestion;
            if (x <= 0) return 0;
            return (int)Math.Ceiling(x - 1e-9);
        }

        /// <summary>Uma medida está "no ritmo" se a líder for no máximo 25% mais rápida.</summary>
        public const double Tolerance = 1.25;

        public static Result ToFastest(IList<Pace> paces)
        {
            var r = new Result { Leader = -1, Extra = new int[paces.Count], Balanced = true };
            for (int i = 0; i < paces.Count; i++)
                if (paces[i].PerBuilding > 0 && paces[i].Rate > 0 && (r.Leader < 0 || paces[i].Rate > paces[r.Leader].Rate)) r.Leader = i;

            double target = r.Leader >= 0 ? paces[r.Leader].Rate : 0;
            for (int i = 0; i < paces.Count; i++)
            {
                var p = paces[i];
                if (p.PerBuilding <= 0) continue;
                if (target <= 0) { if (p.Rate <= 0) { r.Extra[i] = 1; r.Balanced = false; } continue; } // nada anda: uma de cada para começar
                if (p.Rate * Tolerance >= target) continue;
                // Alvo: entrar na faixa "no ritmo" (líder ÷ 1,25), o mesmo critério que decide se está
                // equilibrado. Mirar no ritmo exato da líder pedia uma construção a mais que,
                // depois de feita a primeira, a própria sugestão já não pedia.
                r.Extra[i] = Math.Max(1, SafeCeil((target / Tolerance - Math.Max(0, p.Rate)) / p.PerBuilding));
                r.Balanced = false;
            }
            return r;
        }

        /// <summary>Geradores a mais para a energia não ficar negativa depois de construir o que consome <paramref name="extraUse"/>.</summary>
        /// <summary>
        /// Construções a mais para a soma dos ritmos chegar a <paramref name="totalTarget"/>,
        /// subindo primeiro as medidas mais lentas (todas no mesmo nível, como água enchendo).
        /// <paramref name="fixedRate"/> é o que sobe o total sem dar para construir mais
        /// (medidas sem construção liberada). Ritmos em unidades por segundo.
        /// </summary>
        public static int[] FillTo(IList<Pace> paces, double totalTarget, double fixedRate = 0)
        {
            var extra = new int[paces.Count];
            double need = totalTarget - fixedRate;
            var open = new List<int>();
            double now = 0;
            for (int i = 0; i < paces.Count; i++)
            {
                double r = Math.Max(0, paces[i].Rate);
                if (paces[i].PerBuilding > 0) open.Add(i);
                else need -= r;
                if (paces[i].PerBuilding > 0) now += r;
            }
            if (double.IsNaN(need) || open.Count == 0 || now >= need) return extra;
            if (double.IsInfinity(need)) { foreach (int i in open) extra[i] = MaxSuggestion; return extra; }

            // Nível L em que a soma de max(ritmo, L) dá o alvo.
            open.Sort((x, y) => paces[x].Rate.CompareTo(paces[y].Rate));
            double level = 0, below = 0;
            for (int k = 0; k < open.Count; k++)
            {
                below += Math.Max(0, paces[open[k]].Rate);
                double above = 0;
                for (int j = k + 1; j < open.Count; j++) above += Math.Max(0, paces[open[j]].Rate);
                level = (need - above) / (k + 1);
                double next = k + 1 < open.Count ? Math.Max(0, paces[open[k + 1]].Rate) : double.PositiveInfinity;
                if (level <= next) break;
            }
            foreach (int i in open)
            {
                double gap = level - Math.Max(0, paces[i].Rate);
                if (gap > 0) extra[i] = SafeCeil(gap / paces[i].PerBuilding);
            }
            return extra;
        }

        /// <summary>
        /// Quantas construções novas dão o mesmo ritmo que <paramref name="count"/> antigas.
        /// 0 se não compensa (a nova não é melhor ou não sobra nenhuma a menos).
        /// </summary>
        public static int Replacement(int count, double oldRate, double newRate)
        {
            if (count <= 0 || oldRate <= 0 || newRate <= oldRate) return 0;
            int n = Math.Max(1, SafeCeil(count * oldRate / newRate));
            return n < count ? n : 0;
        }

        /// <summary>
        /// Construções a mais para cobrir <paramref name="remaining"/> em até <paramref name="targetSeconds"/>.
        /// 0 se o ritmo atual já chega no prazo; -1 se não há como calcular.
        /// </summary>
        public static int ExtraForDeadline(double remaining, double rate, double perBuilding, double targetSeconds)
        {
            if (double.IsNaN(remaining) || remaining <= 0) return 0;
            if (perBuilding <= 0 || targetSeconds <= 0) return -1;
            if (rate > 0 && remaining / rate <= targetSeconds) return 0;
            double need = remaining / targetSeconds - System.Math.Max(0, rate);
            return System.Math.Max(1, SafeCeil(need / perBuilding));
        }

        public static int GeneratorsNeeded(double net, double extraUse, double perGenerator)
        {
            double after = net - extraUse;
            if (double.IsNaN(after) || after >= 0) return 0;
            if (perGenerator <= 0) return -1; // nenhum gerador liberado
            return Math.Max(1, SafeCeil(-after / perGenerator));
        }
    }
}
