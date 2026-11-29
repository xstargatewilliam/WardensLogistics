using System.Collections.Generic;
using SpaceCraft;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace WardensLogistics.Terraformacao
{
    /// <summary>
    /// Acima da barra de vida: ícone e nome do próximo item a ser desbloqueado pela
    /// terraformação, com o tempo no ritmo atual ("Vegetubo T2 · 4 min").
    /// - O item é o desbloqueio (por oxigênio, calor, pressão, biomassa, índice...) que chega
    ///   primeiro no ritmo atual. Recalculado uma vez por segundo, numa só passada pelos itens.
    /// - O tempo corre no relógio do jogo: com o jogo pausado, a contagem para junto.
    /// - Nome e ícone só mudam quando o item muda; o texto, quando o tempo mostrado muda.
    /// - Fica no mesmo canvas das barras do jogo, logo acima da mais alta da coluna da vida,
    ///   então acompanha qualquer resolução. Some com qualquer janela aberta (inclusive a
    ///   Central Warden) ou sem nada pela frente. Um erro desliga só este painel.
    /// </summary>
    internal sealed class NextUnlockHud : MonoBehaviour
    {
        private RectTransform _root;
        private Image _icon;
        private TextMeshProUGUI _label;
        private Transform _canvas;
        private float _nextScan;
        private Group _item;
        private double _eta;
        private float _etaAt;
        private Group _shownItem;
        private string _shownText;
        private bool _failed;

        public static void Create()
        {
            var go = new GameObject("WardensLogistics.NextUnlockHud");
            DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.AddComponent<NextUnlockHud>();
        }

        private void LateUpdate()
        {
            if (_failed) return;
            try { Tick(); }
            catch (System.Exception e)
            {
                _failed = true; // não insiste a cada quadro; o resto do mod segue
                Show(false);
                Plugin.Log.LogWarning("[NextUnlockHud] turned off: " + e.Message);
            }
        }

        private void Tick()
        {
            var health = PlayerGaugeHealth.Instance;
            if (!Plugin.NextUnlockHud.Value || health == null || !health.gameObject.activeInHierarchy)
            {
                Show(false);
                return;
            }

            if (Time.time >= _nextScan || Time.time < _etaAt)
            {
                _nextScan = Time.time + 1f;
                _item = Find(out _eta);
                _etaAt = Time.time;
            }

            var windows = Managers.GetManager<WindowsHandler>();
            bool windowOpen = windows != null && windows.GetHasUiOpen(); // inclui a Central Warden
            if (_item == null || windowOpen)
            {
                Show(false);
                return;
            }

            var canvas = health.GetComponentInParent<Canvas>();
            if (canvas == null) { Show(false); return; }
            if (_root == null || _canvas != canvas.rootCanvas.transform) Build(health, canvas.rootCanvas.transform);

            if (_shownItem != _item)
            {
                _shownItem = _item;
                _icon.sprite = _item.GetImage();
                _shownText = null;
            }
            string text = $"{Readable.GetGroupName(_item)}  <color=#FFFFFFB8>{Short(_eta - (Time.time - _etaAt))}</color>";
            if (text != _shownText) { _label.text = text; _shownText = text; }
            Place(health);
            Show(true);
        }

        /// <summary>O item bloqueado que chega primeiro no ritmo atual; null se nada anda.</summary>
        private static Group Find(out double eta)
        {
            eta = double.PositiveInfinity;
            var handler = Managers.GetManager<WorldUnitsHandler>();
            if (handler == null || !handler.AreUnitsInited()) return null;

            // Ritmo e valor de cada medida, uma vez; depois uma só passada pelos itens.
            var rate = new Dictionary<DataConfig.WorldUnitType, double>();
            var current = new Dictionary<DataConfig.WorldUnitType, double>();
            foreach (var type in Terraform.Units)
            {
                var unit = handler.GetUnit(type);
                if (unit == null || unit.GetCurrentValuePersSec() <= 0) continue;
                rate[type] = unit.GetCurrentValuePersSec();
                current[type] = unit.GetValue();
            }
            if (rate.Count == 0) return null;

            Group best = null;
            foreach (var g in GroupsHandler.GetAllGroups())
            {
                var info = g?.GetUnlockingInfos();
                if (info == null || !rate.TryGetValue(info.GetWorldUnit(), out double r)) continue;
                double left = info.GetUnlockingValue() - current[info.GetWorldUnit()];
                if (left <= 0) continue;
                double t = left / r;
                if (t >= eta || Terraform.IsUnlocked(g) || !info.GetIsAvailableOnCurrentPlanet()) continue;
                eta = t;
                best = g;
            }
            return best;
        }

        private static string Short(double seconds)
        {
            if (seconds < 1) seconds = 1;
            if (seconds < 60) return $"{System.Math.Ceiling(seconds):0} s";
            if (seconds < 3600) return $"{System.Math.Ceiling(seconds / 60):0} min";
            return Terraform.Duration(seconds);
        }

        private void Build(MonoBehaviour health, Transform canvas)
        {
            if (_root != null) Destroy(_root.gameObject);
            _canvas = canvas;

            var go = new GameObject("WardensLogistics.NextUnlock", typeof(RectTransform));
            go.transform.SetParent(canvas, false);
            _root = (RectTransform)go.transform;
            _root.anchorMin = _root.anchorMax = new Vector2(0.5f, 0.5f);
            _root.pivot = Vector2.zero;
            _root.sizeDelta = new Vector2(600f, 30f);

            var iconGo = new GameObject("Icon", typeof(RectTransform));
            iconGo.transform.SetParent(_root, false);
            var irt = (RectTransform)iconGo.transform;
            irt.anchorMin = irt.anchorMax = irt.pivot = new Vector2(0f, 0.5f);
            irt.sizeDelta = new Vector2(28f, 28f);
            _icon = iconGo.AddComponent<Image>();
            _icon.preserveAspect = true;
            _icon.raycastTarget = false;

            var textGo = new GameObject("Text", typeof(RectTransform));
            textGo.transform.SetParent(_root, false);
            var trt = (RectTransform)textGo.transform;
            trt.anchorMin = new Vector2(0f, 0f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.offsetMin = new Vector2(36f, 0f);
            trt.offsetMax = Vector2.zero;
            _label = textGo.AddComponent<TextMeshProUGUI>();
            var source = (health as PlayerGaugeHealth)?.valueText;
            if (source != null)
            {
                _label.font = source.font;
                _label.fontSharedMaterial = source.fontSharedMaterial;
            }
            _label.fontSize = 20f;
            _label.alignment = TextAlignmentOptions.MidlineLeft;
            _label.color = Color.white;
            _label.enableWordWrapping = false;
            _label.overflowMode = TextOverflowModes.Overflow;
            _label.raycastTarget = false;
            _label.richText = true;
        }

        private static readonly Vector3[] Corners = new Vector3[4];

        /// <summary>Logo acima da barra mais alta que divide a coluna com a barra de vida.</summary>
        private void Place(PlayerGaugeHealth health)
        {
            var hr = (RectTransform)health.transform;
            hr.GetWorldCorners(Corners);
            float left = Corners[0].x, right = Corners[2].x, top = Corners[1].y;
            foreach (MonoBehaviour g in new MonoBehaviour[] { PlayerGaugeOxygen.Instance, PlayerGaugeThirst.Instance, PlayerGaugeToxic.Instance })
            {
                if (g == null || !g.gameObject.activeInHierarchy) continue;
                ((RectTransform)g.transform).GetWorldCorners(Corners);
                bool sameColumn = Corners[0].x < right && Corners[2].x > left;
                if (sameColumn && Corners[1].y > top) top = Corners[1].y;
            }
            float gap = 8f * _root.lossyScale.y;
            _root.position = new Vector3(left, top + gap, _root.position.z);
        }

        private void Show(bool on)
        {
            if (_root != null && _root.gameObject.activeSelf != on) _root.gameObject.SetActive(on);
        }
    }
}
