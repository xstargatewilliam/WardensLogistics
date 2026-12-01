using HarmonyLib;
using WardensLogistics.Armazem;
using WardensLogistics.Busca;
using WardensLogistics.Core;
using SpaceCraft;
using UnityEngine.InputSystem;

namespace WardensLogistics
{
    /// <summary>
    /// Atalhos da suíte, todos num lugar só. Lidos no Update do próprio leitor de
    /// teclado do jogo (mesmo ponto usado pelos mods do aedenthorn).
    /// - Sem janela aberta: guardar nos baús próximos; ligar/desligar "puxar dos baús".
    /// - Com a janela de baú aberta: a mesma tecla deposita no baú aberto.
    /// </summary>
    [HarmonyPatch(typeof(PlayerInputDispatcher), "Update")]
    internal static class InputPatch
    {
        private static void Postfix()
        {
            Trace.Watch();
            QuickStore.Tick();
            var keyboard = Keyboard.current;
            var windows = Managers.GetManager<WindowsHandler>();
            if (keyboard == null || windows == null) return;

            bool storePressed = Plugin.QuickStoreEnabled.Value && Pressed(keyboard, Plugin.QuickStoreKey.Value);
            if (storePressed && Trace.On)
                Plugin.Log.LogInfo($"[Trace] Quick store key | {Trace.State()}");

            bool findPressed = Plugin.FinderEnabled.Value && Pressed(keyboard, Plugin.FinderKey.Value);

            bool ctrl = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
            bool xrayPressed = Plugin.XRayEnabled.Value && Pressed(keyboard, Plugin.XRayKey.Value);

            // Janela detalhada do Raio-x: Ctrl+N abre e fecha (Esc também fecha, pelo jogo).
            bool logistics = Progress.Unlocked(Progress.Feature.Logistics);

            // Tecla própria da Central (padrão C), sem Ctrl/Alt para não brigar com Ctrl+C dos baús.
            bool alt = keyboard.leftAltKey.isPressed || keyboard.rightAltKey.isPressed;
            bool hubPressed = !ctrl && !alt && Pressed(keyboard, Plugin.HubKey.Value);

            if (Logistica.XRayWindow.IsOpen)
            {
                if ((xrayPressed || hubPressed) && !Logistica.XRayWindow.IsCapturingKey) Logistica.XRayWindow.Close();
                return;
            }
            if (!windows.GetHasUiOpen() && ((xrayPressed && ctrl) || (hubPressed && HubKeyFree(keyboard))))
            {
                Logistica.XRayWindow.Open();
                return;
            }

            if (windows.GetHasUiOpen())
            {
                if (findPressed && windows.GetOpenedUi() != DataConfig.UiType.TextInput && windows.GetOpenedUi() != DataConfig.UiType.Chat)
                    ItemFinder.FindHovered(windows.GetOpenedUi());
                if (windows.GetOpenedUi() == DataConfig.UiType.Container)
                {
                    if (storePressed && Plugin.DepositOpenEnabled.Value) DepositIntoOpenContainer(windows);
                    bool copy = ctrl && Pressed(keyboard, Plugin.CopyKey.Value);
                    bool paste = ctrl && Pressed(keyboard, Plugin.PasteKey.Value);
                    bool buffer = !ctrl && Plugin.BufferEnabled.Value && Pressed(keyboard, Plugin.BufferKey.Value);
                    if ((copy || paste || buffer) && !logistics) Progress.NotifyLocked(Progress.Feature.Logistics);
                    else if (copy) ContainerTools.Copy();
                    else if (paste) ContainerTools.Paste();
                    else if (buffer) ContainerTools.ToggleBuffer();
                }
                return;
            }

            ItemFinder.ForgetHover();

            if (storePressed)
                QuickStore.RunNearby();

            if (findPressed)
                ItemFinder.KeyWithoutWindow();

            if (xrayPressed && !ctrl)
            {
                if (logistics) Logistica.XRayOverlay.Toggle();
                else Progress.NotifyLocked(Progress.Feature.Logistics);
            }

            if (ctrl && Plugin.TimelapseEnabled.Value && Pressed(keyboard, Plugin.TimelapseKey.Value))
            {
                bool shift = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
                if (shift) Timelapse.Timelapse.RemoveLastCamera();
                else Timelapse.Timelapse.AddCameraHere();
            }

            if (Pressed(keyboard, Plugin.PullToggleKey.Value))
                PullFromContainers.Toggle();
        }

        private static void DepositIntoOpenContainer(WindowsHandler windows)
        {
            var window = windows.GetWindowViaUiId(DataConfig.UiType.Container) as UiWindowContainer;
            var backpack = Game.Backpack;
            if (window == null || backpack == null) return;
            // Na janela de baú, um lado é a mochila e o outro é o baú.
            QuickStore.RunIntoOpenContainer(window.GetOtherInventory(backpack));
        }

        private static bool _warnedHubKey;

        /// <summary>
        /// A tecla da Central não pode ser uma tecla que o jogo usa (o jogo faria a ação dele e a
        /// Central abriria junto). Confere nas ações ligadas do jogo na hora de usar, porque o
        /// jogador pode remapear as teclas do jogo a qualquer momento.
        /// </summary>
        private static bool HubKeyFree(Keyboard keyboard)
        {
            var control = keyboard[Plugin.HubKey.Value];
            foreach (var action in InputSystem.ListEnabledActions())
                foreach (var c in action.controls)
                    if (c == control)
                    {
                        if (!_warnedHubKey)
                        {
                            _warnedHubKey = true;
                            Plugin.Log.LogWarning($"[Input] Hub key {Plugin.HubKey.Value} is used by the game action '{action.name}'.");
                            Game.Notify(Text.Get("hub.key_taken", Plugin.HubKey.Value, Plugin.XRayKey.Value), null, 10f);
                        }
                        return false;
                    }
            return true;
        }

        private static bool Pressed(Keyboard keyboard, Key key)
        {
            return key != Key.None && keyboard[key].wasPressedThisFrame;
        }
    }
}
