using MelonLoader;
using UnityEngine;

namespace SpiritValeAutoFarmBot
{
    /// <summary>
    /// Entry point ของ Payload — ถูก load เข้า memory โดย Loader
    /// ไม่ extend MelonMod เพราะ Loader จะ delegate lifecycle events มาให้
    /// </summary>
    public class RealMod
    {
        private AutoFarmController _controller;
        private MelonLogger.Instance _logger;

        public void Initialize(object loggerObj)
        {
            _logger = loggerObj as MelonLogger.Instance;
            _controller = AutoFarmController.Instance;

            _logger?.Msg($"กด [{Config.MenuKey}] เพื่อ เปิด/ปิด เมนู");
            _logger?.Msg($"กด [{Config.ToggleKey}] เพื่อ เปิด/ปิด auto-farm");
            _logger?.Msg($"กด [{Config.EmergencyStopKey}] เพื่อ หยุดฉุกเฉิน");
            _logger?.Msg($"กด [{Config.MarkPortalKey}] เพื่อ บันทึกตำแหน่งประตูวาป ณ จุดที่ยืน");
            _logger?.Msg($"กด [{Config.DumpSeaUiKey}] ที่หน้า Select Region เพื่อ Dump/ทดสอบ SEA");
            _logger?.Msg($"กด [{Config.SimulateDisconnectKey}] เพื่อทดสอบ Simulate Disconnect");

            SkillProfileStore.Initialize();
        }

        public void OnUpdate()
        {
            _controller?.OnUpdate();
            ESPController.OnUpdate();
            MenuController.OnUpdate();
            ReconnectController.OnUpdate();
            InventoryFullController.OnUpdate();
        }

        public void OnGUI()
        {
            ESPController.OnGUI();
            MenuController.OnGUI();
            if (ReconnectController.ShouldDrawReconnectBanner)
                MenuController.DrawReconnectStatusBanner();
        }

        public void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            _controller?.OnSceneLoading();
            ReconnectController.OnSceneLoading(sceneName);
        }

        public void OnSceneWasInitialized(int buildIndex, string sceneName)
        {
            _controller?.OnSceneReady();
            ReconnectController.OnSceneChanged(sceneName);
        }
    }
}
