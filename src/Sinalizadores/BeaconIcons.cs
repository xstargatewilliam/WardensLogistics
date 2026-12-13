using System;
using System.Collections.Generic;
using HarmonyLib;
using SpaceCraft;
using UnityEngine;
using UnityEngine.UI;
using WardensLogistics.Core;
using WardensLogistics.Core.Pure;
using Pos = WardensLogistics.Core.Pure.BeaconIconsFormat.Pos;
using Text = WardensLogistics.Core.Text;

namespace WardensLogistics.Sinalizadores
{
    /// <summary>
    /// Ícone de item nos sinalizadores: na janela de cor do sinalizador aparece "Escolher
    /// ícone"; o item escolhido aparece dentro do hexágono do sinalizador na tela.
    ///
    /// A lista fica num arquivo por save em quem hospeda (fora do save do jogo) e vai para os
    /// convidados com o mod. O convidado pede a mudança ao anfitrião, como no buffer.
    /// Sem o mod, o sinalizador continua igual ao do jogo.
    /// </summary>
    internal static class BeaconIcons
    {
        private static readonly Dictionary<Pos, string> Icons = new Dictionary<Pos, string>();
        private static string _save;
        private static bool _remote;

        public static bool Enabled => Plugin.BeaconIcons.Value;
        /// <summary>A última mudança alterou a lista (senão ela não foi reenviada).</summary>
        public static bool LastSetChanged { get; private set; }

        public static Pos KeyOf(Component beacon)
        {
            var p = beacon.transform.position;
            return BeaconIconsFormat.Quantize(p.x, p.y, p.z);
        }

        public static string IconAt(Pos at) =>
            BeaconIconsFormat.TryFindNear(Icons, at, out var key) ? Icons[key] : null;

        /// <summary>Troca o ícone (id vazio = tira). Convidado: pede ao anfitrião.</summary>
        public static void Set(Pos at, string id)
        {
            id = id ?? "";
            LastSetChanged = false;
            if (id.Length > 0 && !BeaconIconsFormat.ValidId(id)) return;
            if (!Net.IsAuthority) { Net.RequestBeaconIcon(BeaconIconsFormat.FormatRequest(at, id)); return; }

            bool changed;
            if (BeaconIconsFormat.TryFindNear(Icons, at, out var key))
            {
                changed = id.Length == 0 || Icons[key] != id;
                if (changed) Icons.Remove(key);
                if (changed && id.Length > 0) Icons[at] = id;
            }
            else
            {
                changed = id.Length > 0 && Icons.Count < BeaconIconsFormat.MaxEntries;
                if (changed) Icons[at] = id;
            }
            LastSetChanged = changed;
            if (!changed) return;
            Save();
            Net.BroadcastBeaconIcons(Serialize());
        }

        /// <summary>Anfitrião confere o pedido de um convidado: sinalizador existe e item existe.</summary>
        public static bool ValidRequest(Pos at, string id)
        {
            if (id.Length > 0 && GroupsHandler.GetGroupViaId(id) == null) return false;
            foreach (var beacon in UnityEngine.Object.FindObjectsByType<MachineBeaconUpdater>(FindObjectsSortMode.None))
            {
                if (beacon == null) continue;
                var k = KeyOf(beacon);
                if (Math.Abs(k.X - at.X) <= BeaconIconsFormat.Tolerance && Math.Abs(k.Y - at.Y) <= BeaconIconsFormat.Tolerance
                    && Math.Abs(k.Z - at.Z) <= BeaconIconsFormat.Tolerance) return true;
            }
            return false;
        }

        public static string Serialize() => BeaconIconsFormat.Format(Icons);

        public static void Deserialize(string list)
        {
            Icons.Clear();
            foreach (var pair in BeaconIconsFormat.Parse(list)) Icons[pair.Key] = pair.Value;
            _remote = false;
        }

        public static void ReceiveFromHost(string list)
        {
            Deserialize(list);
            _remote = true;
        }

        /// <summary>Conexão trocada: descarta só a lista que veio de um anfitrião.</summary>
        public static void ForgetRemote()
        {
            if (!_remote) return;
            Icons.Clear();
            _remote = false;
        }

        /// <summary>Chamado ao carregar um mundo: lê a lista do save (só quem hospeda guarda).</summary>
        public static void OnWorldLoaded(string save)
        {
            _save = save;
            if (!Net.IsAuthority) return;
            Icons.Clear();
            try
            {
                var text = WorldId.Read("beacons", _save, BeaconIconsFormat.IsValidFile);
                if (text != null) Deserialize(text);
            }
            catch (Exception e) { Plugin.Log.LogWarning("[Beacons] " + e.Message); }
        }

        private static void Save()
        {
            if (string.IsNullOrEmpty(_save)) return;
            try { WorldId.Write("beacons", _save, Serialize(), BeaconIconsFormat.IsValidFile); }
            catch (Exception e) { Plugin.Log.LogWarning("[Beacons] " + e.Message); }
        }

        // ---------- ícone na tela ----------

        /// <summary>Cada sinalizador ganha um observador que põe o ícone dentro do hexágono.</summary>
        [HarmonyPatch(typeof(MachineBeaconUpdater), "Start")]
        private static class AttachView
        {
            private static void Postfix(MachineBeaconUpdater __instance)
            {
                try
                {
                    if (__instance != null && __instance.canvas != null && __instance.GetComponent<BeaconIconView>() == null)
                        __instance.gameObject.AddComponent<BeaconIconView>().Beacon = __instance;
                }
                catch (Exception e) { Plugin.Log.LogWarning("[Beacons] attach: " + e.Message); }
            }
        }

        // ---------- janela de cor ----------

        /// <summary>Sinalizador cuja janela de cor está aberta (null = outra coisa ou fechada).</summary>
        internal static MachineBeaconUpdater Editing { get; private set; }
        internal static UiWindowColorPicker EditingWindow { get; private set; }

        [HarmonyPatch(typeof(UiWindowColorPicker), nameof(UiWindowColorPicker.SetColorWorldObject))]
        private static class ColorWindowOpen
        {
            private static void Postfix(UiWindowColorPicker __instance, WorldObjectColor worldObjectColor)
            {
                try
                {
                    Editing = FindBeacon(worldObjectColor);
                    EditingWindow = Editing != null ? __instance : null;
                }
                catch (Exception e) { Editing = null; Plugin.Log.LogWarning("[Beacons] window: " + e.Message); }
            }
        }

        [HarmonyPatch(typeof(UiWindowColorPicker), nameof(UiWindowColorPicker.OnClose))]
        private static class ColorWindowClose
        {
            private static void Postfix() { Editing = null; EditingWindow = null; }
        }

        private static MachineBeaconUpdater FindBeacon(WorldObjectColor color)
        {
            if (color == null) return null;
            var beacon = color.GetComponentInParent<MachineBeaconUpdater>();
            if (beacon != null) return beacon;
            var woa = color.GetComponentInParent<WorldObjectAssociated>();
            var root = woa != null ? woa.gameObject : color.gameObject;
            return root.GetComponentInChildren<MachineBeaconUpdater>(true);
        }

        /// <summary>Botão "Escolher ícone": fecha a janela de cor e abre a busca de itens.</summary>
        internal static void ChooseFor(MachineBeaconUpdater beacon)
        {
            if (beacon == null) return;
            var at = KeyOf(beacon);
            var windows = Managers.GetManager<WindowsHandler>();
            if (windows != null) windows.CloseAllWindows();
            Busca.SearchBox.Open(g => { if (g != null) Set(at, g.GetId()); }, Text.Get("beacon.pick_title"));
        }
    }

    /// <summary>Põe e atualiza o ícone dentro do hexágono de um sinalizador.</summary>
    internal sealed class BeaconIconView : MonoBehaviour
    {
        public MachineBeaconUpdater Beacon;
        private Image _image, _hex;
        private string _shown;
        private float _next;

        private void Update()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.5f;
            try { Refresh(); }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Beacons] icon: " + e.Message);
                enabled = false; // um erro aqui não pode se repetir a cada quadro
            }
        }

        private void Refresh()
        {
            if (Beacon == null || Beacon.canvas == null) return;
            string id = BeaconIcons.Enabled ? BeaconIcons.IconAt(BeaconIcons.KeyOf(Beacon)) : null;
            Tint();
            if (id == _shown) return;
            _shown = id;
            var group = string.IsNullOrEmpty(id) ? null : GroupsHandler.GetGroupViaId(id);
            var sprite = group != null ? group.GetImage() : null;
            if (sprite == null)
            {
                if (_image != null) _image.gameObject.SetActive(false);
                return;
            }
            if (_image == null) _image = Create();
            if (_image == null) return;
            _image.sprite = sprite;
            _image.gameObject.SetActive(true);
            Tint();
        }

        /// <summary>Filtro da cor do sinalizador por cima do ícone (a cor pode mudar a qualquer hora).</summary>
        private void Tint()
        {
            if (_image == null || _hex == null || !_image.gameObject.activeSelf) return;
            var c = _hex.color;
            _image.color = Color.Lerp(Color.white, new Color(c.r, c.g, c.b, 1f), 0.6f);
        }

        /// <summary>
        /// O ícone fica dentro do hexágono (a imagem que o jogo pinta com a cor do sinalizador),
        /// ocupando o miolo dele. Tamanho relativo ao hexágono: o sinalizador amplia o que está
        /// dentro, então um tamanho fixo em unidades sairia gigante.
        /// </summary>
        private Image Create()
        {
            var hex = FindHexagon();
            if (hex == null) return null;
            _hex = hex;
            var rt = Ui.NewChild("WardensBeaconIcon", hex.transform);
            rt.anchorMin = new Vector2(0.18f, 0.18f);
            rt.anchorMax = new Vector2(0.82f, 0.82f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            rt.localScale = Vector3.one;
            rt.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            var image = rt.gameObject.AddComponent<Image>();
            image.preserveAspect = true;
            image.raycastTarget = false;
            rt.SetAsLastSibling();
            return image;
        }

        private Image FindHexagon()
        {
            var canvas = Beacon.canvas.transform;
            var woa = Beacon.GetComponentInParent<WorldObjectAssociated>();
            var root = woa != null ? woa.gameObject : Beacon.gameObject;
            foreach (var color in root.GetComponentsInChildren<WorldObjectColor>(true))
            {
                if (color == null || color.images == null) continue;
                foreach (var img in color.images)
                    if (img != null && img.transform.IsChildOf(canvas)) return img;
            }
            // Sem imagem pintada: a menor imagem visível do sinalizador (nunca um fundo grande).
            Image best = null;
            float bestSize = float.MaxValue;
            foreach (var img in Beacon.canvas.GetComponentsInChildren<Image>(true))
            {
                if (img == null) continue;
                var r = img.rectTransform.rect;
                float s = Mathf.Min(r.width, r.height);
                if (s > 0f && s < bestSize) { bestSize = s; best = img; }
            }
            return best;
        }
    }

    /// <summary>
    /// Painel ao lado da janela de cor do sinalizador, no mesmo visual da Central Warden
    /// (caixa com borda, fonte do jogo, botões claros). Cliques lidos como na Central.
    /// </summary>
    internal sealed class BeaconIconsOverlay : MonoBehaviour
    {
        private static GameObject _canvas;
        private static GraphicRaycaster _raycaster;
        private static RectTransform _frame, _inner;
        private static string _builtFor = "\u0001";
        private static readonly List<UnityEngine.EventSystems.RaycastResult> Hits = new List<UnityEngine.EventSystems.RaycastResult>();

        public static void Create()
        {
            var go = new GameObject("WardensLogistics.BeaconIcons");
            DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.AddComponent<BeaconIconsOverlay>();
        }

        private void Update()
        {
            try { Tick(); }
            catch (Exception e)
            {
                Plugin.Log.LogWarning("[Beacons] panel: " + e.Message);
                if (_canvas != null) _canvas.SetActive(false);
            }
        }

        private static void Tick()
        {
            var beacon = BeaconIcons.Editing;
            bool show = beacon != null && BeaconIcons.Enabled;
            if (!show)
            {
                if (_canvas != null && _canvas.activeSelf) _canvas.SetActive(false);
                _builtFor = "\u0001";
                return;
            }
            EnsureCanvas();
            if (!_canvas.activeSelf) _canvas.SetActive(true);

            string id = BeaconIcons.IconAt(BeaconIcons.KeyOf(beacon)) ?? "";
            if (id != _builtFor) Build(beacon, id);
            Place();
            HandleMouse();
        }

        private static void EnsureCanvas()
        {
            if (_canvas != null) return;
            _canvas = Ui.NewCanvas("WardensLogistics.BeaconIconsPanel", 29000); // acima das janelas do jogo
            _raycaster = _canvas.AddComponent<GraphicRaycaster>();
            _inner = Ui.Box(_canvas.transform, "Panel", new RectOffset(18, 18, 14, 14), 2f, 10f);
            _inner.GetComponent<Image>().color = new Color(0.02f, 0.02f, 0.03f, 0.9f);
            _frame = (RectTransform)_inner.parent;
            _frame.anchorMin = _frame.anchorMax = new Vector2(0.5f, 0.5f);
            _frame.pivot = new Vector2(1f, 0.5f);
        }

        private static void Build(MachineBeaconUpdater beacon, string id)
        {
            _builtFor = id;
            Ui.ClearChildren(_inner);
            Ui.Label(_inner, Text.Get("beacon.title"), 20f, Color.white).fontStyle = TMPro.FontStyles.Bold;

            var group = id.Length > 0 ? GroupsHandler.GetGroupViaId(id) : null;
            var current = Ui.Row(_inner, 10f);
            if (group != null) Ui.Icon(current, group.GetImage(), 40f);
            Ui.Label(current, group != null ? Readable.GetGroupName(group) : Text.Get("beacon.none"), 16f,
                group != null ? Color.white : new Color(1f, 1f, 1f, 0.6f));

            var buttons = Ui.Row(_inner, 8f);
            SmallButton(buttons, Text.Get("beacon.choose"), true, () => BeaconIcons.ChooseFor(beacon));
            if (group != null)
                SmallButton(buttons, Text.Get("beacon.remove"), false, () => BeaconIcons.Set(BeaconIcons.KeyOf(beacon), ""));
        }

        // Mesmo botão da Central: claro quando é a ação principal.
        private static void SmallButton(Transform parent, string text, bool primary, UnityEngine.Events.UnityAction onClick)
        {
            var box = Ui.Box(parent, "Button", new RectOffset(12, 12, 3, 3), 1.5f, 0f);
            var img = box.GetComponent<Image>();
            img.raycastTarget = true;
            img.color = primary ? new Color(1f, 1f, 1f, 0.92f) : new Color(1f, 1f, 1f, 0.06f);
            var label = Ui.Label(box, text, 15f, primary ? Color.black : Color.white);
            label.alignment = TMPro.TextAlignmentOptions.Center;
            var button = box.gameObject.AddComponent<Button>();
            button.targetGraphic = img;
            button.transition = Selectable.Transition.None;
            button.interactable = false; // o clique é lido em HandleMouse, como na Central
            button.onClick.AddListener(onClick);
        }

        /// <summary>Encosta o painel à esquerda da janela de cor, na altura do meio dela.</summary>
        private static void Place()
        {
            var canvasRect = (RectTransform)_canvas.transform;
            Vector2 screen = new Vector2(Screen.width * 0.7f, Screen.height * 0.5f);
            var picker = PickerScreenRect();
            if (picker.HasValue) screen = new Vector2(picker.Value.xMin - 16f, picker.Value.center.y);
            if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, screen, null, out var local))
                _frame.anchoredPosition = local;
        }

        /// <summary>Retângulo da janela de cor em pixels da tela (origem embaixo, como o Unity).</summary>
        private static Rect? PickerScreenRect()
        {
            var window = BeaconIcons.EditingWindow;
            if (window == null) return null;
            var picker = Traverse.Create(window).Field("_colorPicker").GetValue() as Component;
            var rt = picker != null ? picker.GetComponent<RectTransform>() : null;
            if (rt == null) return null;
            var corners = new Vector3[4];
            rt.GetWorldCorners(corners);
            var canvas = rt.GetComponentInParent<Canvas>();
            Camera cam = null;
            if (canvas != null)
            {
                canvas = canvas.rootCanvas;
                if (canvas.renderMode != RenderMode.ScreenSpaceOverlay) cam = canvas.worldCamera;
            }
            Vector2 min = RectTransformUtility.WorldToScreenPoint(cam, corners[0]);
            Vector2 max = RectTransformUtility.WorldToScreenPoint(cam, corners[2]);
            return Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        }

        private static void HandleMouse()
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null || _raycaster == null || !mouse.leftButton.wasPressedThisFrame) return;
            var pointer = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current)
            {
                position = mouse.position.ReadValue(),
            };
            Hits.Clear();
            _raycaster.Raycast(pointer, Hits);
            foreach (var hit in Hits)
            {
                var button = hit.gameObject.GetComponentInParent<Button>();
                if (button == null) continue;
                button.onClick.Invoke();
                return;
            }
        }
    }
}
