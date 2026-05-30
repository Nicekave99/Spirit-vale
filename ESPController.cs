using System;
using System.Collections.Generic;
using Il2Cpp;
using MelonLoader;
using UnityEngine;
using UObject = UnityEngine.Object;

namespace SpiritValeAutoFarmBot
{
    public static class ESPController
    {
        // ── Settings ─────────────────────────────────────────────
        public static bool   Enabled      = false;
        public const  float  MaxRange     = 80f;
        public const  float  LowHpThresh  = 0.30f;   // ต่ำกว่า 30% = highlight แดง
        public const  float  NearRange    = 15f;
        public const  float  MidRange     = 40f;

        // ── Colors ───────────────────────────────────────────────
        private static readonly Color ColNear   = new Color(0.0f, 1.0f, 0.2f, 1f);   // เขียว
        private static readonly Color ColMid    = new Color(1.0f, 0.9f, 0.0f, 1f);   // เหลือง
        private static readonly Color ColFar    = new Color(1.0f, 0.4f, 0.0f, 1f);   // ส้ม
        private static readonly Color ColBoss   = new Color(0.9f, 0.2f, 1.0f, 1f);   // ม่วง
        private static readonly Color ColLowHp  = new Color(1.0f, 0.1f, 0.1f, 1f);   // แดง
        private static readonly Color ColHpFull = new Color(0.1f, 0.9f, 0.1f, 1f);   // HP bar เขียว
        private static readonly Color ColHpLow  = new Color(0.9f, 0.1f, 0.1f, 1f);   // HP bar แดง
        private static readonly Color ColHpBg   = new Color(0.1f, 0.1f, 0.1f, 0.7f); // HP bar bg

        // ── Internal ─────────────────────────────────────────────
        private static Texture2D _tex;
        private static GUIStyle  _style;
        private static GUIStyle  _styleShadow;

        // cache monsters เพื่อไม่ต้อง FindObjectsOfType ทุก frame
        private static List<MonsterController> _cache     = new List<MonsterController>();
        private static float                   _cacheTime = -999f;
        private const  float                   CacheInterval = 0.4f;

        private static PlayerController _player;
        private static float            _playerTime = -999f;

        private static bool _initialized = false;

        // ══════════════════════════════════════════════════════════
        //  Lifecycle
        // ══════════════════════════════════════════════════════════

        public static void OnUpdate()
        {
            // Log ครั้งแรกเพื่อยืนยันว่า OnUpdate ถูกเรียก
            if (!_initialized)
            {
                _initialized = true;
                MelonLogger.Msg("[ESP] OnUpdate เริ่มทำงาน — กด F7 เพื่อเปิด/ปิด ESP");
            }

            if (Input.GetKeyDown(KeyCode.F7))
            {
                Enabled = !Enabled;
                MelonLogger.Msg($"[ESP] {(Enabled ? "เปิด ✓" : "ปิด")}");
            }

            if (!Enabled) return;

            if (Time.time - _playerTime > 3f)
            {
                _playerTime = Time.time;
                RefreshPlayer();
            }

            if (Time.time - _cacheTime > CacheInterval)
            {
                _cacheTime = Time.time;
                RefreshMonsters();
            }
        }

        public static void OnGUI()
        {
            if (!Enabled) return;
            // Unity destroys textures on scene change — re-init if needed
            if (_tex == null) { _style = null; _styleShadow = null; }

            // Debug: ถ้าเปิด ESP แต่ player null ให้รู้
            if (_player == null)
            {
                GUI.Label(new Rect(10, 10, 300, 20), "[ESP] รอ player...");
                return;
            }

            Camera cam = Camera.main;
            if (cam == null)
            {
                // ลอง find camera อื่น
                cam = UObject.FindObjectOfType<Camera>();
                if (cam == null)
                {
                    GUI.Label(new Rect(10, 10, 300, 20), "[ESP] ไม่เจอ Camera");
                    return;
                }
            }

            InitAssets();

            Vector3 pPos = GetPos(_player);

            foreach (var m in _cache)
            {
                try
                {
                    if (m == null) continue;
                    bool alive = true;
                    try { alive = m.Health.IsAlive; } catch { }
                    if (!alive) continue;

                    Vector3 mPos = GetPos(m);
                    float dist = Vector3.Distance(pPos, mPos);
                    if (dist > MaxRange) continue;

                    // ── world → screen ────────────────────────────
                    // ใช้ top/foot offset เพื่อคำนวณขนาด box จริง
                    Vector3 footW = mPos + Vector3.down  * 0.8f;
                    Vector3 headW = mPos + Vector3.up    * 1.4f;

                    Vector3 footS = cam.WorldToScreenPoint(footW);
                    Vector3 headS = cam.WorldToScreenPoint(headW);

                    if (footS.z < 0 || headS.z < 0) continue;

                    // flip Y (GUI origin = top-left, Screen origin = bottom-left)
                    float fy = Screen.height - footS.y;
                    float hy = Screen.height - headS.y;

                    float cx = footS.x;   // center X in screen

                    float boxH = Mathf.Abs(fy - hy);
                    if (boxH < 5f) boxH = 5f;
                    float boxW = boxH * 0.55f;

                    float bx = cx - boxW * 0.5f;
                    float by = hy;   // head is top of box

                    // ── HP ───────────────────────────────────────
                    float hpNorm = 1f;
                    try { hpNorm = Mathf.Clamp01(m.Health.HealthNormalised); } catch { }

                    bool isBoss  = AutoFarmController.IsBossName(CleanName(m.DisplayName ?? ""));
                    bool isLowHp = hpNorm < LowHpThresh;

                    // ── Color ────────────────────────────────────
                    Color col;
                    if (isBoss)        col = ColBoss;
                    else if (isLowHp)  col = ColLowHp;
                    else if (dist < NearRange) col = ColNear;
                    else if (dist < MidRange)  col = ColMid;
                    else                       col = ColFar;

                    // ── Line from screen-bottom-center → monster ─
                    DrawLine(new Vector2(Screen.width * 0.5f, Screen.height),
                             new Vector2(cx, by + boxH * 0.5f),
                             new Color(col.r, col.g, col.b, 0.25f), 1f);

                    // ── ESP Box ───────────────────────────────────
                    float bord = isBoss ? 2.5f : 1.5f;
                    DrawBox(bx, by, boxW, boxH, col, bord);

                    // ── HP Bar (ด้านล่าง box) ─────────────────────
                    float barY  = by + boxH + 3f;
                    float barH  = 5f;
                    DrawRect(new Rect(bx, barY, boxW, barH), ColHpBg);
                    Color hpCol = Color.Lerp(ColHpLow, ColHpFull, hpNorm);
                    DrawRect(new Rect(bx, barY, boxW * hpNorm, barH), hpCol);
                    // border ของ HP bar
                    DrawBox(bx, barY, boxW, barH, new Color(0f, 0f, 0f, 0.8f), 1f);

                    // ── Label ─────────────────────────────────────
                    string name   = CleanName(m.DisplayName ?? "?");
                    int    hpInt  = Mathf.RoundToInt(hpNorm * 100f);
                    string label  = $"{name}  {dist:F0}m";

                    // boss label พิเศษ
                    if (isBoss) label = $"★ {label} ★";

                    float labelY = by - 18f;
                    // shadow
                    _styleShadow.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
                    GUI.Label(new Rect(bx + 1, labelY + 1, boxW + 60, 18), label, _styleShadow);
                    // main
                    _style.normal.textColor = col;
                    GUI.Label(new Rect(bx, labelY, boxW + 60, 18), label, _style);

                    // HP % ใต้ชื่อ (ถ้า HP ไม่ full)
                    if (hpNorm < 0.99f)
                    {
                        string hpLabel = $"HP {hpInt}%";
                        _styleShadow.normal.textColor = new Color(0f, 0f, 0f, 0.8f);
                        GUI.Label(new Rect(bx + 1, labelY + 14, boxW + 60, 14), hpLabel, _styleShadow);
                        _style.normal.textColor = hpCol;
                        GUI.Label(new Rect(bx, labelY + 14, boxW + 60, 14), hpLabel, _style);
                    }
                }
                catch { }
            }
        }

        // ══════════════════════════════════════════════════════════
        //  Draw Helpers
        // ══════════════════════════════════════════════════════════

        private static void DrawRect(Rect r, Color c)
        {
            var prev = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, _tex);
            GUI.color = prev;
        }

        private static void DrawBox(float x, float y, float w, float h, Color c, float t)
        {
            DrawRect(new Rect(x,         y,         w,  t), c); // top
            DrawRect(new Rect(x,         y + h - t, w,  t), c); // bottom
            DrawRect(new Rect(x,         y,         t,  h), c); // left
            DrawRect(new Rect(x + w - t, y,         t,  h), c); // right
        }

        private static void DrawLine(Vector2 from, Vector2 to, Color color, float width)
        {
            Vector2 d    = to - from;
            float   len  = d.magnitude;
            if (len < 1f) return;
            float   angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;

            Matrix4x4 saved = GUI.matrix;
            GUIUtility.RotateAroundPivot(angle, from);
            DrawRect(new Rect(from.x, from.y - width * 0.5f, len, width), color);
            GUI.matrix = saved;
        }

        // ══════════════════════════════════════════════════════════
        //  Helpers
        // ══════════════════════════════════════════════════════════

        private static void InitAssets()
        {
            if (_tex == null)
            {
                _tex = new Texture2D(1, 1);
                _tex.SetPixel(0, 0, Color.white);
                _tex.Apply();
            }

            if (_style == null)
            {
                _style           = new GUIStyle();
                _style.fontSize  = 12;
                _style.fontStyle = FontStyle.Bold;
                _style.alignment = TextAnchor.UpperLeft;
            }

            if (_styleShadow == null)
            {
                _styleShadow           = new GUIStyle();
                _styleShadow.fontSize  = 12;
                _styleShadow.fontStyle = FontStyle.Bold;
                _styleShadow.alignment = TextAnchor.UpperLeft;
            }
        }

        private static void RefreshPlayer()
        {
            var all = UObject.FindObjectsOfType<PlayerController>();
            foreach (var p in all)
                try { if (p.IsOwner) { _player = p; return; } } catch { }
            if (all.Count > 0) _player = all[0];
        }

        private static void RefreshMonsters()
        {
            _cache.Clear();
            try
            {
                var all = UObject.FindObjectsOfType<MonsterController>();
                foreach (var m in all)
                    if (m != null) _cache.Add(m);
            }
            catch { }
        }

        private static Vector3 GetPos(BaseUnitController u)
        {
            if (u == null) return Vector3.zero;
            try { return u.Position; }
            catch { return Vector3.zero; }
        }

        private static string CleanName(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "?";
            int end = raw.Length;
            for (int i = 0; i < raw.Length; i++)
                if (raw[i] == '<' || raw[i] == '\n') { end = i; break; }
            string r = raw.Substring(0, end).Trim();
            return string.IsNullOrEmpty(r) ? "?" : r;
        }
    }
}
