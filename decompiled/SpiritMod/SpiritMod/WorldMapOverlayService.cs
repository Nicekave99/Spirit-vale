using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine;

namespace SpiritMod;

public static class WorldMapOverlayService
{
	private struct WaypointPoint
	{
		public string Name;

		public Vector3 Position;
	}

	private struct MapPoint
	{
		public string Name;

		public Vector3 Position;

		public Color Color;

		public float Size;

		public bool DrawLabel;
	}

	private static float _scanTimer;

	private static float _lastWaypointScanTime;

	private static string _cachedMapName;

	private static string _waypointScanStatus;

	private static Texture2D _bgTex;

	private static Texture2D _gridTex;

	private static Texture2D _dotTex;

	private static GUIStyle _titleStyle;

	private static GUIStyle _labelStyle;

	private static GUIStyle _hintStyle;

	private static readonly List<MapPoint> _points = new List<MapPoint>(256);

	private static readonly List<WaypointPoint> _waypoints = new List<WaypointPoint>(32);

	public static bool Enabled { get; set; }

	public static float Opacity { get; set; } = 0.72f;

	public static void Tick(float dt)
	{
		if (Enabled)
		{
			_scanTimer -= dt;
			if (!(_scanTimer > 0f))
			{
				_scanTimer = 0.5f;
				GameStateService.TryScanMonsters();
				GameStateService.TryScanLoot(recordCatalog: false);
				RefreshWaypoints();
			}
		}
	}

	public static void Draw()
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_0203: Unknown result type (might be due to invalid IL or missing references)
		//IL_0208: Unknown result type (might be due to invalid IL or missing references)
		//IL_027a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0298: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0324: Unknown result type (might be due to invalid IL or missing references)
		//IL_0353: Unknown result type (might be due to invalid IL or missing references)
		//IL_016d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0172: Unknown result type (might be due to invalid IL or missing references)
		//IL_0180: Unknown result type (might be due to invalid IL or missing references)
		//IL_0185: Unknown result type (might be due to invalid IL or missing references)
		//IL_038b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0390: Unknown result type (might be due to invalid IL or missing references)
		//IL_0392: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_039d: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_04b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_04cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_04dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_04fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0521: Unknown result type (might be due to invalid IL or missing references)
		//IL_0538: Unknown result type (might be due to invalid IL or missing references)
		//IL_0571: Unknown result type (might be due to invalid IL or missing references)
		//IL_0576: Unknown result type (might be due to invalid IL or missing references)
		//IL_057a: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_05c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_05eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0659: Unknown result type (might be due to invalid IL or missing references)
		//IL_06ef: Unknown result type (might be due to invalid IL or missing references)
		if (!Enabled)
		{
			return;
		}
		PlayerController player = GameStateService.Player;
		if ((Object)(object)player == (Object)null)
		{
			return;
		}
		Vector3 position;
		try
		{
			position = ((Il2CppObjectBase)player).Cast<BaseUnitController>().Position;
		}
		catch
		{
			return;
		}
		EnsureResources();
		List<MapPoint> points = _points;
		points.Clear();
		points.Add(new MapPoint
		{
			Name = "You",
			Position = position,
			Color = new Color(0.25f, 1f, 0.35f),
			Size = 8f,
			DrawLabel = true
		});
		for (int i = 0; i < GameStateService.Monsters.Count && i < 80; i++)
		{
			MonsterInfo monsterInfo = GameStateService.Monsters[i];
			if (monsterInfo != null && !((Object)(object)monsterInfo.Controller == (Object)null))
			{
				points.Add(new MapPoint
				{
					Name = monsterInfo.Name,
					Position = monsterInfo.Position,
					Color = new Color(1f, 0.25f, 0.25f, 0.95f),
					Size = 4f
				});
			}
		}
		for (int j = 0; j < GameStateService.Loot.Count && j < 80; j++)
		{
			LootInfo lootInfo = GameStateService.Loot[j];
			if (lootInfo != null && !((Object)(object)lootInfo.Drop == (Object)null))
			{
				points.Add(new MapPoint
				{
					Name = lootInfo.Name,
					Position = lootInfo.Position,
					Color = GetLootColor(lootInfo.Rarity),
					Size = 3f
				});
			}
		}
		for (int k = 0; k < _waypoints.Count; k++)
		{
			WaypointPoint waypointPoint = _waypoints[k];
			points.Add(new MapPoint
			{
				Name = waypointPoint.Name,
				Position = waypointPoint.Position,
				Color = new Color(1f, 0.85f, 0.2f),
				Size = 7f,
				DrawLabel = true
			});
		}
		if (points.Count == 0)
		{
			return;
		}
		Rect val = default(Rect);
		((Rect)(ref val))._002Ector((float)(Screen.width - 700) * 0.5f, (float)(Screen.height - 500) * 0.5f, 700f, 500f);
		Color color = GUI.color;
		GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(Opacity));
		GUI.DrawTexture(val, (Texture)(object)_bgTex);
		GUI.color = color;
		GUI.DrawTexture(new Rect(((Rect)(ref val)).x, ((Rect)(ref val)).y, ((Rect)(ref val)).width, 2f), (Texture)(object)_gridTex);
		GUI.DrawTexture(new Rect(((Rect)(ref val)).x, ((Rect)(ref val)).yMax - 2f, ((Rect)(ref val)).width, 2f), (Texture)(object)_gridTex);
		GUI.DrawTexture(new Rect(((Rect)(ref val)).x, ((Rect)(ref val)).y, 2f, ((Rect)(ref val)).height), (Texture)(object)_gridTex);
		GUI.DrawTexture(new Rect(((Rect)(ref val)).xMax - 2f, ((Rect)(ref val)).y, 2f, ((Rect)(ref val)).height), (Texture)(object)_gridTex);
		float num = float.MaxValue;
		float num2 = float.MinValue;
		float num3 = float.MaxValue;
		float num4 = float.MinValue;
		for (int l = 0; l < points.Count; l++)
		{
			Vector3 position2 = points[l].Position;
			if (position2.x < num)
			{
				num = position2.x;
			}
			if (position2.x > num2)
			{
				num2 = position2.x;
			}
			if (position2.z < num3)
			{
				num3 = position2.z;
			}
			if (position2.z > num4)
			{
				num4 = position2.z;
			}
		}
		if (Mathf.Abs(num2 - num) < 5f)
		{
			num2 += 3f;
			num -= 3f;
		}
		if (Mathf.Abs(num4 - num3) < 5f)
		{
			num4 += 3f;
			num3 -= 3f;
		}
		float num5 = (num2 - num) * 0.12f;
		float num6 = (num4 - num3) * 0.12f;
		float num7 = num - num5;
		float num8 = num2 + num5;
		float num9 = num3 - num6;
		float num10 = num4 + num6;
		Rect val2 = default(Rect);
		((Rect)(ref val2))._002Ector(((Rect)(ref val)).x + 16f, ((Rect)(ref val)).y + 38f, ((Rect)(ref val)).width - 32f, ((Rect)(ref val)).height - 54f);
		GUI.DrawTexture(new Rect(((Rect)(ref val2)).x, ((Rect)(ref val2)).center.y, ((Rect)(ref val2)).width, 1f), (Texture)(object)_gridTex);
		GUI.DrawTexture(new Rect(((Rect)(ref val2)).center.x, ((Rect)(ref val2)).y, 1f, ((Rect)(ref val2)).height), (Texture)(object)_gridTex);
		for (int m = 0; m < points.Count; m++)
		{
			MapPoint mapPoint = points[m];
			float num11 = Mathf.InverseLerp(num7, num8, mapPoint.Position.x);
			float num12 = Mathf.InverseLerp(num9, num10, mapPoint.Position.z);
			float num13 = ((Rect)(ref val2)).x + ((Rect)(ref val2)).width * num11;
			float num14 = ((Rect)(ref val2)).yMax - ((Rect)(ref val2)).height * num12;
			Color color2 = GUI.color;
			GUI.color = mapPoint.Color;
			GUI.DrawTexture(new Rect(num13 - mapPoint.Size * 0.5f, num14 - mapPoint.Size * 0.5f, mapPoint.Size, mapPoint.Size), (Texture)(object)_dotTex);
			GUI.color = color2;
			if (mapPoint.DrawLabel)
			{
				GUI.Label(new Rect(num13 + 6f, num14 - 10f, 220f, 20f), mapPoint.Name ?? "?", _labelStyle);
			}
		}
		string value = TeleporterService.GetCurrentMapName() ?? "UnknownMap";
		GUI.Label(new Rect(((Rect)(ref val)).x + 12f, ((Rect)(ref val)).y + 8f, ((Rect)(ref val)).width - 24f, 24f), $"World Map Overlay - {value}  (Waypoints: {_waypoints.Count})", _titleStyle);
		if (!string.IsNullOrEmpty(_waypointScanStatus))
		{
			GUI.Label(new Rect(((Rect)(ref val)).x + 12f, ((Rect)(ref val)).yMax - 18f, ((Rect)(ref val)).width - 24f, 16f), _waypointScanStatus, _hintStyle);
		}
	}

	private static void RefreshWaypoints()
	{
		try
		{
			string currentMapName = TeleporterService.GetCurrentMapName();
			if (currentMapName != null && (!(_cachedMapName == currentMapName) || !(Time.time - _lastWaypointScanTime < 1f)))
			{
				_cachedMapName = currentMapName;
				_lastWaypointScanTime = Time.time;
				_waypoints.Clear();
				_waypointScanStatus = "Scanning waypoint/portal data...";
				Game game = App.Game;
				MapManager val = (((Object)(object)game != (Object)null) ? game.Map : null);
				Map val2 = (((Object)(object)val != (Object)null) ? val.CurrentMap : null);
				if ((Object)(object)val2 == (Object)null)
				{
					_waypointScanStatus = "CurrentMap unavailable";
				}
				else if (!TryExtractWaypointLikeObjects(val2) && !TryExtractWaypointLikeObjects(val2.Config))
				{
					_waypointScanStatus = "Waypoint fields not discovered (reflection fallback active)";
				}
				else
				{
					_waypointScanStatus = "Waypoint scan OK";
				}
			}
		}
		catch (Exception ex)
		{
			_waypointScanStatus = "Waypoint scan failed: " + ex.Message;
		}
	}

	private static bool TryExtractWaypointLikeObjects(object root)
	{
		if (root == null)
		{
			return false;
		}
		bool flag = false;
		MemberInfo[] members = root.GetType().GetMembers(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		foreach (MemberInfo memberInfo in members)
		{
			string name = memberInfo.Name;
			if (!string.IsNullOrEmpty(name))
			{
				string text = name.ToLowerInvariant();
				if (text.Contains("waypoint") || text.Contains("portal") || text.Contains("warp"))
				{
					object memberValue = GetMemberValue(root, memberInfo);
					flag |= TryReadWaypointCollection(memberValue, name);
				}
			}
		}
		return flag;
	}

	private static bool TryReadWaypointCollection(object obj, string sourceName)
	{
		if (obj == null)
		{
			return false;
		}
		if (obj is IDictionary dictionary)
		{
			bool flag = false;
			{
				foreach (DictionaryEntry item in dictionary)
				{
					flag |= TryAddWaypointFromUnknown(item.Value, item.Key as string, sourceName);
				}
				return flag;
			}
		}
		if (obj is IEnumerable enumerable && !(obj is string))
		{
			bool flag2 = false;
			int num = 0;
			foreach (object item2 in enumerable)
			{
				flag2 |= TryAddWaypointFromUnknown(item2, null, $"{sourceName}#{num}");
				if (++num > 128)
				{
					break;
				}
			}
			return flag2;
		}
		return TryAddWaypointFromUnknown(obj, null, sourceName);
	}

	private static bool TryAddWaypointFromUnknown(object obj, string fallbackName, string sourceTag)
	{
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		if (obj == null)
		{
			return false;
		}
		Vector3? val = TryReadVector3(obj);
		if (!val.HasValue)
		{
			return false;
		}
		string name = TryReadName(obj) ?? fallbackName ?? sourceTag ?? "Waypoint";
		for (int i = 0; i < _waypoints.Count; i++)
		{
			Vector3 val2 = _waypoints[i].Position - val.Value;
			if (((Vector3)(ref val2)).sqrMagnitude < 0.05f)
			{
				return false;
			}
		}
		_waypoints.Add(new WaypointPoint
		{
			Name = name,
			Position = val.Value
		});
		return true;
	}

	private static Vector3? TryReadVector3(object obj)
	{
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		Type type = obj.GetType();
		string[] array = new string[6] { "Position", "WorldPosition", "Pos", "SpawnPosition", "WarpPosition", "Point" };
		foreach (string name in array)
		{
			object memberValueByName = GetMemberValueByName(obj, type, name);
			if (memberValueByName is Vector3)
			{
				return (Vector3)memberValueByName;
			}
		}
		object obj2 = GetMemberValueByName(obj, type, "transform") ?? GetMemberValueByName(obj, type, "Transform");
		Transform val = (Transform)((obj2 is Transform) ? obj2 : null);
		if (val != null)
		{
			return val.position;
		}
		return null;
	}

	private static string TryReadName(object obj)
	{
		Type type = obj.GetType();
		string[] array = new string[4] { "DisplayName", "Name", "Id", "Key" };
		foreach (string name in array)
		{
			if (GetMemberValueByName(obj, type, name) is string text && !string.IsNullOrEmpty(text))
			{
				return text;
			}
		}
		return null;
	}

	private static object GetMemberValueByName(object root, Type type, string name)
	{
		PropertyInfo property = type.GetProperty(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (property != null)
		{
			try
			{
				return property.GetValue(root);
			}
			catch
			{
			}
		}
		FieldInfo field = type.GetField(name, BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
		if (field != null)
		{
			try
			{
				return field.GetValue(root);
			}
			catch
			{
			}
		}
		return null;
	}

	private static object GetMemberValue(object root, MemberInfo member)
	{
		try
		{
			if (member is PropertyInfo propertyInfo)
			{
				return propertyInfo.GetValue(root);
			}
			if (member is FieldInfo fieldInfo)
			{
				return fieldInfo.GetValue(root);
			}
		}
		catch
		{
		}
		return null;
	}

	private static Color GetLootColor(int rarity)
	{
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		return (Color)(rarity switch
		{
			1 => new Color(0.3f, 0.6f, 1f, 0.95f), 
			2 => new Color(0.8f, 0.4f, 1f, 0.95f), 
			3 => new Color(1f, 0.75f, 0.2f, 0.95f), 
			_ => new Color(0.85f, 0.85f, 0.85f, 0.8f), 
		});
	}

	private static void EnsureResources()
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Expected O, but got Unknown
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Expected O, but got Unknown
		//IL_00e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0100: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Expected O, but got Unknown
		//IL_012a: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)_bgTex == (Object)null)
		{
			_bgTex = MakeTex(new Color(0f, 0f, 0f, 0.65f));
		}
		if ((Object)(object)_gridTex == (Object)null)
		{
			_gridTex = MakeTex(new Color(1f, 1f, 1f, 0.12f));
		}
		if ((Object)(object)_dotTex == (Object)null)
		{
			_dotTex = MakeTex(Color.white);
		}
		if (_titleStyle == null)
		{
			_titleStyle = new GUIStyle
			{
				fontSize = 15,
				fontStyle = (FontStyle)1
			};
			_titleStyle.normal.textColor = new Color(0.95f, 0.95f, 0.95f);
		}
		if (_labelStyle == null)
		{
			_labelStyle = new GUIStyle
			{
				fontSize = 11
			};
			_labelStyle.normal.textColor = Color.white;
		}
		if (_hintStyle == null)
		{
			_hintStyle = new GUIStyle
			{
				fontSize = 10,
				alignment = (TextAnchor)8
			};
			_hintStyle.normal.textColor = new Color(0.8f, 0.8f, 0.8f, 0.85f);
		}
	}

	private static Texture2D MakeTex(Color c)
	{
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Expected O, but got Unknown
		Texture2D val = new Texture2D(1, 1, (TextureFormat)4, false);
		val.SetPixel(0, 0, c);
		val.Apply();
		return val;
	}
}
