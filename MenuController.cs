using System;
using System.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace SpiritValeAutoFarmBot
{
    /// <summary>
    /// In-game overlay menu — กด F6 เพื่อเปิด/ปิด, ลากได้จาก title bar
    /// </summary>
    public static class MenuController
    {
        public static bool Visible = false;

        private static float _wx = 20f, _wy = 60f;
        private const  float WW  = 600f;
        private const  float WH_BASE = 678f;
        private const  float WH_AVOID_EXPANDED_EXTRA = 200f;
        private const  float WH_AVOID_COLLAPSED = 28f;
        private const  float COL_GAP = 12f;

        private static bool _avoidSectionExpanded;
        private static int _avoidScrollIndex;

        // Minion name picker (floating panel)
        private static int  _minionPickerSlot = -1;
        private static readonly List<string> _minionPickerNames = new();

        private static float MenuHeight =>
            WH_BASE + (_avoidSectionExpanded ? WH_AVOID_EXPANDED_EXTRA : WH_AVOID_COLLAPSED);

        private static string _profileNameInput = "default";
        private static int    _profilePickIndex;
        private static bool   _profileUiSynced;

        private static List<string> _avoidNameListCache;
        private static float _avoidNameListCacheTime = -999f;
        private const float AvoidNameListCacheSec = 2f;

        private static bool    _drag;
        private static Vector2 _dragOff;
        private static bool    _initDone;

        // ── Textures (all alpha=1 so they render solidly) ─────────
        private static Texture2D _txWhite;
        private static Texture2D _txBg;       // body background
        private static Texture2D _txTitleBg;  // title bar
        private static Texture2D _txGreen, _txGreenH;
        private static Texture2D _txDark,  _txDarkH;
        private static Texture2D _txRed,   _txRedH;
        private static Texture2D _txCloseN, _txCloseH;
        private static Texture2D _txBuff,    _txBuffH;    // buff toggle active
        private static Texture2D _txMinion,  _txMinionH;  // minion toggle active
        private static Texture2D _txAtk,    _txAtkH;     // attack toggle active
        private static Texture2D _txSmBtn,  _txSmBtnH;   // small +/- buttons
        private static Texture2D _txRowEven, _txRowOdd;  // slot row alternating bg

        // ── Styles (no background — textures drawn manually) ──────
        private static GUIStyle _stTitle;
        private static GUIStyle _stSection;
        private static GUIStyle _stBtnWhite;  // transparent bg, white text
        private static GUIStyle _stStatus;
        private static GUIStyle _stHint;
        private static GUIStyle _stSmallBtn;  // small +/- buttons
        private static GUIStyle _stSlotLabel; // "S0" label
        private static GUIStyle _stTimer;     // countdown timer text
        private static GUIStyle _stLicenseTitle;
        private static GUIStyle _stLicenseHint;
        private static GUIStyle _stReconnectBanner;

        private const float PAD    = 14f;
        private static float ColWidth => (WW - PAD * 2f - COL_GAP) / 2f;
        private static float LeftX  => _wx + PAD;
        private static float RightX => _wx + PAD + ColWidth + COL_GAP;
        private const float BTN_H  = 38f;
        private const float EMRG_H   = 34f;
        private const float TITLE_H     = 34f;
        private const float CLOSE_BTN_SZ = 26f;
        private const float SLOT_GRID_H = 84f;
        private const float SLOT_PAD = 6f;
        private const float SLOT_GRID_GAP = 5f;
        private const float SLOT_GRID_ROW_GAP = 10f;
        private const float SLOT_BTN_H = 22f;
        private const float SLOT_BTN_GAP = 3f;
        private const float SLOT_INNER_ROW_GAP = 5f;
        private const float SLOT_STATUS_ROW_GAP = 5f;
        private const float SLOT_STATUS_H = 16f;
        private const int   SLOTS_PER_ROW = 5;
        private const float SM_BTN_H = 26f;
        private const float AVOID_ROW_H = 28f;

        // สีตัวอักษรบนพื้นดำ — สว่างเท่านั้น (ไม่ใช้เทาเข้ม/ดำ)
        private static readonly Color ColSection = new Color(0.90f, 0.92f, 1.00f);
        private static readonly Color ColHint    = new Color(0.84f, 0.88f, 0.98f);
        private static readonly Color ColOff     = new Color(0.82f, 0.86f, 0.96f);
        private static readonly Color ColSlotOff = new Color(0.80f, 0.84f, 0.94f);
        private static readonly Color ColEmpty   = new Color(0.78f, 0.82f, 0.92f);
        private static readonly Color ColCombat  = new Color(0.86f, 0.90f, 1.00f);

        // ══════════════════════════════════════════════════════════
        //  Lifecycle
        // ══════════════════════════════════════════════════════════

        public static void OnUpdate()
        {
            if (Input.GetKeyDown(Config.MenuKey))
            {
                Visible = !Visible;
                MelonLogger.Msg($"[Menu] {(Visible ? "เปิด" : "ปิด")}");
            }
        }

        public static void OnGUI()
        {
            if (!LicenseValidator.IsLicensed)
            {
                DrawLicenseFailureOverlay();
                return;
            }

            if (ReconnectController.ShouldDrawInventoryFullBanner)
                DrawInventoryFullBanner();

            if (!Visible) return;
            // อย่าวาดเมนูขณะ simulate/reconnect — กัน OnGUI ค้างคู่ FishNet
            if (ReconnectController.IsSimulating || ReconnectController.IsReconnecting)
                return;
            // Unity destroys textures on scene change — re-init if needed
            if (_txBg == null) _initDone = false;
            Init();
            HandleDrag();
            DrawMenu();
        }

        // ══════════════════════════════════════════════════════════
        //  Drag
        // ══════════════════════════════════════════════════════════

        private static Rect CloseButtonRect()
            => new Rect(_wx + WW - CLOSE_BTN_SZ - 6f, _wy + 4f, CLOSE_BTN_SZ, CLOSE_BTN_SZ);

        private static void HandleDrag()
        {
            Event e = Event.current;
            if (e == null) return;

            Rect closeR = CloseButtonRect();

            // ปุ่ม ✕ — อย่าให้ title-bar drag กิน event (เคยกดแล้วไม่ปิด)
            if (e.type == EventType.MouseDown && e.button == 0 && closeR.Contains(e.mousePosition))
            {
                Visible = false;
                _drag = false;
                e.Use();
                return;
            }

            if (e.type == EventType.MouseDown && e.button == 0)
            {
                // ลากได้เฉพาะ title ซ้าย (ไม่รวมโซนปิด)
                float dragW = WW - CLOSE_BTN_SZ - 10f;
                if (dragW > 40f && new Rect(_wx, _wy, dragW, TITLE_H).Contains(e.mousePosition))
                {
                    _drag    = true;
                    _dragOff = e.mousePosition - new Vector2(_wx, _wy);
                    e.Use();
                }
            }
            if (e.type == EventType.MouseDrag && _drag)
            {
                _wx = e.mousePosition.x - _dragOff.x;
                _wy = e.mousePosition.y - _dragOff.y;
                e.Use();
            }
            if (e.type == EventType.MouseUp) _drag = false;
        }

        // ══════════════════════════════════════════════════════════
        //  Draw — bg FIRST, content on top
        // ══════════════════════════════════════════════════════════

        private static void DrawMenu()
        {
            var ctrl    = AutoFarmController.Instance;
            bool farmOn  = ctrl.FarmEnabled;
            bool emergOn = ctrl.IsEmergencyStopped;
            bool espOn   = ESPController.Enabled;

            GUI.color = Color.white;

            float menuH = MenuHeight;
            GUI.DrawTexture(new Rect(_wx, _wy, WW, menuH), _txBg);
            GUI.DrawTexture(new Rect(_wx, _wy, WW, TITLE_H), _txTitleBg);
            DrawBorder(_wx, _wy, WW, menuH, new Color(0.4f, 0.35f, 0.55f, 0.8f), 1f);

            float y = _wy;

            GUI.color = Color.white;
            GUI.Label(new Rect(_wx, y + 5f, WW - 36f, 24f), "⚙  SpiritVale Bot", _stTitle);

            Rect closeR = CloseButtonRect();
            bool hClose = closeR.Contains(MousePos());
            GUI.DrawTexture(closeR, hClose ? _txCloseH : _txCloseN);
            GUI.color = Color.white;
            if (GUI.Button(closeR, "✕", _stBtnWhite))
            {
                Visible = false;
                return;
            }

            float contentY = y + TITLE_H + 10f;
            float leftBottom  = DrawMenuLeftColumn(contentY);
            float rightBottom = DrawMenuRightColumn(contentY, farmOn, emergOn, espOn);
            y = Mathf.Max(leftBottom, rightBottom) + 6f;

            Divider(y); y += 10f;
            y = DrawSkillSlotsSection(y);
            y += 6f;

            Divider(y); y += 10f;
            y = DrawStatusSection(y, farmOn, emergOn, espOn);
            y += 6f;

            Divider(y); y += 8f;

            GUI.color = ColHint;
            GUI.Label(new Rect(_wx, y, WW, 18f),
                      "F6=Menu  F7=ESP  F8=Farm  F9=Stop", _stHint);

            GUI.color = Color.white;

            // วาด minion picker panel ทับบนสุด (ถ้าเปิดอยู่)
            DrawMinionPickerPanel();
        }

        private static float DrawMenuLeftColumn(float y)
        {
            var ctrl = AutoFarmController.Instance;
            float x = LeftX;
            float w = ColWidth;

            GUI.color = ColSection;
            GUI.Label(new Rect(x, y, w, 16f), "FARM CONTROL", _stSection);
            y += 20f;

            bool farmOn = ctrl.FarmEnabled;
            Rect farmR = new Rect(x, y, w, BTN_H);
            bool hFarm = farmR.Contains(MousePos());
            GUI.DrawTexture(farmR, farmOn ? (hFarm ? _txGreenH : _txGreen)
                                          : (hFarm ? _txDarkH  : _txDark));
            GUI.color = Color.white;
            if (GUI.Button(farmR, farmOn ? "● กำลังฟาร์ม  (คลิกเพื่อหยุด)"
                                        : "○ ปิดอยู่  (คลิกเพื่อเริ่ม)", _stBtnWhite))
                ctrl.ToggleFarm();
            y += BTN_H + 6f;

            Rect emergR = new Rect(x, y, w, EMRG_H);
            bool hEmerg = emergR.Contains(MousePos());
            GUI.DrawTexture(emergR, hEmerg ? _txRedH : _txRed);
            GUI.color = Color.white;
            if (GUI.Button(emergR, "⚠  Emergency Stop", _stBtnWhite))
                ctrl.TriggerEmergencyStop();
            y += EMRG_H + 6f;

            bool meleeOn = Config.MeleeClassMode;
            Rect meleeR = new Rect(x, y, w, BTN_H);
            bool hMelee = meleeR.Contains(MousePos());
            GUI.DrawTexture(meleeR, meleeOn ? (hMelee ? _txGreenH : _txGreen)
                                            : (hMelee ? _txDarkH  : _txDark));
            GUI.color = Color.white;
            if (GUI.Button(meleeR, meleeOn ? "● สายตี (บัฟ + ตีธรรมดา)"
                                           : "○ สายตี  OFF", _stBtnWhite))
            {
                Config.MeleeClassMode = !meleeOn;
                if (Config.MeleeClassMode)
                    Config.BuffOnlyMode = false;
                if (Config.MeleeClassMode)
                {
                    SkillProfileStore.NormalizeSlotsForMeleeMode();
                    for (int i = 0; i < Config.MaxSkillSlots; i++)
                        ctrl.ResetBuffTimer(i);
                }
                MelonLogger.Msg($"[AutoFarm] สายตี = {Config.MeleeClassMode}");
                SkillProfileStore.SaveActiveIfNamed();
            }
            y += BTN_H + 4f;
            GUI.color = ColHint;
            GUI.Label(new Rect(x, y, w, 22f),
                meleeOn ? "ไม่ร่ายสกิลใส่มอน — เปิดช่องเป็น BUFF เท่านั้น"
                        : "ปิด = ใช้ช่อง ATK ตามที่ตั้งไว้",
                _stHint);
            y += 24f;

            bool buffOnlyOn = Config.BuffOnlyMode;
            Rect buffOnlyR = new Rect(x, y, w, BTN_H);
            bool hBuffOnly = buffOnlyR.Contains(MousePos());
            GUI.DrawTexture(buffOnlyR, buffOnlyOn ? (hBuffOnly ? _txGreenH : _txGreen)
                                                  : (hBuffOnly ? _txDarkH  : _txDark));
            GUI.color = Color.white;
            if (GUI.Button(buffOnlyR, buffOnlyOn ? "● Buff Only  ON"
                                                 : "○ Buff Only  OFF", _stBtnWhite))
            {
                Config.BuffOnlyMode = !buffOnlyOn;
                if (Config.BuffOnlyMode)
                {
                    Config.MeleeClassMode = false;
                    SkillProfileStore.NormalizeSlotsForBuffOnlyMode();
                    for (int i = 0; i < Config.MaxSkillSlots; i++)
                    {
                        ctrl.ResetBuffTimer(i);
                        ctrl.ResetMinionTimer(i);
                    }
                }
                MelonLogger.Msg($"[AutoFarm] BuffOnlyMode = {Config.BuffOnlyMode}");
                SkillProfileStore.SaveActiveIfNamed();
            }
            y += BTN_H + 4f;
            GUI.color = ColHint;
            GUI.Label(new Rect(x, y, w, 22f),
                buffOnlyOn ? "กดเฉพาะช่อง BUFF ที่เปิดไว้ ไม่เดิน ไม่ตี ไม่เก็บของ"
                           : "เปิดเมื่อต้องการวนบัฟอย่างเดียว",
                _stHint);
            y += 24f;

            bool pinOn = Config.AttackPinMouseForSkills;
            Rect pinR  = new Rect(x, y, w, BTN_H);
            bool hPin  = pinR.Contains(MousePos());
            GUI.DrawTexture(pinR, pinOn ? (hPin ? _txGreenH : _txGreen)
                                        : (hPin ? _txDarkH  : _txDark));
            GUI.color = Color.white;
            if (GUI.Button(pinR, pinOn ? "● Pin Mouse  ON"
                                       : "○ Pin Mouse  OFF", _stBtnWhite))
            {
                Config.AttackPinMouseForSkills = !pinOn;
                MelonLogger.Msg($"[Config] AttackPinMouseForSkills = {Config.AttackPinMouseForSkills}");
                SkillProfileStore.SaveActiveIfNamed();
            }
            y += BTN_H + 4f;
            GUI.color = ColHint;
            GUI.Label(new Rect(x, y, w, 20f),
                pinOn ? "เมาส์เคลื่อนตามสกิลขณะสู้"
                      : "เมาส์อยู่นิ่ง — สกิล 1T อาจช้าลงเล็กน้อย",
                _stHint);
            y += 24f;

            Divider(y); y += 10f;
            y = DrawSummonAvoidSection(x, y, w);
            return y;
        }

        private static float DrawMenuRightColumn(float y, bool farmOn, bool emergOn, bool espOn)
        {
            float x = RightX;
            float w = ColWidth;

            GUI.color = ColSection;
            GUI.Label(new Rect(x, y, w, 16f), "ESP OVERLAY", _stSection);
            y += 20f;

            Rect espR = new Rect(x, y, w, BTN_H);
            bool hEsp = espR.Contains(MousePos());
            GUI.DrawTexture(espR, espOn ? (hEsp ? _txGreenH : _txGreen)
                                        : (hEsp ? _txDarkH  : _txDark));
            GUI.color = Color.white;
            if (GUI.Button(espR, espOn ? "● ESP เปิดอยู่  (คลิกเพื่อปิด)"
                                       : "○ ESP ปิดอยู่  (คลิกเพื่อเปิด)", _stBtnWhite))
            {
                ESPController.Enabled = !ESPController.Enabled;
                MelonLogger.Msg($"[ESP] {(ESPController.Enabled ? "เปิด ✓" : "ปิด")} (via menu)");
            }
            y += BTN_H + 10f;

            Divider(y); y += 10f;

            GUI.color = ColSection;
            GUI.Label(new Rect(x, y, w, 16f), "RECONNECT", _stSection);
            y += 20f;

            bool autoRc = Config.AutoReconnect;
            Rect autoRcR = new Rect(x, y, w, BTN_H);
            bool hAutoRc = autoRcR.Contains(MousePos());
            GUI.DrawTexture(autoRcR, autoRc ? (hAutoRc ? _txGreenH : _txGreen)
                                           : (hAutoRc ? _txDarkH  : _txDark));
            GUI.color = Color.white;
            if (GUI.Button(autoRcR, autoRc ? "● Auto Reconnect  ON"
                                           : "○ Auto Reconnect  OFF", _stBtnWhite))
            {
                Config.AutoReconnect = !Config.AutoReconnect;
                MelonLogger.Msg($"[Reconnect] AutoReconnect = {Config.AutoReconnect}");
            }
            y += BTN_H + 10f;

            Divider(y); y += 10f;
            y = DrawSkillProfilesSection(x, y, w);

            GUI.color = Color.white;
            return y;
        }

        private static float DrawStatusSection(float y, bool farmOn, bool emergOn, bool espOn)
        {
            float x = LeftX;
            float w = WW - PAD * 2f;

            GUI.color = ColSection;
            GUI.Label(new Rect(x, y, w, 16f), "STATUS", _stSection);
            y += 20f;

            float colW = (w - COL_GAP) / 2f;
            float x0 = x;
            float x1 = x + colW + COL_GAP;

            GUI.color = farmOn   ? new Color(0.45f, 1f, 0.65f)
                      : emergOn  ? new Color(1f, 0.55f, 0.55f)
                      :            ColOff;
            string fStat = farmOn ? "กำลังทำงาน" : emergOn ? "Emergency Stop" : "ปิด";
            GUI.Label(new Rect(x0, y, colW, 18f), $"Farm  :  {fStat}", _stStatus);
            GUI.color = espOn ? new Color(0.45f, 1f, 0.65f) : ColOff;
            GUI.Label(new Rect(x1, y, colW, 18f), $"ESP   :  {(espOn ? "เปิด" : "ปิด")}", _stStatus);
            y += 20f;

            string rcStat = ReconnectController.StatusLabel;
            GUI.color = rcStat switch
            {
                "Connected"       => new Color(0.45f, 1f, 0.65f),
                "Reconnecting..."   => new Color(1f, 0.82f, 0.45f),
                "Simulating..."     => new Color(1f, 0.90f, 0.50f),
                _                 => new Color(0.88f, 0.90f, 0.98f)
            };
            GUI.Label(new Rect(x0, y, colW, 18f), $"Reconnect :  {rcStat}", _stStatus);
            GUI.color = Config.AutoReconnect ? new Color(0.45f, 1f, 0.65f) : ColOff;
            GUI.Label(new Rect(x1, y, colW, 18f),
                      $"Auto RC   :  {(Config.AutoReconnect ? "เปิด" : "ปิด")}", _stStatus);
            y += 20f;

            GUI.color = ColHint;
            GUI.Label(new Rect(x0, y, w, 18f),
                      $"Last DC   :  {ReconnectController.LastDisconnectText}", _stStatus);
            y += 20f;

            if (ReconnectController.ShouldDrawInventoryFullBanner)
            {
                GUI.color = new Color(1f, 0.55f, 0.25f);
                GUI.Label(new Rect(x0, y, w, 36f), "!! กระเป๋าเต็ม — ออก lobby แล้ว", _stStatus);
                y += 38f;
            }

            GUI.color = Color.white;
            return y;
        }

        private static float DrawSkillProfilesSection(float x, float y, float w)
        {
            if (!_profileUiSynced)
            {
                _profileUiSynced = true;
                if (!string.IsNullOrEmpty(SkillProfileStore.ActiveProfileName))
                    _profileNameInput = SkillProfileStore.ActiveProfileName;
            }

            if (string.IsNullOrEmpty(_profileNameInput))
                _profileNameInput = "default";

            string profMsg = string.IsNullOrEmpty(SkillProfileStore.LastMessage)
                ? $"Active: {SkillProfileStore.ActiveProfileName}"
                : SkillProfileStore.LastMessage;

            const float profTitleW = 118f;
            GUI.color = ColSection;
            GUI.Label(new Rect(x, y, profTitleW, 16f), "SKILL PROFILES :", _stSection);
            GUI.color = new Color(0.55f, 1f, 0.70f);
            GUI.Label(new Rect(x + profTitleW, y, w - profTitleW, 16f), profMsg, _stStatus);
            y += 20f;

            var profiles = SkillProfileStore.ListProfiles();
            SyncProfilePickIndex(profiles);

            Rect prevR = new Rect(x, y, 32f, SM_BTN_H);
            Rect nextR = new Rect(x + w - 68f, y, 32f, SM_BTN_H);
            Rect newR  = new Rect(x + w - 32f, y, 32f, SM_BTN_H);
            if (profiles.Count > 0)
            {
                if (_profilePickIndex >= profiles.Count) _profilePickIndex = 0;
                if (GUI.Button(prevR, "◀", _stSmallBtn))
                {
                    _profilePickIndex = (_profilePickIndex - 1 + profiles.Count) % profiles.Count;
                    _profileNameInput = profiles[_profilePickIndex];
                }
                GUI.color = new Color(0.96f, 0.97f, 1.00f);
                GUI.Label(new Rect(x + 36f, y + 4f, w - 108f, 20f), _profileNameInput, _stBtnWhite);
                if (GUI.Button(nextR, "▶", _stSmallBtn))
                {
                    _profilePickIndex = (_profilePickIndex + 1) % profiles.Count;
                    _profileNameInput = profiles[_profilePickIndex];
                }
            }
            else
            {
                GUI.color = new Color(0.96f, 0.97f, 1.00f);
                GUI.Label(new Rect(x + 4f, y + 4f, w - 40f, 20f), _profileNameInput, _stBtnWhite);
            }
            GUI.color = Color.white;
            if (GUI.Button(newR, "+", _stSmallBtn))
                _profileNameInput = SkillProfileStore.SuggestNewProfileName();
            y += SM_BTN_H + 6f;

            float pw = (w - 10f) / 3f;
            Rect saveR = new Rect(x, y, pw, SM_BTN_H);
            Rect loadR = new Rect(x + pw + 5f, y, pw, SM_BTN_H);
            Rect delR  = new Rect(x + (pw + 5f) * 2f, y, pw, SM_BTN_H);
            if (GUI.Button(saveR, "Save", _stSmallBtn))
                SkillProfileStore.Save(_profileNameInput);
            if (GUI.Button(loadR, "Load", _stSmallBtn))
            {
                if (SkillProfileStore.Load(_profileNameInput))
                    _profileNameInput = SkillProfileStore.ActiveProfileName;
            }
            if (GUI.Button(delR, "Del", _stSmallBtn))
                SkillProfileStore.Delete(_profileNameInput);
            y += SM_BTN_H + 4f;

            GUI.color = Color.white;
            return y;
        }

        private static float DrawSkillSlotsSection(float y)
        {
            float x = LeftX;
            float fullW = WW - PAD * 2f;
            float slotW = (fullW - SLOT_GRID_GAP * (SLOTS_PER_ROW - 1)) / SLOTS_PER_ROW;
            int rows = Config.MaxSkillSlots / SLOTS_PER_ROW;

            GUI.color = ColSection;
            GUI.Label(new Rect(x, y, fullW, 16f), "SKILL SLOTS", _stSection);
            y += 22f;

            for (int row = 0; row < rows; row++)
            {
                for (int col = 0; col < SLOTS_PER_ROW; col++)
                {
                    int si = row * SLOTS_PER_ROW + col;
                    if (si >= Config.MaxSkillSlots) break;
                    float sx = x + col * (slotW + SLOT_GRID_GAP);
                    DrawSkillSlotCompact(sx, y, slotW, si, (row + col) % 2 == 0);
                }
                y += SLOT_GRID_H;
                if (row < rows - 1) y += SLOT_GRID_ROW_GAP;
            }

            return y + 6f;
        }

        private static void DrawSkillSlotCompact(float slotX, float y, float slotW, int si, bool evenRow)
        {
            var ctrlB = AutoFarmController.Instance;
            bool meleeSlots = Config.MeleeClassMode;
            bool buffOnlySlots = Config.BuffOnlyMode;

            bool enabled = Config.SlotEnabled[si];
            bool isBuff  = Config.IsBuffSlot(si);
            bool isMinion = Config.IsMinionSlot(si);
            bool isAtk   = Config.IsAttackSlot(si);

            float pad = SLOT_PAD;
            float innerX = slotX + pad;
            float innerW = slotW - pad * 2f;

            Texture2D rowTex = evenRow ? _txRowEven : _txRowOdd;
            GUI.DrawTexture(new Rect(slotX, y, slotW, SLOT_GRID_H), rowTex);

            float rowY = y + pad;

            // แถว 1: ปุ่มลัด + ON/OFF
            GUI.color = enabled ? new Color(1f, 0.92f, 0.55f) : ColSlotOff;
            GUI.Label(new Rect(innerX, rowY + 2f, 28f, 18f), $"[{Config.SlotKeyName[si]}]", _stSlotLabel);

            Rect onR = new Rect(slotX + slotW - pad - 30f, rowY, 30f, SLOT_BTN_H);
            bool hOn = onR.Contains(MousePos());
            GUI.DrawTexture(onR, enabled ? (hOn ? _txGreenH : _txGreen) : (hOn ? _txDarkH : _txDark));
            GUI.color = Color.white;
            if (GUI.Button(onR, enabled ? "ON" : "OFF", _stSmallBtn))
            {
                Config.SlotEnabled[si] = !enabled;
                if (Config.SlotEnabled[si] && Config.BuffOnlyMode)
                    Config.SetSlotKind(si, Config.SkillSlotKind.Buff);
                else if (Config.SlotEnabled[si] && Config.MeleeClassMode
                    && Config.SlotKind[si] == Config.SkillSlotKind.Attack)
                    Config.SetSlotKind(si, Config.SkillSlotKind.Buff);
                ctrlB.ResetBuffTimer(si);
                ctrlB.ResetMinionTimer(si);
                SkillProfileStore.SaveActiveIfNamed();
            }

            rowY += SLOT_BTN_H + SLOT_INNER_ROW_GAP;

            if (enabled)
            {
                // แถว 2: ATK / BUFF / MIN
                float bx = innerX;
                int btnCount = buffOnlySlots ? 1 : meleeSlots ? 2 : 3;
                float btnW = (innerW - SLOT_BTN_GAP * (btnCount - 1)) / btnCount;

                if (!meleeSlots && !buffOnlySlots)
                {
                    Rect atkR = new Rect(bx, rowY, btnW, SLOT_BTN_H);
                    bool hAtk = atkR.Contains(MousePos());
                    GUI.DrawTexture(atkR, isAtk ? (hAtk ? _txAtkH : _txAtk) : (hAtk ? _txDarkH : _txDark));
                    GUI.color = Color.white;
                    if (GUI.Button(atkR, "ATK", _stSmallBtn))
                    {
                        Config.SetSlotKind(si, Config.SkillSlotKind.Attack);
                        ctrlB.ResetBuffTimer(si);
                        ctrlB.ResetMinionTimer(si);
                        SkillProfileStore.SaveActiveIfNamed();
                    }
                    bx += btnW + SLOT_BTN_GAP;
                }

                Rect bufR = new Rect(bx, rowY, btnW, SLOT_BTN_H);
                bool hBuf = bufR.Contains(MousePos());
                GUI.DrawTexture(bufR, isBuff ? (hBuf ? _txBuffH : _txBuff) : (hBuf ? _txDarkH : _txDark));
                GUI.color = Color.white;
                if (GUI.Button(bufR, "BUFF", _stSmallBtn))
                {
                    Config.SetSlotKind(si, Config.SkillSlotKind.Buff);
                    ctrlB.ResetBuffTimer(si);
                    ctrlB.ResetMinionTimer(si);
                    SkillProfileStore.SaveActiveIfNamed();
                }
                bx += btnW + SLOT_BTN_GAP;

                if (!buffOnlySlots)
                {
                    Rect minR = new Rect(bx, rowY, btnW, SLOT_BTN_H);
                    bool hMin = minR.Contains(MousePos());
                    GUI.DrawTexture(minR, isMinion ? (hMin ? _txMinionH : _txMinion) : (hMin ? _txDarkH : _txDark));
                    GUI.color = Color.white;
                    if (GUI.Button(minR, "MIN", _stSmallBtn))
                    {
                        Config.SetSlotKind(si, Config.SkillSlotKind.Minion);
                        if (Config.BuffDurationSec[si] > 60f)
                            Config.BuffDurationSec[si] = 15f;
                        ctrlB.ResetBuffTimer(si);
                        ctrlB.ResetMinionTimer(si);

                    // auto-detect ชื่อสกิลจาก slot แล้ว add เข้า avoid ทันที
                    // (ชื่อสกิลเสกมักตรงกับ DisplayName ของมอนที่เสก)
                        string detected = ctrlB.TryReadSkillName(si);
                        if (!string.IsNullOrWhiteSpace(detected))
                        {
                            Config.MinionSlotName[si] = detected;
                            Config.EnsureMinionNameInAvoid(detected);
                            NearbyMonsterCatalog.InvalidateScanCache();
                            InvalidateAvoidNameListCache();
                        }

                        SkillProfileStore.SaveActiveIfNamed();
                    }
                }

                // แถว 3: สถานะ — ต่อจากแถว 2 ด้วย gap ชัดเจน
                float statusY = rowY + SLOT_BTN_H + SLOT_STATUS_ROW_GAP;
                var statusR = new Rect(innerX, statusY, innerW, SLOT_STATUS_H);

                if (isBuff)
                {
                    float rem = ctrlB.GetBuffRemaining(si);
                    GUI.color = rem > 0f ? new Color(0.3f, 0.9f, 1f) : new Color(0.3f, 1f, 0.4f);
                    GUI.Label(statusR, rem > 0f ? "Active" : "Ready!", _stTimer);
                }
                else if (isMinion)
                {
                    string mName = Config.MinionSlotName[si];
                    bool hasName = !string.IsNullOrWhiteSpace(mName);

                    if (!hasName)
                    {
                        // ปุ่ม "⊕ เลือกมอน" — เปิด picker panel เลือกชื่อมอนรอบตัว
                        bool pickerOpen = _minionPickerSlot == si;
                        bool hPick = statusR.Contains(MousePos());
                        GUI.DrawTexture(statusR, pickerOpen ? _txMinionH : (hPick ? _txDarkH : _txDark));
                        GUI.color = pickerOpen ? new Color(0.4f, 1f, 0.7f) : Color.white;
                        if (GUI.Button(statusR, "⊕ เลือกมอน", _stSmallBtn))
                            OpenMinionPicker(si);
                    }
                    else
                    {
                        int want  = Config.MinionDesiredCount[si];
                        int alive = ctrlB.GetMinionAliveCount(si);
                        bool ok   = alive >= want;

                        // ปุ่ม × เล็กๆ ด้านขวา — กดเพื่อล้างชื่อและเลือกใหม่
                        float clearW = 14f;
                        var clearR = new Rect(statusR.x + statusR.width - clearW,
                                              statusR.y, clearW, statusR.height);
                        bool hClear = clearR.Contains(MousePos());
                        GUI.color = hClear ? new Color(1f, 0.4f, 0.4f) : new Color(0.7f, 0.4f, 0.4f);
                        if (GUI.Button(clearR, "×", _stSmallBtn))
                        {
                            Config.MinionSlotName[si] = "";
                            if (_minionPickerSlot == si) _minionPickerSlot = -1;
                            ctrlB.ResetMinionTimer(si);
                            SkillProfileStore.SaveActiveIfNamed();
                        }

                        float contentW = statusR.width - clearW - 2f;
                        float nameH    = statusR.height * 0.48f;
                        var nameR = new Rect(statusR.x, statusR.y, contentW, nameH);
                        var cntR  = new Rect(statusR.x, statusR.y + nameH,
                                             contentW, statusR.height - nameH);

                        GUI.color = new Color(0.75f, 0.95f, 1f);
                        GUI.Label(nameR, TruncateLabel(mName, 14), _stTimer);

                        GUI.color = ok ? new Color(0.3f, 1f, 0.4f) : new Color(1f, 0.55f, 0.2f);
                        GUI.Label(cntR, $"{alive}/{want}", _stTimer);
                    }
                }
                else if (isAtk && !meleeSlots && !buffOnlySlots)
                {
                    bool isSt = Config.AttackStyle[si] == Config.AttackSkillStyle.SingleTarget;
                    float halfW = (innerW - SLOT_BTN_GAP) / 2f;
                    Rect stR = new Rect(innerX, statusY, halfW, SLOT_STATUS_H);
                    Rect aoeR = new Rect(innerX + halfW + SLOT_BTN_GAP, statusY, halfW, SLOT_STATUS_H);
                    GUI.DrawTexture(stR, isSt ? _txAtk : _txDark);
                    GUI.color = Color.white;
                    if (GUI.Button(stR, "1T", _stSmallBtn))
                    {
                        Config.AttackStyle[si] = Config.AttackSkillStyle.SingleTarget;
                        SkillProfileStore.SaveActiveIfNamed();
                    }
                    GUI.DrawTexture(aoeR, !isSt ? _txBuff : _txDark);
                    if (GUI.Button(aoeR, "AOE", _stSmallBtn))
                    {
                        Config.AttackStyle[si] = Config.AttackSkillStyle.AoeGround;
                        SkillProfileStore.SaveActiveIfNamed();
                    }
                }
                else
                {
                    GUI.color = ColHint;
                    GUI.Label(statusR, (meleeSlots || buffOnlySlots) ? "BUFF" : "—", _stTimer);
                }
            }
            else
            {
                GUI.color = ColEmpty;
                GUI.Label(new Rect(innerX, y + (SLOT_GRID_H - 18f) * 0.5f, innerW, 18f), "ว่าง", _stTimer);
            }

            GUI.color = Color.white;
        }

        // ── helpers ───────────────────────────────────────────────

        /// <summary>แจ้ง license ไม่ผ่าน — กลางจอเกม</summary>
        public static void DrawLicenseFailureOverlay()
        {
            if (_txBg == null) Init();

            GUI.color = new Color(0f, 0f, 0f, 0.65f);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), _txWhite);

            const string mainMsg =
                "❌ License key ไม่ถูกต้องหรือยังไม่ได้ผูกเครื่อง\nกรุณาติดต่อผู้พัฒนา";

            float w = 560f;
            float h = string.IsNullOrEmpty(LicenseValidator.LastFailureReason) ? 165f : 185f;
            float x = (Screen.width - w) * 0.5f;
            float y = (Screen.height - h) * 0.5f;
            var panel = new Rect(x, y, w, h);

            GUI.color = new Color(0.10f, 0.02f, 0.04f, 0.98f);
            GUI.DrawTexture(panel, _txWhite);
            DrawBorder(x, y, w, h, new Color(1f, 0.35f, 0.35f, 1f), 2f);

            GUI.color = Color.white;
            GUI.Label(new Rect(x + 16f, y + 18f, w - 32f, 56f), mainMsg, _stLicenseTitle);

            if (!string.IsNullOrEmpty(LicenseValidator.LastFailureReason))
                GUI.Label(new Rect(x + 16f, y + 78f, w - 32f, 36f),
                    LicenseValidator.LastFailureReason, _stLicenseHint);

            GUI.Label(new Rect(x + 12f, y + h - 32f, w - 24f, 22f),
                "วางไฟล์ license.key ในโฟลเดอร์ Mods (ข้าง .dll)", _stLicenseHint);

            GUI.color = Color.white;
        }

        public static void DrawReconnectStatusBanner()
        {
            if (!_initDone || _txWhite == null) Init();

            float w = Mathf.Min(520f, Screen.width - 24f);
            float h = 100f;
            float x = (Screen.width - w) * 0.5f;
            float by = 18f;
            var bg = new Rect(x, by, w, h);

            // พื้นทึบ 2 ชั้น (เหมือนแบนเนอร์กระเป๋าเต็ม) — กันท้องฟ้า lobby ลอด
            GUI.color = new Color(0.04f, 0.06f, 0.12f, 1f);
            GUI.DrawTexture(bg, _txBg != null ? _txBg : _txWhite);
            GUI.color = new Color(0.08f, 0.12f, 0.20f, 1f);
            GUI.DrawTexture(new Rect(x + 2f, by + 2f, w - 4f, h - 4f), _txWhite);
            DrawBorder(x, by, w, h, new Color(0.35f, 0.80f, 1f, 1f), 2f);

            if (_stTitle != null)
            {
                _stTitle.normal.background = null;
                _stTitle.hover.background = null;
                _stTitle.active.background = null;
            }
            if (_stReconnectBanner != null)
            {
                _stReconnectBanner.normal.background = null;
                _stReconnectBanner.hover.background = null;
                _stReconnectBanner.active.background = null;
            }

            GUI.color = new Color(0.85f, 0.95f, 1f);
            GUI.Label(new Rect(x + 14f, by + 10f, w - 28f, 24f),
                "⟳  Auto Reconnect", _stTitle);

            GUI.color = new Color(1f, 0.98f, 0.75f);
            if (_stReconnectBanner != null)
                GUI.Label(new Rect(x + 14f, by + 36f, w - 28f, h - 46f),
                    ReconnectController.ReconnectBannerText, _stReconnectBanner);
            else
                GUI.Label(new Rect(x + 14f, by + 36f, w - 28f, h - 46f),
                    ReconnectController.ReconnectBannerText, _stStatus);

            GUI.color = Color.white;
        }

        private static void DrawInventoryFullBanner()
        {
            if (_txBg == null) Init();

            const float closeSz = 20f;
            float w = 440f;
            float h = 92f;
            float x = (Screen.width - w) * 0.5f;
            float y = 14f;
            var bg = new Rect(x, y, w, h);

            // พื้นกล่องทึบ — อย่าให้โปร่งจนมองไม่เห็นบนท้องฟ้า lobby
            GUI.color = new Color(0.06f, 0.04f, 0.08f, 0.98f);
            GUI.DrawTexture(bg, _txWhite);
            DrawBorder(x, y, w, h, new Color(1f, 0.65f, 0.25f, 0.95f), 2f);

            Rect closeR = new Rect(x + w - closeSz - 8f, y + 8f, closeSz, closeSz);
            bool hClose = closeR.Contains(MousePos());
            GUI.DrawTexture(closeR, hClose ? _txCloseH : _txCloseN);
            GUI.color = Color.white;
            if (GUI.Button(closeR, "✕", _stBtnWhite))
            {
                ReconnectController.DismissInventoryFullBanner();
                return;
            }

            GUI.color = new Color(1f, 0.92f, 0.65f);
            if (_stStatus != null)
                GUI.Label(new Rect(x + 12f, y + 10f, w - closeSz - 24f, h - 18f),
                    ReconnectController.InventoryFullBannerText, _stStatus);
            GUI.color = Color.white;
        }

        private static List<string> GetAvoidNameListCached()
        {
            if (_avoidNameListCache == null
                || Time.time - _avoidNameListCacheTime >= AvoidNameListCacheSec)
            {
                _avoidNameListCache = Config.AvoidNameList();
                _avoidNameListCacheTime = Time.time;
            }
            return _avoidNameListCache;
        }

        public static void InvalidateAvoidNameListCache()
        {
            _avoidNameListCacheTime = -999f;
        }

        private static void SyncProfilePickIndex(System.Collections.Generic.IReadOnlyList<string> profiles)
        {
            if (profiles == null || profiles.Count == 0 || string.IsNullOrEmpty(_profileNameInput))
                return;
            for (int i = 0; i < profiles.Count; i++)
            {
                if (string.Equals(profiles[i], _profileNameInput, StringComparison.OrdinalIgnoreCase))
                {
                    _profilePickIndex = i;
                    return;
                }
            }
        }

        private static Vector2 MousePos()
            => Event.current != null ? Event.current.mousePosition : new Vector2(-9999f, -9999f);

        private static void DrawVerifyBadge(float rx, float y, AutoFarmController ctrl, int si)
        {
            int state = ctrl.GetBuffVerifyState(si);
            switch (state)
            {
                case 0:
                    GUI.color = ColSlotOff;
                    GUI.Label(new Rect(rx, y + 6f, 22f, 18f), "—", _stTimer);
                    break;
                case 1: // pending (รอตรวจ)
                    GUI.color = new Color(0.80f, 0.80f, 0.20f);
                    GUI.Label(new Rect(rx, y + 6f, 22f, 18f), "...", _stTimer);
                    break;
                case 2: // ✓ กดติด
                    GUI.color = new Color(0.20f, 1.00f, 0.40f);
                    GUI.Label(new Rect(rx, y + 6f, 16f, 18f), "✓", _stTimer);
                    float cd = ctrl.GetBuffCooldownVal(si);
                    if (cd > 0f)
                    {
                        GUI.color = new Color(0.55f, 1f, 0.65f);
                        GUI.Label(new Rect(rx + 14f, y + 6f, 40f, 18f), $"{cd:F0}s", _stTimer);
                    }
                    break;
                case 3: // ✗ ไม่ติด
                    GUI.color = new Color(1.00f, 0.30f, 0.30f);
                    GUI.Label(new Rect(rx, y + 6f, 22f, 18f), "✗", _stTimer);
                    break;
            }
            GUI.color = Color.white;
        }

        /// <summary>ซัมมอน — เลือกชื่อมอนรอบตัวที่ไม่ให้โจมตี (หลายตัวได้)</summary>
        private static float DrawSummonAvoidSection(float x, float y, float w)
        {
            int avoidCount = Config.AvoidMonsterNames.Count;

            Rect foldR = new Rect(x, y, w - 60f, SM_BTN_H);
            bool hFold = foldR.Contains(MousePos());
            GUI.DrawTexture(foldR, hFold ? _txDarkH : _txDark);
            GUI.color = Color.white;
            string foldLabel = _avoidSectionExpanded
                ? $"▼ SUMMON AVOID  ({avoidCount})"
                : $"▶ SUMMON AVOID  ({avoidCount})";
            if (GUI.Button(foldR, foldLabel, _stSmallBtn))
                _avoidSectionExpanded = !_avoidSectionExpanded;

            if (_avoidSectionExpanded)
            {
                Rect refR = new Rect(x + w - 56f, y, 56f, SM_BTN_H);
                bool hRef = refR.Contains(MousePos());
                GUI.DrawTexture(refR, hRef ? _txSmBtnH : _txSmBtn);
                if (GUI.Button(refR, "↻ สแกน", _stSmallBtn))
                {
                    NearbyMonsterCatalog.InvalidateScanCache();
                    NearbyMonsterCatalog.RefreshScan(force: true);
                    _avoidScrollIndex = 0;
                }
            }

            y += SM_BTN_H + 2f;
            if (!_avoidSectionExpanded)
                return y;

            var entries = new List<NearbyMonsterCatalog.Entry>(NearbyMonsterCatalog.GetCachedEntries());

            GUI.color = ColHint;
            string hint = entries.Count == 0
                ? "ไม่มีมอนในรัศมี — เสกพวกแล้วกด ↻ สแกน"
                : $"รอบตัว {entries.Count} ชนิด | avoid {avoidCount} ชื่อ";
            GUI.Label(new Rect(x, y, w, 16f), hint, _stHint);
            y += 17f;

            if (entries.Count > 0)
            {
                int maxScroll = Math.Max(0, entries.Count - Config.AvoidPickerVisibleRows);
                if (_avoidScrollIndex > maxScroll) _avoidScrollIndex = maxScroll;

                if (entries.Count > Config.AvoidPickerVisibleRows)
                {
                    Rect upR = new Rect(x, y, 32f, SM_BTN_H);
                    Rect dnR = new Rect(x + w - 64f, y, 32f, SM_BTN_H);
                    GUI.color = Color.white;
                    if (GUI.Button(upR, "▲", _stSmallBtn))
                        _avoidScrollIndex = Math.Max(0, _avoidScrollIndex - 1);
                    GUI.color = ColHint;
                    GUI.Label(new Rect(x + 36f, y + 4f, w - 104f, 18f),
                        $"{_avoidScrollIndex + 1}–{Math.Min(_avoidScrollIndex + Config.AvoidPickerVisibleRows, entries.Count)}/{entries.Count}",
                        _stHint);
                    GUI.color = Color.white;
                    if (GUI.Button(dnR, "▼", _stSmallBtn))
                        _avoidScrollIndex = Math.Min(maxScroll, _avoidScrollIndex + 1);
                    y += SM_BTN_H + 2f;
                }

                for (int i = 0; i < Config.AvoidPickerVisibleRows; i++)
                {
                    int idx = _avoidScrollIndex + i;
                    if (idx >= entries.Count) break;

                    var e = entries[idx];
                    bool avoided = Config.AvoidMonsterNames.Contains(e.Name);
                    Texture2D rowTex = i % 2 == 0 ? _txRowEven : _txRowOdd;
                    GUI.DrawTexture(new Rect(x - 2f, y, w + 4f, AVOID_ROW_H - 1f), rowTex);

                    string label = TruncateLabel($"{e.Name} x{e.Count} {e.NearestDist:F0}m", 28);
                    GUI.color = avoided ? new Color(0.55f, 1f, 0.65f) : ColOff;
                    GUI.Label(new Rect(x, y + 4f, w - 62f, 18f), label, _stSlotLabel);

                    Rect togR = new Rect(x + w - 58f, y + 2f, 56f, SM_BTN_H);
                    bool hTog = togR.Contains(MousePos());
                    GUI.DrawTexture(togR, avoided ? (hTog ? _txGreenH : _txGreen) : (hTog ? _txDarkH : _txDark));
                    GUI.color = Color.white;
                    if (GUI.Button(togR, avoided ? "AVOID" : "—", _stSmallBtn))
                    {
                        NearbyMonsterCatalog.ToggleAvoidName(e.Name);
                        InvalidateAvoidNameListCache();
                        SkillProfileStore.SaveActiveIfNamed();
                        MelonLogger.Msg($"[Avoid] {(avoided ? "เอาออก" : "เพิ่ม")} '{e.Name}'");
                    }

                    y += AVOID_ROW_H;
                }
            }

            Rect clrR = new Rect(x, y + 2f, w, SM_BTN_H);
            bool hClr = clrR.Contains(MousePos());
            GUI.DrawTexture(clrR, hClr ? _txRedH : _txRed);
            GUI.color = Color.white;
            if (GUI.Button(clrR, "ล้างรายการ AVOID ทั้งหมด", _stSmallBtn))
            {
                NearbyMonsterCatalog.ClearAvoidNames();
                InvalidateAvoidNameListCache();
                SkillProfileStore.SaveActiveIfNamed();
                MelonLogger.Msg("[Avoid] ล้างรายการ avoid แล้ว");
            }
            y += SM_BTN_H + 4f;

            GUI.color = Color.white;
            return y;
        }
        private static string TruncateLabel(string text, int maxLen)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= maxLen) return text ?? "";
            return text.Substring(0, maxLen - 1) + "…";
        }

        private static void Divider(float y)
        {
            GUI.color = new Color(1f, 1f, 1f, 0.12f);
            GUI.DrawTexture(new Rect(_wx + 8f, y, WW - 16f, 1f), _txWhite);
            GUI.color = Color.white;
        }

        private static void DrawBorder(float x, float y, float w, float h, Color c, float t)
        {
            GUI.color = c;
            GUI.DrawTexture(new Rect(x,         y,         w,  t), _txWhite);
            GUI.DrawTexture(new Rect(x,         y + h - t, w,  t), _txWhite);
            GUI.DrawTexture(new Rect(x,         y,         t,  h), _txWhite);
            GUI.DrawTexture(new Rect(x + w - t, y,         t,  h), _txWhite);
            GUI.color = Color.white;
        }

        // ══════════════════════════════════════════════════════════
        //  Init
        // ══════════════════════════════════════════════════════════

        private static void Init()
        {
            if (_initDone) return;
            _initDone = true;

            _txWhite  = Tex(Color.white);
            _txBg     = Tex(new Color(0.08f, 0.08f, 0.10f, 0.96f));
            _txTitleBg = Tex(new Color(0.13f, 0.10f, 0.20f, 1.00f));
            _txGreen  = Tex(new Color(0.10f, 0.48f, 0.20f, 1f));
            _txGreenH = Tex(new Color(0.14f, 0.64f, 0.26f, 1f));
            _txDark   = Tex(new Color(0.20f, 0.20f, 0.22f, 1f));
            _txDarkH  = Tex(new Color(0.28f, 0.28f, 0.30f, 1f));
            _txRed    = Tex(new Color(0.55f, 0.10f, 0.10f, 1f));
            _txRedH   = Tex(new Color(0.72f, 0.14f, 0.14f, 1f));
            _txCloseN = Tex(new Color(0.30f, 0.10f, 0.10f, 1f));
            _txCloseH = Tex(new Color(0.72f, 0.14f, 0.14f, 1f));
            _txBuff   = Tex(new Color(0.20f, 0.35f, 0.65f, 1f));  // buff = blue
            _txBuffH  = Tex(new Color(0.28f, 0.48f, 0.85f, 1f));
            _txMinion = Tex(new Color(0.42f, 0.22f, 0.58f, 1f));
            _txMinionH= Tex(new Color(0.58f, 0.32f, 0.78f, 1f));
            _txAtk    = Tex(new Color(0.55f, 0.30f, 0.08f, 1f));  // atk = orange
            _txAtkH   = Tex(new Color(0.72f, 0.40f, 0.10f, 1f));
            _txSmBtn   = Tex(new Color(0.22f, 0.22f, 0.25f, 1f));  // small button
            _txSmBtnH  = Tex(new Color(0.32f, 0.32f, 0.35f, 1f));
            _txRowEven = Tex(new Color(0.12f, 0.12f, 0.14f, 1f));  // alternating row bg
            _txRowOdd  = Tex(new Color(0.09f, 0.09f, 0.11f, 1f));

            _stTitle = new GUIStyle();
            _stTitle.fontSize          = 15;
            _stTitle.fontStyle         = FontStyle.Bold;
            _stTitle.alignment         = TextAnchor.MiddleCenter;
            _stTitle.normal.textColor  = new Color(0.98f, 0.95f, 1.00f, 1f);

            _stSection = new GUIStyle();
            _stSection.fontSize        = 11;
            _stSection.fontStyle       = FontStyle.Bold;
            _stSection.alignment       = TextAnchor.MiddleLeft;
            _stSection.normal.textColor = ColSection;

            _stBtnWhite = new GUIStyle();
            _stBtnWhite.normal.background  = null;
            _stBtnWhite.hover.background   = null;
            _stBtnWhite.active.background  = null;
            _stBtnWhite.normal.textColor   = Color.white;
            _stBtnWhite.hover.textColor    = Color.white;
            _stBtnWhite.active.textColor   = new Color(0.95f, 0.95f, 1.00f);
            _stBtnWhite.fontSize           = 13;
            _stBtnWhite.fontStyle          = FontStyle.Bold;
            _stBtnWhite.alignment          = TextAnchor.MiddleCenter;

            _stStatus = new GUIStyle();
            _stStatus.fontSize         = 12;
            _stStatus.fontStyle        = FontStyle.Bold;
            _stStatus.alignment        = TextAnchor.MiddleLeft;
            _stStatus.normal.textColor = new Color(0.92f, 0.94f, 1.00f);

            _stHint = new GUIStyle();
            _stHint.fontSize           = 10;
            _stHint.alignment          = TextAnchor.MiddleCenter;
            _stHint.normal.textColor   = ColHint;

            _stSmallBtn = new GUIStyle();
            _stSmallBtn.normal.background  = null;
            _stSmallBtn.hover.background   = null;
            _stSmallBtn.active.background  = null;
            _stSmallBtn.normal.textColor   = Color.white;
            _stSmallBtn.hover.textColor    = Color.white;
            _stSmallBtn.active.textColor   = new Color(0.92f, 0.94f, 1.00f);
            _stSmallBtn.fontSize           = 12;
            _stSmallBtn.fontStyle          = FontStyle.Bold;
            _stSmallBtn.alignment          = TextAnchor.MiddleCenter;

            _stSlotLabel = new GUIStyle();
            _stSlotLabel.fontSize          = 12;
            _stSlotLabel.fontStyle         = FontStyle.Bold;
            _stSlotLabel.alignment         = TextAnchor.MiddleLeft;
            _stSlotLabel.normal.textColor  = new Color(0.95f, 0.96f, 1.00f);

            _stTimer = new GUIStyle();
            _stTimer.fontSize              = 12;
            _stTimer.fontStyle             = FontStyle.Bold;
            _stTimer.alignment             = TextAnchor.MiddleCenter;
            _stTimer.normal.textColor      = new Color(0.92f, 0.94f, 1.00f);

            _stLicenseTitle = new GUIStyle();
            _stLicenseTitle.fontSize         = 15;
            _stLicenseTitle.fontStyle        = FontStyle.Bold;
            _stLicenseTitle.alignment        = TextAnchor.UpperCenter;
            _stLicenseTitle.wordWrap         = true;
            _stLicenseTitle.normal.textColor = new Color(1f, 0.55f, 0.55f);

            _stLicenseHint = new GUIStyle();
            _stLicenseHint.fontSize         = 11;
            _stLicenseHint.alignment        = TextAnchor.UpperCenter;
            _stLicenseHint.wordWrap         = true;
            _stLicenseHint.normal.textColor = ColHint;

            _stReconnectBanner = new GUIStyle();
            _stReconnectBanner.fontSize         = 12;
            _stReconnectBanner.fontStyle        = FontStyle.Bold;
            _stReconnectBanner.alignment        = TextAnchor.UpperLeft;
            _stReconnectBanner.wordWrap         = true;
            _stReconnectBanner.normal.textColor = new Color(1f, 0.98f, 0.75f);
        }

        private static Texture2D Tex(Color c)
        {
            var t = new Texture2D(1, 1);
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        // ══════════════════════════════════════════════════════════
        //  Minion name picker — floating panel
        // ══════════════════════════════════════════════════════════

        private static void OpenMinionPicker(int slot)
        {
            // toggle: กดซ้ำปิด
            if (_minionPickerSlot == slot)
            {
                _minionPickerSlot = -1;
                return;
            }
            _minionPickerSlot = slot;
            _minionPickerNames.Clear();

            // สแกนมอนรอบตัวทันที
            NearbyMonsterCatalog.RefreshScan(force: true);
            foreach (var e in NearbyMonsterCatalog.GetCachedEntries())
                _minionPickerNames.Add(e.Name);
        }

        private static void DrawMinionPickerPanel()
        {
            if (_minionPickerSlot < 0) return;

            const float panelW  = 230f;
            const float rowH    = 26f;
            const float headerH = 30f;
            float panelH = headerH + 8f
                + (_minionPickerNames.Count > 0
                    ? _minionPickerNames.Count * rowH + 6f
                    : 60f)   // พื้นที่ "ไม่พบมอน" + ปุ่มสแกน
                + 6f;

            // วางกึ่งกลางเมนู แต่เลื่อนลงมานิดให้ไม่ทับ title bar
            float px = _wx + (WW - panelW) * 0.5f;
            float py = _wy + 44f;

            // กรอบ outer (border สี)
            GUI.color = new Color(0.55f, 0.40f, 0.90f, 1f);
            GUI.DrawTexture(new Rect(px - 2f, py - 2f, panelW + 4f, panelH + 4f), _txWhite);
            // พื้น inner
            GUI.color = new Color(0.08f, 0.05f, 0.16f, 0.98f);
            GUI.DrawTexture(new Rect(px, py, panelW, panelH), _txWhite);

            float iy = py + 6f;
            float ix = px + 8f;
            float iw = panelW - 16f;

            // หัว panel
            GUI.color = new Color(0.85f, 0.75f, 1f);
            string slotKey = Config.SlotKeyName[_minionPickerSlot];
            GUI.Label(new Rect(ix, iy + 3f, iw - 28f, 18f),
                      $"Slot [{slotKey}] — เลือกชื่อมอน:", _stSlotLabel);

            // ปุ่มปิด
            Rect xR = new Rect(px + panelW - 28f, iy + 2f, 22f, 22f);
            bool hX = xR.Contains(MousePos());
            GUI.DrawTexture(xR, hX ? _txCloseH : _txCloseN);
            GUI.color = Color.white;
            if (GUI.Button(xR, "✕", _stSmallBtn))
            {
                _minionPickerSlot = -1;
                return;
            }

            iy += headerH;

            if (_minionPickerNames.Count == 0)
            {
                GUI.color = new Color(1f, 0.65f, 0.25f);
                GUI.Label(new Rect(ix, iy, iw, 18f), "ไม่พบมอนรอบตัว", _stHint);
                GUI.color = ColHint;
                GUI.Label(new Rect(ix, iy + 18f, iw, 16f), "เสกมอนก่อน แล้วกด สแกนใหม่", _stHint);
                iy += 40f;

                Rect refR = new Rect(ix, iy, iw, 22f);
                bool hRef = refR.Contains(MousePos());
                GUI.DrawTexture(refR, hRef ? _txSmBtnH : _txSmBtn);
                GUI.color = Color.white;
                if (GUI.Button(refR, "↻ สแกนใหม่", _stSmallBtn))
                    OpenMinionPicker(_minionPickerSlot);
            }
            else
            {
                var ctrl = AutoFarmController.Instance;

                // ปุ่ม refresh เล็กๆ ด้านบน
                Rect refR = new Rect(ix + iw - 52f, iy - rowH * 0.5f - 4f, 50f, 18f);
                bool hRef = refR.Contains(MousePos());
                GUI.DrawTexture(refR, hRef ? _txSmBtnH : _txSmBtn);
                GUI.color = Color.white;
                if (GUI.Button(refR, "↻", _stSmallBtn))
                {
                    OpenMinionPicker(_minionPickerSlot);
                    return;
                }

                foreach (string name in _minionPickerNames)
                {
                    Rect rowR = new Rect(ix, iy, iw, rowH - 2f);
                    bool hRow = rowR.Contains(MousePos());
                    GUI.DrawTexture(rowR, hRow ? _txMinionH : _txDark);
                    GUI.color = Color.white;
                    if (GUI.Button(rowR, name, _stSmallBtn))
                    {
                        int slot = _minionPickerSlot;
                        Config.MinionSlotName[slot] = name;
                        Config.EnsureMinionNameInAvoid(name);
                        NearbyMonsterCatalog.InvalidateScanCache();
                        InvalidateAvoidNameListCache();
                        ctrl.ResetMinionTimer(slot);
                        SkillProfileStore.SaveActiveIfNamed();
                        MelonLogger.Msg($"[MIN] slot[{slot}] เลือก '{name}' จาก picker");
                        _minionPickerSlot = -1;
                        return;
                    }
                    iy += rowH;
                }
            }

            GUI.color = Color.white;
        }
    }
}
