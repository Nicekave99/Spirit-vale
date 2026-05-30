using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes;
using UnityEngine;

namespace SpiritMod;

public static class LootEspService
{
	private const int MaxDrawn = 12;

	private static float _scanTimer;

	private static Texture2D _bgTex;

	private static Texture2D _lineTex;

	private static GUIStyle _labelStyle;

	private static readonly LootInfo[] _nearest = new LootInfo[12];

	private static readonly float[] _distances = new float[12];

	public static bool Enabled { get; set; }

	public static void Tick(float dt)
	{
		if (Enabled)
		{
			_scanTimer -= dt;
			if (!(_scanTimer > 0f))
			{
				_scanTimer = 0.25f;
				GameStateService.TryScanLoot(recordCatalog: false);
			}
		}
	}

	public static void Draw()
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		//IL_012f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0140: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_024d: Unknown result type (might be due to invalid IL or missing references)
		//IL_025c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0261: Unknown result type (might be due to invalid IL or missing references)
		//IL_0268: Unknown result type (might be due to invalid IL or missing references)
		if (!Enabled)
		{
			return;
		}
		Camera main = Camera.main;
		if ((Object)(object)main == (Object)null)
		{
			return;
		}
		EnsureResources();
		Vector3 val = Vector3.zero;
		PlayerController player = GameStateService.Player;
		if ((Object)(object)player != (Object)null)
		{
			try
			{
				val = ((Il2CppObjectBase)player).Cast<BaseUnitController>().Position;
			}
			catch
			{
			}
		}
		for (int i = 0; i < 12; i++)
		{
			_nearest[i] = null;
			_distances[i] = float.MaxValue;
		}
		foreach (LootInfo item in GameStateService.Loot)
		{
			if (item != null && !((Object)(object)item.Drop == (Object)null))
			{
				Vector3 val2 = item.Position - val;
				float sqrMagnitude = ((Vector3)(ref val2)).sqrMagnitude;
				TryInsert(item, sqrMagnitude);
			}
		}
		Vector2 val3 = default(Vector2);
		((Vector2)(ref val3))._002Ector((float)Screen.width * 0.5f, (float)Screen.height * 0.58f);
		Rect val5 = default(Rect);
		for (int j = 0; j < 12; j++)
		{
			LootInfo lootInfo = _nearest[j];
			if (lootInfo == null || (Object)(object)lootInfo.Drop == (Object)null)
			{
				continue;
			}
			Vector3 val4 = main.WorldToScreenPoint(lootInfo.Position + new Vector3(0f, 0.4f, 0f));
			if (!(val4.z <= 0f))
			{
				float x = val4.x;
				float num = (float)Screen.height - val4.y;
				if (!(x < -50f) && !(x > (float)(Screen.width + 50)) && !(num < -50f) && !(num > (float)(Screen.height + 50)))
				{
					float value = Mathf.Sqrt(_distances[j]);
					Color rarityColor = GetRarityColor(lootInfo.Rarity);
					DrawLine(val3, new Vector2(x, num - 8f), new Color(rarityColor.r, rarityColor.g, rarityColor.b, 0.65f), 1.25f);
					((Rect)(ref val5))._002Ector(x - 90f, num - 14f, 180f, 18f);
					GUI.DrawTexture(new Rect(((Rect)(ref val5)).x - 2f, ((Rect)(ref val5)).y - 1f, ((Rect)(ref val5)).width + 4f, ((Rect)(ref val5)).height + 2f), (Texture)(object)_bgTex);
					Color contentColor = GUI.contentColor;
					GUI.contentColor = rarityColor;
					GUI.Label(val5, $"{lootInfo.Name ?? "Loot"} [{value:F0}m]", _labelStyle);
					GUI.contentColor = contentColor;
				}
			}
		}
	}

	private static void TryInsert(LootInfo loot, float distSqr)
	{
		for (int i = 0; i < 12; i++)
		{
			if (distSqr < _distances[i])
			{
				for (int num = 11; num > i; num--)
				{
					_nearest[num] = _nearest[num - 1];
					_distances[num] = _distances[num - 1];
				}
				_nearest[i] = loot;
				_distances[i] = distSqr;
				break;
			}
		}
	}

	private static void DrawLine(Vector2 from, Vector2 to, Color color, float thickness)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		Vector2 val = to - from;
		float magnitude = ((Vector2)(ref val)).magnitude;
		if (!(magnitude <= 0.01f))
		{
			Color color2 = GUI.color;
			Matrix4x4 matrix = GUI.matrix;
			GUI.color = color;
			GUIUtility.RotateAroundPivot(Mathf.Atan2(val.y, val.x) * 57.29578f, from);
			GUI.DrawTexture(new Rect(from.x, from.y, magnitude, thickness), (Texture)(object)_lineTex);
			GUI.matrix = matrix;
			GUI.color = color2;
		}
	}

	private static Color GetRarityColor(int rarity)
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
			1 => new Color(0.3f, 0.6f, 1f, 1f), 
			2 => new Color(0.8f, 0.4f, 1f, 1f), 
			3 => new Color(1f, 0.75f, 0.2f, 1f), 
			_ => new Color(0.85f, 0.85f, 0.85f, 1f), 
		});
	}

	private static void EnsureResources()
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Expected O, but got Unknown
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Expected O, but got Unknown
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Expected O, but got Unknown
		if ((Object)(object)_bgTex == (Object)null)
		{
			_bgTex = new Texture2D(1, 1, (TextureFormat)4, false);
			_bgTex.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.5f));
			_bgTex.Apply();
		}
		if ((Object)(object)_lineTex == (Object)null)
		{
			_lineTex = new Texture2D(1, 1, (TextureFormat)4, false);
			_lineTex.SetPixel(0, 0, Color.white);
			_lineTex.Apply();
		}
		if (_labelStyle == null)
		{
			_labelStyle = new GUIStyle
			{
				alignment = (TextAnchor)4,
				fontSize = 11,
				fontStyle = (FontStyle)1
			};
		}
	}
}
