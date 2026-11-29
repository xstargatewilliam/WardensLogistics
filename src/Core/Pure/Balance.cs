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
                r.Extra[i] = Math.Max(1, SafeCeil((target - Math.Max(0, p.Rate)) / p.PerBuilding));
                r.Balanced = false;
            }
            return r;
        }

        /// <summary>Geradores a mais para a energia não ficar negativa depois de construir o que consome <paramref name="extraUse"/>.</summary>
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
