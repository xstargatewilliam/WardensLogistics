using System.Collections.Generic;
using HarmonyLib;
using SpaceCraft;
using WardensLogistics.Core;
using Text = WardensLogistics.Core.Text;

namespace WardensLogistics.Armazem
{
    /// <summary>
    /// Ferramentas da janela de baú:
    /// - Etiquetar automaticamente: ao fechar um baú que só tem um tipo de item, ele recebe o
    ///   nome desse item (pelo componente de texto do jogo, que sincroniza). Se o nome atual já
    ///   é o de um item e o conteúdo mudou para outro, o nome acompanha; nomes escolhidos pelo
    ///   jogador ficam.
    /// - Copiar e colar a configuração de logística (pedido, oferta, prioridade).
    /// - Ligar e desligar o modo buffer (ver Buffer.cs).
    /// </summary>
    internal static class ContainerTools
    {
        public const string BufferTag = "[Buffer]";

        private static ActionOpenable _openedBy;
        private static Inventory _openedInventory;

        private static int[] _copyDemand;
        private static int[] _copySupply;
        private static int _copyPriority;
        private static string _copySource;

        public static bool HasCopy => _copyDemand != null;

        [HarmonyPatch(typeof(ActionOpenable), "OpenInventories")]
        private static class OpenPatch
        {
            private static void Postfix(ActionOpenable __instance, Inventory objectInventory)
            {
                _openedBy = __instance;
                _openedInventory = objectInventory;
            }
        }

        [HarmonyPatch(typeof(UiWindowContainer), nameof(UiWindowContainer.OnClose))]
        private static class ClosePatch
        {
            private static void Prefix()
            {
                try { AutoName(); }
                catch (System.Exception e) { Plugin.Log.LogWarning("AutoName: " + e.Message); }
                _openedBy = null;
                _openedInventory = null;
            }
        }

        private static WorldObjectText OpenText()
        {
            if (_openedBy == null) return null;
            var text = _openedBy.GetComponent<WorldObjectText>();
            if (text == null) text = _openedBy.GetComponentInParent<WorldObjectText>();
            return text;
        }

        private static void AutoName()
        {
            if (!Plugin.AutoNameEnabled.Value || _openedInventory == null) return;
            if (ContainerIndex.Find(_openedInventory) == null) return; // só baús (não máquinas)
            var text = OpenText();
            if (text == null) return;

            // Já tem nome: só troca se o nome atual for o de um item (dado por esta função ou
            // igual a um item). Nome escolhido pelo jogador, como "Base norte", fica.
            string current = Game.TextOf(text);
            if (string.IsNullOrEmpty(current)) current = null;
            bool buffer = Buffer.HasTag(current);
            if (current != null && !IsItemName(Buffer.StripTag(current))) return;

            Group only = null;
            foreach (var wo in _openedInventory.GetInsideWorldObjects())
            {
                var g = wo?.GetGroup();
                if (g == null) continue;
                if (only == null) only = g;
                else if (only != g) return; // mais de um tipo: mantém como está
            }
            if (only == null) return; // vazio: mantém o nome

            string name = Readable.GetGroupName(only) + (buffer ? " " + BufferTag : "");
            if (name == current) return;
            if (Game.SetTextSafe(text, name)) ContainerIndex.Invalidate();
        }

        private static HashSet<string> _itemNames;
        private static string _itemNamesLanguage;

        /// <summary>O texto é o nome (no idioma atual do jogo) de algum item?</summary>
        private static bool IsItemName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            // Troca de idioma do jogo muda os nomes: a "assinatura" é o nome do primeiro item.
            var all = GroupsHandler.GetAllGroups();
            string lang = all != null && all.Count > 0 && all[0] != null ? Readable.GetGroupName(all[0]) : "";
            if (_itemNames == null || _itemNamesLanguage != lang)
            {
                _itemNames = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);
                if (all != null)
                    foreach (var g in all)
                    {
                        string n = g != null ? Readable.GetGroupName(g) : null;
                        if (!string.IsNullOrEmpty(n)) _itemNames.Add(n.Trim());
                    }
                _itemNamesLanguage = lang;
            }
            return _itemNames.Contains(name.Trim());
        }

        /// <summary>Inventário do baú aberto (o lado que não é a mochila).</summary>
        private static Inventory OpenContainer(out UiWindowContainer window)
        {
            window = Managers.GetManager<WindowsHandler>()?.GetWindowViaUiId(DataConfig.UiType.Container) as UiWindowContainer;
            var backpack = Game.Backpack;
            if (window == null || backpack == null) return null;
            return window.GetOtherInventory(backpack);
        }

        public static void Copy()
        {
            var inv = OpenContainer(out _);
            var entity = inv?.GetLogisticEntity();
            if (entity == null) return;
            (_copyDemand, _copySupply, _copyPriority) = entity.Serialize();
            _copySource = Game.TextOf(OpenText());
            Game.Notify(Text.Get("tools.copied", _copyDemand.Length, _copySupply.Length));
        }

        public static void Paste()
        {
            if (!HasCopy) { Game.Notify(Text.Get("tools.nothing_copied")); return; }
            var inv = OpenContainer(out var window);
            var entity = inv?.GetLogisticEntity();
            if (entity == null) return;
            entity.Deserialize(_copyDemand, _copySupply, _copyPriority);
            InventoriesHandler.Instance.UpdateLogisticEntity(inv);
            // Atualiza a tela de logística aberta, se houver.
            foreach (var selector in window.GetComponentsInChildren<LogisticSelector>(true))
                selector.InitLogisticSelector(inv);
            Game.Notify(Text.Get("tools.pasted", _copyDemand.Length, _copySupply.Length));
        }

        public static void ToggleBuffer()
        {
            var inv = OpenContainer(out var window);
            if (inv == null || ContainerIndex.Find(inv) == null) return;
            var text = OpenText();
            string name = Game.TextOf(text) ?? "";
            bool legacy = Buffer.HasTag(name);
            bool on = Buffer.IsMarked(inv.GetId()) || legacy;
            if (legacy && text != null)
            {
                // Marca da versão antiga: sai do nome; a partir de agora vale a lista.
                name = Buffer.StripTag(name);
                Game.SetTextSafe(text, name);
                window.SetContainerName(name);
                ContainerIndex.Invalidate();
            }
            Buffer.Set(inv.GetId(), !on);
            if (!Net.IsAuthority) Game.Notify(Text.Get("tools.buffer_sent"));
            else Game.Notify(Text.Get(on ? "tools.buffer_off" : "tools.buffer_on"));
        }

        /// <summary>O baú aberto é buffer? (para a legenda de atalhos)</summary>
        public static bool OpenIsBuffer()
        {
            var inv = OpenContainer(out _);
            return inv != null && Buffer.IsMarked(inv.GetId());
        }
    }
}
