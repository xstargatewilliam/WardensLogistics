using System.Collections.Generic;
using SpaceCraft;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using WardensLogistics.Core;
using Text = WardensLogistics.Core.Text;

namespace WardensLogistics.Armazem
{
    /// <summary>
    /// Ao mirar num baú (sem abrir), um painel pequeno ao lado da mira mostra: nome,
    /// quantos itens e espaços ocupados, os itens mais numerosos, o que o baú pede e
    /// oferece na logística, a prioridade e se é buffer.
    /// </summary>
    internal sealed class AimInfo : MonoBehaviour
    {
        private const float Reach = 7f;
        private const float Interval = 0.15f;
        private static readonly Color Muted = new Color(1f, 1f, 1f, 0.6f);
        private static readonly Color Accent = new Color(0.62f, 0.85f, 1f);
        private static readonly Color Buffer = new Color(1f, 0.72f, 0.2f);

        private readonly RaycastHit[] _hits = new RaycastHit[16];
        private GameObject _canvas;
        private RectTransform _panel;
        private float _next;
        private string _signature;

        public static void Create()
        {
            var go = new GameObject("WardensLogistics.AimInfo");
            DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.AddComponent<AimInfo>();
        }

        private void Update()
        {
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + Interval;
            ContainerEntry target = null;
            try
            {
                if (Plugin.AimInfoEnabled.Value && !Game.IsUiOpen) target = Aimed();
            }
            catch (System.Exception e) { Plugin.Debug("[AimInfo] " + e.Message); }

            if (target == null)
            {
                if (_canvas != null && _canvas.activeSelf) _canvas.SetActive(false);
                _signature = null;
                return;
            }
            try { Show(target); }
            catch (System.Exception e) { Plugin.Debug("[AimInfo] " + e.Message); }
        }

        /// <summary>O baú na mira: o primeiro objeto sólido à frente da câmera, se for um baú conhecido.</summary>
        private ContainerEntry Aimed()
        {
            var camera = Draw.PlayerCamera();
            if (camera == null) return null;
            var ray = new Ray(camera.transform.position, camera.transform.forward);
            int n = Physics.RaycastNonAlloc(ray, _hits, Reach, ~0, QueryTriggerInteraction.Collide);
            if (n == 0) return null;
            System.Array.Sort(_hits, 0, n, HitByDistance.Instance);
            var player = Game.Player;
            for (int i = 0; i < n; i++)
            {
                var col = _hits[i].collider;
                if (col == null) continue;
                if (player != null && col.transform.IsChildOf(player.transform)) continue;
                var woa = col.GetComponentInParent<WorldObjectAssociated>();
                var wo = woa != null ? woa.GetWorldObject() : null;
                if (wo != null)
                    foreach (var c in ContainerIndex.All())
                        if (c.WorldObject == wo) return c;
                if (!col.isTrigger) return null; // algo sólido que não é baú está na frente
            }
            return null;
        }

        private sealed class HitByDistance : IComparer<RaycastHit>
        {
            public static readonly HitByDistance Instance = new HitByDistance();
            public int Compare(RaycastHit a, RaycastHit b) => a.distance.CompareTo(b.distance);
        }

        private void Show(ContainerEntry c)
        {
            var inv = c.Inventory;
            if (inv == null) return;
            var items = inv.GetInsideWorldObjects();
            var entity = inv.GetLogisticEntity();
            bool logistics = Progress.Unlocked(Progress.Feature.Logistics);
            bool buffer = logistics && Armazem.Buffer.IsMarked(inv.GetId());
            int demand = entity != null && logistics ? entity.GetDemandGroups().Count : 0;
            int supply = entity != null && logistics ? entity.GetSupplyGroups().Count : 0;
            int priority = entity != null ? entity.GetPriority() : 0;

            // A assinatura inclui o conteúdo (não só a quantidade): trocar um ferro por um
            // titânio também atualiza o painel.
            int content = 17;
            unchecked { foreach (var wo in items) if (wo != null) content = content * 31 + wo.GetId(); }
            string signature = $"{inv.GetId()}|{items.Count}|{content}|{demand}|{supply}|{priority}|{buffer}|{c.DisplayName}|{Pilhas.Stacks.StackSize}";
            EnsureCanvas();
            if (!_canvas.activeSelf) _canvas.SetActive(true);
            if (signature == _signature) return;
            _signature = signature;

            Ui.ClearChildren(_panel);

            // Nome (ou o tipo do baú) e ocupação
            string name = !string.IsNullOrEmpty(c.DisplayName) ? c.DisplayName
                : c.WorldObject?.GetGroup() != null ? Readable.GetGroupName(c.WorldObject.GetGroup()) : "";
            var head = Ui.Row(_panel, 10f);
            Ui.Label(head, name, 18f, Color.white);
            if (buffer) Ui.Label(head, "BUFFER", 13f, Buffer, 1.5f);

            int size = inv.GetSize();
            string occupancy = Pilhas.Stacks.CanStack(inv)
                ? Text.Get("aim.stacked", items.Count, Pilhas.Stacks.SlotsUsed(items), size)
                : Text.Get("aim.plain", items.Count, size);
            Ui.Label(_panel, occupancy, 14f, Muted);

            // Itens mais numerosos
            var counts = new Dictionary<Group, int>();
            foreach (var wo in items)
            {
                var g = wo?.GetGroup();
                if (g == null) continue;
                counts.TryGetValue(g, out int k);
                counts[g] = k + 1;
            }
            if (counts.Count > 0)
            {
                var top = new List<KeyValuePair<Group, int>>(counts);
                top.Sort((a, b) => b.Value.CompareTo(a.Value));
                var row = Ui.Row(_panel, 8f);
                for (int i = 0; i < top.Count && i < 6; i++)
                {
                    if (top[i].Key.GetImage() != null) Ui.Icon(row, top[i].Key.GetImage(), 26f);
                    Ui.Label(row, top[i].Value.ToString(), 15f, Color.white);
                }
                if (top.Count > 6) Ui.Label(row, "+" + (top.Count - 6), 14f, Muted);
            }

            if (entity != null && logistics && (demand > 0 || supply > 0))
            {
                if (demand > 0) Groups(Text.Get("aim.demand"), entity.GetDemandGroups(), Accent);
                if (supply > 0) Groups(Text.Get("aim.supply"), entity.GetSupplyGroups(), new Color(0.55f, 0.95f, 0.6f));
                if (demand > 0) Ui.Label(_panel, Text.Get("aim.priority", priority), 13f, Muted);
            }
        }

        private void Groups(string label, IEnumerable<Group> groups, Color color)
        {
            var row = Ui.Row(_panel, 6f);
            Ui.Label(row, label, 14f, color);
            int shown = 0, total = 0;
            foreach (var g in groups)
            {
                total++;
                if (g == null || shown >= 8 || g.GetImage() == null) continue;
                Ui.Icon(row, g.GetImage(), 24f);
                shown++;
            }
            if (total > shown) Ui.Label(row, "+" + (total - shown), 13f, Muted);
        }

        private void EnsureCanvas()
        {
            if (_canvas != null) return;
            _canvas = Ui.NewCanvas("WardensLogistics.AimInfo", 40);
            _panel = Ui.Box(_canvas.transform, "Panel", new RectOffset(14, 14, 9, 10), 1.5f, 5f);
            var frame = (RectTransform)_panel.parent;
            frame.anchorMin = frame.anchorMax = new Vector2(0.5f, 0.5f);
            frame.pivot = new Vector2(0f, 0.5f);
            frame.anchoredPosition = new Vector2(150f, 0f);
        }
    }
}
