using System.IO;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using HarmonyLib;
using WardensLogistics.Core;
using UnityEngine.InputSystem;

namespace WardensLogistics
{
    /// <summary>
    /// Ponto de entrada. Junta, num só plugin e numa só configuração, os módulos
    /// da suíte: Núcleo (índice de baús) e Armazém (guardar rápido, puxar dos baús).
    /// Nome da suíte: Wardens Logistics.
    /// </summary>
    [BepInPlugin(Guid, Name, Version)]
    [BepInProcess("Planet Crafter.exe")]
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "wardenslogistics.theplanetcrafter";
        public const string Name = "Wardens Logistics";
        public const string Version = "0.90.3";

        internal static ManualLogSource Log;
        internal static Plugin Instance;

        internal static ConfigEntry<bool> UninstallMode;
        internal static ConfigEntry<bool> AllowUnsafeSaves;
        internal static ConfigEntry<bool> DroneRescue;
        internal static ConfigEntry<bool> AlertsEnabled;
        internal static ConfigEntry<bool> AimInfoEnabled;
        internal static ConfigEntry<bool> TimelapseMilestones;

        // Geral
        internal static ConfigEntry<string> Language;
        internal static ConfigEntry<bool> DebugLog;
        internal static ConfigEntry<bool> NextUnlockHud;
        internal static ConfigEntry<bool> BeaconIcons;
        internal static ConfigEntry<bool> ShowKeyHints;

        // Núcleo
        internal static ConfigEntry<float> PullRange;
        internal static ConfigEntry<float> StoreRangePercent;
        internal static ConfigEntry<float> RefreshSeconds;
        internal static ConfigEntry<bool> IncludeWorldContainers;

        // Armazém: guardar rápido
        internal static ConfigEntry<bool> QuickStoreEnabled;
        internal static ConfigEntry<Key> QuickStoreKey;
        internal static ConfigEntry<bool> QuickStoreMatchExisting;
        internal static ConfigEntry<bool> QuickStoreMatchName;
        internal static ConfigEntry<string> QuickStoreExcluded;
        internal static ConfigEntry<bool> DepositOpenEnabled;

        // Armazém: puxar dos baús ao construir/craftar
        internal static ConfigEntry<bool> PullEnabled;
        internal static ConfigEntry<Key> PullToggleKey;

        // Busca: onde está meu item?
        internal static ConfigEntry<bool> FinderEnabled;
        internal static ConfigEntry<Key> FinderKey;
        internal static ConfigEntry<float> FinderSeconds;
        internal static ConfigEntry<int> FinderMaxMarkers;

        // Pilhas
        internal static ConfigEntry<bool> StackEnabled;
        internal static ConfigEntry<int> StackSize;
        internal static ConfigEntry<int> StackFontSize;
        internal static ConfigEntry<bool> AutoNameEnabled;
        internal static ConfigEntry<bool> ProgressionEnabled;
        internal static ConfigEntry<bool> TimelapseEnabled;
        internal static ConfigEntry<Key> TimelapseKey;
        internal static ConfigEntry<float> TimelapseMinutes;
        internal static ConfigEntry<int> TimelapseWidth;
        internal static ConfigEntry<int> TimelapseHeight;
        internal static ConfigEntry<bool> XRayRoutes;
        internal static ConfigEntry<bool> BufferEnabled;
        internal static ConfigEntry<Key> BufferKey;
        internal static ConfigEntry<Key> CopyKey;
        internal static ConfigEntry<Key> PasteKey;
        internal static ConfigEntry<bool> StackMachines;
        internal static ConfigEntry<bool> StackOptimizer;
        internal static ConfigEntry<bool> StackRockets;

        // Raio-x da logística
        internal static ConfigEntry<bool> XRayEnabled;
        internal static ConfigEntry<Key> XRayKey;
        internal static ConfigEntry<Key> HubKey;

        private void Awake()
        {
            Log = Logger;
            Instance = this;
            Files.Warn = m => Log.LogWarning(m);

            Language = Config.Bind("1. General", "Language", "auto",
                "Idioma dos textos do mod. 'auto' segue o idioma do jogo. Outros: portuguese, english, spanish, french, german... " +
                "Para traduzir, veja a pasta lang ao lado da DLL.\n" +
                "Mod text language. 'auto' follows the game language. Others: portuguese, english, spanish, french, german... " +
                "To translate, see the lang folder next to the DLL.");
            DebugLog = Config.Bind("1. General", "DebugLog", false,
                "Escreve mensagens detalhadas no BepInEx/LogOutput.log.\nWrite detailed messages to BepInEx/LogOutput.log.");

            ShowKeyHints = Config.Bind("1. General", "ShowKeyHints", true,
                "Mostrar os atalhos do mod no canto inferior direito, acima da versão do jogo.\n" +
                "Show the mod's shortcuts in the bottom-right corner, above the game version.");
            NextUnlockHud = Config.Bind("1. General", "NextUnlockHud", true,
                "Acima da barra de vida: ícone, nome e tempo do próximo item a ser desbloqueado pela terraformação.\n" +
                "Above the health bar: icon, name and time of the next item unlocked by terraformation.");
            BeaconIcons = Config.Bind("1. General", "BeaconIcons", true,
                "Na janela de cor do sinalizador, escolher o ícone de um item para aparecer dentro dele na tela.\n" +
                "In a beacon's color window, choose an item icon to show inside the beacon on screen.");
            HubKey = Config.Bind("1. General", "HubKey", Key.C,
                "Tecla que abre e fecha a Central Warden (Ctrl+N também funciona). Se o jogo já usar a tecla, o mod avisa e não abre por ela.\n" +
                "Key that opens and closes the Warden Hub (Ctrl+N also works). If the game already uses the key, the mod warns and doesn't open with it.");
            UninstallMode = Config.Bind("1. General", "UninstallMode", false,
                "Modo desinstalação: nada novo entra em inventários que já passaram da capacidade original do jogo. Ligue, esvazie o excesso (lista em Ctrl+N > Ajustes) e só então remova o mod.\n" +
                "Uninstall mode: nothing new enters inventories already above the game's original capacity. Turn it on, empty the excess (list in Ctrl+N > Settings), then remove the mod.");
            AllowUnsafeSaves = Config.Bind("1. General", "AllowUnsafeSaves", false,
                "Só se o mod avisar que a leitura do save não carregou: permitir salvar mesmo assim (pode perder itens de inventários com mais de 8000).\n" +
                "Only if the mod warns that save loading protection is off: allow saving anyway (items in inventories above 8000 may be lost).");
            AlertsEnabled = Config.Bind("1. General", "Alerts", true,
                "Avisar na tela quando a energia fica insuficiente, quando máquinas param por inventário cheio e quando a logística de drones trava.\n" +
                "On-screen warnings when energy runs short, machines stop because their inventory is full, or drone logistics get stuck.");
            ProgressionEnabled = Config.Bind("1. General", "Progression", true,
                "Liberar as funções aos poucos, conforme o jogo avança: construir puxando dos baús após o primeiro baú; " +
                "pilhas crescendo com a terraformação (10% → 40% → 100% do StackSize); Raio-x, rotas, produção, buffer e copiar logística " +
                "quando a estação de drones é liberada. false = tudo liberado desde o início.\n" +
                "Unlock features as the game progresses: build from containers after your first container; stacks growing with " +
                "terraformation (10% → 40% → 100% of StackSize); X-Ray, routes, production, buffer and copy logistics once the drone " +
                "station is unlocked. false = everything available from the start.");

            PullRange = Config.Bind("2. Core", "PullRange", 200f,
                "Raio em metros dos baús usados para construir e craftar.\n" +
                "Radius in meters of the containers used to build and craft.");
            StoreRangePercent = Config.Bind("2. Core", "StoreRangePercent", 50f,
                "Raio para guardar (tecla K), em % do PullRange. 50 = metade.\n" +
                "Radius for storing (K key), as a % of PullRange. 50 = half.");
            RefreshSeconds = Config.Bind("2. Core", "IndexRefreshSeconds", 3f,
                "De quantos em quantos segundos, no máximo, a lista de baús é atualizada.\n" +
                "How often (seconds) the shared container index rescans the map, at most.");
            IncludeWorldContainers = Config.Bind("2. Core", "IncludeWorldContainers", false,
                "Usar também as caixas que vêm com o mapa. Desligado: só baús que você construiu.\n" +
                "Also use containers that came with the map (loot crates). Off: only containers you built.");

            QuickStoreEnabled = Config.Bind("3. Quick Store", "Enabled", true,
                "Guardar itens da mochila nos baús próximos com uma tecla.\nStore backpack items into nearby containers with one key.");
            QuickStoreKey = Config.Bind("3. Quick Store", "Key", Key.K,
                "Tecla para guardar. (Não é L: três mods populares já usam L.)\nKey that stores items. (Not L: three popular mods already use L.)");
            QuickStoreMatchExisting = Config.Bind("3. Quick Store", "MatchExistingItems", true,
                "Guardar o item num baú que já tem o mesmo item.\nStore an item in a container that already holds the same item.");
            QuickStoreMatchName = Config.Bind("3. Quick Store", "MatchContainerName", true,
                "Guardar o item num baú cujo nome contém o nome do item (ex.: baú chamado 'Ferro').\n" +
                "Store an item in a container whose name contains the item name (e.g. a container named 'Iron').");
            QuickStoreExcluded = Config.Bind("3. Quick Store", "ExcludedItemIds", "",
                "IDs de itens que nunca são guardados, separados por vírgula (ex.: OxygenCapsule1,WaterBottle1).\n" +
                "Comma-separated item IDs that are never stored (e.g. OxygenCapsule1,WaterBottle1).");

            DepositOpenEnabled = Config.Bind("3. Quick Store", "DepositIntoOpenContainer", true,
                "Com a janela de um baú aberta, a mesma tecla deposita nele só os itens que combinam (mesmas regras acima).\n" +
                "With a container window open, the same key deposits only matching items into it (same rules as above).");

            AutoNameEnabled = Config.Bind("8. Container Tools", "AutoName", true,
                "Ao fechar um baú sem nome que só tem um tipo de item, ele recebe o nome desse item.\n" +
                "When closing an unnamed container that holds a single item type, it is named after that item.");
            BufferEnabled = Config.Bind("8. Container Tools", "Buffer", true,
                "Baús com [Buffer] no nome pedem e oferecem os mesmos itens (estoque intermediário para os drones).\n" +
                "Containers with [Buffer] in their name both demand and supply the same items (an intermediate stock for drones).");
            BufferKey = Config.Bind("8. Container Tools", "BufferKey", Key.B,
                "Com um baú aberto: liga ou desliga o modo buffer.\nWith a container open: toggles buffer mode.");
            CopyKey = Config.Bind("8. Container Tools", "CopyLogisticsKey", Key.C,
                "Com um baú aberto, Ctrl + esta tecla copia a configuração de logística.\nWith a container open, Ctrl + this key copies the logistics settings.");
            PasteKey = Config.Bind("8. Container Tools", "PasteLogisticsKey", Key.V,
                "Com um baú aberto, Ctrl + esta tecla cola a configuração de logística copiada.\nWith a container open, Ctrl + this key pastes the copied logistics settings.");

            PullEnabled = Config.Bind("4. Pull From Containers", "Enabled", true,
                "Construir e craftar usando ingredientes dos baús próximos. Não age no modo criativo.\n" +
                "Build and craft using ingredients from nearby containers. Inactive in creative (free craft) mode.");
            PullToggleKey = Config.Bind("4. Pull From Containers", "ToggleKey", Key.None,
                "Tecla opcional para ligar/desligar no jogo. None = sem tecla.\nOptional key to turn pulling on/off in game. None = no key.");

            FinderEnabled = Config.Bind("5. Item Finder", "Enabled", true,
                "Mostrar onde está um item: passe o mouse sobre ele (inventário, baú ou menu de construção) e aperte a tecla.\n" +
                "Show where an item is: hover it (inventory, container or build menu) and press the key.");
            FinderKey = Config.Bind("5. Item Finder", "Key", Key.J,
                "Tecla da busca. Com janela aberta: procura o item sob o mouse. Sem janela: abre a caixa de busca (ou apaga os marcadores).\n" +
                "Search key. With a window open: finds the hovered item. With no window: opens the search box (or clears the markers).");
            FinderSeconds = Config.Bind("5. Item Finder", "MarkerSeconds", 20f,
                "Por quantos segundos os marcadores ficam na tela.\nHow many seconds the markers stay on screen.");
            FinderMaxMarkers = Config.Bind("5. Item Finder", "MaxMarkers", 15,
                "Máximo de baús marcados (os mais próximos primeiro).\nMaximum containers marked (nearest first).");

            StackEnabled = Config.Bind("7. Stacking", "Enabled", true,
                "Empilhar itens iguais num mesmo espaço do inventário (mochila, baús e máquinas).\n" +
                "Stack identical items in one inventory slot (backpack, containers and machines).");
            StackSize = Config.Bind("7. Stacking", "StackSize", 250, new ConfigDescription(
                "Quantos itens iguais cabem em um espaço (até 1000: cada item continua sendo um objeto no save).\n" +
                "How many identical items fit in one slot (up to 1000: every item is still an object in the save).",
                new AcceptableValueRange<int>(1, Pilhas.Stacks.MaxStackSize)));
            StackFontSize = Config.Bind("7. Stacking", "FontSize", 22,
                "Tamanho do número da pilha no inventário.\nSize of the stack number in the inventory.");
            StackMachines = Config.Bind("7. Stacking", "StackMachines", true,
                "Empilhar também nas máquinas: extratores, geradores, colmeias, fazendas, autocrafters, conversores, desintegrador e lixeira.\n" +
                "Also stack in machines: extractors, generators, hives, farms, auto-crafters, converters, disintegrator and trash bin.");
            StackOptimizer = Config.Bind("7. Stacking", "StackOptimizer", true,
                "Empilhar no otimizador. Cada fusível conta, então pilhas multiplicam o efeito dele.\n" +
                "Stack in the optimizer. Every fuse counts, so stacks multiply its effect.");
            StackRockets = Config.Bind("7. Stacking", "StackRockets", true,
                "Empilhar nos foguetes de troca e de troca interplanetária (mais itens por viagem).\n" +
                "Stack in trade and interplanetary exchange rockets (more items per trip).");

            XRayEnabled = Config.Bind("6. Logistics X-Ray", "Enabled", true,
                "Painel com o estado da logística de drones e os problemas encontrados (solo ou anfitrião).\n" +
                "Panel with the drone logistics status and the problems found (single player or host).");
            XRayKey = Config.Bind("6. Logistics X-Ray", "Key", Key.N,
                "Tecla que abre e fecha o painel do Raio-x. Ctrl + esta tecla abre a janela detalhada.\n" +
                "Key that opens and closes the X-Ray panel. Ctrl + this key opens the detailed window.");
            TimelapseEnabled = Config.Bind("9. Timelapse", "Enabled", true,
                "Fotografar a evolução do planeta de um ponto fixo, a cada intervalo de jogo.\n" +
                "Photograph the planet's evolution from a fixed spot at every game-time interval.");
            TimelapseKey = Config.Bind("9. Timelapse", "SetSpotKey", Key.T,
                "Ctrl + esta tecla grava o ponto de vista atual como câmera do timelapse.\n" +
                "Ctrl + this key saves the current point of view as the timelapse camera.");
            TimelapseMinutes = Config.Bind("9. Timelapse", "IntervalMinutes", 5f,
                "Minutos de jogo entre uma foto e outra.\nGame minutes between photos.");
            TimelapseWidth = Config.Bind("9. Timelapse", "Width", 1920, "Largura da foto (até 3840).\nPhoto width (up to 3840).");
            TimelapseHeight = Config.Bind("9. Timelapse", "Height", 1080, "Altura da foto (até 2160).\nPhoto height (up to 2160).");
            DroneRescue = Config.Bind("6. Logistics X-Ray", "DronesReturnItems", true,
                "Quando um drone não acha onde entregar, devolve o item a um baú em vez de destruí-lo (o jogo original destrói).\n" +
                "When a drone finds nowhere to deliver, it returns the item to a container instead of destroying it (the base game destroys it).");
            AimInfoEnabled = Config.Bind("8. Container Tools", "AimInfo", true,
                "Ao mirar num baú, mostrar o conteúdo, o que ele pede e oferece, a prioridade e se é buffer.\n" +
                "When aiming at a container, show its contents, what it demands and supplies, its priority and whether it is a buffer.");
            TimelapseMilestones = Config.Bind("9. Timelapse", "PhotoOnMilestones", true,
                "Tirar também uma foto a cada etapa de terraformação alcançada.\nAlso take a photo at every terraformation stage reached.");
            XRayRoutes = Config.Bind("6. Logistics X-Ray", "ShowDroneRoutes", true,
                "Com o Raio-x ligado, desenhar as rotas das entregas (azul: indo buscar, verde: levando, cinza: esperando drone).\n" +
                "With the X-Ray on, draw delivery routes (blue: going to pick up, green: carrying, gray: waiting for a drone).");

            Text.Init(Path.GetDirectoryName(Info.Location));
            Logistica.XRayHud.SetIconFolder(Path.GetDirectoryName(Info.Location));

            ApplyPatches();
            GameFields.Validate();
            Busca.FinderOverlay.Create();
            Logistica.XRayOverlay.Create();
            KeyHints.Create();
            Terraformacao.NextUnlockHud.Create();
            Sinalizadores.BeaconIconsOverlay.Create();
            Timelapse.Timelapse.Create();
            Core.Progress.Create();
            Core.Net.Create();
            Logistica.Alerts.Create();
            Armazem.AimInfo.Create();
            Log.LogInfo($"{Name} {Version} loaded.");
        }

        /// <summary>
        /// Aplica os patches classe por classe. Se uma atualização do jogo renomear algo que
        /// um patch usa, só aquela função deixa de funcionar (com aviso no log); o resto do
        /// mod continua. Com PatchAll, o primeiro erro interromperia todos os seguintes.
        /// </summary>
        private void ApplyPatches()
        {
            var harmony = new Harmony(Guid);
            int ok = 0;
            var failed = new System.Collections.Generic.List<string>();
            foreach (var type in AccessTools.GetTypesFromAssembly(typeof(Plugin).Assembly))
            {
                if (!type.IsDefined(typeof(HarmonyPatch), false)) continue;
                try
                {
                    harmony.CreateClassProcessor(type).Patch();
                    ok++;
                }
                catch (System.Exception e)
                {
                    failed.Add(type.FullName);
                    string module = ModuleOf(type);
                    if (module != null) BrokenModules.Add(module);
                    if (type.Name == "LoadInventoryPatch") BrokenModules.Add(ModuleSave); // leitura do save: aviso especial
                    Log.LogError($"Patch {type.FullName} failed (game update?). Module '{module ?? "-"}' is off: {e.GetBaseException().Message}");
                }
            }
            PatchFailures = failed;
            Log.LogInfo($"Patches: {ok} applied, {failed.Count} failed." +
                (BrokenModules.Count > 0 ? $" Modules off: {string.Join(", ", BrokenModules)}." : ""));
        }

        /// <summary>
        /// Módulos que só funcionam com todas as peças: se uma falha, o módulo inteiro desliga
        /// (as peças que funcionaram passam a deixar o jogo seguir a regra original).
        /// - Pilhas: capacidade, carga do save, tela, drones e foguetes andam juntos; tela
        ///   empilhada com capacidade original (ou o contrário) seria pior que nada.
        /// - Puxar dos baús: "tem o ingrediente?" e "tirar o ingrediente" andam juntos; só a
        ///   primeira funcionando deixaria construir de graça.
        /// </summary>
        public const string ModuleStacks = "stacks", ModulePull = "pull", ModuleSave = "save";

        internal static readonly System.Collections.Generic.HashSet<string> BrokenModules = new System.Collections.Generic.HashSet<string>();

        internal static bool ModuleOk(string module) => !BrokenModules.Contains(module);

        private static string ModuleOf(System.Type type)
        {
            var outer = type;
            while (outer.DeclaringType != null) outer = outer.DeclaringType;
            if (outer.Namespace == "WardensLogistics.Pilhas") return ModuleStacks;
            if (outer == typeof(Armazem.PullFromContainers)) return ModulePull;
            return null;
        }

        /// <summary>Classes de patch que não puderam ser aplicadas (mostradas em Ajustes).</summary>
        internal static System.Collections.Generic.List<string> PatchFailures = new System.Collections.Generic.List<string>();

        /// <summary>Raio dos baús para construir e craftar.</summary>
        internal static float PullRadius => UnityEngine.Mathf.Max(1f, PullRange.Value);

        /// <summary>Raio dos baús para guardar: uma porcentagem do raio de construção.</summary>
        internal static float StoreRadius => PullRadius * UnityEngine.Mathf.Clamp(StoreRangePercent.Value, 1f, 100f) / 100f;

        internal static void Debug(string message)
        {
            if (DebugLog.Value)
                Log.LogInfo(message);
        }
    }
}
