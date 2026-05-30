using MelonLoader;

[assembly: MelonInfo(
    typeof(SpiritValeAutoFarmBot.SpiritValeMod),
    "SpiritVale Auto Buff",
    "1.0.0",
    "SpiritValeAutoFarmBot")]

namespace SpiritValeAutoFarmBot
{
    /// <summary>
    /// Direct MelonLoader entry point. Drop the built DLL into the game's Mods folder.
    /// RealMod is kept for older external payload loaders, but this class lets the DLL run by itself.
    /// </summary>
    public sealed class SpiritValeMod : MelonMod
    {
        private AutoFarmController _controller;

        public override void OnInitializeMelon()
        {
            _controller = AutoFarmController.Instance;

            MelonLogger.Msg($"Press [{Config.MenuKey}] to open/close the menu");
            MelonLogger.Msg($"Press [{Config.ToggleKey}] to start/stop auto mode");
            MelonLogger.Msg($"Press [{Config.EmergencyStopKey}] for emergency stop");
            MelonLogger.Msg($"Press [{Config.MarkPortalKey}] to save the current portal position");
            MelonLogger.Msg($"Press [{Config.DumpSeaUiKey}] on Select Region to dump/test SEA UI");
            MelonLogger.Msg($"Press [{Config.SimulateDisconnectKey}] to test simulated disconnect");

            SkillProfileStore.Initialize();
        }

        public override void OnUpdate()
        {
            _controller?.OnUpdate();
            ESPController.OnUpdate();
            MenuController.OnUpdate();
            if (Config.AutoReconnect || ReconnectController.IsReconnectFlowActive)
                ReconnectController.OnUpdate();
            if (Config.AutoQuitOnInventoryFull || InventoryFullController.IsWarpInProgress)
                InventoryFullController.OnUpdate();
            LocalDisplayNameMasker.OnUpdate();
        }

        public override void OnLateUpdate()
        {
            LocalDisplayNameMasker.OnLateUpdate();
        }

        public override void OnGUI()
        {
            ESPController.OnGUI();
            MenuController.OnGUI();
            if (ReconnectController.ShouldDrawReconnectBanner)
                MenuController.DrawReconnectStatusBanner();
        }

        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            _controller?.OnSceneLoading();
            ReconnectController.OnSceneLoading(sceneName);
        }

        public override void OnSceneWasInitialized(int buildIndex, string sceneName)
        {
            _controller?.OnSceneReady();
            ReconnectController.OnSceneChanged(sceneName);
        }
    }
}
