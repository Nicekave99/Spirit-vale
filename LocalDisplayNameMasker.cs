using System;
using System.Collections.Generic;
using System.IO;
using Il2Cpp;
using Il2CppTMPro;
using MelonLoader;
using UnityEngine;
using UnityEngine.UI;
using UObject = UnityEngine.Object;

namespace SpiritValeAutoFarmBot
{
    /// <summary>
    /// ซ่อนชื่อจริงบนจอ (เครื่องเราเท่านั้น) — mask_names.txt ใส่ชื่อในเกม + บรรทัด display=
    /// สแกน UI ตาม Config.NameMaskScanSec (ไม่ทุกเฟรม — กัน FPS ตก)
    /// </summary>
    public static class LocalDisplayNameMasker
    {
        private static readonly HashSet<string> _hideNames = new(StringComparer.OrdinalIgnoreCase);
        private static string _realNameRaw = "";
        private static float _lastFileLoad = -999f;
        private static bool _loggedReady;
        private static bool _loggedNoNames;
        private static DateTime _maskFileLastWrite = DateTime.MinValue;

        private static float _lastMaskScan = -999f;
        private static float _lastNameRefresh = -999f;
        private static readonly List<TMP_Text> _tmpCache = new();
        private static readonly List<Text> _uiTextCache = new();

        private const float NameRefreshSec = 2f;

        /// <summary>รันหลัง UI เกมอัปเดต — กันเกมเขียนทับชื่อกลับ</summary>
        public static void OnLateUpdate()
        {
            if (!Config.MaskLocalDisplayName) return; // ปิดถาวร — ไม่เรียกจาก MelonMod
            if (ReconnectController.IsReconnectFlowActive) return;

            if (Time.time - _lastNameRefresh >= NameRefreshSec)
            {
                _lastNameRefresh = Time.time;
                RefreshMaskNameSet();
            }

            if (_hideNames.Count == 0) return;
            if (Time.time - _lastMaskScan < Config.NameMaskScanSec) return;
            _lastMaskScan = Time.time;

            MaskAllUiTexts();
        }

        private static void RefreshMaskNameSet()
        {
            try
            {
                var player = ReconnectController.FindLocalPlayer();
                if (player != null)
                {
                    string raw = player.DisplayName ?? "";
                    if (!string.IsNullOrEmpty(raw))
                        AddHideName(CleanName(raw), raw);
                }
            }
            catch
            {
                // ignore
            }

            if (!string.IsNullOrEmpty(ReconnectController.LastCharacterName))
                AddHideName(ReconnectController.LastCharacterName, null);

            TryReloadMaskFile();
        }

        private static void TryReloadMaskFile()
        {
            string path = GetMaskFilePath();
            if (!File.Exists(path))
                return;

            DateTime writeTime;
            try { writeTime = File.GetLastWriteTimeUtc(path); }
            catch { return; }

            if (writeTime <= _maskFileLastWrite && Time.time - _lastFileLoad < 2f)
                return;

            _maskFileLastWrite = writeTime;
            _lastFileLoad = Time.time;
            LoadMaskNamesFile(path);
        }

        private static string GetMaskFilePath()
        {
            string dir = Path.GetDirectoryName(typeof(LocalDisplayNameMasker).Assembly.Location) ?? ".";
            return Path.Combine(dir, "mask_names.txt");
        }

        private static void LoadMaskNamesFile(string path)
        {
            _hideNames.Clear();
            string displayFromFile = null;

            try
            {
                foreach (string line in File.ReadAllLines(path))
                {
                    string n = (line ?? "").Trim();
                    if (string.IsNullOrEmpty(n) || n.StartsWith("#", StringComparison.Ordinal))
                        continue;

                    if (n.StartsWith("display=", StringComparison.OrdinalIgnoreCase))
                    {
                        displayFromFile = n.Substring("display=".Length).Trim();
                        continue;
                    }

                    AddHideName(n, null);
                }

                if (!string.IsNullOrEmpty(displayFromFile))
                    Config.LocalDisplayNameMask = displayFromFile;

                if (_hideNames.Count > 0)
                {
                    _loggedNoNames = false;
                    if (!_loggedReady)
                    {
                        _loggedReady = true;
                        MelonLogger.Msg(
                            $"[NameMask] โหลด {_hideNames.Count} ชื่อจาก mask_names.txt → แสดงเป็น '{Config.LocalDisplayNameMask}' (สแกน UI ทุก {Config.NameMaskScanSec:F1}s)");
                    }
                }
                else if (!_loggedNoNames)
                {
                    _loggedNoNames = true;
                    MelonLogger.Warning(
                        "[NameMask] mask_names.txt ไม่มีชื่อจริง — ใส่ชื่อในเกม เช่น Mrcolor (ไม่ใช่ชื่อที่อยากโชว์)");
                }
            }
            catch (Exception e)
            {
                MelonLogger.Warning($"[NameMask] อ่าน mask_names.txt ไม่ได้: {e.Message}");
            }
        }

        private static void AddHideName(string clean, string raw)
        {
            if (string.IsNullOrEmpty(clean) || clean == "?") return;
            if (string.Equals(clean, Config.LocalDisplayNameMask, StringComparison.OrdinalIgnoreCase))
                return;

            _hideNames.Add(clean);
            if (!string.IsNullOrEmpty(raw))
                _realNameRaw = raw;
        }

        private static void MaskAllUiTexts()
        {
            RefreshActiveTextCache();

            try
            {
                foreach (var t in _tmpCache)
                {
                    if (t == null) continue;
                    string txt = GetTmpText(t);
                    if (!TryMaskString(txt, out string masked)) continue;
                    if (string.Equals(txt, masked, StringComparison.Ordinal)) continue;
                    SetTmpText(t, masked);
                }
            }
            catch (Exception e)
            {
                MelonLogger.Warning($"[NameMask] TMP: {e.Message}");
            }

            try
            {
                foreach (var t in _uiTextCache)
                {
                    if (t == null) continue;
                    string txt = t.text;
                    if (!TryMaskString(txt, out string masked)) continue;
                    if (string.Equals(txt, masked, StringComparison.Ordinal)) continue;
                    t.text = masked;
                }
            }
            catch
            {
                // ignore
            }
        }

        /// <summary>เฉพาะ object ที่ active — ไม่ใช้ FindObjectsOfTypeAll (รวม asset ทั้งโปรเจกต)</summary>
        private static void RefreshActiveTextCache()
        {
            _tmpCache.Clear();
            _uiTextCache.Clear();
            try
            {
                foreach (var t in UObject.FindObjectsOfType<TMP_Text>())
                {
                    if (t == null) continue;
                    try
                    {
                        if (t.gameObject.activeInHierarchy)
                            _tmpCache.Add(t);
                    }
                    catch { }
                }
            }
            catch { }

            try
            {
                foreach (var t in UObject.FindObjectsOfType<Text>())
                {
                    if (t == null) continue;
                    try
                    {
                        if (t.gameObject.activeInHierarchy)
                            _uiTextCache.Add(t);
                    }
                    catch { }
                }
            }
            catch { }
        }

        private static string GetTmpText(TMP_Text t)
        {
            try { return t.text ?? ""; }
            catch { return ""; }
        }

        private static void SetTmpText(TMP_Text t, string value)
        {
            try
            {
                t.SetText(value);
            }
            catch
            {
                try { t.text = value; } catch { return; }
            }

            try { t.ForceMeshUpdate(true, true); }
            catch
            {
                try { t.ForceMeshUpdate(); } catch { /* ignore */ }
            }
        }

        private static bool TryMaskString(string text, out string result)
        {
            result = text;
            if (string.IsNullOrEmpty(text)) return false;

            string show = Config.LocalDisplayNameMask ?? "bot";
            if (string.IsNullOrEmpty(show)) show = "bot";

            if (text.IndexOf(show, StringComparison.OrdinalIgnoreCase) >= 0
                && !ContainsAnyHideName(text))
                return false;

            bool changed = false;
            foreach (string name in _hideNames)
            {
                if (string.IsNullOrEmpty(name) || name.Length < 2) continue;
                if (text.IndexOf(name, StringComparison.OrdinalIgnoreCase) < 0) continue;

                string next = ReplaceAllIgnoreCase(text, name, show);
                if (!string.Equals(next, text, StringComparison.Ordinal))
                {
                    text = next;
                    changed = true;
                }
            }

            if (!changed && !string.IsNullOrEmpty(_realNameRaw)
                && text.IndexOf(_realNameRaw, StringComparison.Ordinal) >= 0)
            {
                text = text.Replace(_realNameRaw,
                    SubstituteInRaw(_realNameRaw, CleanName(_realNameRaw), show));
                changed = true;
            }

            result = text;
            return changed;
        }

        private static bool ContainsAnyHideName(string text)
        {
            foreach (string name in _hideNames)
            {
                if (!string.IsNullOrEmpty(name)
                    && text.IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0)
                    return true;
            }
            return false;
        }

        private static string SubstituteInRaw(string raw, string clean, string show)
        {
            if (string.IsNullOrEmpty(raw)) return show;
            if (string.IsNullOrEmpty(clean)) return show;

            int idx = raw.IndexOf(clean, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return show;

            return raw.Substring(0, idx) + show + raw.Substring(idx + clean.Length);
        }

        private static string ReplaceAllIgnoreCase(string source, string oldValue, string newValue)
        {
            int idx = source.IndexOf(oldValue, StringComparison.OrdinalIgnoreCase);
            if (idx < 0) return source;

            var sb = new System.Text.StringBuilder();
            int start = 0;
            while (idx >= 0)
            {
                sb.Append(source, start, idx - start);
                sb.Append(newValue);
                start = idx + oldValue.Length;
                idx = source.IndexOf(oldValue, start, StringComparison.OrdinalIgnoreCase);
            }

            sb.Append(source, start, source.Length - start);
            return sb.ToString();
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

        /// <summary>โหลด mask_names.txt ตอนเริ่ม (ไม่สแกน UI)</summary>
        public static void OnUpdate()
        {
            if (!Config.MaskLocalDisplayName) return;
            if (_lastNameRefresh < 0f)
            {
                _lastNameRefresh = Time.time;
                RefreshMaskNameSet();
            }
        }

        /// <summary>ชื่อจริงหลักจาก mask_names.txt (ใช้ map กลับจาก display บน lobby)</summary>
        public static string GetPrimaryRealName()
        {
            if (_hideNames.Count == 1)
            {
                foreach (string n in _hideNames)
                    return n;
            }

            if (!string.IsNullOrEmpty(ReconnectController.LastCharacterName)
                && _hideNames.Contains(ReconnectController.LastCharacterName))
                return ReconnectController.LastCharacterName;

            return "";
        }

        /// <summary>รวมชื่อที่ใช้คลิกหน้า character (จริง + display)</summary>
        public static void CollectCharacterClickKeywords(List<string> names)
        {
            if (names == null) return;

            void Add(string s)
            {
                if (string.IsNullOrWhiteSpace(s)) return;
                foreach (string existing in names)
                {
                    if (existing.Equals(s, StringComparison.OrdinalIgnoreCase))
                        return;
                }
                names.Add(s);
            }

            Add(ReconnectController.LastCharacterName);
            foreach (string n in _hideNames)
                Add(n);
            Add(Config.LocalDisplayNameMask);
        }
    }
}
