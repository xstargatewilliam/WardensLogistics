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
    ///   primeiro no ritmo atual. Recalculado uma vez por segundo.
    /// - Fica no mesmo canvas das barras do jogo, logo acima da mais alta da coluna da vida,
    ///   então acompanha qualquer resolução. Some com janelas abertas ou sem nada pela frente.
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

        public static void Create()
        {
            var go = new GameObject("WardensLogistics.NextUnlockHud");
            DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.AddComponent<NextUnlockHud>();
        }

        private void LateUpdate()
        {
            var health = PlayerGaugeHealth.Instance;
            if (!Plugin.NextUnlockHud.Value || health == null || !health.gameObject.activeInHierarchy)
            {
                Show(false);
                return;
            }

            if (Time.unscaledTime >= _nextScan)
            {
                _nextScan = Time.unscaledTime + 1f;
                _item = Find(out _eta);
                _etaAt = Time.unscaledTime;
            }

            var windows = Managers.GetManager<WindowsHandler>();
            bool windowOpen = windows != null && windows.GetOpenedUi() != DataConfig.UiType.Null;
            if (_item == null || windowOpen)
            {
                Show(false);
                return;
            }

            var canvas = health.GetComponentInParent<Canvas>();
            if (canvas == null) { Show(false); return; }
            if (_root == null || _canvas != canvas.rootCanvas.transform) Build(health, canvas.rootCanvas.transform);

            double left = _eta - (Time.unscaledTime - _etaAt);
            _icon.sprite = _item.GetImage();
            _label.text = $"{Readable.GetGroupName(_item)}  <color=#FFFFFFB8>{Short(left)}</color>";
            Place(health);
            Show(true);
        }

        /// <summary>O item bloqueado que chega primeiro no ritmo atual; null se nada anda.</summary>
        private static Group Find(out double eta)
        {
            eta = double.PositiveInfinity;
            var handler = Managers.GetManager<WorldUnitsHandler>();
            if (handler == null || !handler.AreUnitsInited()) return null;
            Group best = null;
            var groups = GroupsHandler.GetAllGroups();
            foreach (var type in Terraform.Units)
            {
                var unit = handler.GetUnit(type);
                if (unit == null) continue;
                double rate = unit.GetCurrentValuePersSec();
                if (rate <= 0) continue;
                double current = unit.GetValue();
                foreach (var g in groups)
                {
                    var info = g?.GetUnlockingInfos();
                    if (info == null || info.GetWorldUnit() != type) continue;
                    double v = info.GetUnlockingValue();
                    if (v <= current) continue;
                    double t = (v - current) / rate;
                    if (t >= eta || Terraform.IsUnlocked(g) || !info.GetIsAvailableOnCurrentPlanet()) continue;
                    eta = t;
                    best = g;
                }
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
