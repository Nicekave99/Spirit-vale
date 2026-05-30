using System;
using System.Collections.Generic;
using Il2Cpp;
using UObject = UnityEngine.Object;
using UnityEngine;

namespace SpiritValeAutoFarmBot
{
    /// <summary>สแกนชื่อมอนรอบตัว + รายการ avoid (ซัมมอน / พวก)</summary>
    public static class NearbyMonsterCatalog
    {
        public struct Entry
        {
            public string Name;
            public int Count;
            public float NearestDist;
        }

        private static readonly List<Entry> _scanCache = new();
        private static readonly Dictionary<string, int> _nameCounts =
            new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        private static float _lastScanTime = -999f;
        private static float _lastScanRange;
        private static float _lastScanTtl = 1.2f;
        private const float AvoidScanCacheTtlSec = 1.2f;
        private const float MinionMenuScanTtlSec   = 10f;

        public static bool IsAvoidName(string cleanName)
        {
            if (string.IsNullOrEmpty(cleanName) || cleanName == "?") return false;
            return Config.AvoidMonsterNames.Contains(cleanName);
        }

        public static void ToggleAvoidName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return;
            name = name.Trim();
            if (Config.AvoidMonsterNames.Contains(name))
                Config.AvoidMonsterNames.Remove(name);
            else
                Config.AvoidMonsterNames.Add(name);
            InvalidateScanCache();
        }

        public static void ClearAvoidNames()
        {
            Config.AvoidMonsterNames.Clear();
            InvalidateScanCache();
        }

        /// <summary>สแกนฉาก (มี cache — อย่าเรียกจาก OnGUI ทุกเฟรมโดย force)</summary>
        public static void RefreshScan(bool force = false)
        {
            EnsureScan(Config.AvoidScanRange, force, AvoidScanCacheTtlSec);
        }

        public static IReadOnlyList<Entry> GetCachedEntries()
        {
            EnsureScan(Config.AvoidScanRange, false, AvoidScanCacheTtlSec);
            return _scanCache;
        }

        public static void InvalidateScanCache() => _lastScanTime = -999f;

        /// <summary>นับจำนวนมอนต่อชื่อในรัศมี — ใช้ cache ร่วมกับ Avoid UI</summary>
        public static Dictionary<string, int> CountNearbyByName(float range, bool force = false)
        {
            float ttl = range <= Config.DetectionRange + 0.01f
                ? MinionMenuScanTtlSec : AvoidScanCacheTtlSec;
            EnsureScan(range, force, ttl);
            return _nameCounts;
        }

        /// <summary>เมนู MIN ตอนปิดฟาร์ม — สแกนทุก 10 วิ รัศมี 20m</summary>
        public static int GetCountForName(string name, float range)
        {
            if (string.IsNullOrWhiteSpace(name)) return 0;
            float ttl = range <= Config.DetectionRange + 0.01f
                ? MinionMenuScanTtlSec : AvoidScanCacheTtlSec;
            EnsureScan(range, false, ttl);
            return _nameCounts.TryGetValue(name.Trim(), out int c) ? c : 0;
        }

        private static void EnsureScan(float range, bool force, float ttl)
        {
            if (!force
                && Time.time - _lastScanTime < _lastScanTtl
                && Mathf.Abs(range - _lastScanRange) < 0.01f)
                return;

            _lastScanTime  = Time.time;
            _lastScanRange = range;
            _lastScanTtl   = ttl;
            _nameCounts.Clear();
            _scanCache.Clear();

            var player = ReconnectController.FindLocalPlayer();
            if (player == null) return;

            Vector3 pPos;
            try { pPos = player.Position; }
            catch { return; }

            var nearest = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);

            try
            {
                foreach (var m in UObject.FindObjectsOfType<MonsterController>())
                {
                    try
                    {
                        if (m == null) continue;
                        bool alive = true;
                        try { alive = m.Health.IsAlive; } catch { }
                        if (!alive) continue;

                        float dist;
                        try { dist = Vector3.Distance(pPos, m.Position); }
                        catch { continue; }

                        if (dist > range) continue;

                        string name = CleanName(m.DisplayName ?? "");
                        if (string.IsNullOrEmpty(name) || name == "?") continue;

                        if (_nameCounts.ContainsKey(name)) _nameCounts[name]++;
                        else _nameCounts[name] = 1;

                        if (!nearest.TryGetValue(name, out float nd) || dist < nd)
                            nearest[name] = dist;
                    }
                    catch { }
                }
            }
            catch { }

            foreach (var kv in _nameCounts)
            {
                nearest.TryGetValue(kv.Key, out float d);
                _scanCache.Add(new Entry
                {
                    Name = kv.Key,
                    Count = kv.Value,
                    NearestDist = d
                });
            }

            _scanCache.Sort((a, b) =>
            {
                int c = a.NearestDist.CompareTo(b.NearestDist);
                return c != 0 ? c : string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase);
            });
        }

        private static string CleanName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "?";
            int end = raw.Length;
            for (int i = 0; i < raw.Length; i++)
            {
                if (raw[i] == '<' || raw[i] == '\n') { end = i; break; }
            }
            string result = raw.Substring(0, end).Trim();
            return string.IsNullOrEmpty(result) ? "?" : result;
        }
    }
}
