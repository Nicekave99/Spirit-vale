using System.Collections.Generic;
using UnityEngine;

namespace SpiritValeAutoFarmBot
{
    public static class Config
    {
        // ══════════════════════════════════════════════════════
        //  Hotkeys
        // ══════════════════════════════════════════════════════

        public static readonly KeyCode MenuKey          = KeyCode.F6;
        public static readonly KeyCode ToggleKey        = KeyCode.F8;
        public static readonly KeyCode EmergencyStopKey = KeyCode.F9;
        /// <summary>Dump / ทดสอบคลิก SEA (ไม่ต้องเปิดเมนู)</summary>
        public static readonly KeyCode DumpSeaUiKey     = KeyCode.F10;
        /// <summary>จำลอง disconnect เพื่อทดสอบ reconnect</summary>
        public static readonly KeyCode SimulateDisconnectKey = KeyCode.F11;
        /// <summary>บันทึกตำแหน่ง portal ณ จุดที่ยืนอยู่ (ยืนหน้าวาปแล้วกด)</summary>
        public static readonly KeyCode MarkPortalKey = KeyCode.F12;

        // ── Auto-Reconnect ─────────────────────────────────────
        /// <summary>เปิด/ปิด reconnect อัตโนมัติเมื่อ disconnect (ปรับได้จากเมนู)</summary>
        public static bool AutoReconnect = false;

        // ── Inventory / weight ─────────────────────────────────
        /// <summary>น้ำหนักเต็ม → ปิดฟาร์ม + กด I'm stuck วาปกลับบ้าน (ไม่ disconnect)</summary>
        public static bool AutoQuitOnInventoryFull = false;

        /// <summary>ช่วงตรวจน้ำหนักขณะฟาร์ม (วินาที)</summary>
        public const float InventoryWeightCheckSec = 2f;

        /// <summary>ข้อความแจ้งบนจอหลังออกจากเกม</summary>
        public const string InventoryFullAlertMessage =
            "กระเป๋าเต็ม / น้ำหนักเกิน\nปิด autofarm แล้ว — วาปกลับบ้านแล้ว\nล้างของก่อนฟาร์มต่อ";

        /// <summary>รอ UI Settings / กดปุ่มวาป (วินาที)</summary>
        public const float InventoryWarpUiTimeoutSec = 20f;

        /// <summary>รอหลังกดวาปก่อนเช็ค autofarm อีกครั้ง (วินาที)</summary>
        public const float InventoryWarpSettleSec = 25f;

        /// <summary>ไม่ยิงวาปซ้ำภายในกี่วิ (กันสแปม)</summary>
        public const float InventoryWarpCooldownSec = 90f;

        /// <summary>แสดงแบนเนอร์แจ้งเตือนกี่วินาที</summary>
        public const float InventoryFullAlertDurationSec = 300f;

        // ── ชื่อบนจอ (เครื่องเราเท่านั้น) ───────────────────────
        /// <summary>แทนชื่อตัวเราบนจอเป็น LocalDisplayNameMask (ปิด — ไม่ใช้งาน)</summary>
        public static bool MaskLocalDisplayName = false;
        public static string LocalDisplayNameMask = "bot";
        public const float NameMaskScanSec = 0.2f;

        // ══════════════════════════════════════════════════════
        //  Detection
        // ══════════════════════════════════════════════════════

        /// <summary>รัศมีสแกนมอนสำหรับ log (Unity units)</summary>
        public const float DetectionRange = 20f;

        /// <summary>
        /// ระยะขั้นต่ำที่จะ target มอน
        /// มอนที่ใกล้กว่านี้ถือว่าเป็น effect / minion ของตัวเอง ข้ามไป
        /// </summary>
        public const float MinTargetDist = 2f;

        // ══════════════════════════════════════════════════════
        //  Boss flee
        // ══════════════════════════════════════════════════════

        /// <summary>
        /// keyword ในชื่อมอนที่ถือว่าเป็น boss → หนี
        /// case-insensitive, partial match
        /// </summary>
        public static readonly string[] BossKeywords = new[]
        {
            "Death Mage",
            // เพิ่ม boss อื่น เช่น "Dragon Lord", "Demon King"
        };

        /// <summary>
        /// keyword ในชื่อมอนที่ให้ข้ามไป ไม่ target ไม่นับ log
        /// เช่น Skeleton ที่บัคกลายเป็นพวก
        /// </summary>
        public static readonly string[] SkipMonsterKeywords = new[]
        {
            "Skeleton",
            "Skeleton Mage",
            // เพิ่มมอนที่บัคอื่น ๆ ได้ที่นี่
        };

        /// <summary>รัศมีตรวจจับ boss (Unity units)</summary>
        public const float BossFleeRange = 25f;

        /// <summary>ระยะหนีแต่ละ step ออกจาก boss (Unity units)</summary>
        public const float BossFleeDist = 20f;

        /// <summary>ระยะที่ถือว่าปลอดภัยจาก boss แล้ว กลับมา farm (Unity units)</summary>
        public const float BossSafeRange = 30f;

        /// <summary>timeout หนีสูงสุด (วินาที) ก่อน retry</summary>
        public const float FleeDurationSec = 10f;

        // ══════════════════════════════════════════════════════
        //  Skills
        // ══════════════════════════════════════════════════════

        public const float SkillHoldTickSec     = 0.20f;
        public const float SkillHoldJitter      = 0.06f;
        public const float SkillBetweenDelaySec = 0.15f;

        /// <summary>หน่วงหลังยิง AOE ก่อนช่องถัดไป (วินาที)</summary>
        public const float AttackBetweenAoeSec = 0.20f;

        // ── สายระยะ: AOE ค้าง + 1T แทรก ─────────────────────────
        /// <summary>กดซ้ำช่อง AOE ทุกกี่วิ (แบบค้างบัฟ)</summary>
        public const float AoeHoldTickSec = 0.22f;

        /// <summary>อย่างน้อยกี่วิระหว่างลองยิง 1T หนึ่งครั้ง</summary>
        public const float SingleTargetBetweenAoeSec = 0.55f;

        /// <summary>รอเล็ง 1T สูงสุด (วินาที) — สั้นเพื่อไม่ค้างรบกวนเดิน</summary>
        public const float SingleTargetReadyMaxSec = 0.35f;

        /// <summary>หยุดกด AOE ชั่วคราวหลังยิง 1T (วินาที)</summary>
        public const float SingleTargetAfterCastPauseSec = 0.25f;

        /// <summary>หน่วงท้ายรอบ farm loop (วินาที) — ต้องมีไม่งั้นสแกนซ้ำทุกเฟรมแล้วค้าง</summary>
        public const float FarmLoopIntervalSec = 0.35f;

        /// <summary>ไกลกว่านี้ = เดินเข้าเป้าก่อน ยังไม่ยิงสกิล</summary>
        public const float AttackAoeEngageRange = 11f;

        /// <summary>ใกล้กว่านี้ถึงยิง 1T (หลัง AOE รอบๆ มอนเหลือน้อย)</summary>
        public const float AttackSingleEngageRange = 6f;

        /// <summary>ยิง 1T เมื่อมอนในรัศมี log เหลือไม่เกินกี่ตัว (รวมทุกชนิด)</summary>
        public const int SingleTargetWhenNearbyCountAtMost = 3;

        /// <summary>คลิกเดินเข้าเป้าทุกกี่วิ (ไม่ชนสกิล — ช่วงไกลเท่านั้น)</summary>
        public const float MoveClickIntervalSec = 0.75f;

        /// <summary>ย้ายเคอร์เซอร์ Windows ไปจุดเล็งบนจอ — ปิดถ้าเล่น Windowed (เมาส์จะกระโดด)</summary>
        public static bool AttackPinMouseForSkills = false;

        /// <summary>1T กดค้างแบบเดียวกับ AOE (ไม่ยิงครั้งเดียวแล้วรอ)</summary>
        public static bool SingleTargetUseHoldMode = true;

        /// <summary>ก่อนค้าง 1T ตั้งเมาส์ที่ตัวละคร (true) หรือที่มอน (false)</summary>
        public static bool SingleTargetPinMouseNearPlayer = true;

        /// <summary>กด buff กี่ครั้งต่อ 1 slot</summary>
        public const int   BuffPressCount  = 3;
        /// <summary>หน่วงระหว่างแต่ละครั้งที่กด buff (วินาที)</summary>
        public const float BuffPressSec    = 0.10f;
        /// <summary>หน่วงระหว่างบัฟแต่ละ slot ในลำดับ</summary>
        public const float BuffBetweenSec  = 0.15f;
        /// <summary>ความถี่ตรวจสถานะบัฟขณะเปิดโหมด (วินาที). ลดภาระจากการเช็คทุก frame</summary>
        public const float BuffCheckIntervalSec = 0.35f;

        // ── สายตี (melee) ───────────────────────────────────────
        /// <summary>
        /// สายตี: ไม่กดสกิลโจมตีใส่มอน — กดบัฟครบแล้วคลิกมอนให้ตีธรรมดา
        /// </summary>
        public static bool MeleeClassMode = false;

        /// <summary>ระยะที่ส่งคำสั่งตีธรรมดา (Unity units)</summary>
        public const float MeleeAttackRange = 4.5f;

        // ── ซัมมอน / พวก — ไม่โจมตีชื่อในรายการนี้ ─────────────
        /// <summary>ชื่อมอน (DisplayName ที่ clean แล้ว) ที่ bot จะข้าม</summary>
        public static readonly HashSet<string> AvoidMonsterNames =
            new HashSet<string>(System.StringComparer.OrdinalIgnoreCase);

        /// <summary>รัศมีสแกนรายชื่อในเมนู avoid (Unity units)</summary>
        public const float AvoidScanRange = 25f;

        public const int AvoidPickerVisibleRows = 6;

        // ── Skill slot configuration ───────────────────────────

        public enum SkillSlotKind
        {
            Attack = 0,
            Buff   = 1,
            Minion = 2
        }

        /// <summary>ช่อง ATK: เป้าเดียว (คลิกมอน) หรือ AOE ลงพื้นที่เป้า</summary>
        public enum AttackSkillStyle
        {
            SingleTarget = 0,
            AoeGround    = 1
        }

        /// <summary>
        /// จำนวน skill slot ที่รองรับ — แถวบน 10 slot (ปุ่ม 1–0)
        /// ถ้าเกมมีแถวล่าง (Q/E/R/T...) ให้เพิ่มเป็น 20
        /// </summary>
        public const int MaxSkillSlots = 10;

        /// <summary>
        /// ชื่อปุ่มที่แสดงในเมนูต่อ slot index
        /// index 0 = ปุ่ม "1", index 9 = ปุ่ม "0", ฯลฯ
        /// </summary>
        public static readonly string[] SlotKeyName =
        {
            "1", "2", "3", "4", "5", "6", "7", "8", "9", "0"
        };

        /// <summary>
        /// true = slot นี้มีสกิลและ bot จะใช้งาน
        /// false = slot ว่าง ข้ามไป
        /// </summary>
        public static bool[] SlotEnabled = { false, false, false, false, false,
                                             false, false, false, false, false };

        /// <summary>ประเภทช่อง: ATK / BUFF / MINION (เสก)</summary>
        public static SkillSlotKind[] SlotKind = {
            SkillSlotKind.Attack, SkillSlotKind.Attack, SkillSlotKind.Attack, SkillSlotKind.Attack, SkillSlotKind.Attack,
            SkillSlotKind.Attack, SkillSlotKind.Attack, SkillSlotKind.Attack, SkillSlotKind.Attack, SkillSlotKind.Attack
        };

        /// <summary>ชื่อมินเนียนต่อช่อง MINION — ใช้ชื่อเดียวกับ Summon Avoid</summary>
        public static string[] MinionSlotName = {
            "", "", "", "", "", "", "", "", "", ""
        };

        /// <summary>จำนวนตัวที่ต้องการรอบตัว (นับจากชื่อใน avoid)</summary>
        public static int[] MinionDesiredCount = { 1, 1, 1, 1, 1, 1, 1, 1, 1, 1 };

        /// <summary>รูปแบบสกิลโจมตีต่อช่อง (เฉพาะ kind = Attack)</summary>
        public static AttackSkillStyle[] AttackStyle = {
            AttackSkillStyle.SingleTarget, AttackSkillStyle.SingleTarget, AttackSkillStyle.SingleTarget,
            AttackSkillStyle.SingleTarget, AttackSkillStyle.SingleTarget, AttackSkillStyle.SingleTarget,
            AttackSkillStyle.SingleTarget, AttackSkillStyle.SingleTarget, AttackSkillStyle.SingleTarget,
            AttackSkillStyle.SingleTarget
        };

        /// <summary>รอ SkillReady หลังกดปุ่มสกิล (วินาที) — เครื่องช้าเพิ่มเป็น 2.0+</summary>
        public const float SkillReadyWaitSec = 2.0f;

        /// <summary>ระยะที่ยังไม่ยิงสกิล — ใช้ ProcessClickedUnit เดินเข้าเป้า (ใกล้กว่านี้ไม่คลิก กันตีธรรมดา)</summary>
        public const float AttackChaseRange = 7f;

        /// <summary>ถ้า SkillReady ไม่ขึ้นแต่กดสกิลแล้ว — ลองคลิกเป้า ProcessClickedUnit อย่างเดียว (ไม่ SendInputs)</summary>
        public static bool AttackSoftConfirmFallback = true;

        /// <summary>หลัง soft-confirm ถ้ายังไม่เข้า CD — ส่ง SendInputs แม้ไม่เห็น SkillReady (เครื่อง Il2Cpp อ่าน field ไม่ได้)</summary>
        public static bool AttackServerConfirmWithoutReady = true;

        /// <summary>Only maintain enabled BUFF slots. No targeting, movement, loot, minion, or combat loops.</summary>
        public static bool BuffOnlyMode = true;

        /// <summary>หน่วงระหว่างคลิกยืนยันเป้า/พื้น (วินาที)</summary>
        public const float AttackConfirmClickDelaySec = 0.1f;

        /// <summary>ลองคลิกยืนยัน 1T ซ้ำกี่ครั้งถ้ายังเล็งอยู่</summary>
        public const int SingleTargetConfirmRetries = 3;

        /// <summary>log รายละเอียดทุกครั้งที่กดช่อง ATK (เปิดเฉพาะตอน debug)</summary>
        public static bool AttackDiagVerboseLog = false;

        /// <summary>log สรุปช่อง ATK ตอนเริ่มฟาร์มครั้งแรก</summary>
        public static bool AttackDiagLogSlotSummary = false;

        /// <summary>
        /// ระยะเวลาบัพ (วินาที) ต่อ slot — bot จะกด slot นั้นใหม่เมื่อเวลาหมด
        /// ช่อง MINION: ช่วงขั้นต่ำระหว่างลองเสกซ้ำ (วินาที)
        /// </summary>
        public static float[] BuffDurationSec = { 30f, 30f, 30f, 30f, 30f,
                                                  30f, 30f, 30f, 30f, 30f };

        /// <summary>เช็ค/เสกมินเนียนทุกกี่วิ — ใช้ข้อมูลสแกนจาก Farm loop (รัศมี = DetectionRange 20m)</summary>
        public const float MinionGlobalCheckSec = 10f;

        /// <summary>หลังกดเสก รอ grace ก่อนลองช่องเดิมอีกครั้ง (วินาที)</summary>
        public const float MinionGraceSec = 5f;

        /// <summary>
        /// ระยะเวลาขั้นต่ำก่อนลองเสก slot เดิมซ้ำ (วินาที)
        /// แยกจาก BuffDurationSec — มินเนียนที่ตายควร retry เร็วกว่า buff
        /// </summary>
        public const float MinionRetryIntervalSec = 12f;

        public static bool IsBuffSlot(int i) =>
            i >= 0 && i < MaxSkillSlots && SlotKind[i] == SkillSlotKind.Buff;

        public static bool IsMinionSlot(int i) =>
            i >= 0 && i < MaxSkillSlots && SlotKind[i] == SkillSlotKind.Minion;

        public static bool IsAttackSlot(int i) =>
            i >= 0 && i < MaxSkillSlots && SlotKind[i] == SkillSlotKind.Attack;

        public static bool IsAoeAttackSlot(int i) =>
            IsAttackSlot(i) && AttackStyle[i] == AttackSkillStyle.AoeGround;

        public static void SetSlotKind(int slot, SkillSlotKind kind)
        {
            if (slot < 0 || slot >= MaxSkillSlots) return;
            var prev = SlotKind[slot];
            SlotKind[slot] = kind;

            if (kind == SkillSlotKind.Minion)
            {
                // ไม่ auto-assign ชื่อจาก avoid list — ปล่อยว่างให้ picker เลือกเอง
                // ถ้ามีชื่ออยู่แล้ว (โหลด profile / detect สำเร็จ) ให้ sync กับ avoid list
                EnsureMinionNameInAvoid(MinionSlotName[slot]);
            }
            else if (prev == SkillSlotKind.Minion)
            {
                // เปลี่ยนออกจาก MIN → ล้างชื่อที่เก็บไว้ใน slot นี้
                MinionSlotName[slot] = "";
            }
        }

        public static void EnsureMinionNameInAvoid(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            name = name.Trim();
            if (!AvoidMonsterNames.Contains(name))
                AvoidMonsterNames.Add(name);
        }

        public static void AssignFirstAvoidNameToMinionSlot(int slot)
        {
            if (slot < 0 || slot >= MaxSkillSlots) return;
            foreach (string n in AvoidMonsterNames)
            {
                if (!string.IsNullOrWhiteSpace(n))
                {
                    MinionSlotName[slot] = n.Trim();
                    return;
                }
            }
        }

        public static System.Collections.Generic.List<string> AvoidNameList()
        {
            var list = new System.Collections.Generic.List<string>();
            foreach (string n in AvoidMonsterNames)
            {
                if (!string.IsNullOrWhiteSpace(n))
                    list.Add(n.Trim());
            }
            list.Sort(System.StringComparer.OrdinalIgnoreCase);
            return list;
        }

        public static void CycleMinionSlotName(int slot, int delta)
        {
            if (slot < 0 || slot >= MaxSkillSlots) return;
            var names = AvoidNameList();
            if (names.Count == 0) return;

            string cur = MinionSlotName[slot] ?? "";
            int idx = names.FindIndex(n => n.Equals(cur, System.StringComparison.OrdinalIgnoreCase));
            if (idx < 0) idx = 0;
            else idx = (idx + delta + names.Count) % names.Count;

            MinionSlotName[slot] = names[idx];
            EnsureMinionNameInAvoid(MinionSlotName[slot]);
        }

        // ══════════════════════════════════════════════════════
        //  Loot
        // ══════════════════════════════════════════════════════

        /// <summary>รัศมีสแกน LootDrop รอบตัวผู้เล่น (Unity units)</summary>
        public const float LootPickupRange = 15f;

        /// <summary>ความถี่เรียก PickupSingle/PickupArea ขณะสู้มอน (วินาที)</summary>
        public const float LootIntervalSec = 1.2f;

        // ══════════════════════════════════════════════════════
        //  Logging
        // ══════════════════════════════════════════════════════

        public const float MovementJitter = 0.6f;

        public const float StatusLogIntervalSec = 5f;
        public const float PlayerAlertRange     = 30f;
        public const float PlayerRepeatLogSec   = 30f;
    }
}
