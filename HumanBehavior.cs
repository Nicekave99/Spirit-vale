using MelonLoader;
using UnityEngine;

namespace SpiritValeAutoFarmBot
{
    /// <summary>
    /// รวม utility สำหรับเพิ่มความ "เป็นมนุษย์" ให้กับ auto-farm
    /// เช่น random delay, jitter ตำแหน่ง, cooldown แบบ fuzzy, auto-break
    /// </summary>
    public static class HumanBehavior
    {
        private static readonly System.Random Rng = new();

        // ══════════════════════════════════════════════════════
        //  Auto-break — หยุดพักสุ่มเหมือนคนเล่นจริง
        // ══════════════════════════════════════════════════════

        private static float _sessionStartTime  = -1f;
        private static float _nextBreakAt       = -1f;
        private static float _breakUntil        = -1f;

        /// <summary>
        /// เรียกทุก frame ใน FarmLoop — คืน true = ควรหยุดพักตอนนี้
        /// จะตั้ง timer พักอัตโนมัติทุก 20–40 นาที นาน 2–8 นาที
        /// </summary>
        public static bool ShouldTakeBreak()
        {
            float now = Time.time;

            // ถ้าอยู่ในช่วงพัก
            if (_breakUntil > 0f && now < _breakUntil)
                return true;

            // หมดช่วงพักแล้ว — reset
            if (_breakUntil > 0f && now >= _breakUntil)
            {
                _breakUntil  = -1f;
                _nextBreakAt = now + Rand(20f * 60f, 40f * 60f); // พักครั้งถัดไป 20–40 นาที
            }

            // เริ่ม session ครั้งแรก
            if (_sessionStartTime < 0f)
            {
                _sessionStartTime = now;
                _nextBreakAt      = now + Rand(20f * 60f, 40f * 60f);
            }

            // ถึงเวลาพักแล้ว
            if (_nextBreakAt > 0f && now >= _nextBreakAt)
            {
                _breakUntil  = now + Rand(2f * 60f, 8f * 60f); // พัก 2–8 นาที
                _nextBreakAt = -1f;
                MelonLoader.MelonLogger.Msg($"[HumanBehavior] พักอัตโนมัติ {(_breakUntil - now) / 60f:F1} นาที");
                return true;
            }

            return false;
        }

        /// <summary>รีเซ็ต session timer เมื่อ StartFarm ใหม่</summary>
        public static void ResetSession()
        {
            _sessionStartTime = -1f;
            _nextBreakAt      = -1f;
            _breakUntil       = -1f;
        }

        /// <summary>เวลาพักที่เหลืออยู่ (วินาที) — 0 ถ้าไม่ได้พัก</summary>
        public static float BreakRemainingSeconds()
        {
            if (_breakUntil <= 0f) return 0f;
            float rem = _breakUntil - Time.time;
            return rem > 0f ? rem : 0f;
        }

        // ── Helpers ────────────────────────────────────────────

        /// <summary>สุ่มค่า float ระหว่าง min–max</summary>
        private static float Rand(float min, float max) =>
            min + (float)Rng.NextDouble() * (max - min);

        // ══════════════════════════════════════════════════════
        //  Startup / loop delays
        // ══════════════════════════════════════════════════════

        /// <summary>หน่วงก่อนเริ่ม loop แรก (0.8 – 2.0 วิ)</summary>
        public static float StartDelay()   => Rand(0.8f, 2.0f);

        /// <summary>หน่วงระหว่างแต่ละรอบ loop (0.1 – 0.4 วิ)</summary>
        public static float LoopDelay()    => Rand(0.1f, 0.4f);

        // ══════════════════════════════════════════════════════
        //  Movement
        // ══════════════════════════════════════════════════════

        /// <summary>tick delay ขณะเดิน (เปรียบเหมือน "framerate" การตัดสินใจ)</summary>
        public static float MoveTickDelay() => Rand(0.05f, 0.15f);

        /// <summary>
        /// เพิ่ม jitter ให้ตำแหน่งปลายทาง เพื่อไม่ให้เดินตรงเป๊ะ 100%
        /// </summary>
        public static Vector3 ApplyPositionJitter(Vector3 target)
        {
            float jx = Rand(-Config.MovementJitter, Config.MovementJitter);
            float jz = Rand(-Config.MovementJitter, Config.MovementJitter);
            return new Vector3(target.x + jx, target.y, target.z + jz);
        }

        /// <summary>ทิศทางและระยะขยับแบบ random (X-Z plane)</summary>
        public static Vector3 RandomWanderOffset()
        {
            float angle = Rand(0f, 360f) * Mathf.Deg2Rad;
            float dist  = Rand(5f, 12f);
            return new Vector3(Mathf.Cos(angle) * dist, 0f, Mathf.Sin(angle) * dist);
        }

        /// <summary>หยุดหลัง wander ก่อนหาเป้าใหม่ (0.5 – 1.5 วิ)</summary>
        public static float AfterWanderPause() => Rand(0.5f, 1.5f);

        // ══════════════════════════════════════════════════════
        //  Combat
        // ══════════════════════════════════════════════════════

        /// <summary>หน่วงก่อน basic attack แต่ละครั้ง (0.05 – 0.2 วิ)</summary>
        public static float AttackDelay() => Rand(0.05f, 0.20f);

        /// <summary>
        /// interval ระหว่าง ClickSkill แต่ละครั้ง (จำลองการค้าง)
        /// เพิ่ม jitter เล็กน้อยเพื่อไม่ให้ tick เป๊ะ
        /// </summary>
        public static float SkillHoldTick()
        {
            float jitter = Rand(-Config.SkillHoldJitter, Config.SkillHoldJitter);
            return Mathf.Max(0.05f, Config.SkillHoldTickSec + jitter);
        }

        /// <summary>รอหลัง kill ก่อนหาเป้าต่อไป (0.3 – 1.0 วิ)</summary>
        public static float AfterKillDelay() => Rand(0.3f, 1.0f);

        // ══════════════════════════════════════════════════════
        //  Death handling
        // ══════════════════════════════════════════════════════

        /// <summary>รอหลัง player ตายก่อน respawn (3 – 6 วิ)</summary>
        public static float DeathWait() => Rand(3f, 6f);
    }
}
