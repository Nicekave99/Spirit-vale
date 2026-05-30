using System;
using System.Collections;
using System.Collections.Generic;
using Il2Cpp;
using Il2CppFishNet;
using Il2CppFishNet.Connection;
using Il2CppTMPro;
using MelonLoader;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UObject = UnityEngine.Object;

namespace SpiritValeAutoFarmBot
{
    /// <summary>
    /// สองหน้าที่:
    ///   1) LobbyTracker — จับ click ของผู้ใช้ใน lobby screens และบันทึก region/server/character
    ///   2) ReconnectFlow — เมื่อ disconnect ให้คลิกผ่านขั้นตอนโดยใช้ค่าที่จำไว้
    /// </summary>
    public class ReconnectController
    {
        // ── ค่าล่าสุดที่ผู้ใช้เลือก (จำไว้สำหรับ reconnect) ─────
        public static string LastRegionLabel   = "";
        public static string LastServerName    = "";
        public static string LastCharacterName = "";

        // ── Region ที่จะลอง (ตามลำดับ priority) ────────────────
        private static readonly string[] PreferredRegions = {
            "South East Asia (SEA)",
            "Oceania (OCE)"
        };

        /// <summary>คำบอกว่ามีแถว region จริง (ไม่รวมหัวข้อ Select Region ที่ว่างได้)</summary>
        private static readonly string[] RegionRowKeywords =
        {
            "South East Asia", "(SEA)", "Oceania", "(OCE)",
            "Europe (EU)", "North America", "South America"
        };

        // ── state ────────────────────────────────────────────────
        private static bool   _inGame        = false;
        private static bool   _reconnecting  = false;
        private static bool   _tracking      = false;
        private static bool   _simulatingDisconnect;
        private static bool   _simulateOrchestrates;   // simulate ควบคุม reconnect เอง — กัน OnSceneChanged ซ้ำ
        private static bool   _resumeFarmAfterReconnect;
        private static bool   _wasNetworkConnected;
        /// <summary>เคยเข้าเกมจริง (มี local player) — กัน reconnect ตอน login ครั้งแรก</summary>
        private static bool   _hasLiveSession;
        private static float  _lastServerSaveCheck = -999f;
        private static float  _lastCharacterSaveCheck = -999f;

        private const float DisconnectWaitSec      = 8f;
        private const float PostLobbySettleSec     = 1.5f;
        /// <summary>เกมโหลดรายการ Region/Server ช้า (~30 วิ) หลังกด Ok</summary>
        private const float LobbyRegionWaitSec     = 40f;
        private const float LobbyServerWaitSec     = 40f;

        private static readonly string[] ServerRowKeywords =
            { "Astra", "Azure", "Crescent", "Nebula", "Eclipse" };
        private const float LobbyUiPollSec         = 0.5f;

        private static string _activeSceneName = "";

        // cache UI scan — FindObjectsOfType ทั้งฉากทำให้ค้างถ้าเรียกจาก OnGUI
        private static float            _uiCacheTime = -999f;
        private static List<Button>     _cachedButtons = new List<Button>();
        private static List<TMP_Text>   _cachedTmp     = new List<TMP_Text>();
        private const  float            UiCacheTtlSec  = 0.75f;

        // ── สำหรับแสดงในเมนู ─────────────────────────────────────
        private static DateTime? _lastSimulatedDisconnectAt;
        private static DateTime? _lastDisconnectAt;
        private static string    _lastDisconnectSource = ""; // "simulated" | "scene" | "inventory-full"

        // ── แบนเนอร์สถานะ reconnect บนหน้า lobby ─────────────────
        private static string _reconnectBannerText = "";

        /// <summary>กำลังรัน ReconnectFlow อยู่หรือไม่</summary>
        public static bool IsReconnecting => _reconnecting;

        /// <summary>ช่วง simulate/reconnect — หยุดงานหนักที่พึ่ง UI scan</summary>
        public static bool IsReconnectFlowActive =>
            _reconnecting || _simulateOrchestrates || _simulatingDisconnect;

        public static bool IsInGameScene => _inGame;
        public static bool IsInventoryFullExitInProgress => InventoryFullController.IsWarpInProgress;
        public static bool ShouldDrawInventoryFullBanner => InventoryFullController.ShouldDrawBanner;
        public static string InventoryFullBannerText => InventoryFullController.BannerText;

        /// <summary>แสดงแบนเนอร์ตอน reconnect — ไม่ใช้ IsLiveInGameSession (scene ยังเป็น Game ตอนอยู่ lobby)</summary>
        public static bool ShouldDrawReconnectBanner =>
            !string.IsNullOrEmpty(_reconnectBannerText)
            && (_reconnecting || _simulateOrchestrates || _simulatingDisconnect);

        public static string ReconnectBannerText => _reconnectBannerText;

        private static void SetReconnectBanner(string text)
        {
            _reconnectBannerText = text ?? "";
        }

        private static void ClearReconnectBanner() => _reconnectBannerText = "";

        /// <summary>ปิดแบนเนอร์แจ้งกระเป๋าเต็ม (กากบาท)</summary>
        public static void DismissInventoryFullBanner()
            => InventoryFullController.DismissBanner();

        /// <summary>กำลังจำลอง disconnect (delay ก่อน reconnect)</summary>
        public static bool IsSimulating => _simulatingDisconnect;

        /// <summary>อยู่ใน scene Game หรือไม่</summary>
        public static bool InGame => _inGame;

        /// <summary>ข้อความสถานะสั้น ๆ สำหรับเมนู</summary>
        public static string StatusLabel
        {
            get
            {
                if (_simulatingDisconnect) return "Simulating...";
                if (_reconnecting)         return "Reconnecting...";
                if (IsNetworkConnected())  return "Connected";
                return "Disconnected";
            }
        }

        public static string LastSimulatedDisconnectText =>
            _lastSimulatedDisconnectAt.HasValue
                ? _lastSimulatedDisconnectAt.Value.ToString("HH:mm:ss")
                : "—";

        public static string LastDisconnectText =>
            _lastDisconnectAt.HasValue
                ? $"{_lastDisconnectAt.Value:HH:mm:ss} ({_lastDisconnectSource})"
                : "—";

        // ── Lobby Tracker state ──────────────────────────────────
        // 0=รอ, 1=รอ region, 2=รอ server, 3=รอ character
        private static int _lobbyState = 0;

        // ── ปุ่ม "system" ที่ไม่นับเป็น region/server/character ─
        private static readonly HashSet<string> SystemBtnKeywords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "ok", "connect", "play character", "play", "back", "cancel", "confirm",
            "create character", "delete character", "close", "×", "x"
        };

        // ══════════════════════════════════════════════════════════
        //  เรียกจาก MelonMod lifecycle
        // ══════════════════════════════════════════════════════════

        /// <summary>เรียกตอน scene เริ่มโหลด — อัปเดต InGame เร็วกว่า Initialized</summary>
        public static void OnSceneLoading(string sceneName)
        {
            UpdateInGameFromScene(sceneName);
            MelonLogger.Msg($"[Reconnect] Scene loading: '{sceneName}' (InGame={_inGame})");
        }

        public static void OnSceneChanged(string sceneName)
        {
            UpdateInGameFromScene(sceneName);
            MelonLogger.Msg($"[Reconnect] Scene พร้อม: '{sceneName}' — net={IsNetworkConnected()} inGame={_inGame}");

            if (_inGame && IsLiveInGameSession())
            {
                _reconnecting        = false;
                _tracking            = false;
                _lobbyState          = 0;
                _wasNetworkConnected = true;
                _hasLiveSession      = true;
                DismissInventoryFullBanner();
                TryResumeAutoFarmAfterReconnect();
                return;
            }

            // ไม่ start tracker อัตโนมัติตอนเปิดเกม — รอ disconnect / simulate เท่านั้น
        }

        /// <summary>เรียกจาก OnUpdate ของ MelonMod (ทุก frame)</summary>
        public static void OnUpdate()
        {
            if (Input.GetKeyDown(Config.DumpSeaUiKey) && !_reconnecting && !IsSimulating)
                DumpLobbyUiForSea();

            if (Input.GetKeyDown(Config.SimulateDisconnectKey) && !_reconnecting && !IsSimulating)
            {
                MelonLogger.Msg("[Reconnect] F11 — Simulate disconnect");
                SimulateDisconnect();
            }

            RefreshSceneState();
            bool netUp = IsNetworkConnected();

            if (_inGame && IsLiveInGameSession())
            {
                _hasLiveSession = true;
                if (Time.time - _lastServerSaveCheck >= 5f)
                {
                    _lastServerSaveCheck = Time.time;
                    TrySaveCurrentServer();
                }
                if (Time.time - _lastCharacterSaveCheck >= 5f)
                {
                    _lastCharacterSaveCheck = Time.time;
                    TrySaveCurrentCharacter();
                }
                _wasNetworkConnected = true;
                return;
            }

            // หลุดจาก session จริงเท่านั้น (ไม่ใช่ตอน login ครั้งแรกที่ยังไม่เคยเข้าเกม)
            if (_hasLiveSession && _wasNetworkConnected && !netUp
                && !_reconnecting && !_simulateOrchestrates
                && (ButtonExists("Ok") || ButtonExists("OK") || !IsNetworkConnected()))
            {
                _lastDisconnectAt      = DateTime.Now;
                _lastDisconnectSource  = "network";
                MelonLogger.Msg("[Reconnect] Network disconnected หลังเข้าเกม — พร้อม reconnect");
                EnsureLobbyTracker();
                TryStartReconnectFlow("network-drop");
            }

            if (_inGame && netUp)
                _wasNetworkConnected = true;
            else if (!_inGame || !netUp)
                _wasNetworkConnected = false;

            if (_reconnecting) return;
            TrackMouseClick();
        }

        private static void EnsureLobbyTracker()
        {
            if (_tracking) return;
            _tracking = true;
            MelonCoroutines.Start(LobbyTracker());
        }

        // ══════════════════════════════════════════════════════════
        //  Simulate disconnect — บังคับออกจาก Game จริง (QuitCharacter_C)
        // ══════════════════════════════════════════════════════════

        /// <summary>
        /// ทดสอบ reconnect: เรียก QuitCharacter_C() ให้ออกจาก Game จริง แล้วรัน ReconnectFlow
        /// ถ้ามี reconnect ค้างอยู่จะยกเลิกและเริ่ม simulate ใหม่ได้
        /// </summary>
        public static void SimulateDisconnect()
        {
            if (_simulatingDisconnect)
            {
                MelonLogger.Warning("[Reconnect] กำลัง simulate อยู่แล้ว — รอให้จบก่อน");
                return;
            }

            if (_reconnecting)
            {
                MelonLogger.Msg("[Reconnect] ยกเลิก reconnect ที่ค้างอยู่ — เริ่ม simulate ใหม่");
                _reconnecting = false;
                ClearReconnectBanner();
            }

            MenuController.Visible = false;
            MelonCoroutines.Start(SimulateDisconnectCoroutine());
        }

        private static IEnumerator SimulateDisconnectCoroutine()
        {
            // ปิดเมนู + รอ 1 frame — อย่าให้ OnGUI ค้างคู่กับ StopConnection
            MenuController.Visible = false;
            yield return null;
            yield return new WaitForSeconds(0.15f);

            _simulatingDisconnect   = true;
            _simulateOrchestrates   = true;
            SetReconnectBanner("กำลัง simulate หลุดการเชื่อมต่อ...");
            InvalidateUiCache();
            _lastSimulatedDisconnectAt = DateTime.Now;
            _lastDisconnectAt       = DateTime.Now;
            _lastDisconnectSource   = "simulated";

            MelonLogger.Msg("[Reconnect] === Simulate disconnect START ===");
            MelonLogger.Msg($"[Reconnect] ก่อนออก: InGame={_inGame}, Region='{LastRegionLabel}', Server='{LastServerName}', Char='{LastCharacterName}'");

            TrySaveCurrentServer();
            TrySaveCurrentCharacter();

            // ไม่ Emergency Stop — คงสถานะฟาร์มไว้ แล้วเปิดต่อหลัง reconnect เข้าแมพ

            yield return ForceDisconnectCoroutine(DisconnectWaitSec);

            _simulatingDisconnect = false;

            if (!IsReadyForReconnect())
            {
                ClearReconnectBanner();
                MelonLogger.Error("[Reconnect] Simulate ล้มเหลว — network ยังเชื่อมต่อ / ไม่เจอ popup Ok");
                LogWorldState("simulate failed");
                _simulateOrchestrates = false;
                yield break;
            }

            _wasNetworkConnected = false;
            EnsureLobbyTracker();
            MelonLogger.Msg("[Reconnect] Disconnect OK — เริ่ม reconnect (scene อาจยังเป็น Game)");
            yield return new WaitForSeconds(PostLobbySettleSec);

            TryStartReconnectFlow("simulate");
            // _simulateOrchestrates ปิดเมื่อ ReconnectFlow จบ
        }

        // ══════════════════════════════════════════════════════════
        //  Inventory full — ออกไปหน้า Region (ไม่ reconnect)
        // ══════════════════════════════════════════════════════════

        public static void RequestExitForInventoryFull()
            => InventoryFullController.RequestWarpHome();

        /// <summary>เริ่ม ReconnectFlow ถ้า AutoReconnect เปิดและมีข้อมูล lobby ที่บันทึกไว้</summary>
        private static void TryStartReconnectFlow(string reason)
        {
            if (_reconnecting)
            {
                MelonLogger.Msg($"[Reconnect] TryStart ({reason}): มี flow อยู่แล้ว — ข้าม");
                return;
            }

            if (reason == "network-drop" && !_hasLiveSession)
            {
                MelonLogger.Msg("[Reconnect] ข้าม network-drop — ยังไม่เคยเข้าเกม (login ปกติ)");
                return;
            }

            MelonLogger.Msg($"[Reconnect] TryStart ({reason}): AutoReconnect={Config.AutoReconnect}, net={IsNetworkConnected()}, scene='{_activeSceneName}'");

            if (!Config.AutoReconnect)
            {
                MelonLogger.Msg("[Reconnect] AutoReconnect ปิด — ไม่เริ่ม flow");
                _simulateOrchestrates = false;
                return;
            }

            if (string.IsNullOrEmpty(LastRegionLabel) && string.IsNullOrEmpty(LastServerName))
            {
                MelonLogger.Warning("[Reconnect] ยังไม่มี Region/Server — เลือกใน lobby ก่อน หรือรอ HUD บันทึก server");
                _simulateOrchestrates = false;
                return;
            }

            _reconnecting = true;
            SetReconnectBanner("กำลังเริ่ม Reconnect อัตโนมัติ...");
            MelonLogger.Msg("[Reconnect] เริ่ม ReconnectFlow...");
            MelonCoroutines.Start(ReconnectFlow());
        }

        // ══════════════════════════════════════════════════════════
        //  Network / disconnect detection (SpiritVale = scene เดียว "Game")
        // ══════════════════════════════════════════════════════════

        public static PlayerController FindLocalPlayer()
        {
            try
            {
                var all = UObject.FindObjectsOfType<PlayerController>();
                foreach (var p in all)
                {
                    try { if (p != null && p.IsOwner) return p; } catch { }
                }
                if (all.Count > 0) return all[0];
            }
            catch { }
            return null;
        }

        private static void RefreshSceneState()
        {
            try { UpdateInGameFromScene(SceneManager.GetActiveScene().name); }
            catch { }
        }

        /// <summary>FishNet client ยังเชื่อม server อยู่หรือไม่</summary>
        public static bool IsNetworkConnected()
        {
            try
            {
                var cm = InstanceFinder.NetworkManager?.ClientManager;
                if (cm == null) return false;
                if (!cm.Started) return false;
                var conn = cm.Connection;
                return conn != null && conn.IsActive;
            }
            catch { return false; }
        }

        /// <summary>กลับเข้า session ในเกม (เชื่อม net + มี local player)</summary>
        private static bool IsLiveInGameSession()
        {
            if (!IsNetworkConnected()) return false;
            var p = FindLocalPlayer();
            if (p == null) return false;
            try { return p.IsOwner; } catch { return true; }
        }

        /// <summary>พร้อม reconnect: หลุดแล้ว หรือมี popup Ok (disconnect)</summary>
        private static bool IsReadyForReconnect()
        {
            if (!IsNetworkConnected()) return true;
            if (ButtonExists("Ok") || ButtonExists("OK")) return true;
            return false;
        }

        private static void LogWorldState(string tag)
        {
            RefreshSceneState();
            MelonLogger.Msg($"[Reconnect] {tag}: scene='{_activeSceneName}' net={IsNetworkConnected()}");
        }

        private static void InvalidateUiCache() => _uiCacheTime = -999f;

        private static void RefreshUiCache(bool force = false)
        {
            if (!force && Time.time - _uiCacheTime < UiCacheTtlSec) return;
            _uiCacheTime = Time.time;
            _cachedButtons.Clear();
            _cachedTmp.Clear();
            try
            {
                foreach (var b in UObject.FindObjectsOfType<Button>())
                    if (b != null) _cachedButtons.Add(b);
                foreach (var t in UObject.FindObjectsOfType<TMP_Text>())
                    if (t != null) _cachedTmp.Add(t);
            }
            catch { }
        }

        /// <summary>จำลองหลุดเซิร์ฟ — StopConnection ครั้งเดียว แล้วรอ popup/หลุด net</summary>
        private static IEnumerator ForceDisconnectCoroutine(float timeoutSec)
        {
            MelonLogger.Msg("[Reconnect] Forcing disconnect (FishNet StopConnection)...");
            LogWorldState("before");

            if (!IsNetworkConnected())
            {
                MelonLogger.Msg("[Reconnect] ไม่ได้เชื่อม server อยู่แล้ว — ข้าม StopConnection");
                yield break;
            }

            if (!TryStopNetworkConnection())
            {
                MelonLogger.Warning("[Reconnect] StopConnection ไม่สำเร็จ");
                yield break;
            }

            float deadline = Time.time + timeoutSec;
            while (Time.time < deadline)
            {
                if (IsReadyForReconnect())
                {
                    MelonLogger.Msg("[Reconnect] Disconnect OK — network down หรือเจอ popup Ok");
                    LogWorldState("after");
                    yield break;
                }
                yield return new WaitForSeconds(0.5f);
            }

            MelonLogger.Warning($"[Reconnect] รอ disconnect เกิน {timeoutSec:F0}s — ลอง reconnect ต่อไปอยู่ดี");
            LogWorldState("timeout");
        }

        private static bool TryStopNetworkConnection()
        {
            try
            {
                var cm = InstanceFinder.NetworkManager?.ClientManager;
                if (cm == null)
                {
                    MelonLogger.Warning("[Reconnect] ClientManager null");
                    return false;
                }
                cm.StopConnection();
                MelonLogger.Msg("[Reconnect] StopConnection() called");
                return true;
            }
            catch (Exception e)
            {
                MelonLogger.Warning($"[Reconnect] StopConnection error: {e.GetType().Name}: {e.Message}");
                return false;
            }
        }

        private static string CleanName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            int end = raw.Length;
            for (int i = 0; i < raw.Length; i++)
            {
                if (raw[i] == '<' || raw[i] == '\n') { end = i; break; }
            }
            return raw.Substring(0, end).Trim();
        }

        private static void UpdateInGameFromScene(string sceneName)
        {
            _activeSceneName = sceneName ?? "";
            _inGame = _activeSceneName == "Game";
        }

        // ── อ่าน server / character จาก in-game ───────────────────
        public static void TrySaveCurrentCharacter()
        {
            if (!IsNetworkConnected()) return;
            try
            {
                var player = FindLocalPlayer();
                if (player == null) return;
                string name = CleanName(player.DisplayName ?? "");
                if (string.IsNullOrEmpty(name) || name == "?") return;
                if (name == LastCharacterName) return;
                LastCharacterName = name;
                MelonLogger.Msg($"[Reconnect] บันทึก character จากเกม: '{name}'");
            }
            catch { }
        }

        public static void TrySaveCurrentServer()
        {
            if (!IsNetworkConnected()) return;
            try
            {
                var allTexts = UObject.FindObjectsOfType<TMP_Text>();
                foreach (var t in allTexts)
                {
                    try
                    {
                        string txt = t.text ?? "";
                        if (!txt.Contains("Server:")) continue;
                        int idx = txt.IndexOf("Server:", StringComparison.Ordinal);
                        string after = txt.Substring(idx + 7).Trim();
                        int end = after.IndexOf('|');
                        string name = end >= 0 ? after.Substring(0, end).Trim() : after.Trim();
                        if (!string.IsNullOrEmpty(name) && name != LastServerName)
                        {
                            LastServerName = name;
                            MelonLogger.Msg($"[Reconnect] บันทึก server จาก HUD: '{name}'");
                        }
                        return;
                    }
                    catch { }
                }
            }
            catch { }
        }

        // ══════════════════════════════════════════════════════════
        //  Lobby Tracker — จับ click ของผู้ใช้
        // ══════════════════════════════════════════════════════════

        private static IEnumerator LobbyTracker()
        {
            // รอหน้าโหลดก่อน
            yield return new WaitForSeconds(0.5f);

            // ตรวจว่าหน้านี้เป็น popup disconnect หรือเปล่า
            bool hasOkBtn = false;
            for (int i = 0; i < 10 && !hasOkBtn; i++)
            {
                hasOkBtn = ButtonExists("Ok") || ButtonExists("OK");
                if (!hasOkBtn) yield return new WaitForSeconds(0.3f);
            }

            if (hasOkBtn)
            {
                // มี popup → รอให้ผู้ใช้กด Ok หรือ reconnect flow กด Ok
                _lobbyState = 0;
                MelonLogger.Msg("[LobbyTracker] เจอ popup Ok — รอ dismiss แล้วจะเริ่ม track region");
                // รอให้ปุ่ม Ok หายไป
                while (ButtonExists("Ok") || ButtonExists("OK"))
                    yield return new WaitForSeconds(0.3f);
                _lobbyState = 1;
                MelonLogger.Msg("[LobbyTracker] popup หายแล้ว — รอ click Region");
            }
            else
            {
                // เข้าหน้า lobby โดยตรง (เปิดเกมครั้งแรก)
                _lobbyState = 1;
            }

            _tracking = false;
        }

        /// <summary>จับ left-click ของผู้ใช้แล้วบันทึก region/server/character</summary>
        private static void TrackMouseClick()
        {
            if (!Input.GetMouseButtonDown(0)) return;
            if (_lobbyState == 0) return;

            string clicked = GetButtonUnderMouse();
            if (string.IsNullOrEmpty(clicked)) return;

            // กรอง system buttons ออก
            bool isSystem = false;
            foreach (var kw in SystemBtnKeywords)
                if (clicked.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0) { isSystem = true; break; }

            if (isSystem)
            {
                // ถ้ากด Connect → รอ character screen
                if (clicked.Equals("Connect", StringComparison.OrdinalIgnoreCase))
                    _lobbyState = 3;
                return;
            }

            switch (_lobbyState)
            {
                case 1:
                    LastRegionLabel = clicked;
                    MelonLogger.Msg($"[LobbyTracker] บันทึก Region: '{clicked}'");
                    _lobbyState = 2;
                    break;
                case 2:
                    LastServerName = clicked;
                    MelonLogger.Msg($"[LobbyTracker] บันทึก Server: '{clicked}'");
                    // หลังจากเลือก server รอกด Connect ต่อ
                    break;
                case 3:
                    LastCharacterName = clicked;
                    MelonLogger.Msg($"[LobbyTracker] บันทึก Character: '{clicked}'");
                    _lobbyState = 0;
                    break;
            }
        }

        // ══════════════════════════════════════════════════════════
        //  ReconnectFlow — กดปุ่มอัตโนมัติ วน region/server จนสำเร็จ
        // ══════════════════════════════════════════════════════════

        private static IEnumerator ReconnectFlow()
        {
            MenuController.Visible = false;
            yield return null;

            MelonLogger.Msg("[Reconnect] === ReconnectFlow START ===");
            MelonLogger.Msg($"[Reconnect] Region='{LastRegionLabel}' Server='{LastServerName}' Char='{LastCharacterName}'");
            SetReconnectBanner("Reconnect — กำลังเตรียม lobby...");

            if (IsNetworkConnected())
            {
                MelonLogger.Msg("[Reconnect] ยังเชื่อม server — ข้าม (ควร disconnect ก่อน)");
            }

            yield return new WaitForSeconds(0.5f);

            // ── Step 1: กด Ok ที่ popup (disconnect/error) ────────
            SetReconnectBanner("ปิด popup หลุดการเชื่อมต่อ...");
            MelonLogger.Msg("[Reconnect] Step 1: รอ Ok popup...");
            yield return WaitAndClickOk(20f);
            MelonLogger.Msg("[Reconnect] popup dismissed");
            _lobbyState = 1;

            // หลัง Ok รอ UI lobby สลับหน้า (เกมโหลด region ~1–30 วิ)
            yield return new WaitForSeconds(2.5f);
            InvalidateUiCache();

            // ── Step 2: รอ UI Region โหลด (เกม delay ~30 วิ) ───────
            SetReconnectBanner("รอรายการ Region โหลด...\n(ปกติ 10–30 วิ อย่าคลิก lobby)");
            yield return WaitForRegionListCoroutine(LobbyRegionWaitSec);
            InvalidateUiCache();
            RefreshUiCache(true);

            // ── Step 3: วน Region → Server จนเชื่อมต่อสำเร็จ ───────
            bool connected = false;

            var regionOrder = new List<string>();
            if (!string.IsNullOrEmpty(LastRegionLabel)) regionOrder.Add(LastRegionLabel);
            foreach (var r in PreferredRegions)
                if (!regionOrder.Contains(r)) regionOrder.Add(r);

            foreach (string region in regionOrder)
            {
                if (IsLiveInGameSession()) { connected = true; break; }

                MelonLogger.Msg($"[Reconnect] ลอง Region: '{region}'");
                SetReconnectBanner($"เลือก Region: {region}\nรอรายการ Server...");
                yield return SelectRegionAndLoadServersCoroutine(region);
                if (!IsServerListReady())
                {
                    MelonLogger.Msg($"[Reconnect] โหลด server ของ '{region}' ไม่สำเร็จ — ข้าม");
                    ClickButtonByText("Back");
                    yield return new WaitForSeconds(0.8f);
                    continue;
                }
                _lobbyState = 2;

                var servers = GetAllServerButtons();
                if (servers.Count == 0)
                {
                    MelonLogger.Msg("[Reconnect] ไม่เจอ server ในหน้านี้");
                    // กด Back แล้วลอง region ถัดไป
                    ClickButtonByText("Back");
                    yield return new WaitForSeconds(1f);
                    continue;
                }

                // เรียงให้ LastServerName มาก่อน
                if (!string.IsNullOrEmpty(LastServerName))
                {
                    int idx = servers.FindIndex(s => s.IndexOf(LastServerName, StringComparison.OrdinalIgnoreCase) >= 0);
                    if (idx > 0) { string tmp = servers[0]; servers[0] = servers[idx]; servers[idx] = tmp; }
                }

                foreach (string server in servers)
                {
                    if (IsLiveInGameSession()) { connected = true; break; }

                    MelonLogger.Msg($"[Reconnect] ลอง Server: '{server}'");
                    SetReconnectBanner($"เชื่อมต่อ Server: {server}\nกด Connect แล้วรอเข้าเกม...");
                    if (!TryClickServer(server) && !ClickLobbyByText(server)) continue;

                    yield return new WaitForSeconds(0.4f);
                    ClickButtonByText("Connect");
                    MelonLogger.Msg($"[Reconnect] กด Connect → รอผล...");
                    _lobbyState = 3;

                    // รอ 12 วิ — ถ้ามี error popup ขึ้นก่อน = ล้มเหลว
                    bool failed = false;
                    for (int w = 0; w < 24 && !IsLiveInGameSession() && !failed; w++)
                    {
                        yield return new WaitForSeconds(0.5f);
                        // ตรวจ error popup (ปุ่ม Ok ปรากฏ = มี error)
                        if (ButtonExists("Ok") || ButtonExists("OK"))
                        {
                            string errMsg = GetAnyPopupText();
                            MelonLogger.Msg($"[Reconnect] Error popup: '{errMsg}' — ลอง server ถัดไป");
                            yield return WaitAndClickOk(5f);
                            failed = true;
                        }
                    }

                    if (IsLiveInGameSession()) { connected = true; break; }
                    if (!failed) MelonLogger.Msg($"[Reconnect] Server '{server}' timeout — ลอง server ถัดไป");

                    yield return new WaitForSeconds(0.5f);
                    // กด Back เพื่อกลับไปหน้า server list หรือ region
                    ClickButtonByText("Back");
                    yield return new WaitForSeconds(1f);

                    if (!ButtonExists("Connect"))
                    {
                        if (!ClickButtonByText(region)) break;
                        yield return WaitForServerListCoroutine(LobbyServerWaitSec);
                    }
                }

                if (connected) break;

                // กลับหน้า region
                ClickButtonByText("Back");
                yield return new WaitForSeconds(1f);
            }

            if (!connected && !IsLiveInGameSession())
            {
                SetReconnectBanner("เข้าเกมไม่สำเร็จ — เลือก Region/Server เอง");
                MelonLogger.Warning("[Reconnect] ลองทุก server แล้ว ยังเข้าเกมไม่ได้ — รอผู้ใช้เลือกเอง");
                FinishReconnectFlow(false);
                yield break;
            }

            // ── Step 4: รอ character select + เลือก character ────
            SetReconnectBanner("เลือกตัวละครและเข้าเกม...");
            MelonLogger.Msg("[Reconnect] Step 4: รอหน้า Character Select...");
            for (int w = 0; w < 30 && !ButtonExists("Play Character"); w++)
                yield return new WaitForSeconds(0.5f);

            if (string.IsNullOrEmpty(LastCharacterName))
            {
                TryDiscoverCharacterFromLobby();
            }

            if (string.IsNullOrEmpty(LastCharacterName))
            {
                MelonLogger.Warning("[Reconnect] ยังไม่มี Character — ลองเลือกปุ่มแรกในหน้า character...");
                TryClickFirstCharacterSlot();
                yield return new WaitForSeconds(0.5f);
            }

            if (string.IsNullOrEmpty(LastCharacterName))
            {
                MelonLogger.Warning("[Reconnect] ยังไม่มี Character ที่บันทึก — รอผู้ใช้เลือกเอง");
                FinishReconnectFlow(false);
                yield break;
            }

            SetReconnectBanner($"เลือกตัวละคร: {LastCharacterName}");
            MelonLogger.Msg($"[Reconnect] Step 4: คลิก Character '{LastCharacterName}'...");
            bool ok4 = false;
            for (int i = 0; i < 40 && !ok4; i++)
            {
                ok4 = ClickButtonByText(LastCharacterName);
                if (!ok4) yield return new WaitForSeconds(0.5f);
            }

            yield return new WaitForSeconds(0.5f);

            bool ok5 = false;
            for (int i = 0; i < 20 && !ok5; i++)
            {
                ok5 = ClickButtonByText("Play Character") || ClickButtonByText("Play");
                if (!ok5) yield return new WaitForSeconds(0.5f);
            }
            if (ok5)
            {
                SetReconnectBanner("โหลดแมพเข้าเกม...");
                MelonLogger.Msg("[Reconnect] กด Play Character แล้ว — กำลังโหลดแมพ...");
            }

            FinishReconnectFlow(ok5 || IsLiveInGameSession());
        }

        private static void FinishReconnectFlow(bool success)
        {
            ClearReconnectBanner();
            _reconnecting          = false;
            _simulateOrchestrates  = false;
            _simulatingDisconnect  = false;
            InvalidateUiCache();
            if (success)
            {
                _wasNetworkConnected = true;
                _resumeFarmAfterReconnect = true;
                MelonLogger.Msg("[Reconnect] === Reconnect completed — รอเข้าแมพแล้วเปิด auto-farm ===");
                MelonCoroutines.Start(WaitAndResumeAutoFarmCoroutine());
            }
            else
            {
                _resumeFarmAfterReconnect = false;
                MelonLogger.Msg("[Reconnect] === ReconnectFlow ended (ไม่สำเร็จ) ===");
            }
        }

        private static IEnumerator WaitAndResumeAutoFarmCoroutine()
        {
            for (int i = 0; i < 120; i++)
            {
                yield return new WaitForSeconds(0.5f);
                if (!_resumeFarmAfterReconnect) yield break;

                RefreshSceneState();
                if (_inGame && IsLiveInGameSession())
                {
                    // รอ 5 วิหลังเข้าเกมก่อนกด buff — ให้ server sync และ player พร้อมก่อน
                    yield return new WaitForSeconds(5f);
                    TryResumeAutoFarmAfterReconnect();
                    yield break;
                }
            }

            _resumeFarmAfterReconnect = false;
        }

        private static void TryResumeAutoFarmAfterReconnect()
        {
            if (!_resumeFarmAfterReconnect) return;
            if (!_inGame || !IsLiveInGameSession()) return;

            _resumeFarmAfterReconnect = false;
            try
            {
                AutoFarmController.Instance?.ResumeFarmAfterReconnect();
            }
            catch (Exception e)
            {
                MelonLogger.Warning($"[Reconnect] Resume auto-farm failed: {e.Message}");
            }
        }

        /// <summary>หา character จากปุ่มในหน้า lobby (ไม่ใช่ system button)</summary>
        private static void TryDiscoverCharacterFromLobby()
        {
            try
            {
                var buttons = UObject.FindObjectsOfType<Button>();
                foreach (var btn in buttons)
                {
                    try
                    {
                        if (btn == null || !btn.interactable) continue;
                        string label = GetButtonLabel(btn);
                        if (string.IsNullOrEmpty(label)) continue;
                        bool isSystem = false;
                        foreach (var kw in SystemBtnKeywords)
                            if (label.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0) { isSystem = true; break; }
                        if (isSystem) continue;
                        if (label.Contains("(") && label.Contains(")")) continue; // region
                        if (label.Length < 2 || label.Length > 32) continue;
                        LastCharacterName = label;
                        MelonLogger.Msg($"[Reconnect] ค้นพบ character จาก lobby UI: '{label}'");
                        return;
                    }
                    catch { }
                }
            }
            catch { }
        }

        private static void TryClickFirstCharacterSlot()
        {
            try
            {
                var buttons = UObject.FindObjectsOfType<Button>();
                foreach (var btn in buttons)
                {
                    try
                    {
                        if (btn == null || !btn.interactable) continue;
                        string label = GetButtonLabel(btn);
                        if (string.IsNullOrEmpty(label)) continue;
                        bool isSystem = false;
                        foreach (var kw in SystemBtnKeywords)
                            if (label.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0) { isSystem = true; break; }
                        if (isSystem) continue;
                        if (label.Contains("(") && label.Contains(")")) continue;
                        btn.onClick.Invoke();
                        LastCharacterName = label;
                        MelonLogger.Msg($"[Reconnect] คลิก character slot แรก: '{label}'");
                        return;
                    }
                    catch { }
                }
            }
            catch { }
        }

        // ── รอ lobby UI โหลด ─────────────────────────────────────

        private static bool IsRegionListReady()
        {
            foreach (var kw in RegionRowKeywords)
                if (IsRegionRowVisibleFresh(kw)) return true;
            if (!string.IsNullOrEmpty(LastRegionLabel) && IsRegionRowVisibleFresh(LastRegionLabel))
                return true;
            foreach (var r in PreferredRegions)
                if (IsRegionRowVisibleFresh(r)) return true;
            return false;
        }

        /// <summary>แถว region ต้อง active + อยู่ใต้ RegionSelectItem (สแกนสด)</summary>
        private static bool IsRegionRowVisibleFresh(string keyword)
        {
            if (string.IsNullOrEmpty(keyword)) return false;
            try
            {
                foreach (var t in UObject.FindObjectsOfType<TMP_Text>())
                {
                    try
                    {
                        if (t == null || !t.gameObject.activeInHierarchy) continue;
                        if (!TextMatches(t.text, keyword)) continue;
                        if (FindRegionSelectItemRoot(t.transform) != null) return true;
                    }
                    catch { }
                }
            }
            catch { }
            return false;
        }

        private static bool IsRegionRowVisible(string keyword)
            => IsRegionRowVisibleFresh(keyword);

        /// <summary>กด Back เฉพาะติดหน้า server ว่าง — ไม่ใช่ตอนยังเห็นรายการ region</summary>
        private static bool ShouldBackFromStuckServerPage()
        {
            if (!LobbyTextExistsActive("Select Server")) return false;
            if (IsServerListReady()) return false;
            if (IsRegionListReady()) return false;
            return true;
        }

        private static IEnumerator WaitForRegionListCoroutine(float timeoutSec)
        {
            MelonLogger.Msg($"[Reconnect] Step 2: รอรายการ Region โหลด (สูงสุด {timeoutSec:F0}s)...");
            float start    = Time.time;
            float deadline = start + timeoutSec;
            int   lastLog  = -1;

            while (Time.time < deadline)
            {
                int elapsed = (int)(Time.time - start);
                SetReconnectBanner(
                    $"รอรายการ Region โหลด... ({elapsed} วิ)\nปกติใช้เวลา 10–30 วิ — อย่าคลิก lobby");

                if (Time.time - start >= 2f && IsRegionListReady())
                {
                    InvalidateUiCache();
                    RefreshUiCache(true);
                    float sec = Time.time - start;
                    SetReconnectBanner($"Region พร้อมแล้ว ({sec:F0} วิ)\nกำลังเลือก Region...");
                    MelonLogger.Msg($"[Reconnect] Region list เห็นแล้ว ({sec:F1}s) — รอ layout คลิกได้...");
                    yield return WaitForRegionRowClickableCoroutine(12f);
                    MelonLogger.Msg($"[Reconnect] Region list พร้อม ({sec:F1}s)");
                    yield break;
                }

                if (elapsed >= 5 && elapsed / 5 != lastLog / 5)
                {
                    lastLog = elapsed;
                    MelonLogger.Msg($"[Reconnect] ยังรอ Region... ({elapsed}s)");
                }

                yield return new WaitForSeconds(LobbyUiPollSec);
            }

            if (!IsRegionListReady())
            {
                SetReconnectBanner("รอ Region นานเกินไป — กำลังลองต่อ...");
                MelonLogger.Warning($"[Reconnect] รอ Region ครบ {timeoutSec:F0}s แล้วยังไม่เห็นรายการ — ลองต่อไป");
                LogLobbyUiSnapshot("region-wait-timeout");
            }
        }

        private static IEnumerator WaitForRegionRowClickableCoroutine(float timeoutSec)
        {
            float deadline = Time.time + timeoutSec;
            while (Time.time < deadline)
            {
                foreach (var r in PreferredRegions)
                {
                    if (TryGetRegionRowScreenPos(r, out _))
                    {
                        yield return new WaitForSeconds(0.2f);
                        yield break;
                    }
                }
                yield return null;
                yield return new WaitForSeconds(0.35f);
            }
            MelonLogger.Warning("[Reconnect] ยังหาพิกัดคลิก region ไม่ได้ — จะลองคลิกตรงที่แถว");
        }

        private static IEnumerator WaitForServerListCoroutine(float timeoutSec)
        {
            MelonLogger.Msg($"[Reconnect] รอรายการ Server โหลด (สูงสุด {timeoutSec:F0}s)...");
            float start    = Time.time;
            float deadline = start + timeoutSec;
            int   lastLog  = -1;

            while (Time.time < deadline)
            {
                TryRefreshServerListOnLogin();

                int elapsed = (int)(Time.time - start);
                SetReconnectBanner($"รอรายการ Server โหลด... ({elapsed} วิ)");

                if (IsServerListReady())
                {
                    var servers = GetAllServerButtons();
                    float sec = Time.time - start;
                    SetReconnectBanner($"Server พร้อม ({servers.Count} รายการ, {sec:F0} วิ)");
                    MelonLogger.Msg($"[Reconnect] Server list พร้อม ({servers.Count} รายการ, {sec:F1}s)");
                    yield break;
                }

                if (elapsed >= 5 && elapsed / 5 != lastLog / 5)
                {
                    lastLog = elapsed;
                    MelonLogger.Msg($"[Reconnect] ยังรอ Server... ({elapsed}s)");
                }

                yield return new WaitForSeconds(LobbyUiPollSec);
            }
        }

        private static bool IsServerListReady()
        {
            if (GetAllServerButtons().Count > 0) return true;
            foreach (var kw in ServerRowKeywords)
                if (LobbyTextExists(kw)) return true;
            if (!string.IsNullOrEmpty(LastServerName) && LobbyTextExists(LastServerName))
                return true;
            return false;
        }

        /// <summary>เลือก region แล้วรอ server — ต้อง Raycast คลิกแถว (SelectRegion อย่างเดียวได้หน้าว่าง)</summary>
        private static IEnumerator SelectRegionAndLoadServersCoroutine(string regionLabel)
        {
            MenuController.Visible = false;
            yield return null;
            yield return new WaitForSeconds(0.2f);

            string display = ResolveRegionDisplayName(regionLabel);
            MelonLogger.Msg($"[Reconnect] เลือก region display='{display}'");

            for (int attempt = 0; attempt < 4; attempt++)
            {
                if (ShouldBackFromStuckServerPage())
                {
                    MelonLogger.Msg($"[Reconnect] ติดหน้า server ว่าง — Back (attempt {attempt + 1})");
                    ClickButtonByText("Back");
                    yield return new WaitForSeconds(1.2f);
                }

                if (!IsRegionListReady())
                {
                    MelonLogger.Msg("[Reconnect] รอ region list ก่อนคลิก...");
                    yield return WaitForRegionListCoroutine(25f);
                }

                yield return WaitForRegionRowClickableCoroutine(8f);

                float deadline = Time.time + 18f;
                while (Time.time < deadline)
                {
                    if (TryClickRegionRowForDisplay(display))
                    {
                        yield return WaitForServerListWithRefreshCoroutine(25f, fetchOnce: true);
                        if (IsServerListReady())
                        {
                            MelonLogger.Msg($"[Reconnect] Server list OK ({GetAllServerButtons().Count})");
                            yield break;
                        }
                    }
                    yield return new WaitForSeconds(0.4f);
                }

                MelonLogger.Warning($"[Reconnect] ยังไม่ได้ server หลัง attempt {attempt + 1}");
            }
        }

        /// <summary>คลิกแถว region — Raycast ถ้ามีพิกัด, ไม่งั้นคลิกตรงที่ GameObject แถว</summary>
        private static bool TryClickRegionRowForDisplay(string display)
        {
            if (string.IsNullOrEmpty(display)) return false;

            if (TryGetRegionRowScreenPos(display, out Vector2 pos))
            {
                MelonLogger.Msg($"[Reconnect] Raycast region @{pos}");
                if (RaycastPointerClickRegionAt(pos, display))
                    return true;
            }

            if (TryGetRegionRowScreenPos("South East Asia", out pos)
                && display.IndexOf("SEA", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                MelonLogger.Msg($"[Reconnect] Raycast region (partial) @{pos}");
                if (RaycastPointerClickRegionAt(pos, display))
                    return true;
            }

            return TryDirectClickRegionRow(display);
        }

        private static bool TryDirectClickRegionRow(string keyword)
        {
            try
            {
                foreach (var tmp in UObject.FindObjectsOfType<TMP_Text>())
                {
                    try
                    {
                        if (tmp == null || !tmp.gameObject.activeInHierarchy) continue;
                        if (!TextMatches(tmp.text, keyword)) continue;
                        var row = FindRegionSelectItemRoot(tmp.transform);
                        if (row == null) continue;

                        ForceUILayout(row);
                        var es = EventSystem.current ?? UObject.FindObjectOfType<EventSystem>();
                        if (es == null) return false;

                        Vector2 pos = GetRectScreenCenter(row.GetComponent<RectTransform>());
                        if (pos.sqrMagnitude < 4f)
                            pos = new Vector2(Screen.width * 0.5f, Screen.height * 0.4f);

                        var ped = new PointerEventData(es)
                        {
                            position   = pos,
                            button     = PointerEventData.InputButton.Left,
                            clickCount = 1,
                            pointerId  = -1
                        };

                        if (ExecuteEvents.ExecuteHierarchy(row.gameObject, ped, ExecuteEvents.pointerClickHandler))
                        {
                            MelonLogger.Msg($"[Reconnect] directClick region '{CleanTmpText(tmp.text)}' @{pos}");
                            return true;
                        }
                    }
                    catch { }
                }
            }
            catch { }
            return false;
        }

        /// <summary>หาพิกัดกลางแถว RegionSelectItem สำหรับ Raycast (สแกนสด ไม่ใช้ cache)</summary>
        private static bool TryGetRegionRowScreenPos(string keyword, out Vector2 screenPos)
        {
            screenPos = Vector2.zero;
            if (string.IsNullOrEmpty(keyword)) return false;

            try
            {
                foreach (var tmp in UObject.FindObjectsOfType<TMP_Text>())
                {
                    try
                    {
                        if (tmp == null || !tmp.gameObject.activeInHierarchy) continue;
                        if (!TextMatches(tmp.text, keyword)) continue;

                        var row = FindRegionSelectItemRoot(tmp.transform);
                        if (row == null) continue;

                        ForceUILayout(row);

                        if (TryGetScreenPosFromRect(tmp.rectTransform, out screenPos)) return true;
                        if (TryGetScreenPosFromRect(row.GetComponent<RectTransform>(), out screenPos)) return true;

                        var cur = row.parent as RectTransform;
                        for (int d = 0; d < 6 && cur != null; d++)
                        {
                            if (TryGetScreenPosFromRect(cur, out screenPos)) return true;
                            cur = cur.parent as RectTransform;
                        }
                    }
                    catch { }
                }
            }
            catch { }
            return false;
        }

        private static bool TryGetScreenPosFromRect(RectTransform rt, out Vector2 screenPos)
        {
            screenPos = Vector2.zero;
            if (rt == null) return false;
            screenPos = GetRectScreenCenter(rt);
            return screenPos.sqrMagnitude >= 4f;
        }

        private static void ForceUILayout(Transform row)
        {
            if (row == null) return;
            try
            {
                var rt = row.GetComponent<RectTransform>();
                if (rt != null)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(rt);
                var layout = row.GetComponentInParent<RectTransform>();
                if (layout != null)
                    LayoutRebuilder.ForceRebuildLayoutImmediate(layout);
            }
            catch { }
        }

        private static bool IsOnEmptyServerPage()
        {
            if (!LobbyTextExistsActive("Select Server")) return false;
            // ยังเห็นแถว region = อยู่หน้าเลือก region ไม่ใช่ server
            if (IsRegionListReady()) return false;
            return !IsServerListReady();
        }

        private static bool LobbyTextExistsActive(string keyword)
        {
            RefreshUiCache();
            try
            {
                foreach (var t in _cachedTmp)
                {
                    try
                    {
                        if (t != null && t.gameObject.activeInHierarchy && TextMatches(t.text, keyword))
                            return true;
                    }
                    catch { }
                }
                foreach (var btn in _cachedButtons)
                {
                    try
                    {
                        if (btn == null || !btn.gameObject.activeInHierarchy) continue;
                        if (TextMatches(GetButtonFullLabel(btn), keyword)) return true;
                    }
                    catch { }
                }
            }
            catch { }
            return false;
        }

        private static IEnumerator WaitForServerListWithRefreshCoroutine(float timeoutSec, bool fetchOnce = false)
        {
            float start    = Time.time;
            float deadline = start + timeoutSec;
            int   lastLog  = -1;
            bool  fetched  = false;

            while (Time.time < deadline)
            {
                TryRefreshServerListOnLogin();
                if (!fetched && fetchOnce)
                {
                    TryInvokeFetchServerList();
                    fetched = true;
                }

                if (IsServerListReady())
                {
                    float sec = Time.time - start;
                    MelonLogger.Msg($"[Reconnect] Server list พร้อม ({GetAllServerButtons().Count}, {sec:F1}s)");
                    yield break;
                }

                int elapsed = (int)(Time.time - start);
                if (elapsed >= 3 && elapsed / 3 != lastLog / 3)
                {
                    lastLog = elapsed;
                    MelonLogger.Msg($"[Reconnect] รอ server list... ({elapsed}s)");
                }

                yield return new WaitForSeconds(LobbyUiPollSec);
            }
        }

        private static string ResolveRegionCode(string regionLabel)
        {
            if (string.IsNullOrEmpty(regionLabel)) return "SEA";
            int p = regionLabel.IndexOf('(');
            int p2 = regionLabel.IndexOf(')');
            if (p >= 0 && p2 > p) return regionLabel.Substring(p + 1, p2 - p - 1).Trim();
            if (regionLabel.IndexOf("Oceania", StringComparison.OrdinalIgnoreCase) >= 0) return "OCE";
            if (regionLabel.IndexOf("South East", StringComparison.OrdinalIgnoreCase) >= 0) return "SEA";
            if (regionLabel.Equals("SEA", StringComparison.OrdinalIgnoreCase)) return "SEA";
            return regionLabel;
        }

        private static string ResolveRegionDisplayName(string regionLabel)
        {
            if (!string.IsNullOrEmpty(regionLabel) && regionLabel.Contains("("))
                return regionLabel;
            if (ResolveRegionCode(regionLabel) == "OCE") return "Oceania (OCE)";
            return "South East Asia (SEA)";
        }

        private static void TryInvokeFetchServerList()
        {
            try { UILogin.FetchServerList(); }
            catch { }
        }

        private static bool TryClickRegion(string region)
        {
            if (RaycastClickRegionRow(region)) return true;
            if (RaycastClickRegionRow(ResolveRegionDisplayName(region))) return true;
            return TryUILoginSelectRegion(ResolveRegionCode(region), requireServersVisible: false);
        }

        private static bool RaycastClickRegionRow(string keyword)
            => TryClickRegionRowForDisplay(keyword);

        private static bool RaycastPointerClickRegionAt(Vector2 screenPos, string logLabel = "")
        {
            try
            {
                var es = EventSystem.current ?? UObject.FindObjectOfType<EventSystem>();
                if (es == null) return false;

                var ped = new PointerEventData(es)
                {
                    position   = screenPos,
                    button     = PointerEventData.InputButton.Left,
                    clickCount = 1,
                    pointerId  = -1
                };

                var hits = new Il2CppSystem.Collections.Generic.List<RaycastResult>();
                es.RaycastAll(ped, hits);
                if (hits.Count == 0)
                {
                    MelonLogger.Msg($"[Reconnect] Raycast '{logLabel}' @{screenPos} hits=0");
                    return false;
                }

                bool clicked = false;
                int regionHits = 0;
                for (int i = 0; i < hits.Count; i++)
                {
                    var go = hits[i].gameObject;
                    if (go == null) continue;
                    if (FindRegionSelectItemRoot(go.transform) == null
                        && go.name.IndexOf("Region", StringComparison.OrdinalIgnoreCase) < 0)
                        continue;

                    regionHits++;
                    if (ExecuteEvents.Execute(go, ped, ExecuteEvents.pointerClickHandler))
                        clicked = true;
                    ExecuteEvents.Execute(go, ped, ExecuteEvents.pointerDownHandler);
                    ExecuteEvents.Execute(go, ped, ExecuteEvents.pointerUpHandler);
                    if (ExecuteEvents.Execute(go, ped, ExecuteEvents.pointerClickHandler))
                        clicked = true;
                }

                MelonLogger.Msg($"[Reconnect] Raycast '{logLabel}' @{screenPos} regionHits={regionHits}/{hits.Count} click={clicked}");
                return regionHits > 0 && clicked;
            }
            catch { return false; }
        }

        private static bool RaycastPointerClickAt(Vector2 screenPos, string logLabel = "")
            => RaycastPointerClickRegionAt(screenPos, logLabel);

        /// <summary>เรียก UILogin.SelectRegion + RefreshServerList (แถว region ไม่มี Unity Button)</summary>
        private static bool TryUILoginSelectRegion(string displayOrKey, bool requireServersVisible = false)
        {
            if (string.IsNullOrEmpty(displayOrKey)) return false;
            bool anySelect = false;
            try
            {
                foreach (var login in UObject.FindObjectsOfType<UILogin>())
                {
                    if (login == null) continue;
                    foreach (var key in BuildRegionSelectKeys(displayOrKey))
                    {
                        try
                        {
                            login.SelectRegion(key);
                            anySelect = true;
                            TryRefreshServerList(login);
                            int n = GetAllServerButtons().Count;
                            MelonLogger.Msg($"[Reconnect] UILogin.SelectRegion('{key}') servers={n}");
                            if (!requireServersVisible || n > 0 || IsServerListReady())
                                return true;
                        }
                        catch { }
                    }
                    TryRefreshServerList(login);
                    if (!requireServersVisible && anySelect) return true;
                    if (IsServerListReady()) return true;
                }
            }
            catch (Exception e)
            {
                MelonLogger.Msg($"[Reconnect] UILogin scan: {e.Message}");
            }
            return !requireServersVisible && anySelect;
        }

        private static void TryRefreshServerListOnLogin()
        {
            try
            {
                foreach (var login in UObject.FindObjectsOfType<UILogin>())
                    if (login != null) TryRefreshServerList(login);
            }
            catch { }
        }

        private static void TryRefreshServerList(UILogin login)
        {
            if (login == null) return;
            try { login.RefreshServerList(); }
            catch { }
        }

        private static bool TryUILoginSelectServer(string serverName)
        {
            if (string.IsNullOrEmpty(serverName)) return false;
            try
            {
                foreach (var login in UObject.FindObjectsOfType<UILogin>())
                {
                    if (login == null) continue;
                    try
                    {
                        login.SelectServer(serverName);
                        MelonLogger.Msg($"[Reconnect] UILogin.SelectServer('{serverName}')");
                        return true;
                    }
                    catch { }
                }
            }
            catch { }
            return false;
        }

        private static bool TryClickServer(string server)
        {
            if (TryUILoginSelectServer(server)) return true;
            return ClickLobbyByText(server);
        }

        /// <summary>ลำดับ key: รหัส region (SEA) ก่อน — ชื่อเต็มเปิดหน้าได้แต่ list ว่าง</summary>
        private static IEnumerable<string> BuildRegionSelectKeys(string displayOrKey)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var list = new List<string>();
            void Add(string s)
            {
                if (string.IsNullOrWhiteSpace(s)) return;
                s = s.Trim();
                if (seen.Add(s)) list.Add(s);
            }

            int p = displayOrKey.IndexOf('(');
            int p2 = displayOrKey.IndexOf(')');
            if (p >= 0 && p2 > p)
                Add(displayOrKey.Substring(p + 1, p2 - p - 1).Trim());

            if (displayOrKey.IndexOf("South East Asia", StringComparison.OrdinalIgnoreCase) >= 0
                || displayOrKey.IndexOf("(SEA)", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                Add("SEA");
                Add("sea");
            }
            if (displayOrKey.IndexOf("Oceania", StringComparison.OrdinalIgnoreCase) >= 0
                || displayOrKey.IndexOf("(OCE)", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                Add("OCE");
                Add("oce");
            }

            try
            {
                foreach (var code in new[] { "SEA", "OCE", "EU", "NA", "SA" })
                {
                    if (displayOrKey.IndexOf(code, StringComparison.OrdinalIgnoreCase) >= 0)
                        Add(code);
                }
            }
            catch { }

            if (p > 0) Add(displayOrKey.Substring(0, p).Trim());
            Add(CleanTmpText(displayOrKey));
            Add(displayOrKey);

            if (displayOrKey.IndexOf("South East Asia", StringComparison.OrdinalIgnoreCase) >= 0)
                Add("South East Asia (SEA)");
            if (displayOrKey.IndexOf("Oceania", StringComparison.OrdinalIgnoreCase) >= 0)
                Add("Oceania (OCE)");

            foreach (var s in list)
                yield return s;
        }

        /// <summary>คลิกแถว RegionSelectItem — Raycast ก่อน แล้ว ExecuteEvents บนลูก</summary>
        private static bool ClickRegionSelectRow(string keyword)
            => RaycastClickRegionRow(keyword) || ClickRegionSelectRowLegacy(keyword);

        private static bool ClickRegionSelectRowLegacy(string keyword)
        {
            if (string.IsNullOrEmpty(keyword)) return false;
            RefreshUiCache(true);
            try
            {
                foreach (var tmp in _cachedTmp)
                {
                    try
                    {
                        if (tmp == null) continue;
                        if (!TextMatches(tmp.text, keyword)) continue;
                        var row = FindRegionSelectItemRoot(tmp.transform);
                        if (row == null) continue;
                        if (SimulatePointerClick(row.gameObject))
                        {
                            MelonLogger.Msg($"[Reconnect] legacyClick RegionSelectItem '{CleanTmpText(tmp.text)}'");
                            return true;
                        }
                    }
                    catch { }
                }
            }
            catch { }
            return false;
        }

        private static Transform FindRegionSelectItemRoot(Transform tr)
        {
            var cur = tr;
            for (int i = 0; i < 16 && cur != null; i++)
            {
                if (cur.name.IndexOf("RegionSelectItem", StringComparison.OrdinalIgnoreCase) >= 0)
                    return cur;
                cur = cur.parent;
            }
            return null;
        }

        private static bool SimulatePointerClick(GameObject go)
        {
            if (go == null) return false;
            if (RaycastPointerClickAt(GetScreenCenter(go), go.name))
                return true;
            try
            {
                var es = EventSystem.current;
                if (es == null)
                    es = UObject.FindObjectOfType<EventSystem>();
                if (es == null) return false;

                var targets = new List<GameObject> { go };
                try
                {
                    foreach (var g in go.GetComponentsInChildren<Graphic>(true))
                    {
                        if (g != null && g.gameObject != null && g.raycastTarget)
                            targets.Add(g.gameObject);
                    }
                }
                catch { }

                foreach (var target in targets)
                {
                    if (target == null) continue;
                    var ped = new PointerEventData(es)
                    {
                        button     = PointerEventData.InputButton.Left,
                        clickCount = 1,
                        pointerId  = 0,
                        position   = GetScreenCenter(target)
                    };

                    if (ExecuteEvents.Execute(target, ped, ExecuteEvents.pointerClickHandler))
                        return true;
                    if (ExecuteEvents.ExecuteHierarchy(target, ped, ExecuteEvents.pointerClickHandler))
                        return true;

                    ExecuteEvents.Execute(target, ped, ExecuteEvents.pointerDownHandler);
                    ExecuteEvents.Execute(target, ped, ExecuteEvents.pointerUpHandler);
                    if (ExecuteEvents.Execute(target, ped, ExecuteEvents.pointerClickHandler))
                        return true;
                }
            }
            catch { }
            return false;
        }

        /// <summary>แปลงจุดกลาง RectTransform เป็นพิกัดหน้าจอ (lobby มักเป็น Overlay — ห้ามแปลงด้วย Camera.main)</summary>
        private static Vector2 GetRectScreenCenter(RectTransform rt)
        {
            if (rt == null) return Vector2.zero;
            try
            {
                Vector3[] corners = new Vector3[4];
                rt.GetWorldCorners(corners);
                Vector3 center = (corners[0] + corners[2]) * 0.5f;

                int onScreen = 0;
                for (int i = 0; i < 4; i++)
                {
                    if (corners[i].x >= 0 && corners[i].x <= Screen.width
                        && corners[i].y >= 0 && corners[i].y <= Screen.height)
                        onScreen++;
                }

                // UI Overlay: มุมอยู่ในจอ → ใช้ค่า GetWorldCorners ตรงๆ (เหมือนตอน Dump ได้ 640,325)
                if (onScreen >= 2)
                    return new Vector2(center.x, center.y);

                // อย่าใช้ Camera.main กับ UI lobby — มักได้พิกัดผิด/0
                if (center.x > 1f || center.y > 1f)
                    return new Vector2(center.x, center.y);
            }
            catch { }
            return Vector2.zero;
        }

        private static Vector2 GetScreenCenter(GameObject go)
            => GetRectScreenCenter(go != null ? go.GetComponent<RectTransform>() : null);

        /// <summary>รอให้มีปุ่ม Ok แล้วกด (timeout วินาที)</summary>
        private static IEnumerator WaitAndClickOk(float timeoutSec)
        {
            float deadline = Time.time + timeoutSec;
            while (Time.time < deadline)
            {
                if (ClickButtonByText("Ok") || ClickButtonByText("OK")) yield break;
                yield return new WaitForSeconds(0.4f);
            }
        }

        /// <summary>ดึงชื่อ server ทั้งหมดที่อยู่ในหน้า server list ปัจจุบัน</summary>
        private static List<string> GetAllServerButtons()
        {
            var result = new List<string>();
            // system labels ที่ไม่ใช่ชื่อ server
            var skipKw = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
                { "connect", "back", "ok", "cancel", "play character", "play", "server", "ping", "players",
                  "select region", "select server" };
            try
            {
                var buttons = UObject.FindObjectsOfType<Button>();
                foreach (var btn in buttons)
                {
                    try
                    {
                        if (btn == null || !btn.interactable) continue;
                        string label = GetButtonLabel(btn);
                        if (string.IsNullOrEmpty(label)) continue;
                        bool skip = false;
                        foreach (var kw in skipKw)
                            if (label.Equals(kw, StringComparison.OrdinalIgnoreCase)) { skip = true; break; }
                        if (skip) continue;
                        // กรอง region buttons ออก (มีวงเล็บ เช่น "Oceania (OCE)")
                        if (label.Contains("(") && label.Contains(")")) continue;
                        if (!result.Contains(label)) result.Add(label);
                    }
                    catch { }
                }
            }
            catch { }

            try
            {
                foreach (var t in UObject.FindObjectsOfType<TMP_Text>())
                {
                    try
                    {
                        string txt = CleanTmpText(t.text ?? "");
                        if (string.IsNullOrEmpty(txt) || txt.Length > 36) continue;
                        if (txt.Contains("(") && txt.Contains(")")) continue;
                        bool skip = false;
                        foreach (var kw in skipKw)
                            if (txt.Equals(kw, StringComparison.OrdinalIgnoreCase)) { skip = true; break; }
                        if (skip) continue;
                        if (!LooksLikeServerName(txt)) continue;
                        if (!result.Contains(txt)) result.Add(txt);
                    }
                    catch { }
                }
            }
            catch { }

            return result;
        }

        private static bool LooksLikeServerName(string txt)
        {
            if (string.IsNullOrEmpty(txt)) return false;
            foreach (var kw in ServerRowKeywords)
                if (txt.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            int space = txt.IndexOf(' ');
            if (space <= 0 || space >= txt.Length - 1) return false;
            for (int i = space + 1; i < txt.Length; i++)
                if (char.IsDigit(txt[i])) return true;
            return false;
        }

        /// <summary>อ่านข้อความจาก popup ปัจจุบัน (TMP_Text ที่ไม่ใช่ปุ่ม)</summary>
        private static string GetAnyPopupText()
        {
            try
            {
                var texts = UObject.FindObjectsOfType<TMP_Text>();
                foreach (var t in texts)
                {
                    try
                    {
                        string txt = t.text ?? "";
                        if (string.IsNullOrEmpty(txt)) continue;
                        if (txt.Equals("Ok", StringComparison.OrdinalIgnoreCase)) continue;
                        if (txt.Length > 5 && txt.Length < 120) return txt.Trim();
                    }
                    catch { }
                }
            }
            catch { }
            return "(unknown)";
        }

        // ══════════════════════════════════════════════════════════
        //  UI Helpers — lobby ใช้ TMP_Text แยกจากปุ่มลูกศร (>)
        // ══════════════════════════════════════════════════════════

        private static string CleanTmpText(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            int end = raw.Length;
            for (int i = 0; i < raw.Length; i++)
            {
                if (raw[i] == '<' || raw[i] == '\n') { end = i; break; }
            }
            string s = raw.Substring(0, end);
            int guard = 0;
            while (s.IndexOf('<') >= 0 && guard++ < 32)
            {
                int a = s.IndexOf('<');
                int b = s.IndexOf('>', a);
                if (b < 0) break;
                s = s.Remove(a, b - a + 1);
            }
            return s.Trim();
        }

        private static bool TextMatches(string text, string keyword)
        {
            if (string.IsNullOrEmpty(keyword)) return false;
            return CleanTmpText(text).IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>มีข้อความบนจอ (ใช้ cache — ไม่สแกนทั้งฉากทุกครั้ง)</summary>
        private static bool LobbyTextExists(string keyword)
        {
            RefreshUiCache();
            try
            {
                foreach (var t in _cachedTmp)
                {
                    try
                    {
                        if (t != null && TextMatches(t.text, keyword)) return true;
                    }
                    catch { }
                }
                foreach (var btn in _cachedButtons)
                {
                    try
                    {
                        if (btn == null) continue;
                        if (TextMatches(GetButtonFullLabel(btn), keyword)) return true;
                    }
                    catch { }
                }
            }
            catch { }
            return false;
        }

        /// <summary>คลิกแถว lobby จากข้อความ — ปุ่มลูกศร, ป้ายรวม TMP, หรือ parent Button</summary>
        private static bool ClickLobbyByText(string keyword)
        {
            if (string.IsNullOrEmpty(keyword)) return false;

            RefreshUiCache(true);

            try
            {
                foreach (var btn in _cachedButtons)
                {
                    try
                    {
                        if (btn == null || !btn.interactable) continue;
                        string label = GetButtonFullLabel(btn);
                        if (!TextMatches(label, keyword)) continue;
                        btn.onClick.Invoke();
                        MelonLogger.Msg($"[Reconnect] คลิก Button '{label}' (ค้นหา: {keyword})");
                        return true;
                    }
                    catch { }
                }
            }
            catch { }

            // 2) ข้อความบนจอ → หา Button แม่ หรือปุ่มลูกศรในแถวเดียวกัน
            try
            {
                foreach (var tmp in _cachedTmp)
                {
                    try
                    {
                        if (tmp == null) continue;
                        if (!TextMatches(tmp.text, keyword)) continue;

                        var tr = tmp.transform;
                        for (int depth = 0; depth < 12 && tr != null; depth++)
                        {
                            var btn = tr.GetComponent<Button>();
                            if (btn != null && btn.interactable)
                            {
                                btn.onClick.Invoke();
                                MelonLogger.Msg($"[Reconnect] คลิกแถว TMP '{CleanTmpText(tmp.text)}' (depth={depth})");
                                return true;
                            }
                            tr = tr.parent;
                        }

                        var rowBtn = FindRowButton(tmp.transform);
                        if (rowBtn != null && rowBtn.interactable)
                        {
                            rowBtn.onClick.Invoke();
                            MelonLogger.Msg($"[Reconnect] คลิก row Button '{GetButtonFullLabel(rowBtn)}' (แถว '{CleanTmpText(tmp.text)}')");
                            return true;
                        }

                        if (TryClickSiblingArrowButton(tmp.transform))
                        {
                            MelonLogger.Msg($"[Reconnect] คลิกลูกศรแถว '{CleanTmpText(tmp.text)}'");
                            return true;
                        }

                        if (ClickRegionSelectRow(keyword))
                            return true;
                    }
                    catch { }
                }
            }
            catch { }

            return false;
        }

        /// <summary>แถว region/server มักมีปุ่ม ">" คู่กับข้อความ</summary>
        private static bool TryClickSiblingArrowButton(Transform textTransform)
        {
            if (textTransform == null || textTransform.parent == null) return false;
            try
            {
                var parent = textTransform.parent;
                for (int i = 0; i < parent.childCount; i++)
                {
                    var child = parent.GetChild(i);
                    if (child == null) continue;
                    var btn = child.GetComponent<Button>();
                    if (btn == null || !btn.interactable) continue;
                    string lbl = GetButtonFullLabel(btn);
                    if (lbl == ">" || lbl.Length <= 2)
                    {
                        btn.onClick.Invoke();
                        return true;
                    }
                }
                var rowBtn = parent.GetComponent<Button>();
                if (rowBtn != null && rowBtn.interactable)
                {
                    rowBtn.onClick.Invoke();
                    return true;
                }
            }
            catch { }
            return false;
        }

        private static string GetButtonFullLabel(Button btn)
        {
            if (btn == null) return "";
            try
            {
                var parts = new List<string>();
                foreach (var tmp in btn.GetComponentsInChildren<TMP_Text>())
                {
                    try
                    {
                        string t = CleanTmpText(tmp.text ?? "");
                        if (!string.IsNullOrEmpty(t) && !parts.Contains(t)) parts.Add(t);
                    }
                    catch { }
                }
                return string.Join(" ", parts);
            }
            catch { return GetButtonLabel(btn); }
        }

        /// <summary>สแกน UI หน้า lobby แล้ว log ค่าจริงของแถว SEA (F10 หรือปุ่มในเมนู)</summary>
        public static void DumpLobbyUiForSea()
        {
            MelonCoroutines.Start(DumpLobbyUiForSeaCoroutine());
        }

        private static IEnumerator DumpLobbyUiForSeaCoroutine()
        {
            MenuController.Visible = false;
            yield return null;
            yield return new WaitForSeconds(0.2f);

            MelonLogger.Msg("[Reconnect] === DUMP lobby UI (SEA / regions) ===");
            InvalidateUiCache();

            int tmpHits = 0;
            try
            {
                foreach (var t in UObject.FindObjectsOfType<TMP_Text>())
                {
                    try
                    {
                        if (t == null) continue;
                        string raw   = t.text ?? "";
                        string clean = CleanTmpText(raw);
                        if (clean.IndexOf("SEA", StringComparison.OrdinalIgnoreCase) < 0
                            && clean.IndexOf("South", StringComparison.OrdinalIgnoreCase) < 0
                            && clean.IndexOf("East Asia", StringComparison.OrdinalIgnoreCase) < 0
                            && clean.IndexOf("Oceania", StringComparison.OrdinalIgnoreCase) < 0
                            && clean.IndexOf("Europe", StringComparison.OrdinalIgnoreCase) < 0)
                            continue;

                        tmpHits++;
                        string path = GetTransformPath(t.transform);
                        MelonLogger.Msg($"[DUMP] TMP: clean='{clean}' | raw='{TruncateForLog(raw, 80)}'");
                        MelonLogger.Msg($"[DUMP]      path={path} active={t.gameObject.activeInHierarchy}");

                        var rowBtn = FindRowButton(t.transform);
                        if (rowBtn != null)
                            MelonLogger.Msg($"[DUMP]      rowButton: interactable={rowBtn.interactable} label='{GetButtonFullLabel(rowBtn)}'");
                        else
                            MelonLogger.Msg("[DUMP]      rowButton: (none)");

                        LogSiblings(t.transform);
                        var row = FindRegionSelectItemRoot(t.transform);
                        if (row != null)
                            LogRowComponents(row);
                    }
                    catch { }
                }
            }
            catch (Exception e) { MelonLogger.Msg($"[DUMP] TMP scan err: {e.Message}"); }

            int btnHits = 0;
            try
            {
                foreach (var btn in UObject.FindObjectsOfType<Button>())
                {
                    try
                    {
                        if (btn == null) continue;
                        string lbl = GetButtonFullLabel(btn);
                        if (lbl.IndexOf("SEA", StringComparison.OrdinalIgnoreCase) < 0
                            && lbl.IndexOf("South", StringComparison.OrdinalIgnoreCase) < 0
                            && lbl != ">"
                            && lbl.IndexOf("OCE", StringComparison.OrdinalIgnoreCase) < 0)
                            continue;

                        btnHits++;
                        MelonLogger.Msg($"[DUMP] Button: label='{lbl}' interactable={btn.interactable} path={GetTransformPath(btn.transform)}");
                    }
                    catch { }
                }
            }
            catch (Exception e) { MelonLogger.Msg($"[DUMP] Button scan err: {e.Message}"); }

            MelonLogger.Msg($"[DUMP] สรุป: TMP ที่เกี่ยวข้อง={tmpHits}, Button ที่เกี่ยวข้อง={btnHits}");

            int loginCount = 0;
            try
            {
                foreach (var login in UObject.FindObjectsOfType<UILogin>())
                {
                    if (login == null) continue;
                    loginCount++;
                    MelonLogger.Msg("[DUMP] UILogin instance found");
                    foreach (var code in new[] { "SEA", "OCE", "EU", "NA", "SA" })
                    {
                        try
                        {
                            string n = UILogin.GetRegionName(code);
                            if (!string.IsNullOrEmpty(n))
                                MelonLogger.Msg($"[DUMP]   GetRegionName('{code}')='{n}'");
                        }
                        catch { }
                    }
                }
            }
            catch (Exception e) { MelonLogger.Msg($"[DUMP] UILogin: {e.Message}"); }
            if (loginCount == 0) MelonLogger.Msg("[DUMP] UILogin: ไม่เจอ instance");

            MelonLogger.Msg("[DUMP] เริ่มทดสอบโหลด SEA (รอสูงสุด 40s)...");
            yield return DumpSeaLoadTestCoroutine();
        }

        private static IEnumerator DumpSeaLoadTestCoroutine()
        {
            yield return SelectRegionAndLoadServersCoroutine("South East Asia (SEA)");
            int n = GetAllServerButtons().Count;
            MelonLogger.Msg($"[DUMP] ผลหลังรอ: servers={n} ready={IsServerListReady()} → {(n > 0 ? "OK" : "FAIL")}");
        }

        private static void LogRowComponents(Transform row)
        {
            try
            {
                foreach (var c in row.GetComponents<Component>())
                {
                    if (c == null) continue;
                    MelonLogger.Msg($"[DUMP]      comp: {c.GetType().Name}");
                }
            }
            catch { }
        }

        private static string TruncateForLog(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Replace("\n", " ").Replace("\r", "");
            return s.Length <= max ? s : s.Substring(0, max) + "...";
        }

        private static string GetTransformPath(Transform tr)
        {
            if (tr == null) return "?";
            var parts = new List<string>();
            var cur = tr;
            for (int i = 0; i < 6 && cur != null; i++)
            {
                parts.Add(cur.name);
                cur = cur.parent;
            }
            return string.Join("/", parts);
        }

        private static Button FindRowButton(Transform tr)
        {
            if (tr == null) return null;
            var cur = tr;
            for (int i = 0; i < 10 && cur != null; i++)
            {
                var btn = cur.GetComponent<Button>();
                if (btn != null) return btn;
                cur = cur.parent;
            }
            return null;
        }

        private static void LogSiblings(Transform tr)
        {
            if (tr?.parent == null) return;
            try
            {
                var parent = tr.parent;
                for (int i = 0; i < parent.childCount && i < 8; i++)
                {
                    var ch = parent.GetChild(i);
                    if (ch == null) continue;
                    var btn = ch.GetComponent<Button>();
                    string extra = btn != null ? $" [Button lbl='{GetButtonFullLabel(btn)}' ia={btn.interactable}]" : "";
                    var tmp = ch.GetComponent<TMP_Text>();
                    if (tmp != null)
                        MelonLogger.Msg($"[DUMP]      sibling[{i}]: TMP='{CleanTmpText(tmp.text)}'{extra}");
                    else if (btn != null)
                        MelonLogger.Msg($"[DUMP]      sibling[{i}]:{extra}");
                }
            }
            catch { }
        }

        private static void LogLobbyUiSnapshot(string tag)
        {
            MelonLogger.Msg($"[Reconnect] UI snapshot ({tag}):");
            int n = 0;
            try
            {
                foreach (var t in UObject.FindObjectsOfType<TMP_Text>())
                {
                    try
                    {
                        string txt = CleanTmpText(t.text ?? "");
                        if (txt.Length < 4) continue;
                        if (txt.IndexOf("Asia", StringComparison.OrdinalIgnoreCase) >= 0
                            || txt.IndexOf("SEA", StringComparison.OrdinalIgnoreCase) >= 0
                            || txt.IndexOf("Server", StringComparison.OrdinalIgnoreCase) >= 0
                            || txt.IndexOf("Azure", StringComparison.OrdinalIgnoreCase) >= 0
                            || txt.IndexOf("Astra", StringComparison.OrdinalIgnoreCase) >= 0)
                        {
                            MelonLogger.Msg($"[Reconnect]   TMP: '{txt}'");
                            if (++n >= 12) break;
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }

        /// <summary>หา Button ใต้เมาส์แล้ว return text ของมัน</summary>
        private static string GetButtonUnderMouse()
        {
            try
            {
                string region = GetRegionRowUnderMouse();
                if (!string.IsNullOrEmpty(region)) return region;

                Vector2 mPos = Input.mousePosition;
                var buttons = UObject.FindObjectsOfType<Button>();
                foreach (var btn in buttons)
                {
                    try
                    {
                        if (btn == null || !btn.interactable) continue;
                        var rt = btn.GetComponent<RectTransform>();
                        if (rt == null) continue;

                        // หา bounding box ของ RectTransform ใน screen space
                        var corners = new Vector3[4];
                        rt.GetWorldCorners(corners);
                        // corners: [0]=bottom-left, [1]=top-left, [2]=top-right, [3]=bottom-right
                        float minX = corners[0].x, maxX = corners[2].x;
                        float minY = corners[0].y, maxY = corners[2].y;
                        if (mPos.x >= minX && mPos.x <= maxX && mPos.y >= minY && mPos.y <= maxY)
                            return GetButtonLabel(btn);
                    }
                    catch { }
                }
            }
            catch { }
            return null;
        }

        /// <summary>แถว RegionSelectItem ไม่มี Button — ใช้ hit-test RectTransform</summary>
        private static string GetRegionRowUnderMouse()
        {
            try
            {
                Vector2 mPos = Input.mousePosition;
                foreach (var tmp in UObject.FindObjectsOfType<TMP_Text>())
                {
                    try
                    {
                        if (tmp == null) continue;
                        string clean = CleanTmpText(tmp.text ?? "");
                        if (string.IsNullOrEmpty(clean) || clean.IndexOf("ms", StringComparison.OrdinalIgnoreCase) >= 0)
                            continue;
                        if (clean.IndexOf("Select", StringComparison.OrdinalIgnoreCase) >= 0)
                            continue;

                        var row = FindRegionSelectItemRoot(tmp.transform);
                        if (row == null) continue;
                        var rt = row.GetComponent<RectTransform>();
                        if (rt == null) continue;

                        var corners = new Vector3[4];
                        rt.GetWorldCorners(corners);
                        if (mPos.x >= corners[0].x && mPos.x <= corners[2].x
                            && mPos.y >= corners[0].y && mPos.y <= corners[2].y)
                            return clean;
                    }
                    catch { }
                }
            }
            catch { }
            return null;
        }

        private static string GetButtonLabel(Button btn)
        {
            string full = GetButtonFullLabel(btn);
            return string.IsNullOrEmpty(full) ? "" : full;
        }

        private static bool ButtonExists(string keyword)
            => LobbyTextExists(keyword);

        private static bool ClickButtonByText(string keyword)
            => ClickLobbyByText(keyword);

        /// <summary>คลิก UI ในเกม/เมนู (Settings, General, I'm stuck ฯลฯ)</summary>
        public static bool TryClickGameUi(string keyword)
            => ClickLobbyByText(keyword);

        public static bool GameUiTextVisible(string keyword)
            => LobbyTextExistsActive(keyword);

        public static void InvalidateGameUiCache()
            => InvalidateUiCache();
    }
}
