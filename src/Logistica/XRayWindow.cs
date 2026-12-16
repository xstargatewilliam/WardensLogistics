using System.Collections.Generic;
using HarmonyLib;
using SpaceCraft;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WardensLogistics.Core;
using Text = WardensLogistics.Core.Text;

namespace WardensLogistics.Logistica
{
    /// <summary>
    /// Janela detalhada do Raio-x (Ctrl+N). Comporta-se como uma janela do jogo: enquanto
    /// está aberta, o jogo é informado de que há uma janela aberta (o personagem para e o
    /// cursor aparece), e ela fecha junto quando o jogo fecha as janelas (Esc ou outra
    /// janela abrindo).
    ///
    /// Abas, na ordem em que o jogo libera cada assunto:
    /// - Terraformação: medidas do planeta, próximo desbloqueio, tempo estimado, sugestão e planejador.
    /// - Estoque: tudo que a base guarda, somado por item, com um botão para marcar no mundo.
    /// - Produção: itens criados pelas máquinas por minuto.
    /// - Drones (Raio-x): visão geral, problemas com "por quê" e "como resolver", itens na logística.
    /// - Ajustes: todas as opções do mod, editáveis sem sair do jogo, e a desinstalação segura.
    /// </summary>
    internal static class XRayWindow
    {
        private const float RefreshSeconds = 3f;
        private const float Width = 1180f;
        private const float ScrollHeight = 760f;

        private static readonly Color Critical = new Color(1f, 0.32f, 0.28f);
        private static readonly Color Warning = new Color(1f, 0.72f, 0.2f);
        private static readonly Color Ok = new Color(0.55f, 0.95f, 0.6f);
        private static readonly Color Muted = new Color(1f, 1f, 1f, 0.6f);
        private static readonly Color Accent = new Color(0.62f, 0.85f, 1f);

        private static GameObject _canvas;
        private static RectTransform _content;
        private static ScrollRect _scroll;
        private static bool _open;
        private static bool _unlockedCursor;
        private static float _nextRefresh;
        private static int _tab;
        private static readonly List<TextMeshProUGUI> TabLabels = new List<TextMeshProUGUI>();
        private static readonly List<Image> TabFrames = new List<Image>();
        private static readonly string[] TabKeys = { "w.tab.terraform", "w.tab.stock", "w.tab.production", "w.tab.drones", "w.tab.settings" };
        private const int TabTerraform = 0, TabStock = 1, TabProduction = 2, TabDrones = 3, TabSettings = 4;

        private static float _planHours = 1f;
        private static bool _planByPace;           // Planejador: false = prazo do desbloqueio, true = ritmo da etapa
        private static float _pacePercent = 1f;
        private static float _paceSeconds = 60f;
        private static BepInEx.Configuration.ConfigEntry<UnityEngine.InputSystem.Key> _capturing;
        private static int _captureEndFrame = -1;

        /// <summary>Esperando o jogador apertar a tecla nova de um atalho (aba Ajustes).</summary>
        public static bool IsCapturingKey => _capturing != null || _captureEndFrame == Time.frameCount;

        private static bool TabLocked(int tab) =>
            (tab == TabProduction || tab == TabDrones) && !Progress.Unlocked(Progress.Feature.Logistics);

        public static bool IsOpen => _open;

        public static void Toggle()
        {
            if (_open) Close(); else Open();
        }

        public static void Open()
        {
            var windows = Managers.GetManager<WindowsHandler>();
            if (windows == null || _open) return;
            EnsureCanvas();
            _open = true;
            _canvas.SetActive(true);
            _unlockedCursor = Cursor.lockState == CursorLockMode.Locked;
            if (_unlockedCursor) CursorStateManager.SetLockCursorStatus(isLocked: false);
            Rebuild(keepScroll: false);
        }

        public static void Close()
        {
            if (!_open) return;
            _open = false;
            _capturing = null;
            if (_canvas != null) _canvas.SetActive(false);
            if (_unlockedCursor) CursorStateManager.SetLockCursorStatus(isLocked: true);
            _unlockedCursor = false;
        }

        /// <summary>Chamado a cada quadro: atualiza o conteúdo a cada poucos segundos.</summary>
        public static void Tick()
        {
            if (!_open) return;
            // Alguma parte do jogo pode travar o cursor de novo: com a janela aberta ele fica solto.
            if (Cursor.lockState != CursorLockMode.None) CursorStateManager.SetLockCursorStatus(isLocked: false);
            Compat.Architect.KeepWindowOpen();
            try { HandleMouse(); }
            catch (System.Exception e) { Plugin.Debug("[Window] mouse: " + e.Message); }
            if (_capturing != null) { CaptureKey(); return; }
            if (Time.unscaledTime < _nextRefresh) return;
            if (_tab == TabSettings) { _nextRefresh = Time.unscaledTime + RefreshSeconds; return; } // nada muda sozinho aqui
            Rebuild(keepScroll: true);
        }

        // ---------- integração com o sistema de janelas do jogo ----------

        [HarmonyPatch(typeof(WindowsHandler), nameof(WindowsHandler.GetHasUiOpen))]
        private static class HasUiOpenPatch
        {
            private static void Postfix(ref bool __result) { if (_open) __result = true; }
        }

        [HarmonyPatch(typeof(WindowsHandler), nameof(WindowsHandler.CloseAllWindows))]
        private static class CloseAllPatch
        {
            private static void Postfix() => Close();
        }

        // ---------- construção da janela ----------

        private static void EnsureCanvas()
        {
            if (_canvas != null) return;
            _canvas = Ui.NewCanvas("WardensLogistics.XRayWindow", 30000); // acima de qualquer tela do jogo
            _raycaster = _canvas.AddComponent<GraphicRaycaster>();

            // Escurece o jogo atrás da janela.
            var dim = Ui.NewChild("Dim", _canvas.transform);
            dim.anchorMin = Vector2.zero; dim.anchorMax = Vector2.one;
            dim.offsetMin = dim.offsetMax = Vector2.zero;
            dim.gameObject.AddComponent<Image>().color = new Color(0f, 0f, 0f, 0.55f);

            var inner = Ui.Box(_canvas.transform, "Window", new RectOffset(26, 26, 20, 20), 2f, 12f);
            var frame = (RectTransform)inner.parent;
            frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(0.5f, 0.5f);
            frame.anchoredPosition = Vector2.zero;
            inner.GetComponent<Image>().color = new Color(0.02f, 0.02f, 0.03f, 0.9f);

            // Cabeçalho
            var header = Ui.Row(inner, 20f);
            var title = Ui.Label(header, Text.Get("w.title").ToUpperInvariant(), 28f, Color.white, 2f);
            title.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
            Ui.Label(header, Text.Get("xray.w.close", Plugin.HubKey.Value != UnityEngine.InputSystem.Key.None ? Plugin.HubKey.Value.ToString() : "Ctrl+" + Plugin.XRayKey.Value), 15f, Muted);

            // Abas
            var tabs = Ui.Row(inner, 10f);
            TabLabels.Clear();
            TabFrames.Clear();
            for (int i = 0; i < TabKeys.Length; i++)
            {
                int index = i;
                var box = Ui.Box(tabs, "Tab", new RectOffset(18, 18, 6, 6), 1.5f, 0f);
                var img = box.GetComponent<Image>();
                img.raycastTarget = true;
                var label = Ui.Label(box, Text.Get(TabKeys[i]).ToUpperInvariant(), 16f, Color.white, 1.5f);
                MakeButton(box.gameObject, img, () => SelectTab(index));
                TabLabels.Add(label);
                TabFrames.Add(img);
                box.parent.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0f;
            }
            // Espaço vazio à direita: as abas ficam juntas à esquerda, no tamanho do texto.
            Ui.NewChild("Spacer", tabs).gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;

            // Área com rolagem
            var scrollGo = Ui.NewChild("Scroll", inner);
            var le = scrollGo.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = Width;
            le.preferredHeight = ScrollHeight;
            scrollGo.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, 0.001f); // recebe a roda do mouse
            scrollGo.gameObject.AddComponent<RectMask2D>();
            _scroll = scrollGo.gameObject.AddComponent<ScrollRect>();
            _scroll.horizontal = false;
            _scroll.movementType = ScrollRect.MovementType.Clamped;
            _scroll.scrollSensitivity = 0f; // a roda é tratada em HandleMouse

            _content = Ui.NewChild("Content", scrollGo);
            _content.anchorMin = new Vector2(0f, 1f);
            _content.anchorMax = new Vector2(1f, 1f);
            _content.pivot = new Vector2(0.5f, 1f);
            _content.offsetMin = _content.offsetMax = Vector2.zero;
            var v = _content.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = 14f;
            v.padding = new RectOffset(2, 18, 2, 10);
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandHeight = false;
            _content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            _scroll.content = _content;
            _scroll.viewport = scrollGo;
            _canvas.SetActive(false);
        }

        // ---------- mouse ----------

        private static GraphicRaycaster _raycaster;
        private static readonly List<UnityEngine.EventSystems.RaycastResult> Hits = new List<UnityEngine.EventSystems.RaycastResult>();

        /// <summary>
        /// Botões da janela. O clique é lido pelo próprio mod (HandleMouse), não pelo sistema
        /// de interface do jogo: fora das janelas dele, o jogo não entrega cliques a telas de
        /// mods. O botão fica "não interativo" para o sistema do jogo, para o clique nunca
        /// valer duas vezes se um dia ele passar a entregar.
        /// </summary>
        private static void MakeButton(GameObject go, Image target, UnityEngine.Events.UnityAction onClick)
        {
            var button = go.AddComponent<Button>();
            button.targetGraphic = target;
            button.transition = Selectable.Transition.None;
            button.interactable = false;
            button.onClick.AddListener(onClick);
        }

        private static void HandleMouse()
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null || _raycaster == null) return;

            // Roda do mouse: rola a área de conteúdo.
            float wheel = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) > 0.01f && _scroll != null && _content != null && _scroll.viewport != null)
            {
                float overflow = _content.rect.height - _scroll.viewport.rect.height;
                if (overflow > 1f)
                {
                    float step = 90f * Mathf.Sign(wheel);
                    _scroll.verticalNormalizedPosition = Mathf.Clamp01(_scroll.verticalNormalizedPosition + step / overflow);
                }
            }

            if (!mouse.leftButton.wasPressedThisFrame) return;
            var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
            {
                position = mouse.position.ReadValue(),
            };
            Hits.Clear();
            _raycaster.Raycast(pointer, Hits); // já vem do que está mais na frente para trás
            foreach (var hit in Hits)
            {
                var handler = UnityEngine.EventSystems.ExecuteEvents.GetEventHandler<UnityEngine.EventSystems.IPointerClickHandler>(hit.gameObject);
                var button = handler != null ? handler.GetComponent<Button>() : null;
                if (button == null) continue;
                button.onClick.Invoke();
                return;
            }
        }

        private static void SelectTab(int index)
        {
            if (index == _tab) return;
            _tab = index;
            Rebuild(keepScroll: false);
        }

        private static void PaintTabs()
        {
            for (int i = 0; i < TabLabels.Count; i++)
            {
                bool on = i == _tab;
                bool locked = TabLocked(i);
                TabLabels[i].color = on ? Color.black : new Color(1f, 1f, 1f, locked ? 0.35f : 0.75f);
                TabFrames[i].color = on ? new Color(1f, 1f, 1f, 0.92f) : new Color(1f, 1f, 1f, 0.04f);
            }
        }

        private static void Rebuild(bool keepScroll)
        {
            _nextRefresh = Time.unscaledTime + RefreshSeconds;
            float scrollPos = keepScroll && _scroll != null ? _scroll.verticalNormalizedPosition : 1f;
            PaintTabs();

            if (TabLocked(_tab))
            {
                Ui.ClearChildren(_content);
                Section(Text.Get(TabKeys[_tab]));
                Paragraph(_content, Text.Get("prog.tab_locked", Progress.WhenText(Progress.Feature.Logistics)), 17f, Muted);
                Canvas.ForceUpdateCanvases();
                _scroll.verticalNormalizedPosition = 1f;
                return;
            }

            if (_tab != TabDrones)
            {
                Ui.ClearChildren(_content);
                try
                {
                    if (_tab == TabTerraform) TerraformTab();
                    else if (_tab == TabStock) StockTab();
                    else if (_tab == TabSettings) SettingsTab();
                    else ProductionTab();
                }
                catch (System.Exception ex) { Plugin.Log.LogWarning($"[Window] Tab {_tab} failed: {ex}"); }
                Canvas.ForceUpdateCanvases();
                _scroll.verticalNormalizedPosition = scrollPos;
                return;
            }

            XRay.Report r;
            try { r = XRay.Analyze(); }
            catch (System.Exception ex)
            {
                Plugin.Log.LogWarning($"[XRay] Analysis failed: {ex}");
                return;
            }

            Ui.ClearChildren(_content);
            if (!r.Available)
            {
                Paragraph(_content, Text.Get("xray.w.host_only"), 17f, Color.white);
                return;
            }

            Overview(r);
            Problems(r);
            Items(r);

            Canvas.ForceUpdateCanvases();
            _scroll.verticalNormalizedPosition = scrollPos;
        }

        // ---------- aba Terraformação ----------

        private static void TerraformTab()
        {
            var r = Terraformacao.Terraform.Analyze();
            if (!r.Available) { Paragraph(_content, Text.Get("tf.loading"), 16f, Muted); return; }

            // Sugestão: levar todas as medidas ao ritmo da mais rápida, e a energia para aguentar.
            Section(Text.Get("tf.suggestion"));
            string gen = r.EnergyBuilder != null ? Readable.GetGroupName(r.EnergyBuilder) : null;
            if (r.EnergyShort)
            {
                int n = Core.Pure.Balance.GeneratorsNeeded(r.EnergyNet, 0, r.EnergyBuilderRate);
                Paragraph(_content, gen != null && n > 0 ? Text.Get("tf.energy_short", Count(n), gen) : Text.Get("tf.energy_short_any"), 17f, Critical);
            }
            else
            {
                if (r.CatchUp.Count > 0)
                {
                    Paragraph(_content, r.Leader != null ? Text.Get("tf.balance", r.Leader.Name.ToLowerInvariant(), r.Leader.Rate) : Text.Get("tf.start"), 17f, Color.white);
                    foreach (var sug in r.CatchUp)
                        Paragraph(_content, Text.Get("tf.balance_line", sug.Names, Count(sug.Count), Readable.GetGroupName(sug.Builder)), 17f, Color.white);
                }
                else if (r.Leader != null)
                    Paragraph(_content, Text.Get("tf.balanced"), 17f, Ok);

                if (r.Waiting.Count > 0) Paragraph(_content, Text.Get("tf.waiting"), 15f, Muted);
                foreach (var row in r.Idle) Paragraph(_content, Text.Get("tf.idle", row.Name), 15f, Warning);

                if (r.EnergyNetText != null && (r.CatchUp.Count > 0 || r.GeneratorsNeeded != 0))
                {
                    if (r.GeneratorsNeeded > 0 && gen != null)
                        Paragraph(_content, Text.Get("tf.energy_more", Count(r.GeneratorsNeeded), gen), 16f, Warning);
                    else if (r.GeneratorsNeeded != 0)
                        Paragraph(_content, Text.Get("tf.energy_no_gen", r.EnergyAfterText), 16f, Warning);
                    else
                        Paragraph(_content, Text.Get("tf.energy_ok", r.EnergyAfterText), 16f, Muted);
                }
            }

            // Trocar máquinas antigas: o mesmo ritmo com menos máquinas.
            if (r.Upgrades.Count > 0)
            {
                Section(Text.Get("tf.upgrades"));
                Paragraph(_content, Text.Get("tf.upgrades_intro"), 15f, Muted);
                foreach (var u in r.Upgrades)
                {
                    string line = Text.Get("tf.upgrade_line", u.Measure, u.OldCount, Readable.GetGroupName(u.Old), u.NewCount, Readable.GetGroupName(u.New));
                    if (u.EnergyDelta != null) line += Text.Get("tf.upgrade_energy", u.EnergyDelta);
                    Paragraph(_content, line, 16f, Color.white);
                }
            }

            // Medidas (as partes da biomassa só aparecem depois de começarem)
            Section(Text.Get("tf.units"));
            TfRow(null, Text.Get("tf.col_unit"), Text.Get("tf.col_value"), Text.Get("tf.col_rate"), Text.Get("tf.col_next"), Text.Get("tf.col_eta"), true);
            foreach (var row in r.Rows)
            {
                bool part = row.Type == DataConfig.WorldUnitType.Plants || row.Type == DataConfig.WorldUnitType.Insects || row.Type == DataConfig.WorldUnitType.Animals;
                if (part && row.Current <= 0 && row.PerSecond <= 0f) continue;
                string next = row.NextValue < 0 ? "—" : $"{What(row)}  ·  {row.NextValueText}";
                string eta = row.NextValue < 0 ? "—" : row.PerSecond <= 0 ? Text.Get("tf.stopped") : Terraformacao.Terraform.Duration(row.Eta);
                Sprite icon = row.NextGroups.Count > 0 ? row.NextGroups[0].GetImage() : null;
                TfRow(icon, row.Name, row.Value, row.Rate, next, eta, false);
            }
            Planner(r);
        }

        // Planejador: quantas máquinas a mais para o próximo desbloqueio chegar no prazo escolhido.
        private static void Planner(Terraformacao.Terraform.Report r)
        {
            Section(Text.Get("plan.title"));
            var mode = Ui.Row(_content, 8f);
            SmallButton(mode, Text.Get("plan.by_unlock"), !_planByPace, () => { _planByPace = false; Rebuild(true); });
            SmallButton(mode, Text.Get("plan.by_pace"), _planByPace, () => { _planByPace = true; Rebuild(true); });
            if (_planByPace) { PacePlanner(r); return; }

            var pick = Ui.Row(_content, 8f);
            Ui.Label(pick, Text.Get("plan.target"), 15f, Muted);
            foreach (float h in new[] { 0.5f, 1f, 3f, 8f })
            {
                float hours = h;
                SmallButton(pick, Terraformacao.Terraform.Duration(h * 3600), Mathf.Approximately(_planHours, h), () => { _planHours = hours; Rebuild(true); });
            }

            double target = _planHours * 3600.0;
            var asks = new List<(Terraformacao.Terraform.UnitRow, int)>();
            int lines = 0;
            foreach (var row in r.Rows)
            {
                if (row.NextValue < 0 || row.BestBuilder == null || row.BestBuilderRate <= 0f) continue;
                int extra = Core.Pure.Balance.ExtraForDeadline(row.NextValue - row.Current, row.PerSecond, row.BestBuilderRate, target);
                if (extra < 0) continue;
                lines++;
                if (extra == 0) Paragraph(_content, Text.Get("plan.on_time", row.Name, Terraformacao.Terraform.Duration(row.Eta)), 16f, Ok);
                else asks.Add((row, extra));
            }
            if (lines == 0) { Paragraph(_content, Text.Get("plan.nothing"), 15f, Muted); return; }

            // Mesma construção pedida por várias medidas: vale o maior pedido (e a energia conta uma vez).
            var merged = Terraformacao.Terraform.Merge(asks);
            foreach (var sug in merged)
                Paragraph(_content, Text.Get("plan.need", sug.Names, Count(sug.Count), Readable.GetGroupName(sug.Builder)), 16f, Color.white);

            float energyNeeded = Terraformacao.Terraform.EnergyUse(merged);
            if (energyNeeded > 0f)
            {
                int n = Core.Pure.Balance.GeneratorsNeeded(r.EnergyNet, energyNeeded, r.EnergyBuilderRate);
                if (n > 0 && r.EnergyBuilder != null)
                    Paragraph(_content, Text.Get("tf.energy_more", Count(n), Readable.GetGroupName(r.EnergyBuilder)), 16f, Warning);
                else if (n == 0)
                    Paragraph(_content, Text.Get("plan.energy_ok"), 16f, Muted);
            }
        }

        /// <summary>
        /// Ritmo da etapa: o jogador escolhe "1% por minuto" (por exemplo) e vê quantas
        /// construções fazer, subindo primeiro as medidas mais lentas.
        /// </summary>
        private static void PacePlanner(Terraformacao.Terraform.Report r)
        {
            if (r.StageTo == null) { Paragraph(_content, Text.Get("plan.pace_done"), 15f, Muted); return; }

            double nowPerMin = r.TiRate / r.StageSpan * 100.0 * 60.0;
            Paragraph(_content, Text.Get("plan.pace_now", r.StageFrom, r.StageTo, r.StageCompletion.ToString("0.00") + Pct, PaceText(nowPerMin)), 16f, Color.white);

            var amount = Ui.Row(_content, 8f);
            Ui.Label(amount, Text.Get("plan.pace_want"), 15f, Muted);
            foreach (float p in new[] { 0.1f, 0.5f, 1f, 5f })
            {
                float v = p;
                SmallButton(amount, p.ToString("0.#") + Pct, Mathf.Approximately(_pacePercent, p), () => { _pacePercent = v; Rebuild(true); });
            }
            Ui.Label(amount, Text.Get("plan.pace_per"), 15f, Muted);
            foreach (var (sec, key) in new[] { (1f, "plan.unit_s"), (60f, "plan.unit_min"), (3600f, "plan.unit_h") })
            {
                float v = sec;
                SmallButton(amount, Text.Get(key), Mathf.Approximately(_paceSeconds, sec), () => { _paceSeconds = v; Rebuild(true); });
            }

            var list = Terraformacao.Terraform.ForStagePace(r, _pacePercent, _paceSeconds);
            if (list.Count == 0) { Paragraph(_content, Text.Get("plan.pace_ok"), 16f, Ok); return; }
            foreach (var sug in list)
                Paragraph(_content, Text.Get("plan.need", sug.Names, Count(sug.Count), Readable.GetGroupName(sug.Builder)), 16f, Color.white);
            double left = 100.0 - r.StageCompletion;
            Paragraph(_content, Text.Get("plan.pace_eta", r.StageTo, Terraformacao.Terraform.Duration(left / _pacePercent * _paceSeconds)), 15f, Muted);

            float energyNeeded = Terraformacao.Terraform.EnergyUse(list);
            if (energyNeeded > 0f)
            {
                int n = Core.Pure.Balance.GeneratorsNeeded(r.EnergyNet, energyNeeded, r.EnergyBuilderRate);
                if (n > 0 && r.EnergyBuilder != null)
                    Paragraph(_content, Text.Get("tf.energy_more", Count(n), Readable.GetGroupName(r.EnergyBuilder)), 16f, Warning);
                else if (n == 0)
                    Paragraph(_content, Text.Get("plan.energy_ok"), 16f, Muted);
            }
        }

        /// <summary>"%" em negrito: na fonte do jogo, em tamanho pequeno, os círculos somem e ele parece "/".</summary>
        private const string Pct = "<b>%</b>";

        /// <summary>Ritmo da etapa em %/min, mostrado na unidade que fica legível.</summary>
        private static string PaceText(double perMin)
        {
            if (perMin <= 0) return Text.Get("tf.stopped");
            if (perMin >= 60) return (perMin / 60).ToString("0.##") + Pct + " / " + Text.Get("plan.unit_s");
            if (perMin >= 0.1) return perMin.ToString("0.##") + Pct + " / " + Text.Get("plan.unit_min");
            return (perMin * 60).ToString("0.##") + Pct + " / " + Text.Get("plan.unit_h");
        }

        /// <summary>Quantidade para a tela; no teto, a meta é inviável no ritmo atual.</summary>
        private static string Count(int n) => n >= Core.Pure.Balance.MaxSuggestion ? Core.Pure.Balance.MaxSuggestion + "+" : n.ToString();

        private static void SmallButton(Transform parent, string text, bool selected, UnityEngine.Events.UnityAction onClick, float minWidth = 0f)
        {
            var box = Ui.Box(parent, "Button", new RectOffset(12, 12, 3, 3), 1.5f, 0f);
            var img = box.GetComponent<Image>();
            img.raycastTarget = true;
            img.color = selected ? new Color(1f, 1f, 1f, 0.92f) : new Color(1f, 1f, 1f, 0.06f);
            var label = Ui.Label(box, text, 15f, selected ? Color.black : Color.white);
            label.alignment = TextAlignmentOptions.Center;
            if (minWidth > 0f) label.gameObject.AddComponent<LayoutElement>().minWidth = minWidth;
            MakeButton(box.gameObject, img, onClick);
            box.parent.gameObject.AddComponent<LayoutElement>().flexibleWidth = 0f;
        }

        // ---------- aba Estoque ----------

        private sealed class StockLine
        {
            public Group Group;
            public int Total;
            public int Containers;
            public ContainerEntry Nearest;
            public float NearestSqr = float.MaxValue;
        }

        private static void StockTab()
        {
            Section(Text.Get("stock.title"));
            if (Core.Net.IsGuest)
            {
                // Convidado: o jogo só manda o conteúdo de um baú quando ele é aberto.
                var guest = Ui.Row(_content, 8f);
                SmallButton(guest, Text.Get("stock.guest_refresh"), false, () =>
                {
                    int asked = ContainerIndex.RequestAllFromHost(null);
                    Game.Notify(Text.Get("stock.guest_asked", asked));
                    _nextRefresh = Time.unscaledTime + 1.5f;
                });
                Paragraph(_content, Text.Get("stock.guest_note"), 14f, Muted);
            }
            var player = Game.PlayerPosition;
            var lines = new Dictionary<Group, StockLine>();
            int containers = 0, items = 0;
            foreach (var c in ContainerIndex.All())
            {
                if (c.Inventory == null) continue;
                containers++;
                float d = player.HasValue ? (c.Position - player.Value).sqrMagnitude : 0f;
                var seen = new HashSet<Group>();
                foreach (var wo in c.Inventory.GetInsideWorldObjects())
                {
                    var g = wo?.GetGroup();
                    if (g == null) continue;
                    items++;
                    if (!lines.TryGetValue(g, out var line)) lines[g] = line = new StockLine { Group = g };
                    line.Total++;
                    if (!seen.Add(g)) continue;
                    line.Containers++;
                    if (d < line.NearestSqr) { line.NearestSqr = d; line.Nearest = c; }
                }
            }
            Paragraph(_content, Text.Get("stock.summary", items, lines.Count, containers, Plugin.FinderKey.Value), 15f, Muted);
            if (lines.Count == 0) { Paragraph(_content, Text.Get("stock.none"), 16f, Muted); return; }

            var sorted = new List<StockLine>(lines.Values);
            sorted.Sort((a, b) => b.Total.CompareTo(a.Total));

            StockRow(null, Text.Get("xray.w.col_item"), Text.Get("stock.col_total"), Text.Get("stock.col_containers"), Text.Get("stock.col_nearest"), null, true);
            int shown = 0;
            foreach (var line in sorted)
            {
                if (shown++ >= 150) { Paragraph(_content, Text.Get("xray.w.and_more", sorted.Count - 150), 14f, Muted); break; }
                string nearest = "—";
                if (line.Nearest != null)
                {
                    string name = string.IsNullOrEmpty(line.Nearest.DisplayName) ? Text.Get("stock.unnamed") : line.Nearest.DisplayName;
                    nearest = player.HasValue ? $"{name} ({Mathf.Sqrt(line.NearestSqr):0} m)" : name;
                }
                StockRow(line.Group.GetImage(), Readable.GetGroupName(line.Group), line.Total.ToString(), line.Containers.ToString(), nearest, line.Group, false);
            }
        }

        private static void StockRow(Sprite icon, string name, string total, string containers, string nearest, Group group, bool header)
        {
            var row = Ui.Row(_content, 10f);
            float size = header ? 14f : 16f;
            var c = header ? Muted : Color.white;
            var iconCell = Ui.NewChild("IconCell", row);
            iconCell.gameObject.AddComponent<LayoutElement>().preferredWidth = 34f;
            if (icon != null)
            {
                var img = Ui.NewChild("Icon", iconCell);
                img.sizeDelta = new Vector2(28f, 28f);
                img.gameObject.AddComponent<Image>().sprite = icon;
                img.GetComponent<Image>().preserveAspect = true;
            }
            Cell(row, name, 330f, size, c, TextAlignmentOptions.Left);
            Cell(row, total, 100f, size, header ? Muted : Ok, TextAlignmentOptions.Center);
            Cell(row, containers, 90f, size, c, TextAlignmentOptions.Center);
            Cell(row, nearest, 370f, size, header ? Muted : new Color(1f, 1f, 1f, 0.8f), TextAlignmentOptions.Left);
            if (group != null)
                SmallButton(row, Text.Get("stock.mark"), false, () =>
                {
                    Close();
                    Busca.ItemFinder.Find(new List<Group> { group }, null);
                });
        }

        // ---------- aba Ajustes ----------

        private static void SettingsTab()
        {
            UninstallSection();

            var config = Plugin.Instance != null ? Plugin.Instance.Config : null;
            if (config == null) return;
            var bySection = new SortedDictionary<string, List<BepInEx.Configuration.ConfigEntryBase>>(System.StringComparer.Ordinal);
            foreach (var def in config.Keys)
            {
                if (!bySection.TryGetValue(def.Section, out var list)) bySection[def.Section] = list = new List<BepInEx.Configuration.ConfigEntryBase>();
                list.Add(config[def]);
            }
            Paragraph(_content, Text.Get("set.intro"), 14f, Muted);
            if (Plugin.PatchFailures.Count > 0)
                Paragraph(_content, Text.Get("set.patch_failed", string.Join(", ", Plugin.PatchFailures)), 15f, Critical);
            foreach (var section in bySection)
            {
                var shown = section.Value.FindAll(e => !Hidden(e));
                if (shown.Count == 0) continue;
                string id = SettingId(section.Key);
                Section(Text.Find("cfgs." + id) ?? section.Key);
                foreach (var entry in shown) SettingRow(entry);
            }
            Paragraph(_content, Text.Get("set.advanced", Plugin.Guid), 13f, Muted);
        }

        private static void SettingRow(BepInEx.Configuration.ConfigEntryBase entry)
        {
            if (_pendingEntry == entry)
            {
                var warn = Ui.Row(_content, 12f);
                Paragraph(warn, _pendingAffected < 0 ? Text.Get("set.unknown_impact") : Text.Get("set.shrink_warn", _pendingAffected), 15f, Warning, 760f);
                SmallButton(warn, Text.Get("set.confirm"), false, () => { var e = _pendingEntry; var v = _pendingValue; _pendingEntry = null; e.BoxedValue = v; Changed(); });
                SmallButton(warn, Text.Get("set.cancel"), false, () => { _pendingEntry = null; Rebuild(true); });
            }
            var row = Ui.Row(_content, 12f);
            var texts = Ui.NewChild("Texts", row);
            var v = texts.gameObject.AddComponent<VerticalLayoutGroup>();
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandHeight = false;
            texts.gameObject.AddComponent<LayoutElement>().preferredWidth = 760f;
            Ui.Label(texts, Text.Find("cfg." + SettingId(entry)) ?? entry.Definition.Key, 16f, Color.white);
            string description = Describe(entry);
            if (!string.IsNullOrEmpty(description)) Paragraph(texts, description, 13f, Muted, 750f);

            var controls = Ui.Row(row, 6f);
            controls.gameObject.AddComponent<LayoutElement>().preferredWidth = 330f;
            object value = entry.BoxedValue;
            if (value is bool b)
            {
                SmallButton(controls, Text.Get(b ? "set.on" : "set.off"), b, () => Guarded(entry, !b), 90f);
            }
            else if (value is int i)
            {
                int step = i >= 1000 ? 100 : i >= 100 ? 10 : 1;
                SmallButton(controls, "−", false, () => Guarded(entry, Mathf.Max(0, i - step)), 22f);
                ValueLabel(controls, i.ToString());
                SmallButton(controls, "+", false, () => { entry.BoxedValue = i + step; Changed(); }, 22f);
            }
            else if (value is float f)
            {
                float step = f >= 100f ? 10f : f >= 10f ? 1f : 0.5f;
                SmallButton(controls, "−", false, () => { entry.BoxedValue = Mathf.Max(0f, f - step); Changed(); }, 22f);
                ValueLabel(controls, f.ToString("0.##"));
                SmallButton(controls, "+", false, () => { entry.BoxedValue = f + step; Changed(); }, 22f);
            }
            else if (entry is BepInEx.Configuration.ConfigEntry<UnityEngine.InputSystem.Key> keyEntry)
            {
                bool waiting = _capturing == keyEntry;
                SmallButton(controls, waiting ? Text.Get("set.press_key") : keyEntry.Value.ToString(), waiting, () =>
                {
                    _capturing = keyEntry;
                    Rebuild(true);
                }, 110f);
                if (!waiting && keyEntry.Value != UnityEngine.InputSystem.Key.None)
                    SmallButton(controls, Text.Get("set.clear"), false, () => { keyEntry.Value = UnityEngine.InputSystem.Key.None; Changed(); });
            }
            else
            {
                string text = value != null ? value.ToString() : "";
                ValueLabel(controls, string.IsNullOrEmpty(text) ? "—" : text);
                Ui.Label(controls, Text.Get("set.file_only"), 12f, Muted);
            }
        }

        private static BepInEx.Configuration.ConfigEntryBase _pendingEntry;
        private static object _pendingValue;
        private static int _pendingAffected;

        /// <summary>
        /// Opções que diminuem a capacidade (desligar pilhas, pilha menor, desligar pilhas em
        /// máquinas/foguetes/otimizador). Antes de aplicar, conta os inventários que ficariam
        /// acima da capacidade; se houver algum, pede confirmação. Nada é apagado: esses
        /// inventários só param de receber itens até serem esvaziados.
        /// </summary>
        private static void Guarded(BepInEx.Configuration.ConfigEntryBase entry, object newValue)
        {
            int affected = 0;
            bool shrinks =
                (entry == Plugin.StackEnabled && newValue is bool on && !on) ||
                (entry == Plugin.StackSize && newValue is int size && size < (int)entry.BoxedValue) ||
                ((entry == Plugin.StackMachines || entry == Plugin.StackOptimizer || entry == Plugin.StackRockets) && newValue is bool m && !m);
            if (shrinks) affected = CountOverAfter(entry, newValue);
            if (affected != 0) // >0: há inventários afetados; -1: não deu para conferir
            {
                _pendingEntry = entry;
                _pendingValue = newValue;
                _pendingAffected = affected;
                Rebuild(true);
                return;
            }
            entry.BoxedValue = newValue;
            Changed();
        }

        /// <summary>Quantos inventários ficariam acima da capacidade; -1 se não dá para conferir agora.</summary>
        private static int CountOverAfter(BepInEx.Configuration.ConfigEntryBase entry, object newValue)
        {
            int newSize = entry == Plugin.StackSize ? Mathf.Max(1, (int)newValue) : 1; // desligar = 1 por espaço
            if (entry == Plugin.StackSize && newSize >= Pilhas.Stacks.StackSize) return 0;
            var all = InventoriesHandler.Instance != null ? InventoriesHandler.Instance.GetAllInventories() : null;
            if (all == null) return -1;
            int n = 0;
            foreach (var inv in all.Values)
            {
                // Todos os inventários com mais itens que espaços, inclusive de outros planetas
                // que ainda não foram classificados (não só os registrados como empilháveis).
                if (inv == null) continue;
                var items = inv.GetInsideWorldObjects();
                if (items.Count <= inv.GetSize()) continue;
                int id = inv.GetId();
                if (entry == Plugin.StackMachines && !Pilhas.Stacks.IsMachine(id)) continue;
                if (entry == Plugin.StackOptimizer && !Pilhas.Stacks.IsOptimizer(id)) continue;
                if (entry == Plugin.StackRockets && !Pilhas.Stacks.IsRocket(id)) continue;
                if (Pilhas.Stacks.SlotsUsedWith(items, newSize) > inv.GetSize()) n++;
            }
            return n;
        }

        private static void ValueLabel(Transform parent, string text)
        {
            var label = Ui.Label(parent, text, 16f, Accent);
            label.alignment = TextAlignmentOptions.Center;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.gameObject.AddComponent<LayoutElement>().minWidth = 70f;
        }

        /// <summary>A descrição no idioma do jogo: as opções trazem uma linha em português e uma em inglês.</summary>
        /// <summary>Opções técnicas ficam só no arquivo .cfg, para a aba Ajustes ficar curta.</summary>
        private static bool Hidden(BepInEx.Configuration.ConfigEntryBase e) =>
            e == Plugin.Language || e == Plugin.DebugLog || e == Plugin.RefreshSeconds || e == Plugin.QuickStoreExcluded ||
            e == Plugin.TimelapseWidth || e == Plugin.TimelapseHeight ||
            (e == Plugin.AllowUnsafeSaves && !Plugin.AllowUnsafeSaves.Value);

        /// <summary>"3. Quick Store" → "QuickStore"; com a opção: "QuickStore.Key".</summary>
        private static string SettingId(string section)
        {
            int dot = section.IndexOf(". ", System.StringComparison.Ordinal);
            if (dot >= 0) section = section.Substring(dot + 2);
            return section.Replace(" ", "").Replace("-", "");
        }

        private static string SettingId(BepInEx.Configuration.ConfigEntryBase e) => SettingId(e.Definition.Section) + "." + e.Definition.Key;

        private static string Describe(BepInEx.Configuration.ConfigEntryBase entry)
        {
            string id = SettingId(entry);
            if (Text.Find("cfg." + id) != null) return Text.Find("cfgd." + id) ?? "";
            string d = entry.Description != null ? entry.Description.Description : null;
            if (string.IsNullOrEmpty(d)) return "";
            var lines = d.Split('\n');
            if (lines.Length < 2) return d;
            return Text.IsPortuguese ? lines[0] : lines[lines.Length - 1];
        }

        private static void Changed()
        {
            ContainerIndex.Invalidate();
            Rebuild(keepScroll: true);
        }

        /// <summary>Lê a próxima tecla apertada e grava no atalho em edição. Esc cancela (e fecha a janela, pelo jogo).</summary>
        private static void CaptureKey()
        {
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard == null) return;
            foreach (var key in keyboard.allKeys)
            {
                if (key == null || !key.wasPressedThisFrame) continue;
                var code = key.keyCode;
                if (code == UnityEngine.InputSystem.Key.LeftCtrl || code == UnityEngine.InputSystem.Key.RightCtrl ||
                    code == UnityEngine.InputSystem.Key.LeftShift || code == UnityEngine.InputSystem.Key.RightShift ||
                    code == UnityEngine.InputSystem.Key.LeftAlt || code == UnityEngine.InputSystem.Key.RightAlt) continue;
                var entry = _capturing;
                _capturing = null;
                _captureEndFrame = Time.frameCount;
                if (code != UnityEngine.InputSystem.Key.Escape) entry.Value = code;
                Rebuild(keepScroll: true);
                return;
            }
        }

        // Desinstalação segura: o que está acima da capacidade original do jogo.
        private static void UninstallSection()
        {
            Section(Text.Get("un.title"));
            Paragraph(_content, Text.Get("un.explain"), 15f, Color.white);

            bool mode = Plugin.UninstallMode.Value;
            var toggle = Ui.Row(_content, 12f);
            SmallButton(toggle, Text.Get(mode ? "un.mode_on" : "un.mode_off"), mode, () => { Plugin.UninstallMode.Value = !mode; Changed(); }, 240f);
            Ui.Label(toggle, Text.Get(mode ? "un.mode_on_d" : "un.mode_off_d"), 14f, Muted);

            var player = Game.PlayerPosition;
            var over = new List<ContainerEntry>();
            foreach (var c in ContainerIndex.All())
                if (c.Inventory != null && c.Inventory.GetInsideWorldObjects().Count > c.Inventory.GetSize()) over.Add(c);
            var backpack = Game.Backpack;
            int backpackExcess = backpack != null ? backpack.GetInsideWorldObjects().Count - backpack.GetSize() : 0;

            // Varredura do save inteiro: todos os inventários que o jogo tem em memória, de
            // todos os planetas, inclusive máquinas e foguetes, não só os baús perto daqui.
            int others = 0, othersExcess = 0, huge = 0;
            var seen = new HashSet<int>();
            foreach (var c in over) seen.Add(c.Inventory.GetId());
            if (backpack != null) seen.Add(backpack.GetId());
            var all = InventoriesHandler.Instance != null ? InventoriesHandler.Instance.GetAllInventories() : null;
            if (all != null)
                foreach (var inv in all.Values)
                {
                    if (inv == null) continue;
                    int count = inv.GetInsideWorldObjects().Count, size = inv.GetSize();
                    if (count > 8000) huge++;
                    if (seen.Contains(inv.GetId()) || size <= 0 || count <= size) continue;
                    others++;
                    othersExcess += count - size;
                }
            bool partialView = Core.Net.IsGuest; // convidado só conhece parte dos inventários
            bool verified = all != null && !partialView;

            if (over.Count == 0 && backpackExcess <= 0 && others == 0 && huge == 0)
            {
                // Três estados: seguro (save inteiro conferido), ou não dá para garantir.
                if (verified) Paragraph(_content, Text.Get("un.safe"), 16f, Ok);
                else Paragraph(_content, Text.Get(partialView ? "un.guest" : "un.unverified"), 16f, Warning);
                return;
            }

            int excess = 0;
            foreach (var c in over) excess += c.Inventory.GetInsideWorldObjects().Count - c.Inventory.GetSize();
            Paragraph(_content, Text.Get("un.summary", over.Count, excess), 16f, Warning);
            if (backpackExcess > 0) Paragraph(_content, Text.Get("un.backpack", backpackExcess), 16f, Warning);
            if (others > 0) Paragraph(_content, Text.Get("un.other_inv", others, othersExcess), 16f, Warning);
            if (huge > 0) Paragraph(_content, Text.Get("un.big", huge), 16f, Critical);
            if (!verified) Paragraph(_content, Text.Get(partialView ? "un.guest" : "un.unverified"), 14f, Muted);

            if (over.Count > 0)
            {
                var actions = Ui.Row(_content, 10f);
                SmallButton(actions, Text.Get("un.mark"), false, () => { Close(); MarkOverCapacity(over); });
                over.Sort((a, b) => (b.Inventory.GetInsideWorldObjects().Count - b.Inventory.GetSize())
                    .CompareTo(a.Inventory.GetInsideWorldObjects().Count - a.Inventory.GetSize()));
                int shown = 0;
                foreach (var c in over)
                {
                    if (shown++ >= 25) { Paragraph(_content, Text.Get("xray.w.and_more", over.Count - 25), 14f, Muted); break; }
                    int count = c.Inventory.GetInsideWorldObjects().Count, size = c.Inventory.GetSize();
                    string name = string.IsNullOrEmpty(c.DisplayName) ? Text.Get("stock.unnamed") : c.DisplayName;
                    string distance = player.HasValue ? $"{Vector3.Distance(player.Value, c.Position):0} m" : "";
                    var row = Ui.Row(_content, 10f);
                    Cell(row, name, 420f, 16f, Color.white, TextAlignmentOptions.Left);
                    Cell(row, Text.Get("un.row", count, size, count - size), 420f, 16f, Warning, TextAlignmentOptions.Left);
                    Cell(row, distance, 120f, 16f, Muted, TextAlignmentOptions.Left);
                }
            }
        }

        private static void MarkOverCapacity(List<ContainerEntry> over)
        {
            var markers = new List<Busca.FinderOverlay.Marker>();
            foreach (var c in over)
            {
                if (markers.Count >= Plugin.FinderMaxMarkers.Value) break;
                // O item mais numeroso do baú, com a quantidade que sobra.
                var counts = new Dictionary<Group, int>();
                Group top = null;
                foreach (var wo in c.Inventory.GetInsideWorldObjects())
                {
                    var g = wo?.GetGroup();
                    if (g == null) continue;
                    counts.TryGetValue(g, out int n);
                    counts[g] = n + 1;
                    if (top == null || counts[g] > counts[top]) top = g;
                }
                markers.Add(new Busca.FinderOverlay.Marker
                {
                    Position = c.Position + Vector3.up * 1.6f,
                    Name = c.DisplayName,
                    Items = new List<Busca.FinderOverlay.Entry>
                    {
                        new Busca.FinderOverlay.Entry
                        {
                            Icon = top != null ? top.GetImage() : null,
                            Count = c.Inventory.GetInsideWorldObjects().Count - c.Inventory.GetSize(),
                        },
                    },
                });
            }
            if (markers.Count > 0) Busca.FinderOverlay.Show(markers, 120f);
        }

        private static string What(Terraformacao.Terraform.UnitRow row)
        {
            if (row.NextStage != null) return row.NextStage;
            if (row.NextGroups.Count == 0) return "—";
            string first = Readable.GetGroupName(row.NextGroups[0]);
            return row.NextGroups.Count == 1 ? first : Text.Get("tf.and_more", first, row.NextGroups.Count - 1);
        }

        private static void TfRow(Sprite icon, string unit, string value, string rate, string next, string eta, bool header)
        {
            var row = Ui.Row(_content, 10f);
            float size = header ? 14f : 16f;
            var c = header ? Muted : Color.white;
            Cell(row, unit, 170f, size, header ? Muted : Accent, TextAlignmentOptions.Left);
            Cell(row, value, 120f, size, c, TextAlignmentOptions.Left);
            Cell(row, rate, 150f, size, c, TextAlignmentOptions.Left);
            var iconCell = Ui.NewChild("IconCell", row);
            iconCell.gameObject.AddComponent<LayoutElement>().preferredWidth = 34f;
            if (icon != null)
            {
                var img = Ui.NewChild("Icon", iconCell);
                img.sizeDelta = new Vector2(26f, 26f);
                img.gameObject.AddComponent<Image>().sprite = icon;
                img.GetComponent<Image>().preserveAspect = true;
            }
            Cell(row, next, 420f, size, c, TextAlignmentOptions.Left);
            Cell(row, eta, 110f, size, c, TextAlignmentOptions.Left);
        }

        // ---------- aba Produção ----------

        private static void ProductionTab()
        {
            Section(Text.Get("prod.title"));
            var net = Unity.Netcode.NetworkManager.Singleton;
            if (net != null && net.IsListening && !net.IsServer)
            {
                Paragraph(_content, Text.Get("prod.host_only"), 16f, Muted);
                return;
            }
            float measured = Production.MeasuredSeconds;
            Paragraph(_content, Text.Get("prod.explain", Terraformacao.Terraform.Duration(measured), (int)(Production.WindowSeconds / 60)), 15f, Muted);
            var rates = Production.Rates();
            if (rates.Count == 0) { Paragraph(_content, Text.Get("prod.none"), 16f, Muted); return; }

            var stock = new Dictionary<Group, int>();
            foreach (var e in ContainerIndex.All())
                foreach (var wo in e.Inventory.GetInsideWorldObjects())
                {
                    var g = wo?.GetGroup();
                    if (g == null) continue;
                    stock.TryGetValue(g, out int n);
                    stock[g] = n + 1;
                }

            ProdRow(null, Text.Get("xray.w.col_item"), Text.Get("prod.col_rate"), Text.Get("prod.col_hour"), Text.Get("xray.w.col_stock"), Muted, true);
            int shown = 0;
            foreach (var rate in rates)
            {
                if (shown++ >= 60) break;
                stock.TryGetValue(rate.Group, out int n);
                ProdRow(rate.Group.GetImage(), Readable.GetGroupName(rate.Group), rate.PerMinute.ToString(rate.PerMinute < 10 ? "0.0" : "0"),
                    (rate.PerMinute * 60f).ToString("0"), n.ToString(), Color.white, false);
            }
        }

        private static void ProdRow(Sprite icon, string name, string perMinute, string perHour, string stock, Color color, bool header)
        {
            var row = Ui.Row(_content, 0f);
            float size = header ? 14f : 16f;
            var iconCell = Ui.NewChild("IconCell", row);
            iconCell.gameObject.AddComponent<LayoutElement>().preferredWidth = 40f;
            if (icon != null)
            {
                var img = Ui.NewChild("Icon", iconCell);
                img.sizeDelta = new Vector2(28f, 28f);
                img.gameObject.AddComponent<Image>().sprite = icon;
                img.GetComponent<Image>().preserveAspect = true;
            }
            Cell(row, name, 400f, size, header ? Muted : color, TextAlignmentOptions.Left);
            Cell(row, perMinute, 160f, size, header ? Muted : Ok, TextAlignmentOptions.Center);
            Cell(row, perHour, 160f, size, header ? Muted : Color.white, TextAlignmentOptions.Center);
            Cell(row, stock, 160f, size, header ? Muted : Color.white, TextAlignmentOptions.Center);
        }

        private static void Section(string title)
        {
            var row = Ui.Row(_content, 10f);
            Ui.Label(row, title.ToUpperInvariant(), 17f, Accent, 2f);
        }

        // 1. Visão geral
        private static void Overview(XRay.Report r)
        {
            Section(Text.Get("xray.w.overview"));
            var cards = Ui.Row(_content, 14f);
            int tasks = r.TasksWaiting + r.TasksToSupply + r.TasksToDemand;

            Card(cards, XRayHud.Icon("drone", GameIcons.Drone), (r.DronesInStations + r.DronesFlying).ToString(), Color.white,
                Text.Get("xray.w.drones"), Text.Get("xray.w.drones_d", r.DronesFlying, r.DronesInStations));
            Card(cards, XRayHud.Icon("station", GameIcons.Station), r.Stations.ToString(), r.Stations == 0 && r.DemandContainers > 0 ? Critical : Color.white,
                Text.Get("xray.w.stations"), Text.Get("xray.w.stations_d"));
            Card(cards, XRayHud.Icon("delivery", GameIcons.Delivery), tasks.ToString(), Color.white,
                Text.Get("xray.w.tasks"), Text.Get("xray.w.tasks_d", r.TasksWaiting, r.TasksToSupply, r.TasksToDemand));
            if (r.Stations == 0)
                Card(cards, XRayHud.Icon("energy", GameIcons.Energy), "—", Muted, Text.Get("xray.w.energy"), Text.Get("xray.w.energy_na"));
            else
                Card(cards, XRayHud.Icon("energy", GameIcons.Energy), r.Energy ? "OK" : "!", r.Energy ? Ok : Critical,
                    Text.Get("xray.w.energy"), Text.Get(r.Energy ? "xray.w.energy_ok" : "xray.w.energy_low"));

            Paragraph(_content, Text.Get("xray.w.containers", r.DemandContainers, r.SupplyContainers), 15f, Muted);
        }

        private static void Card(Transform parent, Sprite icon, string value, Color valueColor, string label, string description)
        {
            var box = Ui.Box(parent, "Card", new RectOffset(14, 14, 10, 12), 1.5f, 4f);
            box.GetComponent<Image>().color = new Color(1f, 1f, 1f, 0.04f);
            var le = box.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = 270f;
            le.minHeight = 128f;
            var top = Ui.Row(box, 12f);
            if (icon != null) Ui.Icon(top, icon, 46f);
            var numbers = Ui.NewChild("Numbers", top);
            var v = numbers.gameObject.AddComponent<VerticalLayoutGroup>();
            v.childControlWidth = v.childControlHeight = true;
            v.childForceExpandHeight = false;
            Ui.Label(numbers, value, 30f, valueColor);
            Ui.Label(numbers, label, 15f, Muted);
            Paragraph(box, description, 14f, new Color(1f, 1f, 1f, 0.85f), 240f);
        }

        // 2. Problemas
        private static void Problems(XRay.Report r)
        {
            Section(Text.Get("xray.w.problems", r.Issues.Count));
            if (r.Issues.Count == 0)
            {
                Paragraph(_content, Text.Get(r.DemandContainers + r.SupplyContainers == 0 ? "xray.w.no_logistics" : "xray.w.all_good"), 16f, Ok);
                return;
            }
            var player = Game.PlayerPosition;
            foreach (var issue in r.Issues)
            {
                var color = issue.Level == XRay.Severity.Critical ? Critical : Warning;
                var card = Ui.Box(_content, "Problem", new RectOffset(16, 16, 10, 12), 1.5f, 5f);
                card.GetComponent<Image>().color = new Color(color.r, color.g, color.b, 0.07f);

                var head = Ui.Row(card, 10f);
                var icon = issue.Icon ?? XRayHud.Icon(issue.Level == XRay.Severity.Critical ? "critical" : "warning", null);
                if (icon != null) Ui.Icon(head, icon, 34f);
                Ui.Label(head, issue.Title, 20f, color);

                Labeled(card, Text.Get("xray.w.why"), issue.Why, Color.white);
                Labeled(card, Text.Get("xray.w.fix"), issue.Fix, Accent);

                if (issue.Involved.Count > 0)
                {
                    var names = new List<string>();
                    foreach (var p in issue.Involved)
                    {
                        if (names.Count == 5) { names.Add(Text.Get("xray.w.and_more", issue.Involved.Count - 5)); break; }
                        string d = player.HasValue ? $" ({Vector3.Distance(player.Value, p.Position):0} m)" : "";
                        names.Add(p.Name + d);
                    }
                    Labeled(card, Text.Get("xray.w.where"), string.Join(" · ", names), Muted);
                }
            }
            Paragraph(_content, Text.Get("xray.w.markers_hint", Plugin.XRayKey.Value), 14f, Muted);
        }

        private static void Labeled(Transform parent, string label, string text, Color color)
        {
            Paragraph(parent, $"<b>{label}</b>  {text}", 16f, color, Width - 80f);
        }

        // 3. Itens na logística
        private static void Items(XRay.Report r)
        {
            Section(Text.Get("xray.w.items"));
            if (r.Items.Count == 0)
            {
                Paragraph(_content, Text.Get("xray.w.no_items"), 16f, Muted);
                return;
            }
            TableRow(null, Text.Get("xray.w.col_item"), Text.Get("xray.w.col_demand"), Text.Get("xray.w.col_supply"),
                Text.Get("xray.w.col_stock"), Text.Get("xray.w.col_delivery"), Text.Get("xray.w.col_status"), Muted, true);
            foreach (var row in r.Items)
            {
                var (status, color) = StatusText(row.Status);
                TableRow(row.Group.GetImage(), Readable.GetGroupName(row.Group), row.DemandedBy.ToString(), row.SuppliedBy.ToString(),
                    row.Stock.ToString(), row.InDelivery.ToString(), status, color, false);
            }
        }

        private static (string, Color) StatusText(XRay.ItemStatus s)
        {
            switch (s)
            {
                case XRay.ItemStatus.NoSupplier: return (Text.Get("xray.w.st_no_supplier"), Critical);
                case XRay.ItemStatus.SupplierEmpty: return (Text.Get("xray.w.st_empty"), Warning);
                case XRay.ItemStatus.Stuck: return (Text.Get("xray.w.st_stuck"), Warning);
                case XRay.ItemStatus.Idle: return (Text.Get("xray.w.st_idle"), Muted);
                default: return (Text.Get("xray.w.st_ok"), Ok);
            }
        }

        private static void TableRow(Sprite icon, string name, string demand, string supply, string stock, string delivery,
            string status, Color statusColor, bool header)
        {
            var row = Ui.Row(_content, 0f);
            float size = header ? 14f : 16f;
            var iconCell = Ui.NewChild("IconCell", row);
            iconCell.gameObject.AddComponent<LayoutElement>().preferredWidth = 40f;
            if (icon != null)
            {
                var img = Ui.NewChild("Icon", iconCell);
                img.sizeDelta = new Vector2(28f, 28f);
                img.gameObject.AddComponent<Image>().sprite = icon;
                img.GetComponent<Image>().preserveAspect = true;
            }
            Cell(row, name, 330f, size, header ? Muted : Color.white, TextAlignmentOptions.Left);
            Cell(row, demand, 120f, size, header ? Muted : Color.white, TextAlignmentOptions.Center);
            Cell(row, supply, 120f, size, header ? Muted : Color.white, TextAlignmentOptions.Center);
            Cell(row, stock, 120f, size, header ? Muted : Color.white, TextAlignmentOptions.Center);
            Cell(row, delivery, 120f, size, header ? Muted : Color.white, TextAlignmentOptions.Center);
            Cell(row, status, 300f, size, statusColor, TextAlignmentOptions.Left);
        }

        private static void Cell(Transform row, string text, float width, float size, Color color, TextAlignmentOptions align)
        {
            var label = Ui.Label(row, text, size, color);
            label.alignment = align;
            label.overflowMode = TextOverflowModes.Ellipsis;
            var le = label.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = width;
            le.minHeight = 32f;
        }

        private static void Paragraph(Transform parent, string text, float size, Color color, float width = Width - 40f)
        {
            var label = Ui.Label(parent, text, size, color);
            label.enableWordWrapping = true;
            label.richText = true;
            label.gameObject.AddComponent<LayoutElement>().preferredWidth = width;
        }
    }
}
