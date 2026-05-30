using System.Collections;
using MelonLoader;
using Il2Cpp;
using UnityEngine;

namespace SpiritValeAutoFarmBot
{
    /// <summary>ตรวจน้ำหนักเต็ม → ปิดฟาร์ม → Settings &gt; General → I'm stuck วาปกลับบ้าน</summary>
    public static class InventoryFullController
    {
        private static float _lastCheck;
        private static float _lastWarpAt = -999f;

        private static bool   _warpInProgress;
        private static bool   _showBanner;
        private static float  _bannerUntil = -999f;
        private static string _bannerText  = "";

        private static readonly string[] StuckWarpKeywords =
        {
            "Take me home",
            "Take me Home",
            "I'm stuck",
            "Im stuck"
        };

        public static bool IsWarpInProgress => _warpInProgress;

        public static bool ShouldDrawBanner =>
            _showBanner
            && Time.time < _bannerUntil
            && !string.IsNullOrEmpty(_bannerText);

        public static string BannerText => _bannerText;

        public static void DismissBanner()
        {
            _showBanner  = false;
            _bannerUntil = -999f;
            _bannerText  = "";
        }

        public static void OnUpdate()
        {
            if (!Config.AutoQuitOnInventoryFull) return;
            if (_warpInProgress) return;
            if (ReconnectController.IsReconnecting || ReconnectController.IsSimulating) return;
            if (!ReconnectController.IsInGameScene) return;
            if (Time.time - _lastWarpAt < Config.InventoryWarpCooldownSec) return;

            if (Time.time - _lastCheck < Config.InventoryWeightCheckSec) return;
            _lastCheck = Time.time;

            if (!TryIsOverweight()) return;

            var farm = AutoFarmController.Instance;
            if (farm == null || !farm.FarmEnabled) return;

            RequestWarpHome();
        }

        public static void RequestWarpHome()
        {
            if (_warpInProgress) return;
            MelonCoroutines.Start(WarpHomeCoroutine());
        }

        private static IEnumerator WarpHomeCoroutine()
        {
            _warpInProgress = true;
            _lastWarpAt     = Time.time;
            _showBanner     = false;
            MenuController.Visible = false;

            MelonLogger.Warning("[Inventory] น้ำหนักเต็ม — ปิด autofarm แล้ววาปกลับบ้าน");

            EnsureAutoFarmOff("กระเป๋าเต็ม");

            yield return null;
            yield return new WaitForSeconds(0.2f);

            yield return OpenSettingsGeneralCoroutine();

            bool clicked = false;
            float clickDeadline = Time.time + Config.InventoryWarpUiTimeoutSec;
            while (Time.time < clickDeadline && !clicked)
            {
                ReconnectController.InvalidateGameUiCache();
                foreach (string kw in StuckWarpKeywords)
                {
                    if (!ReconnectController.TryClickGameUi(kw)) continue;
                    clicked = true;
                    MelonLogger.Msg($"[Inventory] กดปุ่มวาป: {kw}");
                    break;
                }
                if (clicked) break;
                yield return new WaitForSeconds(0.5f);
            }

            if (!clicked)
                MelonLogger.Warning("[Inventory] ไม่เจอปุ่ม I'm stuck — เปิด Settings > General แล้วกดเอง");

            yield return WaitForWarpSettleCoroutine();

            EnsureAutoFarmOff("หลังวาป");

            _bannerText  = Config.InventoryFullAlertMessage;
            _bannerUntil = Time.time + Config.InventoryFullAlertDurationSec;
            _showBanner  = true;
            _warpInProgress = false;

            MelonLogger.Msg("[Inventory] จบขั้นตอนกระเป๋าเต็ม — autofarm ปิดอยู่");
        }

        private static IEnumerator OpenSettingsGeneralCoroutine()
        {
            float deadline = Time.time + Config.InventoryWarpUiTimeoutSec;

            while (Time.time < deadline)
            {
                if (ReconnectController.GameUiTextVisible("General"))
                    yield break;

                ReconnectController.InvalidateGameUiCache();
                if (ReconnectController.TryClickGameUi("Settings")
                    || ReconnectController.TryClickGameUi("Setting"))
                {
                    MelonLogger.Msg("[Inventory] เปิด Settings");
                    yield return new WaitForSeconds(0.6f);
                    continue;
                }

                yield return new WaitForSeconds(0.45f);
            }

            while (Time.time < deadline)
            {
                if (ReconnectController.GameUiTextVisible("General"))
                    yield break;

                if (ReconnectController.TryClickGameUi("General"))
                {
                    MelonLogger.Msg("[Inventory] เปิดแท็บ General");
                    yield return new WaitForSeconds(0.5f);
                    yield break;
                }

                yield return new WaitForSeconds(0.4f);
            }

            if (!ReconnectController.GameUiTextVisible("General"))
                MelonLogger.Warning("[Inventory] ไม่เห็นแท็บ General — ลองกด Settings > General เอง");
        }

        private static IEnumerator WaitForWarpSettleCoroutine()
        {
            float deadline = Time.time + Config.InventoryWarpSettleSec;
            float startAt    = Time.time;

            while (Time.time < deadline)
            {
                yield return new WaitForSeconds(0.5f);

                if (Time.time - startAt < 2f) continue;

                if (!TryIsOverweight())
                {
                    MelonLogger.Msg("[Inventory] วาปเสร็จ (น้ำหนักไม่เกินแล้ว)");
                    yield break;
                }
            }

            MelonLogger.Msg("[Inventory] รอวาปครบเวลา — เช็ค autofarm อีกครั้ง");
        }

        private static void EnsureAutoFarmOff(string reason)
        {
            try
            {
                AutoFarmController.Instance?.EnsureFarmDisabled(reason);
            }
            catch { }

            var farm = AutoFarmController.Instance;
            if (farm != null && farm.FarmEnabled)
            {
                MelonLogger.Warning("[Inventory] autofarm ยังเปิดอยู่ — บังคับปิด");
                farm.EnsureFarmDisabled(reason + " (retry)");
            }
        }

        private static bool TryIsOverweight()
        {
            var player = ReconnectController.FindLocalPlayer();
            if (player == null) return false;

            try { return player.IsOverweight; }
            catch (System.Exception e)
            {
                MelonLogger.Warning($"[Inventory] IsOverweight err: {e.GetType().Name}");
                return false;
            }
        }
    }
}
