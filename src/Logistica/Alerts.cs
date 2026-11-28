using System.Collections.Generic;
using SpaceCraft;
using UnityEngine;
using WardensLogistics.Core;
using Text = WardensLogistics.Core.Text;

namespace WardensLogistics.Logistica
{
    /// <summary>
    /// Alertas: o Raio-x só mostra um problema quando o jogador abre o painel. Aqui o mod
    /// confere a base de tempos em tempos e avisa na tela quando algo novo aparece:
    /// - energia insuficiente;
    /// - máquinas paradas porque o inventário encheu;
    /// - problema crítico novo na logística de drones (os mesmos do Raio-x).
    /// Cada aviso aparece uma vez e só volta depois que o problema some e reaparece.
    /// Máquinas e logística são conferidas no jogo solo e no anfitrião (é onde elas rodam).
    /// </summary>
    internal sealed class Alerts : MonoBehaviour
    {
        private const float Interval = 15f;
        private const float MachineCooldown = 180f;

        private float _next;
        private bool _energyLow;
        private int _fullMachines;
        private float _lastMachineAlert = float.NegativeInfinity;
        private readonly HashSet<string> _issues = new HashSet<string>();
        private bool _firstPass = true;

        public static void Create()
        {
            var go = new GameObject("WardensLogistics.Alerts");
            DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.AddComponent<Alerts>();
        }

        private void Update()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + Interval;
            var loader = Managers.GetManager<PlanetLoader>();
            if (!Plugin.AlertsEnabled.Value || loader == null || !loader.GetIsLoaded() || loader.GetCurrentPlanetData() == null)
            {
                _firstPass = true;
                _energyLow = false;
                _fullMachines = 0;
                _issues.Clear();
                return;
            }
            // Na primeira conferida depois de carregar, só registra o estado (sem avisar o que já estava assim).
            bool quiet = _firstPass;
            _firstPass = false;
            try
            {
                Energy(loader.GetCurrentPlanetData().GetPlanetHash(), quiet);
                if (Net.IsAuthority)
                {
                    Machines(quiet);
                    Logistics(quiet);
                }
            }
            catch (System.Exception e) { Plugin.Log.LogWarning("[Alerts] " + e.Message); }
        }

        private void Energy(int planet, bool quiet)
        {
            var handler = Managers.GetManager<RequireEnergyHandler>();
            var unit = Managers.GetManager<WorldUnitsHandler>()?.GetUnit(DataConfig.WorldUnitType.Energy);
            if (handler == null || unit == null || handler.GetIsStarting()) return;
            // Saldo negativo de verdade (consumo maior que geração); zero sem consumidores não conta.
            bool low = unit.GetCurrentValuePersSec() < 0f && !handler.HasEnoughEnergy(planet);
            if (low && !_energyLow && !quiet) Game.Notify(Text.Get("alert.energy"), XRayHud.Icon("energy", null), 6f);
            _energyLow = low;
        }

        private void Machines(bool quiet)
        {
            var handler = InventoriesHandler.Instance;
            if (handler == null) return;
            int full = 0;
            Group example = null;
            List<int> dead = null;
            foreach (var kv in Pilhas.Stacks.Generators)
            {
                if (kv.Value == null) { (dead ?? (dead = new List<int>())).Add(kv.Key); continue; }
                var inv = handler.GetInventoryById(kv.Key);
                if (inv == null || inv.GetSize() <= 0 || !inv.IsFull()) continue;
                full++;
                if (example == null)
                {
                    var woa = kv.Value.GetComponentInChildren<WorldObjectAssociated>(true);
                    example = woa != null && woa.GetWorldObject() != null ? woa.GetWorldObject().GetGroup() : null;
                }
            }
            if (dead != null) foreach (int id in dead) Pilhas.Stacks.Generators.Remove(id);

            if (full > _fullMachines && !quiet)
            {
                // Durante o intervalo entre avisos, a base de comparação não avança: a máquina
                // que encheu agora ainda é avisada quando o intervalo acabar.
                if (Time.unscaledTime - _lastMachineAlert < MachineCooldown) return;
                _lastMachineAlert = Time.unscaledTime;
                string name = example != null ? Readable.GetGroupName(example) : "?";
                Game.Notify(Text.Get(full == 1 ? "alert.machine_full" : "alert.machines_full", full, name),
                    example != null ? example.GetImage() : null, 6f);
            }
            _fullMachines = full;
        }

        private void Logistics(bool quiet)
        {
            if (!Plugin.XRayEnabled.Value || !Progress.Unlocked(Progress.Feature.Logistics)) return;
            var report = XRay.Analyze();
            if (!report.Available) return;
            var now = new HashSet<string>();
            foreach (var issue in report.Issues)
            {
                if (issue.Level != XRay.Severity.Critical || string.IsNullOrEmpty(issue.Title)) continue;
                now.Add(issue.Title);
                if (!_issues.Contains(issue.Title) && !quiet)
                    Game.Notify(Text.Get("alert.logistics", issue.Title, Plugin.XRayKey.Value), issue.Icon ?? XRayHud.Icon("critical", null), 7f);
            }
            _issues.Clear();
            _issues.UnionWith(now);
        }
    }
}
