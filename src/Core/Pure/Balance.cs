using System;
using System.Collections.Generic;

namespace WardensLogistics.Core.Pure
{
    /// <summary>
    /// Equilíbrio da terraformação, sem nada do jogo (testado em tests/).
    /// Cada medida tem unidade própria (ppq, pK, nPa...), então a régua comum é o tempo até
    /// o próximo desbloqueio de cada uma. A medida mais atrasada é a que leva mais tempo; a
    /// sugestão é construir o suficiente para ela chegar junto com a segunda mais atrasada.
    /// Repetindo isso, as medidas andam juntas.
    /// </summary>
    public static class Balance
    {
        public struct Measure
        {
            public double Remaining;   // quanto falta até o próximo desbloqueio
            public double Rate;        // quanto sobe por segundo agora
            public double PerBuilding; // quanto cada construção a mais soma por segundo
        }

        public struct Result
        {
            public int Lagging;        // índice da medida mais atrasada (-1: nada a equilibrar)
            public int CatchUpTo;      // índice da medida que ela deve alcançar
            public double LagEta;      // segundos até o desbloqueio da atrasada, hoje
            public double TargetEta;   // segundos da medida a alcançar
            public int Extra;          // construções a mais para chegar junto
            public bool Balanced;      // já estão parecidas (a atrasada leva no máximo 25% a mais)
        }

        public const double Tolerance = 1.25;

        public static double Eta(Measure m) => m.Rate > 0 ? m.Remaining / m.Rate : double.PositiveInfinity;

        public static Result Compute(IList<Measure> measures)
        {
            var r = new Result { Lagging = -1, CatchUpTo = -1 };
            // Só medidas que andam e têm o que liberar; as paradas são tratadas à parte (falta construir ou energia).
            int slow = -1, second = -1;
            for (int i = 0; i < measures.Count; i++)
            {
                var m = measures[i];
                if (m.Remaining <= 0 || m.Rate <= 0 || m.PerBuilding <= 0) continue;
                if (slow < 0 || Eta(m) > Eta(measures[slow])) { second = slow; slow = i; }
                else if (second < 0 || Eta(m) > Eta(measures[second])) second = i;
            }
            if (slow < 0 || second < 0) return r;

            r.Lagging = slow;
            r.CatchUpTo = second;
            r.LagEta = Eta(measures[slow]);
            r.TargetEta = Eta(measures[second]);
            if (r.LagEta <= r.TargetEta * Tolerance) { r.Balanced = true; return r; }

            var lag = measures[slow];
            double needed = lag.Remaining / r.TargetEta;
            r.Extra = Math.Max(1, (int)Math.Ceiling((needed - lag.Rate) / lag.PerBuilding - 1e-9));
            return r;
        }

        /// <summary>Geradores a mais para a energia não ficar negativa depois de construir o que consome <paramref name="extraUse"/>.</summary>
        /// <summary>
        /// Construções a mais para cobrir <paramref name="remaining"/> em até <paramref name="targetSeconds"/>.
        /// 0 se o ritmo atual já chega no prazo; -1 se não há como calcular.
        /// </summary>
        public static int ExtraForDeadline(double remaining, double rate, double perBuilding, double targetSeconds)
        {
            if (remaining <= 0) return 0;
            if (perBuilding <= 0 || targetSeconds <= 0) return -1;
            if (rate > 0 && remaining / rate <= targetSeconds) return 0;
            double need = remaining / targetSeconds - System.Math.Max(0, rate);
            return System.Math.Max(1, (int)System.Math.Ceiling(need / perBuilding - 1e-9));
        }

        public static int GeneratorsNeeded(double net, double extraUse, double perGenerator)
        {
            double after = net - extraUse;
            if (after >= 0) return 0;
            if (perGenerator <= 0) return -1; // nenhum gerador liberado
            return (int)Math.Ceiling(-after / perGenerator - 1e-9);
        }
    }
}
