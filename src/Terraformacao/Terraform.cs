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
            public List<UnitRow> Waiting = new List<UnitRow>();  // paradas, já com construção, e energia em ordem (o ritmo ainda vai aparecer)
            public bool EnergyShort;          // consumo maior que a geração: máquinas paradas

            // Equilíbrio pela produção por segundo (ver Core/Pure/Balance.cs)
            public UnitRow Leader;            // medida mais rápida (null: nenhuma anda)
            public List<Suggestion> CatchUp = new List<Suggestion>();
            public List<UnitRow> Idle = new List<UnitRow>();  // construídas, com energia, paradas há mais de 30 s
            public bool Balanced = true;

            // Etapa global (a mesma tela "Etapas de Terraformação" do jogo)
            public string StageFrom, StageTo;   // null: sem próxima etapa
            public double StageSpan;            // Ti entre o início da etapa atual e o da próxima
            public double StageCompletion;      // 0..100, como o jogo mostra
            public double TiRate;               // Ti por segundo agora

            // Trocar máquinas antigas por novas (mesmo ritmo com menos máquinas)
            public List<Upgrade> Upgrades = new List<Upgrade>();

            // Construção que mais soma no índice (usada no Planejador)
            public Group TiBuilder;
            public float TiBuilderRate;
            public string TiBuilderRateText;

            // Energia para aguentar tudo
            public double EnergyNet;          // geração menos consumo, agora
            public double EnergyExtraUse;     // quanto as construções sugeridas vão consumir
            public int GeneratorsNeeded;      // -1: nenhum gerador liberado
            public string EnergyNetText, EnergyExtraUseText, EnergyAfterText;
            public float EnergyBuilderRate;
            public Group EnergyBuilder;       // melhor gerador de energia já liberado
            public string EnergyBuilderRateText;
        }

        public static Report Analyze()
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
                if (gen <= bestEnergy || !Usable(g)) continue;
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
                    float gen = Gen(gc, type);
                    if (gen <= row.BestBuilderRate || !Usable(g)) continue;
                    row.BestBuilder = g;
                    row.BestBuilderRate = gen;
                }
                foreach (var kv in builtCount)
                    if (kv.Key is GroupConstructible built && Gen(built, type) > 0f) row.Built += kv.Value;
                if (row.BestBuilder != null)
                    row.BestBuilderRateText = "+" + unit.GetDisplayStringForValue(row.BestBuilderRate, false) + "/s";

                r.Rows.Add(row);
                // Construída, com energia, mas sem ritmo: nos primeiros segundos é o jogo atualizando;
                // depois disso, a máquina está parada por outro motivo (sementes, insumos, condições).
                bool zero = row.PerSecond <= 0f && row.Built > 0 && !r.EnergyShort && row.BestBuilder != null && type != DataConfig.WorldUnitType.Terraformation;
                if (!zero) ZeroSince.Remove(type);
                else
                {
                    if (!ZeroSince.TryGetValue(type, out float since)) ZeroSince[type] = since = Time.time;
                    if (Time.time - since < IdleAfterSeconds) r.Waiting.Add(row);
                    else r.Idle.Add(row);
                }
            }
            FindTiBuilder(r, handler, groups);
            foreach (var row in r.Rows)
                if (row.Type == DataConfig.WorldUnitType.Terraformation && r.TiBuilder != null)
                {
                    row.BestBuilder = r.TiBuilder;
                    row.BestBuilderRate = r.TiBuilderRate;
                    row.BestBuilderRateText = r.TiBuilderRateText;
                }
            ComputeBalance(r, energyUnit);
            ReadStage(r, handler);
            FindUpgrades(r, builtCount, energyUnit);
            return r;
        }

        /// <summary>
        /// Para cada máquina construída que já tem versão melhor liberada: quantas novas dão o
        /// mesmo ritmo. Máquinas que sobem mais de uma medida ficam de fora (trocar por uma de
        /// uma medida só perderia as outras).
        /// </summary>
        private static void FindUpgrades(Report r, Dictionary<Group, int> built, WorldUnit energyUnit)
        {
            float Use(Group g) => g is GroupConstructible c ? System.Math.Max(0f, -c.GetGroupUnitGeneration(DataConfig.WorldUnitType.Energy)) : 0f;
            int Outputs(GroupConstructible c)
            {
                int n = 0;
                foreach (var t in TiParts) if (c.GetGroupUnitGeneration(t) > 0f) n++;
                return n;
            }
            void Add(string measure, Group old, int count, float oldRate, Group best, float bestRate, bool energy)
            {
                int n = Core.Pure.Balance.Replacement(count, oldRate, bestRate);
                if (n <= 0) return;
                var up = new Upgrade { Measure = measure, Old = old, New = best, OldCount = count, NewCount = n };
                float delta = energy ? 0f : n * Use(best) - count * Use(old);
                if (System.Math.Abs(delta) > 0.001f && energyUnit != null)
                    up.EnergyDelta = (delta > 0 ? "+" : "−") + energyUnit.GetDisplayStringForValue(System.Math.Abs(delta), false);
                r.Upgrades.Add(up);
            }

            foreach (var row in r.Rows)
            {
                if (System.Array.IndexOf(Balanced, row.Type) < 0 || row.BestBuilder == null) continue;
                foreach (var kv in built)
                {
                    if (!(kv.Key is GroupConstructible c) || kv.Key == row.BestBuilder || Outputs(c) > 1) continue;
                    float gen = Gen(c, row.Type);
                    if (gen > 0f) Add(row.Name, kv.Key, kv.Value, gen, row.BestBuilder, row.BestBuilderRate, false);
                }
            }
            if (r.EnergyBuilder != null)
                foreach (var kv in built)
                {
                    if (!(kv.Key is GroupConstructible c) || kv.Key == r.EnergyBuilder) continue;
                    float gen = c.GetGroupUnitGeneration(DataConfig.WorldUnitType.Energy);
                    if (gen > 0f) Add(Readable.GetWorldUnitLabel(DataConfig.WorldUnitType.Energy), kv.Key, kv.Value, gen, r.EnergyBuilder, r.EnergyBuilderRate, true);
                }
        }

        private static void ReadStage(Report r, WorldUnitsHandler handler)
        {
            var stages = Managers.GetManager<TerraformStagesHandler>();
            var ti = handler.GetUnit(DataConfig.WorldUnitType.Terraformation);
            if (stages == null || ti == null) return;
            r.TiRate = ti.GetCurrentValuePersSec();
            var from = stages.GetCurrentGlobalStage();
            var to = stages.GetNextGlobalStage();
            if (from == null || to == null) return;
            r.StageSpan = to.GetStageStartValue() - from.GetStageStartValue();
            if (r.StageSpan <= 0) return;
            r.StageFrom = Readable.GetTerraformStageName(from);
            r.StageTo = Readable.GetTerraformStageName(to);
            r.StageCompletion = stages.GetNextGlobalStageCompletion();
        }

        /// <summary>
        /// Construções para a etapa avançar <paramref name="percent"/>% a cada <paramref name="perSeconds"/> s,
        /// subindo primeiro as medidas mais lentas. Vazio se já está nesse ritmo.
        /// </summary>
        public static List<Suggestion> ForStagePace(Report r, double percent, double perSeconds)
        {
            var asks = new List<(UnitRow, int)>();
            if (r.StageTo == null || perSeconds <= 0) return Merge(asks);
            double target = percent / 100.0 * r.StageSpan / perSeconds; // Ti por segundo
            var rows = new List<UnitRow>();
            var paces = new List<Core.Pure.Balance.Pace>();
            double counted = 0;
            foreach (var row in r.Rows)
            {
                if (System.Array.IndexOf(Balanced, row.Type) < 0) continue;
                rows.Add(row);
                bool can = row.BestBuilder != null && !r.Idle.Contains(row);
                paces.Add(new Core.Pure.Balance.Pace { Rate = row.PerSecond, PerBuilding = can ? row.BestBuilderRate : 0 });
                counted += System.Math.Max(0, row.PerSecond);
            }
            double other = System.Math.Max(0, r.TiRate - counted); // o que soma no índice fora das quatro medidas
            var extra = Core.Pure.Balance.FillTo(paces, target, other);
            for (int i = 0; i < rows.Count; i++) asks.Add((rows[i], extra[i]));
            return Merge(asks);
        }

        public sealed class Upgrade
        {
            public string Measure;       // "Pressão", "Energia"...
            public Group Old, New;
            public int OldCount, NewCount;
            public string EnergyDelta;   // diferença de consumo (+/-), ou null se igual
        }

        private const float IdleAfterSeconds = 30f;
        private static readonly Dictionary<DataConfig.WorldUnitType, float> ZeroSince = new Dictionary<DataConfig.WorldUnitType, float>();

        /// <summary>Uma sugestão de construção, juntando as medidas que pedem a mesma construção.</summary>
        public sealed class Suggestion
        {
            public Group Builder;
            public int Count;
            public List<UnitRow> Rows = new List<UnitRow>();
            public string Names => string.Join(", ", Rows.ConvertAll(x => x.Name));
        }

        /// <summary>
        /// Junta pedidos da mesma construção: uma máquina conta para todas as medidas que ela
        /// sobe, então vale o maior pedido, não a soma (e a energia é contada uma vez).
        /// </summary>
        public static List<Suggestion> Merge(IEnumerable<(UnitRow Row, int Count)> asks)
        {
            var list = new List<Suggestion>();
            foreach (var (row, count) in asks)
            {
                if (count <= 0 || row.BestBuilder == null) continue;
                var s = list.Find(x => x.Builder == row.BestBuilder);
                if (s == null) list.Add(s = new Suggestion { Builder = row.BestBuilder });
                s.Rows.Add(row);
                if (count > s.Count) s.Count = count;
            }
            return list;
        }

        /// <summary>Energia que as sugestões vão consumir.</summary>
        public static float EnergyUse(List<Suggestion> list)
        {
            float sum = 0f;
            foreach (var s in list)
                if (s.Builder is GroupConstructible gc)
                    sum += s.Count * System.Math.Max(0f, -gc.GetGroupUnitGeneration(DataConfig.WorldUnitType.Energy));
            return sum;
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
                if (!(g is GroupConstructible gc) || !Usable(g)) continue;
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

        /// <summary>Quanto uma construção soma nesta medida por segundo. Biomassa = plantas + insetos + animais.</summary>
        private static float Gen(GroupConstructible gc, DataConfig.WorldUnitType type)
        {
            float direct = gc.GetGroupUnitGeneration(type);
            if (type != DataConfig.WorldUnitType.Biomass) return direct;
            float parts = System.Math.Max(0f, gc.GetGroupUnitGeneration(DataConfig.WorldUnitType.Plants))
                        + System.Math.Max(0f, gc.GetGroupUnitGeneration(DataConfig.WorldUnitType.Insects))
                        + System.Math.Max(0f, gc.GetGroupUnitGeneration(DataConfig.WorldUnitType.Animals));
            return System.Math.Max(direct, parts);
        }

        /// <summary>As medidas que somam no índice; o equilíbrio é entre elas.</summary>
        private static readonly DataConfig.WorldUnitType[] Balanced =
        {
            DataConfig.WorldUnitType.Oxygen, DataConfig.WorldUnitType.Heat,
            DataConfig.WorldUnitType.Pressure, DataConfig.WorldUnitType.Biomass,
        };

        private static void ComputeBalance(Report r, WorldUnit energyUnit)
        {
            var rows = new List<UnitRow>();
            var paces = new List<Core.Pure.Balance.Pace>();
            foreach (var row in r.Rows)
            {
                if (System.Array.IndexOf(Balanced, row.Type) < 0 || row.BestBuilder == null) continue;
                if (r.Waiting.Contains(row) || r.Idle.Contains(row)) continue; // ligando, ou parada por outro motivo
                rows.Add(row);
                paces.Add(new Core.Pure.Balance.Pace { Rate = row.PerSecond, PerBuilding = row.BestBuilderRate });
            }
            var b = Core.Pure.Balance.ToFastest(paces);
            r.Balanced = b.Balanced;
            r.Leader = b.Leader >= 0 ? rows[b.Leader] : null;
            var asks = new List<(UnitRow, int)>();
            for (int i = 0; i < rows.Count; i++) asks.Add((rows[i], b.Extra[i]));
            r.CatchUp = Merge(asks);
            r.EnergyExtraUse = EnergyUse(r.CatchUp);
            r.GeneratorsNeeded = Core.Pure.Balance.GeneratorsNeeded(r.EnergyNet, r.EnergyExtraUse, r.EnergyBuilderRate);
            if (energyUnit != null)
            {
                r.EnergyNetText = energyUnit.GetDisplayStringForValue(r.EnergyNet, false);
                r.EnergyExtraUseText = energyUnit.GetDisplayStringForValue(r.EnergyExtraUse, false);
                r.EnergyAfterText = energyUnit.GetDisplayStringForValue(r.EnergyNet - r.EnergyExtraUse, false);
            }
        }

        /// <summary>Pode ser sugerida aqui: liberada e utilizável no planeta atual.</summary>
        public static bool Usable(Group g)
        {
            if (!IsUnlocked(g)) return false;
            var info = g.GetUnlockingInfos();
            return info == null || info.GetIsAvailableOnCurrentPlanet();
        }

        public static bool IsUnlocked(Group g)
        {
            var info = g.GetUnlockingInfos();
            if (info != null && info.GetIsUnlocked()) return true;
            var u = UnlockedGroupsHandler.Instance;
            return u != null && u.IsGloballyUnlocked(g);
        }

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
