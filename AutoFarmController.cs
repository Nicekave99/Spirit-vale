using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using System.Runtime.InteropServices;
using Il2Cpp;
using UObject = UnityEngine.Object;
using URandom = UnityEngine.Random;
using MelonLoader;
using UnityEngine;

namespace SpiritValeAutoFarmBot
{
    public class AutoFarmController
    {
        private static float[] NewFloatArray(int size, float value)
        {
            var arr = new float[size];
            for (int i = 0; i < size; i++) arr[i] = value;
            return arr;
        }

        private bool _farmEnabled;
        private bool _emergencyStop;
        private bool _sceneReady;          // true เมื่อ scene โหลดเสร็จสมบูรณ์
        private PlayerController _player;

        // ── log throttle ───────────────────────────────────────
        private float _lastStatusLog       = -999f;
        private string _lastMonsterSummary = "";
        private Dictionary<string, float> _playerLoggedAt = new Dictionary<string, float>();

        // ── loot ───────────────────────────────────────────────
        private float _lastLootPickup = -999f;

        // ── anti-idle ──────────────────────────────────────────
        private float _lastAntiIdle   = -999f;
        private const float AntiIdleIntervalSec = 25f;

        // ── buff timers ─────────────────────────────────────────
        // ใช้ -9999 เพื่อให้ buff ถูกกดทันทีที่เริ่ม farm
        private float[] _lastBuffTime = { -9999f, -9999f, -9999f, -9999f, -9999f,
                                          -9999f, -9999f, -9999f, -9999f, -9999f };

        // ── buff verification ────────────────────────────────────
        // 0=ยังไม่เคยกด  1=รอตรวจ  2=กดติด(cooldown)  3=กดไม่ติด
        private int[]   _buffVerifyState = new int  [Config.MaxSkillSlots];
        private float[] _buffCooldownVal = new float[Config.MaxSkillSlots];
        private bool[]  _buffPending     = new bool [Config.MaxSkillSlots];
        private bool[]  _buffHolding     = new bool [Config.MaxSkillSlots];
        private bool    _buffSequenceActive;
        private readonly bool[]  _buffActiveCache   = new bool [Config.MaxSkillSlots];
        private readonly float[] _buffActiveCacheAt = NewFloatArray(Config.MaxSkillSlots, -999f);
        private readonly bool[]  _buffUnsupportedLogged = new bool [Config.MaxSkillSlots];
        private float _lastBuffCheck = -999f;

        // ── minion summon ───────────────────────────────────────
        private float _lastMinionCheck = -999f;
        private readonly float[] _minionGraceUntil = new float[Config.MaxSkillSlots];
        private readonly float[] _lastMinionTry    = new float[Config.MaxSkillSlots];
        private Dictionary<string, int> _nearbyAllMap = new Dictionary<string, int>();
        private float _nearbyAllMapTime = -999f;
        private string _lastMinionLogSummary = "";

        // ── stuck-target / No-KS blacklist ─────────────────────
        private int   _currentTargetId    = -1;
        private float _currentTargetSince = -999f;
        private float _currentTargetHp    = -1f;      // HP normalised ล่าสุดที่เห็น
        private float _currentTargetHpAt  = -999f;    // เวลาที่จด HP ล่าสุด
        private Dictionary<int, float> _blacklist = new Dictionary<int, float>();
        private const float StuckTargetSec   = 5f;    // เวลาไม่เห็นความคืบหน้าก่อน blacklist
        private const float BlacklistDurSec  = 10f;   // blacklist มอนนั้น 10 วิ
        private const float HpProgressSec    = 2.5f;  // เช็ค HP ทุกกี่วิ
        private const float NoCdBuffRetrySec        = 60f;   // passive/undetectable: retry ทุก 60 วิ
        private const float NoCdBuffEffectCheckSec   = 0.4f;  // รอหลังกดก่อนเช็ค IsBuffEffectActive

        // ── สายระยะ: AOE ค้าง + 1T แทรก (ไม่บล็อก farm loop) ───
        private MonsterController _combatTarget;
        private bool              _rangedCombatLoopActive;
        private bool              _lastCombatTargetWasAlive;
        private float             _lastSingleTargetAt = -999f;
        private readonly float[]  _lastCastSentAt     = NewFloatArray(Config.MaxSkillSlots, -999f);
        private float             _lastMoveClickAt    = -999f;
        private int               _aoeSlotCursor;

        // ── Portal avoidance ────────────────────────────────────
        private struct PortalZone { public Vector3 Pos; public float Radius; }
        private readonly List<PortalZone> _portalZones = new List<PortalZone>();
        private bool    _portalScanDone;
        private float   _lastPlayerFindAt = -999f;
        private const float PlayerFindIntervalSec  = 3f;
        private const float PortalAvoidRadius      = 4f;
        private const float PortalBypassMargin     = 2.5f;
        private static readonly string PortalZoneFile =
            System.IO.Path.Combine(
                System.IO.Path.GetDirectoryName(
                    System.Reflection.Assembly.GetExecutingAssembly().Location) ?? ".",
                "portal_zones.txt");
        private int               _combatNearbyMonsterCount;
        private readonly List<int> _aoeSlots    = new List<int>(4);
        private readonly List<int> _singleSlots = new List<int>(4);

        private static AutoFarmController _instance;
        public static AutoFarmController Instance => _instance ?? (_instance = new AutoFarmController());

        private AutoFarmController() { LoadPortalZones(); }

        public bool FarmEnabled        => _farmEnabled;
        public bool IsEmergencyStopped => _emergencyStop;

        /// <summary>วินาทีที่เหลือก่อน buff หมดอายุ (0 = ready / ไม่ใช่ buff)</summary>
        public float GetBuffRemaining(int slot)
        {
            if (slot < 0 || slot >= Config.MaxSkillSlots) return 0f;
            if (!Config.SlotEnabled[slot] || !Config.IsBuffSlot(slot)) return 0f;
            if (_player == null) return 0f;
            try
            {
                // ถ้า effect ยังมีอยู่ (active) = บัฟกำลัง active
                // คืน 1f เพื่อให้ UI แสดงว่า "มีบัฟอยู่"
                // (ไม่สามารถดู remaining time จาก EffectsDictionary โดยตรง)
                if (IsBuffEffectActiveCached(slot, 0.25f)) return 1f;
                return 0f;
            }
            catch { return 0f; }
        }

        /// <summary>Reset timer ของ buff slot (เช่นเมื่อ user เปลี่ยน config)</summary>
        public void ResetBuffTimer(int slot)
        {
            if (slot < 0 || slot >= Config.MaxSkillSlots) return;
            _lastBuffTime[slot]    = -9999f;
            _buffVerifyState[slot] = 0;
            _buffCooldownVal[slot] = 0f;
            _buffPending[slot]     = false;
            _buffHolding[slot]     = false;
            _buffActiveCache[slot] = false;
            _buffActiveCacheAt[slot] = -999f;
            _buffUnsupportedLogged[slot] = false;
        }

        public void ResetMinionTimer(int slot)
        {
            if (slot < 0 || slot >= Config.MaxSkillSlots) return;
            _minionGraceUntil[slot] = -999f;
            _lastMinionTry[slot]    = -999f;
        }

        /// <summary>รีเซ็ต timer ทุก MIN slot — เรียกตอน farm เริ่มใหม่ / reconnect</summary>
        private void ResetAllMinionTimers()
        {
            _lastMinionCheck = -999f;
            for (int i = 0; i < Config.MaxSkillSlots; i++)
            {
                _minionGraceUntil[i] = -999f;
                _lastMinionTry[i]    = -999f;
            }
        }

        private void ResetAllBuffTimers()
        {
            for (int i = 0; i < Config.MaxSkillSlots; i++)
                ResetBuffTimer(i);
        }

        /// <summary>จำนวนมินเนียนชื่อนี้รอบตัว (จาก avoid)</summary>
        public int GetMinionAliveCount(int slot)
        {
            if (slot < 0 || slot >= Config.MaxSkillSlots) return 0;
            string name = Config.MinionSlotName[slot];
            if (string.IsNullOrWhiteSpace(name)) return 0;
            name = name.Trim();

            if (Time.time - _nearbyAllMapTime < Config.MinionGlobalCheckSec + 2f
                && _nearbyAllMap != null
                && _nearbyAllMap.TryGetValue(name, out int cached))
                return cached;

            return NearbyMonsterCatalog.GetCountForName(name, Config.DetectionRange);
        }

        /// <summary>
        /// อ่านชื่อแสดงผลของสกิลในช่อง slot ผ่าน reflection
        /// ชื่อสกิลเสกมักตรงกับ DisplayName ของมอนที่เสก → ใช้ auto-add avoid list
        /// คืน null ถ้าอ่านไม่ได้ (ช่องว่าง / field ไม่มีใน Il2Cpp version นี้)
        /// </summary>
        public string TryReadSkillName(int slotIndex)
        {
            if (_player == null || slotIndex < 0 || slotIndex >= Config.MaxSkillSlots)
                return null;
            try
            {
                var skill = _player.GetAssignedSkill(slotIndex);
                if (skill == null) return null;

                var skillType = skill.GetType();
                var bf = System.Reflection.BindingFlags.Instance
                       | System.Reflection.BindingFlags.Public
                       | System.Reflection.BindingFlags.NonPublic;

                // ชื่อ field/property ที่น่าจะมีชื่อสกิลใน Il2Cpp
                var nameCandidates = new[]
                {
                    "SkillName", "skillName", "DisplayName", "displayName",
                    "Name", "name", "Title", "title", "SkillTitle", "skillTitle",
                    "LocalizedName", "localizedName", "NameKey", "nameKey",
                };

                // 1. ลองตรง field/property ของ skill object
                foreach (var candidate in nameCandidates)
                {
                    string val = TryGetMemberString(skill, skillType, candidate, bf);
                    if (!string.IsNullOrWhiteSpace(val))
                    {
                        string extracted = ExtractMinionNameFromSkill(val);
                        MelonLogger.Msg($"[MIN] slot[{slotIndex}] raw='{val}' → monster='{extracted}' (field '{candidate}')");
                        return extracted;
                    }
                }

                // 2. ลองผ่าน nested Data object (SkillData, data, SkillInfo ฯลฯ)
                var dataCandidates = new[] { "Data", "data", "SkillData", "skillData", "Info", "info" };
                foreach (var dc in dataCandidates)
                {
                    object nested = TryGetMemberValue(skill, skillType, dc, bf);
                    if (nested == null) continue;
                    var nestedType = nested.GetType();
                    foreach (var candidate in nameCandidates)
                    {
                        string val = TryGetMemberString(nested, nestedType, candidate, bf);
                        if (!string.IsNullOrWhiteSpace(val))
                        {
                            string extracted = ExtractMinionNameFromSkill(val);
                            MelonLogger.Msg($"[MIN] slot[{slotIndex}] raw='{val}' → monster='{extracted}' (field '{dc}.{candidate}')");
                            return extracted;
                        }
                    }
                }

                MelonLogger.Msg($"[MIN] slot[{slotIndex}] ไม่พบ field ชื่อสกิลใน SkillState — ใช้ SUMMON AVOID แทน");
            }
            catch (Exception ex)
            {
                MelonLogger.Msg($"[MIN] slot[{slotIndex}] TryReadSkillName err: {ex.GetType().Name}");
            }
            return null;
        }

        private static string TryGetMemberString(object obj, Type type,
            string memberName, System.Reflection.BindingFlags bf)
        {
            try
            {
                var p = type.GetProperty(memberName, bf);
                if (p != null) return p.GetValue(obj)?.ToString();
            }
            catch { }
            try
            {
                var f = type.GetField(memberName, bf);
                if (f != null) return f.GetValue(obj)?.ToString();
            }
            catch { }
            return null;
        }

        private static object TryGetMemberValue(object obj, Type type,
            string memberName, System.Reflection.BindingFlags bf)
        {
            try
            {
                var p = type.GetProperty(memberName, bf);
                if (p != null) return p.GetValue(obj);
            }
            catch { }
            try
            {
                var f = type.GetField(memberName, bf);
                if (f != null) return f.GetValue(obj);
            }
            catch { }
            return null;
        }

        /// <summary>
        /// ตัด prefix "Summon / Spawn / Call / Raise" และ suffix " Lv.N"
        /// ออกจากชื่อสกิล เพื่อให้ได้ชื่อมอนที่ตรงกับ DisplayName ในเกม
        /// เช่น "Summon Skeleton Lv.3" → "Skeleton"
        ///      "Summon Skeleton Mage Lv.2" → "Skeleton Mage"
        ///      "Summon Abomination Lv.1"  → "Abomination"
        /// </summary>
        public static string ExtractMinionNameFromSkill(string skillName)
        {
            if (string.IsNullOrWhiteSpace(skillName)) return skillName?.Trim() ?? "";
            string s = skillName.Trim();

            // ตัด prefix คำกริยาเสก
            var prefixes = new[]
            {
                "Summon ", "Spawn ", "Call ", "Raise ",
                "Conjure ", "Summons ", "Summon: ", "Spawn: "
            };
            foreach (var prefix in prefixes)
            {
                if (s.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                {
                    s = s.Substring(prefix.Length).TrimStart();
                    break;
                }
            }

            // ตัด suffix " Lv.N" / " Lv N" / " LvN" / " Level N"
            // หา " Lv" ตัวสุดท้าย (case-insensitive) แล้วตัดออก
            int lvPos = -1;
            string sl = s.ToLowerInvariant();
            int search = 0;
            while (true)
            {
                int idx = sl.IndexOf(" lv", search, StringComparison.Ordinal);
                if (idx < 0) break;
                // ตรวจว่าหลัง " lv" เป็น . หรือ digit หรือ space
                int after = idx + 3;
                if (after >= sl.Length
                    || sl[after] == '.' || char.IsDigit(sl[after]) || sl[after] == ' ')
                    lvPos = idx;
                search = idx + 1;
            }
            if (lvPos < 0)
            {
                // ลอง " level "
                int idx2 = sl.IndexOf(" level ", StringComparison.Ordinal);
                if (idx2 >= 0) lvPos = idx2;
            }
            if (lvPos > 0) s = s.Substring(0, lvPos).Trim();

            return string.IsNullOrWhiteSpace(s) ? skillName.Trim() : s;
        }

        /// <summary>
        /// สถานะ verify ของ buff slot ล่าสุด
        /// 0=ยังไม่เคยกด  1=รอตรวจ  2=กดติด  3=กดไม่ติด
        /// </summary>
        public int   GetBuffVerifyState(int slot) =>
            (slot >= 0 && slot < Config.MaxSkillSlots) ? _buffVerifyState[slot] : 0;

        /// <summary>Cooldown value ที่ตรวจได้หลังกด (วินาที)</summary>
        public float GetBuffCooldownVal(int slot) =>
            (slot >= 0 && slot < Config.MaxSkillSlots) ? _buffCooldownVal[slot] : 0f;

        public void ToggleFarm()
        {
            if (_emergencyStop) _emergencyStop = false;
            _farmEnabled = !_farmEnabled;
            if (_farmEnabled)
            {
                MelonLogger.Msg("[AutoFarm] เปิดใช้งาน");
                StartFarm();
            }
            else
            {
                MelonLogger.Msg("[AutoFarm] ปิดใช้งาน");
            }
        }

        /// <summary>ปิดฟาร์มโดยไม่ใช้ Emergency Stop (เช่น กระเป๋าเต็ม)</summary>
        public void EnsureFarmDisabled(string reason = "")
        {
            if (!_farmEnabled) return;
            _farmEnabled = false;
            _combatTarget = null;
            string extra = string.IsNullOrEmpty(reason) ? "" : $" ({reason})";
            MelonLogger.Msg($"[AutoFarm] ปิดใช้งาน{extra}");
        }

        /// <summary>เปิดฟาร์มหลัง reconnect สำเร็จ (ถ้ายังไม่เปิดและไม่ได้ emergency stop)</summary>
        public void ResumeFarmAfterReconnect()
        {
            if (_emergencyStop)
            {
                MelonLogger.Msg("[AutoFarm] ข้ามเปิดอัตโนมัติ — อยู่ในสถานะ Emergency Stop");
                return;
            }

            // รีเซ็ต buff timers ก่อนเสมอ ไม่ว่า farm จะ enabled หรือเปล่า
            for (int i = 0; i < Config.MaxSkillSlots; i++)
            {
                if (!Config.SlotEnabled[i] || !Config.IsBuffSlot(i)) continue;
                _lastBuffTime[i]    = -9999f;
                _buffVerifyState[i] = 0;
                _buffPending[i]     = false;
                _buffHolding[i]     = false;
                _buffSeenActive[i]  = false;
            }

            if (!Config.BuffOnlyMode)
            {
                // รีเซ็ต minion timers เสมอ แม้ farm จะรันอยู่แล้ว
                // เพื่อให้เสก burst ใหม่ทันทีหลัง reconnect เข้า map
                ResetAllMinionTimers();
                MelonCoroutines.Start(InitialMinionBurstCoroutine());
            }

            if (_farmEnabled) return;  // farm วนอยู่แล้ว ไม่ต้อง StartFarm ใหม่

            _farmEnabled = true;
            MelonLogger.Msg("[AutoFarm] เปิดอัตโนมัติหลัง reconnect");
            StartFarm();
        }

        public void TriggerEmergencyStop()
        {
            _emergencyStop = true;
            _farmEnabled   = false;
            MelonLogger.Msg("[AutoFarm] !! EMERGENCY STOP !!");
        }

        // ══════════════════════════════════════════════════════
        //  Helpers
        // ══════════════════════════════════════════════════════

        private static Vector3 SafePos(BaseUnitController unit)
        {
            if (unit == null) return Vector3.zero;
            try { return unit.Position; }
            catch { return Vector3.zero; }
        }

        private static bool IsMonsterAlive(MonsterController m)
        {
            if (m == null) return false;
            try { return m.Health.IsAlive; }
            catch { return true; }
        }

        private float DistanceTo(MonsterController target)
        {
            if (_player == null || target == null) return float.MaxValue;
            return Vector3.Distance(SafePos(_player), SafePos(target));
        }

        /// <summary>ไกลอยู่ — ล้างเล็งแล้วคลิกเดิน (ไม่กดสกิลในรอบนี้)</summary>
        // ══════════════════════════════════════════════════════
        //  Portal Avoidance
        // ══════════════════════════════════════════════════════

        /// <summary>
        /// สแกน GameObject ทุกตัวใน scene เพื่อหาประตูวาป
        /// รันครั้งเดียวต่อ scene หลัง player พร้อม
        /// </summary>
        private void ScanPortalZones()
        {
            _portalZones.Clear();
            _portalScanDone = true;

            try
            {
                // keyword ครอบคลุมชื่อ zone ทุก map ในเกม SpiritVale
                // + คำทั่วไปสำหรับ portal/warp object
                string[] keywords = {
                    // generic portal words
                    "portal", "warp", "gate", "exit", "entrance", "teleport",
                    "transition", "door", "zone", "trigger",
                    // SpiritVale zone name keywords
                    "garden", "labyrinth", "meadow", "treant", "trail",
                    "festering", "woods", "wilderness", "swamp",
                    "sanctum", "cavern", "demon", "forge",
                    "depths", "crystal", "cave", "abyss", "castle",
                    "mystic", "lake", "wayfarer", "stormreef", "isle",
                    "sunken", "nexus", "goblin", "village", "warcamp",
                    "tundra", "starfall", "windy", "desert", "fairy", "glen",
                    "night", "dungeon", "camp", "crypt", "library", "keep",
                    "underground", "maw"
                };

                var allGo = UObject.FindObjectsOfType<GameObject>();
                int found = 0;

                foreach (var go in allGo)
                {
                    if (go == null) continue;
                    string rawName = go.name ?? "";
                    string nameLow = rawName.ToLower();

                    bool isPortal = false;
                    foreach (var kw in keywords)
                        if (nameLow.Contains(kw)) { isPortal = true; break; }
                    if (!isPortal) continue;

                    Vector3 pos = go.transform.position;

                    // diagnostic candidate log ปิดแล้ว (ใช้ระหว่าง reverse-engineer เท่านั้น)

                    // เพิ่มเป็น avoid zone ถ้ามี trigger collider (น่าจะเป็น portal จริง)
                    // ถ้ายังไม่แน่ใจก็เพิ่มไว้ก่อน แล้วดู log แยกแยะทีหลัง
                    _portalZones.Add(new PortalZone { Pos = pos, Radius = PortalAvoidRadius });
                    found++;
                }

                if (found > 0)
                    MelonLogger.Msg($"[Portal] scan พบ {found} zone ใหม่ใน scene นี้");
            }
            catch (Exception ex)
            {
                MelonLogger.Warning($"[Portal] ScanPortalZones: {ex.GetType().Name}: {ex.Message}");
            }
        }

        // ── Portal Save / Load ──────────────────────────────────

        private void SavePortalZones()
        {
            try
            {
                var lines = new System.Collections.Generic.List<string>();
                foreach (var z in _portalZones)
                    lines.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                        "{0:F2},{1:F2},{2:F2},{3:F2}", z.Pos.x, z.Pos.y, z.Pos.z, z.Radius));
                System.IO.File.WriteAllLines(PortalZoneFile, lines);
                MelonLogger.Msg($"[Portal] บันทึก {lines.Count} zone → {PortalZoneFile}");
            }
            catch (Exception ex) { MelonLogger.Warning($"[Portal] save: {ex.Message}"); }
        }

        private void LoadPortalZones()
        {
            if (!System.IO.File.Exists(PortalZoneFile)) return;
            try
            {
                int loaded = 0;
                foreach (var line in System.IO.File.ReadAllLines(PortalZoneFile))
                {
                    var p = line.Trim().Split(',');
                    if (p.Length < 3) continue;
                    if (!float.TryParse(p[0], System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out float x)) continue;
                    float.TryParse(p[1], System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out float y);
                    float.TryParse(p[2], System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out float z);
                    float r = PortalAvoidRadius;
                    if (p.Length >= 4) float.TryParse(p[3], System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out r);
                    _portalZones.Add(new PortalZone { Pos = new Vector3(x, y, z), Radius = r });
                    loaded++;
                }
                if (loaded > 0)
                    MelonLogger.Msg($"[Portal] โหลด {loaded} zone จากไฟล์");
            }
            catch (Exception ex) { MelonLogger.Warning($"[Portal] load: {ex.Message}"); }
        }

        /// <summary>เพิ่ม portal zone ที่ตำแหน่ง pos (กัน duplicate ใกล้เกิน 6u และกัน origin)</summary>
        private void AddPortalZone(Vector3 pos, string source)
        {
            // กัน false positive จาก position default (0,0,0)
            if (pos.magnitude < 1f) return;

            // กัน duplicate — ถ้ามี zone ใกล้กว่า 6u ถือว่าซ้ำ
            foreach (var z in _portalZones)
                if (Vector3.Distance(z.Pos, pos) < 6f) return;

            _portalZones.Add(new PortalZone { Pos = pos, Radius = PortalAvoidRadius });
            MelonLogger.Msg($"[Portal] +zone ({pos.x:F1},{pos.y:F1},{pos.z:F1}) [{source}]" +
                            $" รวม {_portalZones.Count} zone");
            SavePortalZones();
        }

        // ── Manual mark (F12) & Auto-detect teleport ───────────

        private void HandlePortalHotkey()
        {
            if (!Input.GetKeyDown(Config.MarkPortalKey)) return;
            if (_player == null) { MelonLogger.Msg("[Portal] ยังไม่เจอ player"); return; }
            AddPortalZone(SafePos(_player), "F12-manual");
            MelonLogger.Msg("[Portal] ✓ บันทึกตำแหน่งวาปตรงนี้แล้ว");
        }

        /// <summary>true ถ้า pos อยู่ในเขต portal</summary>
        private bool IsNearPortal(Vector3 pos, float extra = 0f)
        {
            foreach (var z in _portalZones)
                if (Vector3.Distance(pos, z.Pos) < z.Radius + extra) return true;
            return false;
        }

        /// <summary>
        /// ถ้า segment (from→to) ตัดผ่าน portal zone ใด — คืน bypass position รอบ portal นั้น
        /// ถ้าเส้นทางปลอดภัย คืน null
        /// </summary>
        private Vector3? GetPortalBypass(Vector3 from, Vector3 to)
        {
            if (_portalZones.Count == 0) return null;

            Vector3 dir = to - from;
            float   len = dir.magnitude;
            if (len < 0.1f) return null;
            Vector3 dirN = dir / len;

            foreach (var z in _portalZones)
            {
                // จุดใกล้สุดบน segment จาก portal center
                float t = Vector3.Dot(z.Pos - from, dirN);
                t = Mathf.Clamp(t, 0f, len);
                Vector3 closest = from + dirN * t;

                if (Vector3.Distance(closest, z.Pos) >= z.Radius) continue;

                // เส้นทางตัดผ่าน portal — คำนวณ bypass
                Vector3 perp = Vector3.Cross(dirN, Vector3.up).normalized;
                // เลือกฝั่งที่ห่างจาก portal center มากกว่า
                if (Vector3.Dot(z.Pos - from, perp) > 0f) perp = -perp;

                Vector3 bypass = z.Pos + perp * (z.Radius + PortalBypassMargin);
                bypass.y = from.y;
                // bypass log ปิด (noisy);
                return bypass;
            }
            return null;
        }

        private void TryMoveTowardTarget(MonsterController target)
        {
            if (_player == null || target == null) return;
            if (Time.time - _lastMoveClickAt < Config.MoveClickIntervalSec) return;

            TryClearSkillReady();

            Vector3 pPos = SafePos(_player);
            Vector3 tPos = SafePos(target);
            Vector3? bypass = GetPortalBypass(pPos, tPos);
            if (bypass.HasValue)
                try { _player.ProcessClickedPosition(HumanBehavior.ApplyPositionJitter(bypass.Value)); } catch { }
            else
                try { _player.ProcessClickedPosition(HumanBehavior.ApplyPositionJitter(tPos)); } catch { }

            _lastMoveClickAt = Time.time;
        }

        private static int CountMonstersInScan(Dictionary<string, int> nearbyMap)
        {
            if (nearbyMap == null) return 0;
            int n = 0;
            foreach (var kv in nearbyMap)
                n += kv.Value;
            return n;
        }

        private static Camera GetGameplayCamera()
        {
            try
            {
                var cam = Camera.main;
                if (cam != null) return cam;
            }
            catch { }

            try
            {
                var cams = UObject.FindObjectsOfType<Camera>();
                for (int i = 0; i < cams.Count; i++)
                {
                    var c = cams[i];
                    if (c != null && c.enabled && c.gameObject.activeInHierarchy)
                        return c;
                }
            }
            catch { }

            return null;
        }

        /// <summary>เกมอ่านตำแหน่งเมาส์จริงตอนเล็ง 1T — ย้ายเคอร์เซอร์ Windows ไปจุดบนจอ</summary>
        private static void PinMouseToWorld(Vector3 world)
        {
            if (!Config.AttackPinMouseForSkills || MenuController.Visible) return;

            var cam = GetGameplayCamera();
            if (cam == null) return;

            Vector3 sp = cam.WorldToScreenPoint(world);
            if (sp.z < 0f) return;

            try
            {
                int x = Mathf.RoundToInt(sp.x);
                int y = Mathf.RoundToInt(Screen.height - sp.y);
                SetCursorPos(x, y);
            }
            catch { }
        }

        private void TrySetCastAimAt(MonsterController target)
        {
            if (_player == null || target == null) return;
            EnsurePlayerControllerReflection();
            try
            {
                _castTargetFi?.SetValue(_player, target);
                _castPositionFi?.SetValue(_player, SafePos(target));
            }
            catch { }
        }

        private void PinMouseNearPlayerForHold()
        {
            if (_player == null) return;
            Vector3 p = SafePos(_player);
            p.y += 1.2f;
            PinMouseToWorld(p);
        }

        private static bool IsValid(PlayerController p)
        {
            if (p == null) return false;
            try { var go = p.gameObject; return go != null && go.activeInHierarchy; }
            catch { return false; }
        }

        private static PlayerController FindLocalPlayer()
        {
            var all = UObject.FindObjectsOfType<PlayerController>();
            foreach (var p in all)
            {
                try { if (p.IsOwner) return p; } catch { }
            }
            return all.Count > 0 ? all[0] : null;
        }

        // ── ตัด rich-text tag ออก – ไม่ใช้ Regex, ไม่ allocate StringBuilder
        private static string CleanName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "?";
            // หาตำแหน่งสิ้นสุดของชื่อ (หน้า '<' แรก หรือ '\n' แรก)
            int end = raw.Length;
            for (int i = 0; i < raw.Length; i++)
            {
                if (raw[i] == '<' || raw[i] == '\n') { end = i; break; }
            }
            string result = raw.Substring(0, end).Trim();
            return string.IsNullOrEmpty(result) ? "?" : result;
        }

        // ── ตรวจว่าชื่อมอนเป็น boss ────────────────────────────
        public static bool IsBossName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            foreach (var kw in Config.BossKeywords)
                if (name.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        // ── ตรวจว่าชื่อมอนอยู่ใน skip list (บัค/พวกพ้อง) ────
        private static bool IsSkipName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            foreach (var kw in Config.SkipMonsterKeywords)
                if (name.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0) return true;
            return false;
        }

        // ══════════════════════════════════════════════════════
        //  Scene scan – เรียกครั้งเดียวต่อ tick แล้วแจก result
        // ══════════════════════════════════════════════════════

        private struct ScanResult
        {
            public MonsterController Boss;
            public MonsterController Nearest;
            /// <summary>มอนสำหรับโจมตี/log (ไม่รวม avoid)</summary>
            public Dictionary<string, int> NearbyMap;
            /// <summary>มอนทุกชื่อใน DetectionRange รวมพวก/avoid — ใช้เช็ค minion</summary>
            public Dictionary<string, int> NearbyAllMap;
            public List<LootDrop> NearbyDrops;  // drops ที่อยู่ในรัศมี LootPickupRange
        }

        private ScanResult ScanScene()
        {
            var result = new ScanResult
            {
                NearbyMap     = new Dictionary<string, int>(),
                NearbyAllMap  = new Dictionary<string, int>(),
                NearbyDrops = new List<LootDrop>()
            };

            Vector3 pPos = SafePos(_player);
            if (pPos == Vector3.zero) return result;

            try
            {
                var all = UObject.FindObjectsOfType<MonsterController>();
                MonsterController bestNamed = null;
                MonsterController bestAny   = null;
                float distNamed = float.MaxValue;
                float distAny   = float.MaxValue;

                foreach (var m in all)
                {
                    try
                    {
                        if (m == null) continue;
                        bool alive;
                        try   { alive = m.Health.IsAlive; }
                        catch { alive = true; }
                        if (!alive) continue;

                        float dist = Vector3.Distance(pPos, SafePos(m));
                        string name = "?";
                        try { name = CleanName(m.DisplayName); } catch { }

                        if (dist <= Config.DetectionRange
                            && name != "?" && !string.IsNullOrWhiteSpace(name))
                        {
                            if (result.NearbyAllMap.ContainsKey(name)) result.NearbyAllMap[name]++;
                            else result.NearbyAllMap[name] = 1;
                        }

                        // ── ตรวจ boss ──────────────────────────
                        if (IsBossName(name))
                        {
                            if (dist <= Config.BossFleeRange && result.Boss == null)
                                result.Boss = m;
                            continue;
                        }

                        // ── ข้าม monster ที่บัค/ไม่ควร target ──
                        if (IsSkipName(name)) continue;

                        // ── ซัมมอน / พวก (เลือก avoid จากเมนู) ──
                        if (NearbyMonsterCatalog.IsAvoidName(name)) continue;

                        // ── ข้าม blacklist (ติดบัค / เพิ่ง No KS) ──
                        int mId = -1;
                        try { mId = m.NetworkObject.ObjectId; } catch { }
                        if (mId >= 0 && _blacklist.TryGetValue(mId, out float blExp) && Time.time < blExp) continue;

                        // ── ข้าม No KS — มอนที่คนอื่น claim แล้ว ──
                        // ตรวจ NoKS.Player ตรงๆ: ถ้า Player != null และไม่ใช่เรา = KS
                        bool isKS = false;
                        try
                        {
                            var noKs = m.NoKS;
                            if (noKs != null)
                            {
                                var owner = noKs.Player;
                                if (owner != null)
                                    isKS = owner.NetworkObject.ObjectId != _player.NetworkObject.ObjectId;
                            }
                        }
                        catch { }
                        if (isKS) continue;

                        // ── นับสำหรับ log ──────────────────────
                        if (dist <= Config.DetectionRange)
                        {
                            if (result.NearbyMap.ContainsKey(name)) result.NearbyMap[name]++;
                            else result.NearbyMap[name] = 1;
                        }

                        // ── หา nearest (ข้ามมอนที่ติดชิดเกิน) ─
                        if (dist < Config.MinTargetDist) continue;

                        // ── ข้ามมอนที่อยู่ใกล้ portal zone ─────
                        if (IsNearPortal(SafePos(m), 0f)) continue;

                        if (dist < distAny) { distAny = dist; bestAny = m; }
                        if (name != "?" && !string.IsNullOrWhiteSpace(name) && dist < distNamed)
                        { distNamed = dist; bestNamed = m; }
                    }
                    catch { }
                }

                result.Nearest = bestNamed ?? bestAny;
            }
            catch { }

            // ── สแกน LootDrop รอบตัว (กรอง lock ออกด้วย) ──────
            try
            {
                var drops = UObject.FindObjectsOfType<LootDrop>();
                foreach (var ld in drops)
                {
                    try
                    {
                        if (ld == null) continue;
                        float dist = Vector3.Distance(pPos, ld.transform.position);
                        if (dist > Config.LootPickupRange) continue;

                        // ตรวจว่า drop ถูก lock อยู่หรือเปล่า (party loot protection)
                        bool locked = false;
                        try
                        {
                            var lockVar = ld.Lock;
                            if (lockVar != null)
                            {
                                var dto = lockVar.Value;
                                locked = dto.IsLocked(_player);
                            }
                        }
                        catch { }
                        if (locked) continue;

                        result.NearbyDrops.Add(ld);
                    }
                    catch { }
                }
            }
            catch { }

            return result;
        }

        private static string MonsterSummary(Dictionary<string, int> dict)
        {
            if (dict.Count == 0) return "(ว่าง)";
            var parts = new List<string>();
            foreach (var kv in dict)
                parts.Add($"{kv.Key} {kv.Value}x");
            return string.Join(", ", parts);
        }

        /// <summary>สรุปเฉพาะชื่อใน avoid (พวก/minion) จากแผนที่รอบตัว</summary>
        private static string MinionAvoidSummary(Dictionary<string, int> nearbyAll)
        {
            if (nearbyAll == null || nearbyAll.Count == 0 || Config.AvoidMonsterNames.Count == 0)
                return "(ไม่มีพวกในรัศมี)";

            var parts = new List<string>();
            foreach (var kv in nearbyAll)
            {
                if (NearbyMonsterCatalog.IsAvoidName(kv.Key))
                    parts.Add($"{kv.Key} {kv.Value}x");
            }
            return parts.Count == 0 ? "(ไม่มีพวกในรัศมี)" : string.Join(", ", parts);
        }

        // ── ตรวจ player อื่นในรัศมี ────────────────────────────
        private void CheckNearbyPlayers()
        {
            Vector3 pPos = SafePos(_player);
            if (pPos == Vector3.zero) return;
            try
            {
                var all = UObject.FindObjectsOfType<PlayerController>();
                foreach (var p in all)
                {
                    try
                    {
                        if (p == null) continue;
                        bool isOwner;
                        try { isOwner = p.IsOwner; } catch { isOwner = false; }
                        if (isOwner) continue;
                        if (Vector3.Distance(pPos, SafePos(p)) > Config.PlayerAlertRange) continue;

                        string name = "?";
                        try { name = CleanName(p.DisplayName); } catch { }

                        float lastLogged;
                        _playerLoggedAt.TryGetValue(name, out lastLogged);
                        if (Time.time - lastLogged >= Config.PlayerRepeatLogSec)
                        {
                            _playerLoggedAt[name] = Time.time;
                            MelonLogger.Msg($"[AutoFarm] !! Player เข้ามาในรัศมี: {name}");
                        }
                    }
                    catch { }
                }
            }
            catch { }
        }

        // ══════════════════════════════════════════════════════
        //  Hotkeys
        // ══════════════════════════════════════════════════════

        // ── เรียกจาก MelonMod เมื่อ scene เริ่ม / พร้อมใช้ ───
        public void OnSceneLoading()
        {
            _sceneReady     = false;
            _portalScanDone = false;
            _portalZones.Clear();
            LoadPortalZones();   // โหลด zone ที่บันทึกไว้กลับมาทุก scene
        }
        public void OnSceneReady()
        {
            _sceneReady = true;
            // สแกน portal zones ทันทีที่ scene พร้อม (รันใน Update frame ถัดไปผ่าน flag)
        }

        public void OnUpdate()
        {
            if (Input.GetKeyDown(Config.EmergencyStopKey)) { TriggerEmergencyStop(); return; }
            if (Input.GetKeyDown(Config.ToggleKey))          ToggleFarm();

            if (_sceneReady)
            {
                // ค้นหา player ใน map จริง (throttle 3 วิ) — ถ้ายังไม่มี farm ก็ยังค้นได้
                if (_player == null && Time.time - _lastPlayerFindAt > PlayerFindIntervalSec)
                {
                    _player = FindLocalPlayer();
                    _lastPlayerFindAt = Time.time;
                }

                // สแกน portal หลังเจอ player (แปลว่าอยู่ใน gameplay scene แล้ว)
                if (_player != null && !_portalScanDone && !Config.BuffOnlyMode)
                    ScanPortalZones();
            }

            // F12 — บันทึกตำแหน่ง portal ด้วยมือ
            HandlePortalHotkey();

            if (_player != null && _sceneReady)
            {
                // ตรวจ verify ที่รอจาก frame ก่อน (หลังกด buff 1 frame)
                ProcessBuffVerifications();
                // กด buff ที่หมดอายุ — รันทุก frame แต่เฉพาะตอน farm เปิดและไม่ได้ reconnect
                if (_farmEnabled && !ReconnectController.IsReconnectFlowActive
                    && Time.time - _lastBuffCheck >= Config.BuffCheckIntervalSec)
                {
                    _lastBuffCheck = Time.time;
                    ApplyDueBuffs();
                }
            }
        }

        private void ProcessBuffVerifications()
        {
            for (int i = 0; i < Config.MaxSkillSlots; i++)
            {
                if (!_buffPending[i]) continue;
                _buffPending[i] = false;
                try
                {
                    var skill = _player.GetAssignedSkill(i);
                    if (skill == null) { _buffVerifyState[i] = 3; continue; }

                    bool onCd = skill.IsOnCooldown;
                    float cdVal = 0f;
                    try { cdVal = skill.CooldownValue; } catch { }

                    _buffVerifyState[i] = onCd ? 2 : 3;
                    _buffCooldownVal[i] = cdVal;

                    string key = i < Config.SlotKeyName.Length ? Config.SlotKeyName[i] : i.ToString();
                    if (onCd)
                        MelonLogger.Msg($"[Buff] [{key}] ✓ กดติด  cooldown {cdVal:F1}s");
                    else
                        MelonLogger.Msg($"[Buff] [{key}] ไม่มี CD — รอตรวจ effect...");
                }
                catch { _buffVerifyState[i] = 3; }
            }
        }

        // ══════════════════════════════════════════════════════
        //  Start
        // ══════════════════════════════════════════════════════

        private void StartFarm()
        {
            _playerLoggedAt.Clear();
            _attackSlotSummaryLogged = false;
            ResetAllMinionTimers();
            if (Config.BuffOnlyMode)
            {
                _combatTarget = null;
                ResetAllBuffTimers();
            }
            HumanBehavior.ResetSession();
            MelonCoroutines.Start(StartFarmCoroutine());
        }

        private IEnumerator StartFarmCoroutine()
        {
            // รอจนแมพโหลดเสร็จก่อน
            if (!_sceneReady)
            {
                MelonLogger.Msg("[AutoFarm] รอแมพโหลด...");
                while (!_sceneReady && _farmEnabled)
                    yield return new WaitForSeconds(0.5f);
                if (!_farmEnabled) yield break;
            }

            // รอเพิ่มอีกนิดให้ตัวละครและ network sync พร้อม
            yield return new WaitForSeconds(2f);

            _player = FindLocalPlayer();
            if (_player == null)
            {
                MelonLogger.Warning("[AutoFarm] หา PlayerController ไม่เจอ");
                _farmEnabled = false;
                yield break;
            }
            MelonLogger.Msg($"[AutoFarm] พบ player: {_player.DisplayName} (IsOwner={_player.IsOwner})");

            if (Config.BuffOnlyMode)
            {
                MelonLogger.Msg("[AutoFarm] Buff-only mode: maintaining BUFF slots only");
                yield break;
            }

            // เสก minion burst รอบแรกก่อน FarmLoop เพื่อให้พวกออกมาเร็วที่สุด
            MelonCoroutines.Start(InitialMinionBurstCoroutine());

            MelonCoroutines.Start(FarmLoop());
            EnsureRangedCombatLoop();
        }

        /// <summary>
        /// เสก minion ทุกช่องแบบ burst ทันทีหลัง farm เริ่ม / reconnect
        /// รอจน scene พร้อมและ farm loop scan ผ่านอย่างน้อย 1 รอบก่อน
        /// </summary>
        private IEnumerator InitialMinionBurstCoroutine()
        {
            // รอจน scene ready + player มีชีวิต + FarmLoop scan ผ่านแล้วอย่างน้อย 1 รอบ
            // (_nearbyAllMapTime อัปเดตทุก tick ของ FarmLoop = ยืนยันว่าอยู่ใน map แล้ว)
            float timeout = Time.time + 30f;
            while (Time.time < timeout && _farmEnabled)
            {
                if (_sceneReady && _player != null
                    && Time.time - _nearbyAllMapTime < 3f)
                    break;
                yield return new WaitForSeconds(0.5f);
            }
            if (!_farmEnabled) yield break;

            // buffer นิดหนึ่งให้ server รับ state หลัง spawn
            yield return new WaitForSeconds(1f);

            int summoned = 0;
            for (int i = 0; i < Config.MaxSkillSlots; i++)
            {
                if (!_farmEnabled || _player == null) yield break;
                if (!Config.SlotEnabled[i] || !Config.IsMinionSlot(i)) continue;

                string name = Config.MinionSlotName[i];
                if (string.IsNullOrWhiteSpace(name)) continue;
                name = name.Trim();

                // ตรวจว่ามีอยู่แล้วพอไหม (จาก catalog ก่อนที่ FarmLoop จะสแกน)
                int have = NearbyMonsterCatalog.GetCountForName(name, Config.DetectionRange);
                int want = Mathf.Max(1, Config.MinionDesiredCount[i]);
                if (have >= want) continue;

                // ตรวจ cooldown
                bool onCd = false;
                try
                {
                    var skill = _player.GetAssignedSkill(i);
                    if (skill != null) try { onCd = skill.IsOnCooldown; } catch { }
                }
                catch { }
                if (onCd) continue;

                try
                {
                    _player.ClickSkill(i);
                    _lastMinionTry[i]    = Time.time;
                    _minionGraceUntil[i] = Time.time + Config.MinionGraceSec;
                    string key = i < Config.SlotKeyName.Length ? Config.SlotKeyName[i] : i.ToString();
                    MelonLogger.Msg($"[Minion] [{key}] burst เสก '{name}' ({have}/{want})");
                    summoned++;
                }
                catch { }

                // หน่วงนิดให้ server รับได้ทัน ก่อนเสก slot ถัดไป
                yield return new WaitForSeconds(0.5f);
            }

            if (summoned > 0)
                MelonLogger.Msg($"[Minion] burst เสกทั้งหมด {summoned} ช่อง");
        }

        private void EnsureRangedCombatLoop()
        {
            if (_rangedCombatLoopActive) return;
            _rangedCombatLoopActive = true;
            MelonCoroutines.Start(RangedCombatLoopCoroutine());
        }

        private void RefreshAttackSlotLists()
        {
            _aoeSlots.Clear();
            _singleSlots.Clear();
            for (int i = 0; i < Config.MaxSkillSlots; i++)
            {
                if (!Config.SlotEnabled[i] || !Config.IsAttackSlot(i)) continue;
                if (Config.IsAoeAttackSlot(i)) _aoeSlots.Add(i);
                else _singleSlots.Add(i);
            }
        }

        /// <summary>ลูปค้าง: หมุน AOE + แทรก 1T — ไม่คลิกมอนเพื่อเดิน</summary>
        private IEnumerator RangedCombatLoopCoroutine()
        {
            LogAttackSlotSummaryOnce();

            while (_farmEnabled && !_emergencyStop)
            {
                if (Config.BuffOnlyMode)
                {
                    _combatTarget = null;
                    yield return new WaitForSeconds(0.5f);
                    continue;
                }

                if (Config.MeleeClassMode || _player == null || !IsValid(_player))
                {
                    yield return new WaitForSeconds(0.2f);
                    continue;
                }

                RefreshAttackSlotLists();
                if (_aoeSlots.Count == 0 && _singleSlots.Count == 0)
                {
                    yield return new WaitForSeconds(0.25f);
                    continue;
                }

                var target = _combatTarget;
                bool isAlive = target != null && IsMonsterAlive(target);
                if (!isAlive)
                {
                    TryClearSkillReady();
                    if (_lastCombatTargetWasAlive && target != null)
                    {
                        // มอนเพิ่งตาย → หยุดสักครู่เหมือนคนเล่นจริงก่อนหาเป้าใหม่
                        _lastCombatTargetWasAlive = false;
                        yield return new WaitForSeconds(HumanBehavior.AfterKillDelay());
                    }
                    else
                        yield return new WaitForSeconds(Config.AoeHoldTickSec);
                    continue;
                }
                _lastCombatTargetWasAlive = true;

                float dist = DistanceTo(target);

                // ไกล — เดินอย่างเดียว ไม่เล็ง/ไม่ยิง
                if (dist > Config.AttackAoeEngageRange)
                {
                    TryMoveTowardTarget(target);
                    yield return new WaitForSeconds(Config.AoeHoldTickSec);
                    continue;
                }

                Vector3 targetPos = SafePos(target);

                // เมาส์เสมือนใกล้ตัว — ให้สกิลค้าง (โดยเฉพาะ 1T) ทำงานแม้เมาส์จริงอยู่นอกจอ
                if (Config.AttackPinMouseForSkills && !MenuController.Visible)
                    PinMouseNearPlayerForHold();

                // AOE ค้าง — หมุนช่อง (เข้าระยะแล้ว)
                if (_aoeSlots.Count > 0)
                {
                    int aoe = PickNextAoeSlot();
                    if (aoe >= 0)
                        TickAoeHold(aoe, targetPos);
                }

                // 1T ค้าง — ใกล้เป้า (เล็งที่มอนก่อนยืนยัน)
                // ถ้าไม่มี AOE เลย → ขยาย range 1T ให้เท่ากับ AOE engage range
                float singleRange = _aoeSlots.Count == 0
                    ? Config.AttackAoeEngageRange
                    : Config.AttackSingleEngageRange;
                if (_singleSlots.Count > 0 && dist <= singleRange)
                {
                    int st = PickReadySlot(_singleSlots);
                    if (st >= 0)
                    {
                        if (Config.SingleTargetUseHoldMode)
                            TickSingleTargetHold(st, target);
                        else if (_combatNearbyMonsterCount <= Config.SingleTargetWhenNearbyCountAtMost
                                 && Time.time - _lastSingleTargetAt >= Config.SingleTargetBetweenAoeSec)
                        {
                            var one = FireSingleTargetQuick(target, st);
                            while (one.MoveNext()) yield return one.Current;
                            _lastSingleTargetAt = Time.time;
                            TryClearSkillReady();
                            yield return new WaitForSeconds(Config.SingleTargetAfterCastPauseSec);
                            continue;
                        }
                    }
                }

                yield return new WaitForSeconds(Config.AoeHoldTickSec);
            }

            _rangedCombatLoopActive = false;
            _combatTarget = null;
            TryClearSkillReady();
        }

        private int PickReadySlot(List<int> slots)
        {
            for (int n = 0; n < slots.Count; n++)
            {
                int si = slots[n];
                if (!IsSkillOnCooldown(si) && _player.GetAssignedSkill(si) != null)
                    return si;
            }
            return -1;
        }

        private int PickNextAoeSlot()
        {
            if (_aoeSlots.Count == 0) return -1;
            for (int attempt = 0; attempt < _aoeSlots.Count; attempt++)
            {
                int idx = (_aoeSlotCursor + attempt) % _aoeSlots.Count;
                int si  = _aoeSlots[idx];
                if (IsSkillOnCooldown(si) || _player.GetAssignedSkill(si) == null)
                    continue;
                _aoeSlotCursor = (idx + 1) % _aoeSlots.Count;
                return si;
            }
            return -1;
        }

        private void TickAoeHold(int si, Vector3 groundPos)
        {
            if (_player == null || IsSkillOnCooldown(si)) return;

            Vector3 jitteredPos = HumanBehavior.ApplyPositionJitter(groundPos);
            PinMouseToWorld(jitteredPos);

            try { _player.ClickSkill(si); }
            catch { return; }

            if (!IsSkillAimingForSlot(si))
                return;

            _aimingAttackSlot = si;
            ConfirmGroundServerOnly(jitteredPos, si);
        }

        /// <summary>1T ค้าง: ส่ง SetHotkey(Skill1_X) + UnitId ผ่าน SendInputsToServer ตรงๆ</summary>
        private void TickSingleTargetHold(int si, MonsterController target)
        {
            if (_player == null || target == null || IsSkillOnCooldown(si)) return;

            DumpInputDiagOnce(_player);

            // rate-limit: กันส่ง cast ซ้ำถี่เกินไปต่อ slot
            // ใช้ SkillBetweenDelaySec เป็น minimum interval ระหว่าง cast
            float minInterval = Mathf.Max(Config.AoeHoldTickSec * 3f, Config.SkillBetweenDelaySec);
            if (Time.time - _lastCastSentAt[si] < minInterval) return;

            if (Config.SingleTargetPinMouseNearPlayer)
                PinMouseNearPlayerForHold();
            else
                PinMouseToWorld(SafePos(target));

            // วิธีหลัก: ส่ง Hotkey.Skill1_X + ClickSkillIndex + UnitId ผ่าน SendInputsToServer
            bool sent = CastSkillOnTarget(si, target);

            // fallback: ลอง CastOnTarget ผ่าน reflection ถ้า SendInputs ไม่ทำงาน
            if (!sent)
                TryCastOnTarget(target);

            // ลอง ClickSkill เผื่อเกมต้องการสัญญาณ client-side ด้วย
            try { _player.ClickSkill(si); } catch { }

            _lastCastSentAt[si] = Time.time;
        }

        private IEnumerator FireSingleTargetQuick(MonsterController target, int si)
        {
            if (_player == null || target == null) yield break;

            TryClearSkillReady();
            _aimingAttackSlot = -1;

            if (IsSkillOnCooldown(si))
                yield break;

            // rate-limit เหมือน TickSingleTargetHold
            float minInterval = Mathf.Max(Config.AoeHoldTickSec * 3f, Config.SkillBetweenDelaySec);
            if (Time.time - _lastCastSentAt[si] < minInterval)
                yield break;

            PinMouseNearPlayerForHold();

            // ใช้ CastSkillOnTarget (Hotkey-based) แทน ClickSkill + รอ aiming
            CastSkillOnTarget(si, target);
            try { _player.ClickSkill(si); } catch { }

            _lastCastSentAt[si] = Time.time;

            yield return new WaitForSeconds(Config.AttackConfirmClickDelaySec);
        }

        /// <summary>
        /// ยิงสกิล 1T บนเป้า — วิธีที่ถูกต้องตาม API เกม:
        /// SetHotkey(Skill1_X) + ClickSkillIndex + UnitId + Click → SendInputsToServer
        /// เหมือนกดปุ่ม Skill key แล้วคลิกที่มอน
        /// </summary>
        private bool CastSkillOnTarget(int si, MonsterController target)
        {
            if (_player == null || target == null) return false;
            EnsurePlayerControllerReflection();
            try
            {
                int unitId = target.NetworkObject.ObjectId;
                Vector3 mPos = SafePos(target);
                var dto = _player.currentInputs;
                dto.UnitId = unitId;
                dto.Click = true;
                dto.AltClick = false;
                dto.ClickPosition = new Vector3Int(
                    Mathf.RoundToInt(mPos.x),
                    Mathf.RoundToInt(mPos.y),
                    Mathf.RoundToInt(mPos.z));
                dto.ClickSkillIndex = si;
                dto.SetHotkey(GetSlotHotkey(si), true);
                dto.SkillHold = true;
                _player.SendInputsToServer(dto);
                if (Config.AttackDiagVerboseLog)
                    MelonLogger.Msg($"[ATK][{SlotKey(si)}] CastSkillOnTarget unit={unitId} hotkey={GetSlotHotkey(si)}");
                return true;
            }
            catch (Exception e)
            {
                MelonLogger.Warning($"[ATK][{SlotKey(si)}] CastSkillOnTarget: {e.GetType().Name}");
                return false;
            }
        }

        /// <summary>ลอง CastOnTarget ผ่าน reflection (server-authoritative cast)</summary>
        private bool TryCastOnTarget(MonsterController target)
        {
            EnsurePlayerControllerReflection();
            if (_castOnTargetMi == null || _player == null || target == null) return false;
            try
            {
                _castOnTargetMi.Invoke(_player, new object[] { target });
                return true;
            }
            catch { return false; }
        }

        private bool ConfirmGroundServerOnly(Vector3 worldPos, int slot)
        {
            if (_player == null) return false;
            try
            {
                var dto = _player.currentInputs;
                dto.UnitId = 0;
                dto.Click = true;
                dto.AltClick = false;
                dto.ClickPosition = new Vector3Int(
                    Mathf.RoundToInt(worldPos.x),
                    Mathf.RoundToInt(worldPos.y),
                    Mathf.RoundToInt(worldPos.z));
                _player.SendInputsToServer(dto);
                return true;
            }
            catch { return false; }
        }

        private bool ConfirmSingleTargetServerOnly(MonsterController target, int slot)
        {
            if (_player == null || target == null) return false;
            try
            {
                int unitId = target.NetworkObject.ObjectId;
                Vector3 mPos = SafePos(target);
                var dto = _player.currentInputs;
                dto.UnitId = unitId;
                dto.Click = true;
                dto.AltClick = false;
                dto.ClickPosition = new Vector3Int(
                    Mathf.RoundToInt(mPos.x),
                    Mathf.RoundToInt(mPos.y),
                    Mathf.RoundToInt(mPos.z));
                _player.SendInputsToServer(dto);
                return true;
            }
            catch { return false; }
        }

        // ══════════════════════════════════════════════════════
        //  Main loop
        // ══════════════════════════════════════════════════════

        private IEnumerator FarmLoop()
        {
            if (Config.BuffOnlyMode)
            {
                MelonLogger.Msg("[AutoFarm] Buff-only mode active: farm loop skipped");
                yield break;
            }

            MelonLogger.Msg(Config.MeleeClassMode
                ? "[AutoFarm] Farm loop เริ่ม — โหมดสายตี (บัฟ + ตีธรรมดา)"
                : "[AutoFarm] Farm loop เริ่มทำงาน");
            yield return new WaitForSeconds(HumanBehavior.StartDelay());

            while (_farmEnabled && !_emergencyStop)
            {
                if (Config.BuffOnlyMode)
                {
                    _combatTarget = null;
                    MelonLogger.Msg("[AutoFarm] Buff-only mode active: farm loop stopped");
                    yield break;
                }

                // ── auto-break (หยุดพักเหมือนคนเล่นจริง) ──────
                if (HumanBehavior.ShouldTakeBreak())
                {
                    float rem = HumanBehavior.BreakRemainingSeconds();
                    if (rem > 5f)
                        yield return new WaitForSeconds(5f);
                    else
                        yield return new WaitForSeconds(Mathf.Max(0.5f, rem));
                    continue;
                }

                // ── refresh player ─────────────────────────────
                if (!IsValid(_player))
                {
                    _player = FindLocalPlayer();
                    if (_player == null) { yield return new WaitForSeconds(2f); continue; }
                    MelonLogger.Msg($"[AutoFarm] Re-found: {_player.DisplayName}");
                }

                // ── player ตาย ─────────────────────────────────
                bool isDead;
                try   { isDead = !_player.Health.IsAlive; }
                catch { isDead = false; }
                if (isDead)
                {
                    MelonLogger.Msg("[AutoFarm] Player ตาย – รอฟื้น");
                    yield return new WaitForSeconds(HumanBehavior.DeathWait());
                    continue;
                }

                // ── ตรวจ player อื่น (ทุก StatusLogInterval) ───
                bool doLog = Time.time - _lastStatusLog >= Config.StatusLogIntervalSec;
                if (doLog) CheckNearbyPlayers();

                // ── สแกน scene ครั้งเดียว (รวมนับ minion ใน NearbyAllMap) ──
                ScanResult scan = ScanScene();
                _nearbyAllMap     = scan.NearbyAllMap;
                _nearbyAllMapTime = Time.time;

                if (Time.time - _lastMinionCheck >= Config.MinionGlobalCheckSec)
                    ApplyDueMinions(scan.NearbyAllMap);

                // ── log ─────────────────────────────────────────
                if (doLog)
                {
                    _lastStatusLog = Time.time;
                    string summary = MonsterSummary(scan.NearbyMap);
                    if (summary != _lastMonsterSummary)
                    {
                        _lastMonsterSummary = summary;
                        MelonLogger.Msg($"[AutoFarm] มอนในรัศมี: {summary}");
                    }
                    if (scan.Boss != null)
                    {
                        string bn = "?";
                        try { bn = CleanName(scan.Boss.DisplayName); } catch { }
                        float bd = Vector3.Distance(SafePos(_player), SafePos(scan.Boss));
                        MelonLogger.Msg($"[AutoFarm] !! BOSS อยู่ใกล้: {bn} ({bd:F1} หน่วย)");
                    }
                }

                // ── หนี boss ────────────────────────────────────
                if (scan.Boss != null)
                {
                    var flee = FleeFromCoroutine(scan.Boss);
                    while (flee.MoveNext()) yield return flee.Current;
                    continue;
                }

                // ── anti-idle kick ──────────────────────────────
                if (Time.time - _lastAntiIdle >= AntiIdleIntervalSec)
                    AntiIdle();

                // ── ไม่มีมอน ── เก็บของ + wander สุ่มแทนยืนนิ่ง ──────
                if (scan.Nearest == null)
                {
                    PickupNearbyDrops(scan.NearbyDrops);
                    Vector3 pPos = SafePos(_player);
                    if (pPos != Vector3.zero)
                    {
                        Vector3 wander = pPos + HumanBehavior.RandomWanderOffset();
                        try { _player.ProcessClickedPosition(wander); } catch { }
                    }
                    yield return new WaitForSeconds(1f + HumanBehavior.AfterWanderPause());
                    continue;
                }

                // ── stuck-target check ─────────────────────────
                int nearId = -1;
                try { nearId = scan.Nearest.NetworkObject.ObjectId; } catch { }

                if (nearId != _currentTargetId)
                {
                    // เปลี่ยนเป้าใหม่ — reset timer + HP tracking
                    _currentTargetId    = nearId;
                    _currentTargetSince = Time.time;
                    _currentTargetHp    = -1f;
                    _currentTargetHpAt  = -999f;
                }
                else if (nearId >= 0 && Time.time - _currentTargetSince >= StuckTargetSec)
                {
                    // ติดมอนเดิมนานเกิน StuckTargetSec — เช็คว่า HP ลดลงไหม
                    // ถ้า HP ลด = ยังตีโดนอยู่ → reset timer (ไม่ blacklist)
                    bool makingProgress = false;
                    try
                    {
                        float curHp = scan.Nearest.Health.HealthNormalised;
                        if (Time.time - _currentTargetHpAt >= HpProgressSec)
                        {
                            if (_currentTargetHp >= 0f && curHp < _currentTargetHp - 0.001f)
                            {
                                // HP ลดลง → ยังมีความคืบหน้า reset stuck timer
                                makingProgress = true;
                                _currentTargetSince = Time.time;
                            }
                            _currentTargetHp   = curHp;
                            _currentTargetHpAt = Time.time;
                        }
                        else if (_currentTargetHp >= 0f)
                        {
                            // ยังไม่ถึง check interval — ถ้า HP เคยลดมาก่อนก็ถือว่า progress
                            makingProgress = curHp < _currentTargetHp - 0.001f;
                        }
                    }
                    catch { }

                    if (!makingProgress)
                    {
                        // ไม่เห็น HP ลดเลย = ติดจริง → blacklist
                        _blacklist[nearId]  = Time.time + BlacklistDurSec;
                        _currentTargetId    = -1;
                        _currentTargetSince = Time.time;
                        _currentTargetHp    = -1f;
                        string stuckName = "?";
                        try { stuckName = CleanName(scan.Nearest.DisplayName); } catch { }
                        MelonLogger.Msg($"[AutoFarm] ติดมอนบัค '{stuckName}' — blacklist 30 วิ, เปลี่ยนเป้า");
                        yield return new WaitForSeconds(0.3f);
                        continue;
                    }
                }

                if (Config.MeleeClassMode)
                    EngageMeleeTarget(scan.Nearest);
                else
                {
                    _combatTarget = scan.Nearest;
                    _combatNearbyMonsterCount = CountMonstersInScan(scan.NearbyMap);
                }

                // ── เก็บของใกล้ตัวหลังสกิล ──────────────────────
                if (Time.time - _lastLootPickup >= Config.LootIntervalSec)
                    PickupNearbyDrops(scan.NearbyDrops);

                yield return new WaitForSeconds(Config.FarmLoopIntervalSec + HumanBehavior.LoopDelay());
            }

            MelonLogger.Msg("[AutoFarm] Farm loop หยุดทำงาน");
        }

        // ══════════════════════════════════════════════════════
        //  Auto Buff
        // ══════════════════════════════════════════════════════

        /// <summary>
        /// กด buff ที่หมดอายุ — ใช้ skill.IsOnCooldown เป็นตัวชี้วัดแทน timer
        /// CD อยู่ = บัฟยังใช้งาน, CD หมด = บัฟหมด → กดใหม่
        /// </summary>
        private void ApplyDueBuffs()
        {
            if (_player == null || _buffSequenceActive) return;

            // LogBuffDictionaries() — ปิดแล้ว (ใช้สำหรับ debug buff เท่านั้น)

            var due = new List<int>();
            for (int i = 0; i < Config.MaxSkillSlots; i++)
            {
                if (!Config.SlotEnabled[i]) continue;
                if (!Config.IsBuffSlot(i))  continue;
                if (_buffHolding[i])        continue;

                bool effectActive = IsBuffEffectActiveCached(i, Config.BuffCheckIntervalSec);

                // เรียนรู้พฤติกรรม StatusDisplays_C ของสกิลนี้
                if (effectActive)
                    _buffSeenActive[i] = true;
                else if (_buffSeenActive[i])
                    _buffExpiresCorrectly[i] = true;  // เคย active แล้วหายไป = expires ถูกต้อง

                if (_buffExpiresCorrectly[i])
                {
                    // StatusDisplays_C ลบถูกต้อง (เช่น EnchantArmorHoly, Endure)
                    // → กดเฉพาะตอน effect ไม่มี ไม่ใช้ timer
                    if (effectActive) continue;
                }
                else
                {
                    // StatusDisplays_C ไม่ลบ (เช่น HolyShield) หรือยังไม่รู้
                    // → ใช้ timer เป็นตัวกระตุ้น refresh
                    float elapsed  = _lastBuffTime[i] > 0f ? Time.time - _lastBuffTime[i] : float.MaxValue;
                    float minRetry = Mathf.Max(Config.BuffDurationSec[i], 10f);
                    if (effectActive && elapsed < minRetry) continue;
                }

                // กันสแปมสำหรับ buff toggle/passive ที่ไม่มี CD และ effect ไม่ปรากฏ:
                if (!effectActive && _buffVerifyState[i] == 3 && _lastBuffTime[i] > 0f)
                {
                    if (Time.time - _lastBuffTime[i] < NoCdBuffRetrySec) continue;
                }

                due.Add(i);
            }

            if (due.Count == 0) return;
            MelonCoroutines.Start(BuffSequenceCoroutine(due));
        }

        private IEnumerator BuffSequenceCoroutine(List<int> slots)
        {
            _buffSequenceActive = true;
            try
            {
                for (int n = 0; n < slots.Count; n++)
                {
                    int slot = slots[n];
                    var hold = BuffHoldSlotCoroutine(slot, n + 1, slots.Count);
                    while (hold.MoveNext()) yield return hold.Current;
                    if (n < slots.Count - 1)
                        yield return new WaitForSeconds(Config.BuffBetweenSec);
                }
            }
            finally
            {
                _buffSequenceActive = false;
            }
        }

        private IEnumerator BuffHoldSlotCoroutine(int slot, int order, int total)
        {
            _buffHolding[slot]     = true;
            _lastBuffTime[slot]    = Time.time;
            _buffVerifyState[slot] = 1;
            _buffPending[slot]     = false;

            string key = slot < Config.SlotKeyName.Length ? Config.SlotKeyName[slot] : slot.ToString();
            MelonLogger.Msg($"[Buff] [{key}] ({order}/{total}) กด {Config.BuffPressCount} ครั้ง...");

            for (int i = 0; i < Config.BuffPressCount; i++)
            {
                if (_player == null || !IsValid(_player)) break;
                try { _player.ClickSkill(slot); }
                catch (Exception e)
                {
                    _buffVerifyState[slot] = 3;
                    MelonLogger.Msg($"[Buff] slot {slot} err: {e.GetType().Name}");
                    _buffHolding[slot] = false;
                    yield break;
                }
                if (i < Config.BuffPressCount - 1)
                    yield return new WaitForSeconds(Config.BuffPressSec);
            }

            // รอสักครู่แล้วเช็ค IsBuffEffectActive — ถ้าเจอให้ verify เป็น ✓ และไม่ต้องเช็ค CD อีก
            yield return new WaitForSeconds(NoCdBuffEffectCheckSec);
            bool effectFoundAfterPress = false;
            try { effectFoundAfterPress = IsBuffEffectActive(slot); }
            catch { }

            if (effectFoundAfterPress)
            {
                _buffVerifyState[slot] = 2;   // ✓ เจอ effect — ไม่ต้องเช็ค CD
                _buffSeenActive[slot]  = true;
                MelonLogger.Msg($"[Buff] [{key}] ✓ effect ขึ้นหลังกด");
                // ไม่ set _buffPending เพื่อไม่ให้ ProcessBuffVerifications ทับ state
            }
            else
            {
                _buffPending[slot] = true;   // ให้ ProcessBuffVerifications เช็ค CD ต่อ
            }
            _buffHolding[slot] = false;
        }

        /// <summary>เสกมินเนียน — ใช้ NearbyAllMap จาก ScanScene (ไม่สแกนซ้ำ)</summary>
        private void ApplyDueMinions(Dictionary<string, int> nearbyAll)
        {
            if (_player == null || _buffSequenceActive) return;
            _lastMinionCheck = Time.time;

            nearbyAll ??= new Dictionary<string, int>();
            string avoidSummary = MinionAvoidSummary(nearbyAll);
            _lastMinionLogSummary = avoidSummary;

            for (int i = 0; i < Config.MaxSkillSlots; i++)
            {
                if (!Config.SlotEnabled[i] || !Config.IsMinionSlot(i)) continue;

                string name = Config.MinionSlotName[i];
                if (string.IsNullOrWhiteSpace(name)) continue;
                name = name.Trim();

                int want = Mathf.Max(1, Config.MinionDesiredCount[i]);
                nearbyAll.TryGetValue(name, out int have);
                if (have >= want) continue;

                if (Time.time < _minionGraceUntil[i]) continue;

                float interval = Config.MinionRetryIntervalSec;
                if (Time.time - _lastMinionTry[i] < interval) continue;

                try
                {
                    var skill = _player.GetAssignedSkill(i);
                    if (skill != null)
                    {
                        bool onCd = false;
                        try { onCd = skill.IsOnCooldown; } catch { }
                        if (onCd) continue;
                    }
                }
                catch { }

                try
                {
                    _player.ClickSkill(i);
                    _lastMinionTry[i]    = Time.time;
                    _minionGraceUntil[i] = Time.time + Config.MinionGraceSec;

                    string key = i < Config.SlotKeyName.Length ? Config.SlotKeyName[i] : i.ToString();
                    MelonLogger.Msg($"[Minion] [{key}] เสก '{name}' ({have}/{want})");
                }
                catch (Exception e)
                {
                    MelonLogger.Msg($"[Minion] slot {i} err: {e.GetType().Name}");
                }
            }
        }

        private bool _attackSlotSummaryLogged;

        private static readonly BindingFlags _pcMemberFlags =
            BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

        // ── Hotkey map: slot index → Hotkey.Skill1_X (แถวหลัก 10 ช่อง) ──────
        private static readonly Hotkey[] _skillHotkeyRow1 = new Hotkey[]
        {
            Hotkey.Skill1_1, Hotkey.Skill1_2, Hotkey.Skill1_3, Hotkey.Skill1_4,
            Hotkey.Skill1_5, Hotkey.Skill1_6, Hotkey.Skill1_7, Hotkey.Skill1_8,
            Hotkey.Skill1_9, Hotkey.Skill1_0
        };

        private static Hotkey GetSlotHotkey(int si) =>
            (si >= 0 && si < _skillHotkeyRow1.Length) ? _skillHotkeyRow1[si] : Hotkey.Skill1_1;

        private static MethodInfo _readySkillMi;
        private static MethodInfo _clearSkillReadyMi;
        private static MethodInfo _castOnTargetMi;
        private static FieldInfo  _clickSkillIndexFi;
        private static FieldInfo  _readySkillIndicatorFi;
        private static FieldInfo  _castTargetFi;
        private static FieldInfo  _castPositionFi;
        private static bool       _pcReflectionWarned;

        [DllImport("user32.dll")]
        private static extern bool SetCursorPos(int x, int y);

        /// <summary>ช่องที่เพิ่งกด — กัน SkillReady ค้างจาก AOE ไปรบกวน 1T (clickIdx มักเป็น -1)</summary>
        private int   _aimingAttackSlot = -1;

        private static string SlotKey(int si) =>
            si < Config.SlotKeyName.Length ? Config.SlotKeyName[si] : si.ToString();

        private static string SlotLabel(int si) => $"[{SlotKey(si)}] index={si}";

        private static bool _pcReflectionScanned;

        private static void DumpInputDiagOnce(PlayerController player) { } // diagnostic เก่า ปิดแล้ว

        private static void EnsurePlayerControllerReflection()
        {
            if (_pcReflectionScanned) return;
            _pcReflectionScanned = true;
            var t = typeof(PlayerController);
            _readySkillMi = t.GetMethod("ReadySkill", _pcMemberFlags);
            _clearSkillReadyMi = t.GetMethod("ClearSkillReady", _pcMemberFlags);
            _castOnTargetMi = t.GetMethod("CastOnTarget", _pcMemberFlags);
            _clickSkillIndexFi = t.GetField("ClickSkillIndex", _pcMemberFlags);
            _readySkillIndicatorFi = t.GetField("ReadySkillIndicator", _pcMemberFlags);
            _castTargetFi = t.GetField("CastTarget", _pcMemberFlags);
            _castPositionFi = t.GetField("CastPosition", _pcMemberFlags);
        }

        private void TryClearSkillReady()
        {
            _aimingAttackSlot = -1;
            EnsurePlayerControllerReflection();
            if (_clearSkillReadyMi == null || _player == null) return;
            try { _clearSkillReadyMi.Invoke(_player, null); }
            catch { }
        }

        private bool HasReadySkillIndicator()
        {
            EnsurePlayerControllerReflection();
            if (_readySkillIndicatorFi == null || _player == null) return false;
            try { return _readySkillIndicatorFi.GetValue(_player) != null; }
            catch { return false; }
        }

        private int GetClickSkillIndex()
        {
            EnsurePlayerControllerReflection();
            if (_clickSkillIndexFi == null || _player == null) return -1;
            try { return (int)_clickSkillIndexFi.GetValue(_player); }
            catch { return -1; }
        }

        private bool TryInvokeReadySkill(int si)
        {
            EnsurePlayerControllerReflection();
            if (_readySkillMi == null || _player == null) return false;
            try
            {
                _readySkillMi.Invoke(_player, new object[] { si, false });
                return true;
            }
            catch { return false; }
        }

        private bool IsSkillAiming()
        {
            try { return _player != null && _player.SkillReady != null; }
            catch { return false; }
        }

        private bool IsSkillAimingForSlot(int si)
        {
            try
            {
                int idx = GetClickSkillIndex();
                if (idx >= 0)
                    return idx == si;
            }
            catch { }

            // clickIdx มักเป็น -1 — ใช้เฉพาะช่องที่เพิ่งกดในรอบนี้ ไม่ยืม SkillReady จากช่องอื่น
            if (_aimingAttackSlot == si && IsSkillAiming())
                return true;
            return false;
        }

        // cache SkillState.Id ต่อ slot (ไม่เปลี่ยนระหว่าง session)
        private readonly string[] _buffEffectId = new string[Config.MaxSkillSlots];

        // เรียนรู้พฤติกรรม StatusDisplays_C ต่อ slot
        // _buffSeenActive       = เคยเห็น active=True อย่างน้อยครั้งนึง
        // _buffExpiresCorrectly = เคยเห็น active=True แล้วกลายเป็น False → StatusDisplays_C ลบถูกต้อง
        private readonly bool[] _buffSeenActive        = new bool[Config.MaxSkillSlots];
        private readonly bool[] _buffExpiresCorrectly  = new bool[Config.MaxSkillSlots];

        /// <summary>
        /// ตรวจว่า buff slot นั้นยังมีผลอยู่บน player หรือไม่
        /// ใช้ status.EffectsDictionary และ SkillDisplays_C
        /// แทนการตรวจ IsOnCooldown (ซึ่ง CD = 0.3s สั้นเกินไป)
        /// </summary>
        private void LogBuffDictionaries()
        {
            if (_player == null) return;
            try
            {
                var status = _player.Status;
                if (status == null) return;

                // Attunements (Paladin-style buffs / stances)
                var attune = status.Attunements;
                var sbAt = new System.Text.StringBuilder();
                if (attune != null)
                    foreach (var a in attune) sbAt.Append(a).Append(", ");
                MelonLogger.Msg($"[BuffDict] Attunements:       {(sbAt.Length > 0 ? sbAt.ToString() : "(empty)")}");

                // EffectsDictionary
                var effDict = status.EffectsDictionary;
                var sbEff = new System.Text.StringBuilder();
                if (effDict != null) { var en = effDict.GetEnumerator(); while (en.MoveNext()) sbEff.Append(en.Current.Key).Append(", "); }
                MelonLogger.Msg($"[BuffDict] EffectsDictionary: {(sbEff.Length > 0 ? sbEff.ToString() : "(empty)")}");

                // SkillDisplays_C
                var skillDisp = status.SkillDisplays_C;
                var sbSk = new System.Text.StringBuilder();
                if (skillDisp != null) { var en = skillDisp.GetEnumerator(); while (en.MoveNext()) sbSk.Append(en.Current.Key).Append(", "); }
                MelonLogger.Msg($"[BuffDict] SkillDisplays_C:  {(sbSk.Length > 0 ? sbSk.ToString() : "(empty)")}");

                // StatusDisplays_C
                var statDisp = status.StatusDisplays_C;
                var sbSd = new System.Text.StringBuilder();
                if (statDisp != null) { var en = statDisp.GetEnumerator(); while (en.MoveNext()) sbSd.Append(en.Current.Key).Append(", "); }
                MelonLogger.Msg($"[BuffDict] StatusDisplays_C: {(sbSd.Length > 0 ? sbSd.ToString() : "(empty)")}");

                // Effects list
                var effects = status.Effects;
                var sbEf2 = new System.Text.StringBuilder();
                if (effects != null) foreach (var e2 in effects) try { sbEf2.Append(e2.Config?.Id ?? "?").Append(", "); } catch { sbEf2.Append("? "); }
                MelonLogger.Msg($"[BuffDict] Effects list:      {(sbEf2.Length > 0 ? sbEf2.ToString() : "(empty)")}");

                // แสดง effectId ที่ bot ใช้ตรวจแต่ละ buff slot
                for (int i = 0; i < Config.MaxSkillSlots; i++)
                {
                    if (!Config.SlotEnabled[i] || !Config.IsBuffSlot(i)) continue;
                    string id = _buffEffectId[i];
                    if (string.IsNullOrEmpty(id))
                    {
                        var sk = _player.GetAssignedSkill(i);
                        id = sk != null ? sk.Id : "(null)";
                    }
                    bool active = IsBuffEffectActive(i);
                    string key = i < Config.SlotKeyName.Length ? Config.SlotKeyName[i] : i.ToString();
                    MelonLogger.Msg($"[BuffDict] slot[{key}] skillId='{id}' active={active}");
                }
            }
            catch (Exception e) { MelonLogger.Msg($"[BuffDict] err: {e.Message}"); }
        }

        private bool IsBuffEffectActive(int slot)
        {
            if (_player == null) return false;
            try
            {
                var status = _player.Status;
                if (status == null) return false;

                // หา skill ID จาก SkillState.Id (cache ไว้)
                string effectId = _buffEffectId[slot];
                if (string.IsNullOrEmpty(effectId))
                {
                    var skillState = _player.GetAssignedSkill(slot);
                    if (skillState == null) return false;
                    effectId = skillState.Id;
                    if (string.IsNullOrEmpty(effectId)) return false;
                    _buffEffectId[slot] = effectId;
                }

                // 1. ตรวจ Attunements (Paladin stances / long-duration self-buffs)
                var attune = status.Attunements;
                if (attune != null)
                    foreach (var a in attune)
                        if (a == effectId) return true;

                // 2. ตรวจ EffectsDictionary (timed active effects)
                var effDict = status.EffectsDictionary;
                if (effDict != null && effDict.ContainsKey(effectId))
                    return true;

                // 3. ตรวจ SkillDisplays_C (client-side skill buff icon)
                var skillDisp = status.SkillDisplays_C;
                if (skillDisp != null && skillDisp.ContainsKey(effectId))
                    return true;

                // 4. ตรวจ StatusDisplays_C
                var statDisp = status.StatusDisplays_C;
                if (statDisp != null && statDisp.ContainsKey(effectId))
                    return true;

                return false;
            }
            catch { return false; }
        }

        private bool IsBuffEffectActiveCached(int slot, float ttl)
        {
            if (slot < 0 || slot >= Config.MaxSkillSlots) return false;
            if (ttl > 0f && Time.time - _buffActiveCacheAt[slot] < ttl)
                return _buffActiveCache[slot];

            bool active = IsBuffEffectActive(slot);
            _buffActiveCache[slot] = active;
            _buffActiveCacheAt[slot] = Time.time;
            return active;
        }

        private bool IsSkillOnCooldown(int si)
        {
            if (_player == null) return false;
            try
            {
                var skill = _player.GetAssignedSkill(si);
                return skill != null && skill.IsOnCooldown;
            }
            catch { return false; }
        }

        private bool TryActivateSkillSlot(int si, out bool enteredCd)
        {
            enteredCd = false;
            if (_player == null) return false;

            bool cdBefore = IsSkillOnCooldown(si);
            var skill = _player.GetAssignedSkill(si);
            if (skill == null)
            {
                MelonLogger.Warning($"[ATK]{SlotLabel(si)} ช่องว่าง (GetAssignedSkill=null) — ตั้งสกิลให้ตรงปุ่ม {SlotKey(si)} ในเมนู");
                return false;
            }

            if (IsSkillAimingForSlot(si))
                return true;

            _aimingAttackSlot = -1;
            try { _player.ClickSkill(si); }
            catch (Exception e)
            {
                MelonLogger.Warning($"[ATK]{SlotLabel(si)} ClickSkill: {e.GetType().Name}");
                return false;
            }

            if (!IsSkillAimingForSlot(si))
            {
                bool usedReady = TryInvokeReadySkill(si);
                if (!usedReady && !_pcReflectionWarned && Config.AttackDiagVerboseLog)
                {
                    _pcReflectionWarned = true;
                    MelonLogger.Msg("[ATK] ไม่พบ ReadySkill ผ่าน reflection — ใช้ ClickSkill อย่างเดียว");
                }
            }

            if (!IsSkillAimingForSlot(si))
            {
                try { _player.ClickSkill(si); }
                catch { }
            }

            enteredCd = IsSkillOnCooldown(si) && !cdBefore;
            if (IsSkillAimingForSlot(si))
                _aimingAttackSlot = si;
            return true;
        }

        private string DescribeSkillSlot(int si)
        {
            if (_player == null) return "no player";
            try
            {
                var skill = _player.GetAssignedSkill(si);
                if (skill == null) return "skill=null (ปุ่มว่าง?)";
                bool onCd = false;
                float cd = 0f;
                try
                {
                    onCd = skill.IsOnCooldown;
                    cd   = skill.CooldownValue;
                }
                catch { }
                string style = Config.IsAoeAttackSlot(si) ? "AOE" : "1T";
                int clickIdx = GetClickSkillIndex();
                return $"style={style} cd={(onCd ? $"{cd:F1}s" : "ready")} aiming={IsSkillAiming()} clickIdx={clickIdx}";
            }
            catch (Exception e) { return $"err={e.GetType().Name}"; }
        }

        private void LogAttackSlotSummaryOnce()
        {
            if (!Config.AttackDiagLogSlotSummary || _attackSlotSummaryLogged) return;
            _attackSlotSummaryLogged = true;

            MelonLogger.Msg($"[ATK] === สรุปช่องโจมตี | melee={Config.MeleeClassMode} waitReady={Config.SkillReadyWaitSec:F1}s ===");
            int atkCount = 0;
            for (int i = 0; i < Config.MaxSkillSlots; i++)
            {
                if (!Config.SlotEnabled[i]) continue;
                string kind = Config.SlotKind[i].ToString();
                if (Config.IsAttackSlot(i))
                {
                    atkCount++;
                    MelonLogger.Msg($"[ATK] {SlotLabel(i)} ON kind=ATK {DescribeSkillSlot(i)}");
                }
                else if (Config.AttackDiagVerboseLog)
                    MelonLogger.Msg($"[ATK] [{SlotKey(i)}] ON kind={kind}");
            }
            if (!Config.MeleeClassMode && atkCount == 0)
                MelonLogger.Warning("[ATK] ไม่มีช่อง ATK เปิด — จะไม่กดสกิลโจมตี (มีแต่เดินเข้าเป้า/ตีธรรมดาถ้ามีอย่างอื่น)");
        }

        /// <returns>true ถ้าเห็น SkillReady ภายในเวลาที่กำหนด</returns>
        private IEnumerator WaitForSkillReadyCoroutine(int slot, float waitStart)
        {
            float deadline = waitStart + Config.SkillReadyWaitSec;
            while (Time.time < deadline)
            {
                if (IsSkillAimingForSlot(slot)) yield break;
                yield return new WaitForSeconds(0.05f);
            }
        }

        /// <summary>คลิกยืนยันเป้าเดียว — ส่ง Click ไป server เฉพาะตอนเล็งสกิล (กันตีธรรมดา)</summary>
        private bool ConfirmSingleTargetClick(MonsterController target, int slot, int attempt)
        {
            if (_player == null || target == null) return false;

            if (!IsSkillAimingForSlot(slot))
            {
                if (Config.AttackDiagVerboseLog)
                    MelonLogger.Warning($"[ATK]{SlotLabel(slot)} ยืนยัน #{attempt}: ข้าม — ไม่ได้เล็ง");
                return false;
            }

            try { _player.ProcessClickedUnit(target); }
            catch (Exception e)
            {
                MelonLogger.Warning($"[ATK][{SlotKey(slot)}] ProcessClickedUnit: {e.GetType().Name}");
                return false;
            }

            try
            {
                int unitId = target.NetworkObject.ObjectId;
                Vector3 mPos = SafePos(target);
                var dto = _player.currentInputs;
                dto.UnitId = unitId;
                dto.Click = true;
                dto.AltClick = false;
                dto.ClickPosition = new Vector3Int(
                    Mathf.RoundToInt(mPos.x),
                    Mathf.RoundToInt(mPos.y),
                    Mathf.RoundToInt(mPos.z));
                _player.SendInputsToServer(dto);
                if (Config.AttackDiagVerboseLog)
                    MelonLogger.Msg($"[ATK][{SlotKey(slot)}] ยืนยัน #{attempt}: คลิกเป้า unit={unitId} ✓");
                return true;
            }
            catch (Exception e)
            {
                MelonLogger.Warning($"[ATK][{SlotKey(slot)}] SendInputs: {e.GetType().Name}");
                return false;
            }
        }

        /// <summary>คลิกยืนยัน AOE ลงพื้น — ส่ง Click เฉพาะตอนเล็งสกิล</summary>
        private bool ConfirmGroundClick(Vector3 worldPos, int slot, int attempt)
        {
            if (_player == null) return false;

            if (!IsSkillAimingForSlot(slot))
            {
                if (Config.AttackDiagVerboseLog)
                    MelonLogger.Warning($"[ATK]{SlotLabel(slot)} AOE #{attempt}: ข้าม — ไม่ได้เล็ง");
                return false;
            }

            try { _player.ProcessClickedPosition(worldPos); }
            catch (Exception e)
            {
                MelonLogger.Warning($"[ATK][{SlotKey(slot)}] ProcessClickedPosition: {e.GetType().Name}");
                return false;
            }

            try
            {
                var dto = _player.currentInputs;
                dto.UnitId = 0;
                dto.Click = true;
                dto.AltClick = false;
                dto.ClickPosition = new Vector3Int(
                    Mathf.RoundToInt(worldPos.x),
                    Mathf.RoundToInt(worldPos.y),
                    Mathf.RoundToInt(worldPos.z));
                _player.SendInputsToServer(dto);
                if (Config.AttackDiagVerboseLog)
                    MelonLogger.Msg($"[ATK][{SlotKey(slot)}] AOE #{attempt}: คลิกพื้น ✓");
                return true;
            }
            catch (Exception e)
            {
                MelonLogger.Warning($"[ATK][{SlotKey(slot)}] AOE SendInputs: {e.GetType().Name}");
                return false;
            }
        }

        /// <summary>ยืนยันเป้าโดยไม่ส่ง SendInputs — กรณี SkillReady อ่านไม่ได้แต่เกมเล็งอยู่จริง</summary>
        private bool ConfirmSingleTargetSoft(MonsterController target, int slot)
        {
            if (_player == null || target == null) return false;
            try
            {
                _player.ProcessClickedUnit(target);
                if (Config.AttackDiagVerboseLog)
                    MelonLogger.Msg($"[ATK]{SlotLabel(slot)} soft-confirm เป้า (ไม่ SendInputs)");
                return true;
            }
            catch (Exception e)
            {
                MelonLogger.Warning($"[ATK]{SlotLabel(slot)} soft-confirm: {e.GetType().Name}");
                return false;
            }
        }

        /// <summary>ยืนยันเป้า + SendInputs แม้ SkillReady อ่านไม่ได้ (เครื่องที่ soft อย่างเดียวไม่ยิง)</summary>
        private bool ConfirmSingleTargetServer(MonsterController target, int slot)
        {
            if (_player == null || target == null) return false;

            try { _player.ProcessClickedUnit(target); }
            catch (Exception e)
            {
                MelonLogger.Warning($"[ATK]{SlotLabel(slot)} server-confirm ProcessClickedUnit: {e.GetType().Name}");
                return false;
            }

            try
            {
                int unitId = target.NetworkObject.ObjectId;
                Vector3 mPos = SafePos(target);
                var dto = _player.currentInputs;
                dto.UnitId = unitId;
                dto.Click = true;
                dto.AltClick = false;
                dto.ClickPosition = new Vector3Int(
                    Mathf.RoundToInt(mPos.x),
                    Mathf.RoundToInt(mPos.y),
                    Mathf.RoundToInt(mPos.z));
                _player.SendInputsToServer(dto);
                if (Config.AttackDiagVerboseLog)
                    MelonLogger.Msg($"[ATK]{SlotLabel(slot)} server-confirm เป้า unit={unitId} (ไม่มี SkillReady)");
                return true;
            }
            catch (Exception e)
            {
                MelonLogger.Warning($"[ATK]{SlotLabel(slot)} server-confirm SendInputs: {e.GetType().Name}");
                return false;
            }
        }

        private bool ConfirmGroundSoft(Vector3 worldPos, int slot)
        {
            if (_player == null) return false;
            try
            {
                _player.ProcessClickedPosition(worldPos);
                if (Config.AttackDiagVerboseLog)
                    MelonLogger.Msg($"[ATK]{SlotLabel(slot)} soft-confirm AOE (ไม่ SendInputs)");
                return true;
            }
            catch (Exception e)
            {
                MelonLogger.Warning($"[ATK]{SlotLabel(slot)} soft-AOE: {e.GetType().Name}");
                return false;
            }
        }

        /// <summary>ลำดับยิง: 1T ก่อน AOE — ลดโหมดเล็งค้างจาก AOE ไปบล็อกปุ่ม 4</summary>
        private static IEnumerable<int> AttackSlotOrder()
        {
            for (int pass = 0; pass < 2; pass++)
            {
                for (int si = 0; si < Config.MaxSkillSlots; si++)
                {
                    if (!Config.SlotEnabled[si] || !Config.IsAttackSlot(si)) continue;
                    bool aoe = Config.IsAoeAttackSlot(si);
                    if (pass == 0 && !aoe) yield return si;
                    if (pass == 1 && aoe) yield return si;
                }
            }
        }

        /// <summary>
        /// ช่อง ATK 1T: กดสกิล → รอเล็ง (SkillReady) → คลิกเป้าอีกครั้ง | AOE: กดสกิล → คลิกพื้น
        /// </summary>
        private IEnumerator UseAttackSlotsCoroutine(MonsterController target)
        {
            if (_player == null || target == null) yield break;

            LogAttackSlotSummaryOnce();
            TryClearSkillReady();

            Vector3 targetPos = SafePos(target);
            string targetName = "?";
            try { targetName = CleanName(target.DisplayName); } catch { }

            bool anyAttack = false;
            int  castOk = 0;
            int  castSkip = 0;
            int  castMeleeMisclick = 0;

            foreach (int si in AttackSlotOrder())
            {
                bool isAoe = Config.IsAoeAttackSlot(si);

                if (IsSkillOnCooldown(si))
                {
                    castSkip++;
                    if (Config.AttackDiagVerboseLog)
                        MelonLogger.Msg($"[ATK]{SlotLabel(si)} ข้าม — ยัง CD");
                    continue;
                }

                bool alreadyAiming = IsSkillAimingForSlot(si);
                if (Config.AttackDiagVerboseLog)
                    MelonLogger.Msg($"[ATK]{SlotLabel(si)} → เป้า {targetName} | {DescribeSkillSlot(si)}");

                bool enteredCd = false;
                bool activated = alreadyAiming || TryActivateSkillSlot(si, out enteredCd);

                if (!activated)
                {
                    castSkip++;
                    if (Config.AttackDiagVerboseLog)
                        MelonLogger.Warning($"[ATK]{SlotLabel(si)} ข้าม — กดสกิลไม่ได้ (ช่องว่าง/CD)");
                    continue;
                }

                float waitStart = Time.time;
                float waited    = 0f;
                bool readyNow   = alreadyAiming;

                if (!alreadyAiming)
                {
                    var waitReady = WaitForSkillReadyCoroutine(si, waitStart);
                    while (waitReady.MoveNext()) yield return waitReady.Current;
                    readyNow = IsSkillAimingForSlot(si);
                    waited   = Time.time - waitStart;
                }

                if (enteredCd && !readyNow)
                {
                    if (Config.AttackDiagVerboseLog)
                        MelonLogger.Msg($"[ATK]{SlotLabel(si)} FastCast/CD หลังกด ({waited:F2}s)");
                    castOk++;
                    anyAttack = true;
                    yield return new WaitForSeconds(Config.SkillBetweenDelaySec);
                    continue;
                }

                bool confirmed = false;
                if (readyNow)
                {
                    if (Config.AttackDiagVerboseLog)
                        MelonLogger.Msg($"[ATK]{SlotLabel(si)} เล็งภายใน {waited:F2}s");

                    if (isAoe)
                    {
                        for (int r = 0; r < Config.SingleTargetConfirmRetries; r++)
                        {
                            if (ConfirmGroundClick(targetPos, si, r + 1))
                            {
                                confirmed = true;
                                break;
                            }
                            yield return new WaitForSeconds(Config.AttackConfirmClickDelaySec);
                        }
                    }
                    else
                    {
                        for (int r = 0; r < Config.SingleTargetConfirmRetries; r++)
                        {
                            if (ConfirmSingleTargetClick(target, si, r + 1))
                            {
                                confirmed = true;
                                if (!IsSkillAimingForSlot(si)) break;
                            }
                            else
                                castMeleeMisclick++;
                            yield return new WaitForSeconds(Config.AttackConfirmClickDelaySec);
                            if (!IsSkillAimingForSlot(si) && confirmed) break;
                        }
                    }
                }
                else if (Config.AttackSoftConfirmFallback)
                {
                    MelonLogger.Warning(
                        $"[ATK]{SlotLabel(si)} SkillReady ไม่ขึ้นหลัง {waited:F2}s ({DescribeSkillSlot(si)}) — ลองยืนยันเป้า");
                    yield return new WaitForSeconds(0.08f);
                    if (isAoe)
                        confirmed = ConfirmGroundSoft(targetPos, si);
                    else
                    {
                        confirmed = ConfirmSingleTargetSoft(target, si);
                        yield return new WaitForSeconds(0.1f);
                        if (!IsSkillOnCooldown(si) && Config.AttackServerConfirmWithoutReady)
                            confirmed = ConfirmSingleTargetServer(target, si) || confirmed;
                    }
                    if (confirmed)
                        yield return new WaitForSeconds(0.15f);
                    if (IsSkillOnCooldown(si))
                        confirmed = true;
                }
                else
                {
                    MelonLogger.Warning(
                        $"[ATK]{SlotLabel(si)} ไม่เข้าโหมดเล็งหลัง {waited:F2}s — ข้าม (ตั้ง AttackSoftConfirmFallback=true เพื่อลองยืนยัน)");
                    castSkip++;
                    anyAttack = true;
                    yield return new WaitForSeconds(Config.SkillBetweenDelaySec);
                    continue;
                }

                if (confirmed) castOk++;
                else
                {
                    castSkip++;
                    MelonLogger.Warning($"[ATK]{SlotLabel(si)} ยืนยันไม่สำเร็จ — ตรวจปุ่ม {SlotKey(si)} ในเมนูตรงแถบสกิลเกม");
                }

                anyAttack = true;
                TryClearSkillReady();
                yield return new WaitForSeconds(isAoe
                    ? Config.AttackBetweenAoeSec
                    : Config.SkillBetweenDelaySec);
            }

            TryClearSkillReady();

            if (anyAttack && Config.AttackDiagVerboseLog)
                MelonLogger.Msg($"[ATK] รอบนี้: ยิงสกิล={castOk} ข้าม={castSkip} คลิกถูกข้าม={castMeleeMisclick}");

            if (anyAttack)
                yield return new WaitForSeconds(HumanBehavior.SkillHoldTick());
        }

        /// <summary>
        /// สายตี: เดินเข้าเป้า (ProcessClickedUnit) + ส่งคลิกโจมตีไป server (UnitId + Click)
        /// </summary>
        private void EngageMeleeTarget(MonsterController target)
        {
            if (_player == null || target == null) return;

            // throttle การส่ง ProcessClickedUnit — ถ้าส่งถี่เกิน 0.2s ต่อครั้งเกมจะ
            // ตีความว่าคลิกใหม่ทุกเฟรม ทำให้ตัวละครหยุด-เริ่มเดินซ้ำๆ (ตุกๆ)
            Vector3 pPos  = SafePos(_player);
            Vector3 tPos  = SafePos(target);
            float   dist  = Vector3.Distance(pPos, tPos);
            bool needMove = dist > Config.MeleeAttackRange;

            if (needMove && Time.time - _lastMoveClickAt >= Config.MoveClickIntervalSec)
            {
                Vector3? bypass = GetPortalBypass(pPos, tPos);
                if (bypass.HasValue)
                    try { _player.ProcessClickedPosition(HumanBehavior.ApplyPositionJitter(bypass.Value)); } catch { }
                else
                    try { _player.ProcessClickedPosition(HumanBehavior.ApplyPositionJitter(tPos)); } catch { }
                _lastMoveClickAt = Time.time;
            }
            else if (!needMove)
            {
                // ถึงระยะแล้ว — ส่ง 1 ครั้งเพื่อหยุดเดินและ lock เป้า
                if (Time.time - _lastMoveClickAt >= Config.MoveClickIntervalSec)
                {
                    try { _player.ProcessClickedUnit(target); } catch { }
                    _lastMoveClickAt = Time.time;
                }
            }

            if (dist > Config.MeleeAttackRange) return;

            try
            {
                int unitId = target.NetworkObject.ObjectId;
                Vector3 mPos = SafePos(target);
                var dto = _player.currentInputs;
                dto.UnitId = unitId;
                dto.Click = true;
                dto.AltClick = false;
                dto.ClickPosition = new Vector3Int(
                    Mathf.RoundToInt(mPos.x),
                    Mathf.RoundToInt(mPos.y),
                    Mathf.RoundToInt(mPos.z));
                _player.SendInputsToServer(dto);
            }
            catch (Exception e)
            {
                MelonLogger.Msg($"[AutoFarm] melee attack input: {e.GetType().Name}");
            }
        }

        // ══════════════════════════════════════════════════════
        //  Anti-Idle
        // ══════════════════════════════════════════════════════

        private void AntiIdle()
        {
            _lastAntiIdle = Time.time;
            if (_player == null) return;
            try { _player.ResetIdle(); }
            catch { }
        }

        // ══════════════════════════════════════════════════════
        //  Pickup helpers
        // ══════════════════════════════════════════════════════

        private void PickupNearbyDrops(List<LootDrop> drops)
        {
            if (drops == null || drops.Count == 0) return;
            _lastLootPickup = Time.time;

            Vector3 pPos = SafePos(_player);

            // ── วิธีที่ถูกต้อง: ส่ง Hotkey.Pickup ผ่าน SendInputsToServer
            // เหมือนผู้เล่นกด V — server process Hotkey.Pickup แล้วเก็บของในรัศมี

            // ── 1. กด Hotkey.Pickup (V) ผ่าน input system
            string pickupHotkeyResult = "ok";
            try
            {
                var dto = _player.currentInputs;
                dto.SetHotkey(Hotkey.Pickup, true);
                dto.AreaLoot = true;
                _player.SendInputsToServer(dto);
            }
            catch (Exception e) { pickupHotkeyResult = e.GetType().Name; }

            // ── 2. LootId ต่อ drop (เก็บทีละชิ้น ใกล้ผู้เล่น)
            int lootIdOk = 0;
            foreach (var ld in drops)
            {
                if (ld == null) continue;
                float dist = Vector3.Distance(pPos, ld.transform.position);
                if (dist > 6f) continue;
                try
                {
                    var dto = _player.currentInputs;
                    dto.LootId = ld.NetworkObject.ObjectId;
                    _player.SendInputsToServer(dto);
                    lootIdOk++;
                }
                catch { }
            }

            // loot pickup log ปิด (noisy)
        }

        // ══════════════════════════════════════════════════════
        //  Flee from boss
        // ══════════════════════════════════════════════════════

        private IEnumerator FleeFromCoroutine(MonsterController boss)
        {
            float fleeUntil = Time.time + Config.FleeDurationSec;

            while (_farmEnabled && !_emergencyStop && Time.time < fleeUntil)
            {
                Vector3 pPos = SafePos(_player);
                Vector3 bPos = SafePos(boss);
                if (pPos == Vector3.zero) yield break;

                float dist = (bPos == Vector3.zero) ? float.MaxValue
                                                    : Vector3.Distance(pPos, bPos);
                if (dist > Config.BossSafeRange)
                {
                    MelonLogger.Msg("[AutoFarm] พ้น boss แล้ว – กลับมา farm");
                    yield break;
                }

                Vector3 awayDir = (bPos != Vector3.zero)
                    ? (pPos - bPos).normalized
                    : URandom.insideUnitSphere.normalized;
                awayDir.y = 0f;
                if (awayDir == Vector3.zero) awayDir = Vector3.forward;

                try { _player.ProcessClickedPosition(pPos + awayDir * Config.BossFleeDist); } catch { }
                yield return new WaitForSeconds(0.4f);
            }
        }
    }
}
