using System.Collections.Generic;
using SpaceCraft;
using UnityEngine;

namespace WardensLogistics.Terraformacao
{
    /// <summary>
    /// Assistente de terraformação: para cada medida do planeta (oxigênio, calor, pressão,
    /// plantas, insetos, animais, biomassa e índice de terraformação) mostra o valor, quanto
    /// sobe por segundo, o próximo desbloqueio e em quanto tempo ele chega no ritmo atual,
    /// e a melhor construção já liberada para acelerar essa medida.
    /// Usa só valores que o jogo sincroniza para todos, então funciona também para quem
    /// entra no jogo de outra pessoa.
    /// </summary>
    internal static class Terraform
    {
        public static readonly DataConfig.WorldUnitType[] Units =
        {
            DataConfig.WorldUnitType.Terraformation,
            DataConfig.WorldUnitType.Oxygen,
            DataConfig.WorldUnitType.Heat,
            DataConfig.WorldUnitType.Pressure,
            DataConfig.WorldUnitType.Biomass,
            DataConfig.WorldUnitType.Plants,
            DataConfig.WorldUnitType.Insects,
            DataConfig.WorldUnitType.Animals,
        };

        public sealed class UnitRow
        {
            public DataConfig.WorldUnitType Type;
            public string Name;
            public string Value;
            public string Rate;
            public float PerSecond;
            public double Current;
            public double NextValue = -1;     // -1: nada mais para desbloquear
            public string NextValueText;
            public List<Group> NextGroups = new List<Group>();
            public string NextStage;          // etapa de terraformação (só no índice)
            public double Eta = -1;           // segundos; -1: parado ou sem próximo
            public Group BestBuilder;
            public float BestBuilderRate;
            public string BestBuilderRateText;
            public int Built;                 // construções neste planeta que geram esta medida
        }

        public sealed class Report
        {
            public bool Available;
            public List<UnitRow> Rows = new List<UnitRow>();
            public UnitRow Soonest;           // desbloqueio mais próximo no ritmo atual
            public List<UnitRow> Stalled = new List<UnitRow>();  // paradas e sem nenhuma construção que as gere
            public List<UnitRow> Waiting = new List<UnitRow>();  // paradas, já com construção, e energia em ordem (o ritmo ainda vai aparecer)
            public List<UnitRow> Unpowered = new List<UnitRow>(); // paradas com construção, mas sem energia
            public bool EnergyShort;          // consumo maior que a geração: máquinas paradas

            // Equilíbrio (ver Core/Pure/Balance.cs)
            public UnitRow Lagging;           // medida mais atrasada (null: nada a equilibrar)
            public UnitRow CatchUpTo;         // medida que ela deve alcançar
            public int Extra;                 // construções a mais na atrasada
            public bool Balanced;             // já estão parecidas
            public double TargetEta;

            // Depois de todos os marcos das medidas: o índice (Ti) vira a régua.
            public UnitRow TiRow;             // não-nulo: modo Ti
            public Group TiBuilder;           // construção que mais soma no índice
            public float TiBuilderRate;
            public string TiBuilderRateText;
            public int TiExtra;               // a mais para chegar no prazo (0: já chega)
            public double TiTarget;

            // Energia para aguentar tudo
            public double EnergyNet;          // geração menos consumo, agora
            public double EnergyExtraUse;     // quanto as construções sugeridas vão consumir
            public int GeneratorsNeeded;      // -1: nenhum gerador liberado
            public string EnergyNetText, EnergyExtraUseText, EnergyAfterText;
            public float EnergyBuilderRate;
            public Group EnergyBuilder;       // melhor gerador de energia já liberado
            public string EnergyBuilderRateText;
        }

        /// <param name="planSeconds">prazo do Planejador; usado como alvo quando o índice vira a régua</param>
        public static Report Analyze(double planSeconds = 3600)
        {
            var r = new Report();
            var handler = Managers.GetManager<WorldUnitsHandler>();
            if (handler == null || !handler.AreUnitsInited()) return r;
            r.Available = true;

            var groups = GroupsHandler.GetAllGroups();

            // O que já está construído neste planeta (para distinguir "falta construir" de "construído, mas parado").
            var currentPlanet = Managers.GetManager<PlanetLoader>()?.GetCurrentPlanetData();
            int planetHash = currentPlanet != null ? currentPlanet.GetPlanetHash() : 0;
            var builtCount = new Dictionary<Group, int>();
            var constructed = WorldObjectsHandler.Instance != null ? WorldObjectsHandler.Instance.GetConstructedWorldObjects() : null;
            if (constructed != null)
                foreach (var wo in constructed)
                {
                    var g = wo?.GetGroup();
                    if (g == null || (planetHash != 0 && wo.GetPlanetHash() != 0 && wo.GetPlanetHash() != planetHash)) continue;
                    builtCount.TryGetValue(g, out int n);
                    builtCount[g] = n + 1;
                }

            // Energia: com consumo maior que a geração, as máquinas param.
            var energyHandler = Managers.GetManager<RequireEnergyHandler>();
            r.EnergyShort = energyHandler != null && !energyHandler.GetIsStarting() && !energyHandler.HasEnoughEnergy(planetHash);
            var energyUnit = handler.GetUnit(DataConfig.WorldUnitType.Energy);
            float bestEnergy = 0f;
            foreach (var g in groups)
            {
                if (!(g is GroupConstructible gc)) continue;
                float gen = gc.GetGroupUnitGeneration(DataConfig.WorldUnitType.Energy);
                if (gen <= bestEnergy || !IsUnlocked(g)) continue;
                bestEnergy = gen;
                r.EnergyBuilder = g;
            }
            r.EnergyBuilderRate = bestEnergy;
            if (r.EnergyBuilder != null && energyUnit != null)
                r.EnergyBuilderRateText = "+" + energyUnit.GetDisplayStringForValue(bestEnergy, false);
            if (energyUnit != null) r.EnergyNet = energyUnit.GetIncreaseValuePersSec() + energyUnit.GetDecreaseValuePersSec();

            foreach (var type in Units)
            {
                var unit = handler.GetUnit(type);
                if (unit == null) continue;
                var row = new UnitRow
                {
                    Type = type,
                    Name = Readable.GetWorldUnitLabel(type),
                    Value = unit.GetValueString(),
                    PerSecond = unit.GetCurrentValuePersSec(),
                    Current = unit.GetValue(),
                };
                row.Rate = (row.PerSecond >= 0 ? "+" : "") + unit.GetDisplayStringForValue(row.PerSecond, false) + "/s";

                // Próximo desbloqueio desta medida
                double next = double.MaxValue;
                foreach (var g in groups)
                {
                    var info = g?.GetUnlockingInfos();
                    if (info == null || info.GetWorldUnit() != type) continue;
                    double v = info.GetUnlockingValue();
                    if (v <= row.Current || v > next) continue;
                    if (IsUnlocked(g) || !info.GetIsAvailableOnCurrentPlanet()) continue;
                    if (v < next) { next = v; row.NextGroups.Clear(); }
                    row.NextGroups.Add(g);
                }

                // Etapas de terraformação desta medida
                var planet = Managers.GetManager<PlanetLoader>()?.GetCurrentPlanetData();
                if (planet != null)
                {
                    TerraformStage stage = null;
                    foreach (var s in planet.GetPlanetTerraformationStages())
                    {
                        if (s == null || s.GetWorldUnitType() != type) continue;
                        double v = s.GetStageStartValue();
                        if (v > row.Current && (stage == null || v < stage.GetStageStartValue())) stage = s;
                    }
                    if (stage != null && stage.GetStageStartValue() <= next)
                    {
                        if (stage.GetStageStartValue() < next) row.NextGroups.Clear();
                        next = stage.GetStageStartValue();
                        row.NextStage = Readable.GetTerraformStageName(stage);
                    }
                }

                if (next < double.MaxValue)
                {
                    row.NextValue = next;
                    row.NextValueText = unit.GetDisplayStringForValue(next);
                    if (row.PerSecond > 0f) row.Eta = (next - row.Current) / row.PerSecond;
                }

                // Melhor construção liberada para esta medida
                foreach (var g in groups)
                {
                    if (!(g is GroupConstructible gc)) continue;
                    float gen = gc.GetGroupUnitGeneration(type);
                    if (gen <= row.BestBuilderRate || !IsUnlocked(g)) continue;
                    row.BestBuilder = g;
                    row.BestBuilderRate = gen;
                }
                foreach (var kv in builtCount)
                    if (kv.Key is GroupConstructible built && built.GetGroupUnitGeneration(type) > 0f) row.Built += kv.Value;
                if (row.BestBuilder != null)
                    row.BestBuilderRateText = "+" + unit.GetDisplayStringForValue(row.BestBuilderRate, false) + "/s";

                r.Rows.Add(row);
                if (row.Eta >= 0 && (r.Soonest == null || row.Eta < r.Soonest.Eta)) r.Soonest = row;
                if (row.NextValue >= 0 && row.PerSecond <= 0f && type != DataConfig.WorldUnitType.Terraformation && row.BestBuilder != null)
                {
                    if (row.Built == 0) r.Stalled.Add(row);
                    else if (r.EnergyShort) r.Unpowered.Add(row);
                    else r.Waiting.Add(row);
                }
            }
            FindTiBuilder(r, handler, groups);
            ComputeBalance(r, energyUnit, planSeconds);
            return r;
        }

        // O índice é a soma simples de oxigênio + calor + pressão + biomassa (WorldUnitTerraformation).
        private static readonly DataConfig.WorldUnitType[] TiParts =
        {
            DataConfig.WorldUnitType.Oxygen, DataConfig.WorldUnitType.Heat, DataConfig.WorldUnitType.Pressure,
            DataConfig.WorldUnitType.Plants, DataConfig.WorldUnitType.Insects, DataConfig.WorldUnitType.Animals,
        };

        private static void FindTiBuilder(Report r, WorldUnitsHandler handler, List<Group> groups)
        {
            foreach (var g in groups)
            {
                if (!(g is GroupConstructible gc) || !IsUnlocked(g)) continue;
                float sum = 0f;
                foreach (var t in TiParts) sum += System.Math.Max(0f, gc.GetGroupUnitGeneration(t));
                if (sum <= r.TiBuilderRate) continue;
                r.TiBuilder = g;
                r.TiBuilderRate = sum;
            }
            var ti = handler.GetUnit(DataConfig.WorldUnitType.Terraformation);
            if (r.TiBuilder != null && ti != null)
                r.TiBuilderRateText = "+" + ti.GetDisplayStringForValue(r.TiBuilderRate, false) + "/s";
        }

        private static void ComputeBalance(Report r, WorldUnit energyUnit, double planSeconds)
        {
            var candidates = new List<UnitRow>();
            var measures = new List<Core.Pure.Balance.Measure>();
            foreach (var row in r.Rows)
            {
                if (row.Type == DataConfig.WorldUnitType.Terraformation || row.BestBuilder == null || row.NextValue < 0) continue;
                candidates.Add(row);
                measures.Add(new Core.Pure.Balance.Measure
                {
                    Remaining = row.NextValue - row.Current,
                    Rate = row.PerSecond,
                    PerBuilding = row.BestBuilderRate,
                });
            }
            var b = Core.Pure.Balance.Compute(measures);
            if (b.Lagging >= 0)
            {
                r.Lagging = candidates[b.Lagging];
                r.CatchUpTo = candidates[b.CatchUpTo];
                r.Extra = b.Extra;
                r.Balanced = b.Balanced;
                r.TargetEta = b.TargetEta;
                if (!b.Balanced && r.Lagging.BestBuilder is GroupConstructible gc)
                    r.EnergyExtraUse = b.Extra * System.Math.Max(0f, -gc.GetGroupUnitGeneration(DataConfig.WorldUnitType.Energy));
            }
            else if (r.TiBuilder != null && !r.Rows.Exists(x => x.Type != DataConfig.WorldUnitType.Terraformation && x.NextValue >= 0))
            {
                // Nenhuma medida tem marco pela frente: o índice (soma de todas) vira a régua.
                foreach (var row in r.Rows)
                    if (row.Type == DataConfig.WorldUnitType.Terraformation && row.NextValue >= 0) r.TiRow = row;
                if (r.TiRow != null)
                {
                    r.TiTarget = planSeconds;
                    r.TiExtra = System.Math.Max(0, Core.Pure.Balance.ExtraForDeadline(
                        r.TiRow.NextValue - r.TiRow.Current, r.TiRow.PerSecond, r.TiBuilderRate, planSeconds));
                    if (r.TiExtra > 0 && r.TiBuilder is GroupConstructible tc)
                        r.EnergyExtraUse = r.TiExtra * System.Math.Max(0f, -tc.GetGroupUnitGeneration(DataConfig.WorldUnitType.Energy));
                }
            }
            r.GeneratorsNeeded = Core.Pure.Balance.GeneratorsNeeded(r.EnergyNet, r.EnergyExtraUse, r.EnergyBuilderRate);
            if (energyUnit != null)
            {
                r.EnergyNetText = energyUnit.GetDisplayStringForValue(r.EnergyNet, false);
                r.EnergyExtraUseText = energyUnit.GetDisplayStringForValue(r.EnergyExtraUse, false);
                r.EnergyAfterText = energyUnit.GetDisplayStringForValue(r.EnergyNet - r.EnergyExtraUse, false);
            }
        }

        public static bool IsUnlocked(Group g)
        {
            var info = g.GetUnlockingInfos();
            if (info != null && info.GetIsUnlocked()) return true;
            var u = UnlockedGroupsHandler.Instance;
            return u != null && u.IsGloballyUnlocked(g);
        }

        public static double EtaOf(UnitRow row) => row.PerSecond > 0 ? (row.NextValue - row.Current) / row.PerSecond : double.PositiveInfinity;

        /// <summary>Tempo legível: "45 s", "12 min", "3 h 20 min", "2 d 5 h".</summary>
        public static string Duration(double seconds)
        {
            if (seconds < 0 || double.IsNaN(seconds) || double.IsInfinity(seconds)) return "—";
            if (seconds < 60) return $"{seconds:0} s";
            double m = seconds / 60;
            if (m < 60) return $"{m:0} min";
            double h = m / 60;
            if (h < 24) return $"{(int)h} h {(int)(m % 60):00} min";
            double d = h / 24;
            if (d < 365) return $"{(int)d} d {(int)(h % 24)} h";
            return "> 1 a";
        }
    }
}
