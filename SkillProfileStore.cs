using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using MelonLoader;
using UnityEngine;

namespace SpiritValeAutoFarmBot
{
    /// <summary>บันทึก/โหลด config skill slot (ON/OFF, ATK/BUFF, duration) เป็น profile</summary>
    public static class SkillProfileStore
    {
        private static string ProfilesDir
        {
            get
            {
                string modsDir = Path.GetDirectoryName(typeof(SkillProfileStore).Assembly.Location) ?? ".";
                string gameRoot = Directory.GetParent(modsDir)?.Parent?.FullName ?? modsDir;
                return Path.Combine(gameRoot, "UserData", "SpiritValeAutoFarmBot", "profiles");
            }
        }

        private static string ActiveNamePath =>
            Path.Combine(ProfilesDir, "_last_profile.txt");

        public static string ActiveProfileName { get; private set; } = "default";
        public static string LastMessage { get; private set; } = "";

        public static void Initialize()
        {
            try
            {
                Directory.CreateDirectory(ProfilesDir);
                string last = ReadActiveName();
                if (!string.IsNullOrEmpty(last) && File.Exists(ProfilePath(last)))
                    Load(last, log: true);
                else if (File.Exists(ProfilePath("default")))
                    Load("default", log: true);
            }
            catch (Exception e)
            {
                LastMessage = $"Init err: {e.Message}";
                MelonLogger.Warning($"[Profile] {LastMessage}");
            }
        }

        /// <summary>ชื่อ profile ใหม่ที่ยังไม่มีในโฟลเดอร์ (ใช้แทน TextField บน IL2CPP)</summary>
        public static string SuggestNewProfileName()
        {
            var existing = new HashSet<string>(ListProfiles(), StringComparer.OrdinalIgnoreCase);
            if (!existing.Contains("default")) return "default";
            for (int i = 2; i <= 99; i++)
            {
                string n = $"profile{i}";
                if (!existing.Contains(n)) return n;
            }
            return $"profile_{DateTime.Now:HHmmss}";
        }

        public static IReadOnlyList<string> ListProfiles()
        {
            try
            {
                if (!Directory.Exists(ProfilesDir)) return Array.Empty<string>();
                return Directory.GetFiles(ProfilesDir, "*.profile")
                    .Select(Path.GetFileNameWithoutExtension)
                    .Where(n => !string.IsNullOrEmpty(n) && n != "_last_profile")
                    .OrderBy(n => n, StringComparer.OrdinalIgnoreCase)
                    .ToArray();
            }
            catch { return Array.Empty<string>(); }
        }

        public static bool Save(string name)
        {
            name = SanitizeName(name);
            if (string.IsNullOrEmpty(name))
            {
                LastMessage = "ชื่อ profile ว่าง";
                return false;
            }

            try
            {
                Directory.CreateDirectory(ProfilesDir);
                var lines = new List<string>
                {
                    "v2",
                    $"melee,{(Config.MeleeClassMode ? 1 : 0)}",
                    $"buffonly,{(Config.BuffOnlyMode ? 1 : 0)}",
                    $"pinmouse,{(Config.AttackPinMouseForSkills ? 1 : 0)}"
                };
                for (int i = 0; i < Config.MaxSkillSlots; i++)
                {
                    string mName = Config.MinionSlotName[i] ?? "";
                    int p4 = Config.SlotKind[i] == Config.SkillSlotKind.Minion
                        ? Config.MinionDesiredCount[i]
                        : Config.SlotKind[i] == Config.SkillSlotKind.Attack
                            ? (int)Config.AttackStyle[i]
                            : 0;
                    lines.Add(string.Format(System.Globalization.CultureInfo.InvariantCulture,
                        "{0},{1},{2},{3:F1},{4},{5}",
                        i,
                        Config.SlotEnabled[i] ? 1 : 0,
                        (int)Config.SlotKind[i],
                        Config.BuffDurationSec[i],
                        p4,
                        EscapeCsv(mName)));
                }
                foreach (string avoid in Config.AvoidMonsterNames)
                {
                    if (!string.IsNullOrWhiteSpace(avoid))
                        lines.Add("avoid," + EscapeCsv(avoid.Trim()));
                }
                File.WriteAllLines(ProfilePath(name), lines);
                SetActiveName(name);
                ActiveProfileName = name;
                LastMessage = $"บันทึก '{name}' แล้ว";
                MelonLogger.Msg($"[Profile] {LastMessage}");
                return true;
            }
            catch (Exception e)
            {
                LastMessage = $"บันทึกไม่ได้: {e.Message}";
                MelonLogger.Warning($"[Profile] {LastMessage}");
                return false;
            }
        }

        public static bool Load(string name, bool log = true)
        {
            name = SanitizeName(name);
            if (string.IsNullOrEmpty(name))
            {
                LastMessage = "ชื่อ profile ว่าง";
                return false;
            }

            string path = ProfilePath(name);
            if (!File.Exists(path))
            {
                LastMessage = $"ไม่พบ profile '{name}'";
                if (log) MelonLogger.Warning($"[Profile] {LastMessage}");
                return false;
            }

            try
            {
                ApplyFromFile(path);
                SetActiveName(name);
                ActiveProfileName = name;
                ResetAllBuffTimers();
                ResetAllMinionTimers();
                LastMessage = $"โหลด '{name}' แล้ว";
                if (log) MelonLogger.Msg($"[Profile] {LastMessage}");
                return true;
            }
            catch (Exception e)
            {
                LastMessage = $"โหลดไม่ได้: {e.Message}";
                if (log) MelonLogger.Warning($"[Profile] {LastMessage}");
                return false;
            }
        }

        public static bool Delete(string name)
        {
            name = SanitizeName(name);
            if (string.IsNullOrEmpty(name))
            {
                LastMessage = "ชื่อ profile ว่าง";
                return false;
            }

            try
            {
                string path = ProfilePath(name);
                if (!File.Exists(path))
                {
                    LastMessage = $"ไม่พบ '{name}'";
                    return false;
                }
                File.Delete(path);
                if (ActiveProfileName.Equals(name, StringComparison.OrdinalIgnoreCase))
                    ActiveProfileName = "";
                LastMessage = $"ลบ '{name}' แล้ว";
                MelonLogger.Msg($"[Profile] {LastMessage}");
                return true;
            }
            catch (Exception e)
            {
                LastMessage = $"ลบไม่ได้: {e.Message}";
                MelonLogger.Warning($"[Profile] {LastMessage}");
                return false;
            }
        }

        /// <summary>บันทึกทับ profile ที่ใช้อยู่ (หลังติ๊ก slot)</summary>
        public static void SaveActiveIfNamed()
        {
            if (string.IsNullOrEmpty(ActiveProfileName)) return;
            Save(ActiveProfileName);
        }

        private static void ApplyFromFile(string path)
        {
            var enabled = new bool[Config.MaxSkillSlots];
            var kind    = new Config.SkillSlotKind[Config.MaxSkillSlots];
            var dur     = new float[Config.MaxSkillSlots];
            var mCount  = new int[Config.MaxSkillSlots];
            var mName   = new string[Config.MaxSkillSlots];
            var atkSt   = new Config.AttackSkillStyle[Config.MaxSkillSlots];

            for (int i = 0; i < Config.MaxSkillSlots; i++)
            {
                enabled[i] = false;
                kind[i]    = Config.SkillSlotKind.Attack;
                dur[i]     = 30f;
                mCount[i]  = 1;
                mName[i]   = "";
                atkSt[i]   = Config.AttackSkillStyle.SingleTarget;
            }

            Config.MeleeClassMode          = false;
            Config.BuffOnlyMode            = false;
            Config.AttackPinMouseForSkills = false;
            Config.AvoidMonsterNames.Clear();

            foreach (string raw in File.ReadAllLines(path))
            {
                string line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("v", StringComparison.OrdinalIgnoreCase))
                    continue;

                if (line.StartsWith("melee,", StringComparison.OrdinalIgnoreCase))
                {
                    string[] mp = line.Split(',');
                    if (mp.Length >= 2)
                        Config.MeleeClassMode = mp[1] == "1";
                    continue;
                }

                if (line.StartsWith("buffonly,", StringComparison.OrdinalIgnoreCase))
                {
                    string[] bp = line.Split(',');
                    if (bp.Length >= 2)
                        Config.BuffOnlyMode = bp[1] == "1";
                    continue;
                }

                if (line.StartsWith("pinmouse,", StringComparison.OrdinalIgnoreCase))
                {
                    string[] pp = line.Split(',');
                    if (pp.Length >= 2)
                        Config.AttackPinMouseForSkills = pp[1] == "1";
                    continue;
                }

                if (line.StartsWith("avoid,", StringComparison.OrdinalIgnoreCase))
                {
                    string n = line.Substring("avoid,".Length).Trim();
                    if (!string.IsNullOrEmpty(n))
                        Config.AvoidMonsterNames.Add(n);
                    continue;
                }

                string[] p = line.Split(',');
                if (p.Length < 4) continue;
                if (!int.TryParse(p[0], out int idx) || idx < 0 || idx >= Config.MaxSkillSlots)
                    continue;

                enabled[idx] = p[1] == "1";
                if (p.Length >= 6 && int.TryParse(p[2], out int kindInt))
                {
                    kind[idx] = (Config.SkillSlotKind)Mathf.Clamp(kindInt, 0, 2);
                    if (float.TryParse(p[3], System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out float d))
                        dur[idx] = Mathf.Clamp(d, 5f, 600f);
                    if (int.TryParse(p[4], out int extra))
                    {
                        if (kind[idx] == Config.SkillSlotKind.Minion)
                            mCount[idx] = Mathf.Clamp(extra, 1, 20);
                        else if (kind[idx] == Config.SkillSlotKind.Attack)
                            atkSt[idx] = extra == 1
                                ? Config.AttackSkillStyle.AoeGround
                                : Config.AttackSkillStyle.SingleTarget;
                    }
                    mName[idx] = UnescapeCsvField(p, 5);
                }
                else
                {
                    kind[idx] = p[2] == "1" ? Config.SkillSlotKind.Buff : Config.SkillSlotKind.Attack;
                    if (float.TryParse(p[3], System.Globalization.NumberStyles.Float,
                            System.Globalization.CultureInfo.InvariantCulture, out float d))
                        dur[idx] = Mathf.Clamp(d, 5f, 600f);
                }
            }

            for (int i = 0; i < Config.MaxSkillSlots; i++)
            {
                Config.SlotEnabled[i]      = enabled[i];
                Config.SlotKind[i]         = kind[i];
                Config.BuffDurationSec[i]  = dur[i];
                Config.MinionDesiredCount[i] = mCount[i];
                Config.MinionSlotName[i]   = mName[i] ?? "";
                Config.AttackStyle[i]      = atkSt[i];
                if (Config.SlotKind[i] == Config.SkillSlotKind.Minion)
                    Config.EnsureMinionNameInAvoid(Config.MinionSlotName[i]);
            }

            if (Config.BuffOnlyMode)
                NormalizeSlotsForBuffOnlyMode();
            else if (Config.MeleeClassMode)
                NormalizeSlotsForMeleeMode();
        }

        /// <summary>โปรไฟล์สายตี — ช่องที่เปิดต้องเป็น BUFF เท่านั้น</summary>
        public static void NormalizeSlotsForMeleeMode()
        {
            for (int i = 0; i < Config.MaxSkillSlots; i++)
            {
                if (!Config.SlotEnabled[i]) continue;
                if (Config.SlotKind[i] == Config.SkillSlotKind.Attack)
                    Config.SetSlotKind(i, Config.SkillSlotKind.Buff);
            }
        }

        /// <summary>Buff-only profiles should never keep ATK or MINION slots enabled.</summary>
        public static void NormalizeSlotsForBuffOnlyMode()
        {
            Config.MeleeClassMode = false;
            for (int i = 0; i < Config.MaxSkillSlots; i++)
            {
                if (!Config.SlotEnabled[i]) continue;
                Config.SetSlotKind(i, Config.SkillSlotKind.Buff);
            }
        }

        private static void ResetAllBuffTimers()
        {
            try
            {
                var ctrl = AutoFarmController.Instance;
                if (ctrl == null) return;
                for (int i = 0; i < Config.MaxSkillSlots; i++)
                    ctrl.ResetBuffTimer(i);
            }
            catch { }
        }

        private static void ResetAllMinionTimers()
        {
            try
            {
                var ctrl = AutoFarmController.Instance;
                if (ctrl == null) return;
                for (int i = 0; i < Config.MaxSkillSlots; i++)
                    ctrl.ResetMinionTimer(i);
            }
            catch { }
        }

        private static string UnescapeCsvField(string[] parts, int startIndex)
        {
            if (startIndex >= parts.Length) return "";
            string s = parts[startIndex];
            if (s.StartsWith("\"") && s.EndsWith("\"") && s.Length >= 2)
                return s.Substring(1, s.Length - 2).Replace("\"\"", "\"");
            if (startIndex + 1 < parts.Length)
                return string.Join(",", parts, startIndex, parts.Length - startIndex);
            return s;
        }

        private static string ProfilePath(string name)
            => Path.Combine(ProfilesDir, SanitizeName(name) + ".profile");

        private static string SanitizeName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "";
            name = name.Trim();
            var chars = new List<char>();
            foreach (char c in name)
            {
                if (char.IsLetterOrDigit(c) || c == '_' || c == '-' || c == ' ')
                    chars.Add(c);
            }
            string s = new string(chars.ToArray()).Trim();
            return s.Length > 32 ? s.Substring(0, 32) : s;
        }

        private static void SetActiveName(string name)
        {
            try { File.WriteAllText(ActiveNamePath, name); }
            catch { }
        }

        private static string ReadActiveName()
        {
            try
            {
                if (!File.Exists(ActiveNamePath)) return "";
                return SanitizeName(File.ReadAllText(ActiveNamePath));
            }
            catch { return ""; }
        }

        private static string EscapeCsv(string value)
        {
            if (string.IsNullOrEmpty(value)) return "";
            if (value.IndexOf(',') < 0) return value;
            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }
    }
}
