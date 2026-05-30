using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes;
using MelonLoader;
using UnityEngine;

namespace SpiritMod;

public static class MonsterEspService
{
	private const int MaxDrawn = 10;

	private static float _scanTimer;

	private static Texture2D _bgTex;

	private static Texture2D _lineTex;

	private static GUIStyle _labelStyle;

	private static readonly MonsterInfo[] _nearest = new MonsterInfo[10];

	private static readonly float[] _distances = new float[10];

	public static bool Enabled { get; set; }

	public static void Tick(float dt)
	{
		if (Enabled)
		{
			_scanTimer -= dt;
			if (!(_scanTimer > 0f))
			{
				_scanTimer = 0.25f;
				GameStateService.TryScanMonsters();
			}
		}
	}

	public static void Draw()
	{
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_014c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		//IL_015d: Unknown result type (might be due to invalid IL or missing references)
		//IL_016e: Unknown result type (might be due to invalid IL or missing references)
		//IL_017d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01df: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_025a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0269: Unknown result type (might be due to invalid IL or missing references)
		if (!Enabled)
		{
			return;
		}
		Camera main = Camera.main;
		if ((Object)(object)main == (Object)null)
		{
			return;
		}
		PlayerController player = GameStateService.Player;
		Vector3 val = (((Object)(object)player != (Object)null) ? ((Il2CppObjectBase)player).Cast<BaseUnitController>().Position : Vector3.zero);
		EnsureResources();
		for (int i = 0; i < 10; i++)
		{
			_nearest[i] = null;
			_distances[i] = float.MaxValue;
		}
		foreach (MonsterInfo monster in GameStateService.Monsters)
		{
			if (monster != null && !((Object)(object)monster.Controller == (Object)null))
			{
				Vector3 val2 = ((Il2CppObjectBase)monster.Controller).Cast<BaseUnitController>().Position - val;
				float sqrMagnitude = ((Vector3)(ref val2)).sqrMagnitude;
				if (sqrMagnitude > 0f)
				{
					TryInsert(monster, sqrMagnitude);
				}
			}
		}
		Vector2 val3 = default(Vector2);
		((Vector2)(ref val3))._002Ector((float)Screen.width * 0.5f, (float)Screen.height * 0.55f);
		Vector2 to = default(Vector2);
		Rect val5 = default(Rect);
		for (int j = 0; j < 10; j++)
		{
			MonsterInfo monsterInfo = _nearest[j];
			if (monsterInfo == null || (Object)(object)monsterInfo.Controller == (Object)null)
			{
				continue;
			}
			Vector3 position = ((Il2CppObjectBase)monsterInfo.Controller).Cast<BaseUnitController>().Position;
			Vector3 val4 = main.WorldToScreenPoint(position + new Vector3(0f, 1.6f, 0f));
			if (!(val4.z <= 0f))
			{
				float x = val4.x;
				float num = (float)Screen.height - val4.y;
				if (!(x < -50f) && !(x > (float)(Screen.width + 50)) && !(num < -50f) && !(num > (float)(Screen.height + 50)))
				{
					float value = Mathf.Sqrt(_distances[j]);
					((Vector2)(ref to))._002Ector(x, num - 8f);
					DrawLine(val3, to, new Color(1f, 0.25f, 0.25f, 0.75f), 1.5f);
					((Rect)(ref val5))._002Ector(x - 80f, num - 16f, 160f, 20f);
					GUI.DrawTexture(new Rect(((Rect)(ref val5)).x - 2f, ((Rect)(ref val5)).y - 1f, ((Rect)(ref val5)).width + 4f, ((Rect)(ref val5)).height + 2f), (Texture)(object)_bgTex);
					GUI.Label(val5, $"{monsterInfo.Name ?? "Mob"} [{value:F0}m]", _labelStyle);
				}
			}
		}
	}

	public static void Toggle(Instance logger = null)
	{
		Enabled = !Enabled;
		_scanTimer = 0f;
		if (logger != null)
		{
			logger.Msg("Monster ESP: " + (Enabled ? "ENABLED" : "DISABLED"));
		}
	}

	private static void TryInsert(MonsterInfo monster, float distSqr)
	{
		for (int i = 0; i < 10; i++)
		{
			if (distSqr < _distances[i])
			{
				for (int num = 9; num > i; num--)
				{
					_nearest[num] = _nearest[num - 1];
					_distances[num] = _distances[num - 1];
				}
				_nearest[i] = monster;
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
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)_bgTex == (Object)null)
		{
			_bgTex = new Texture2D(1, 1, (TextureFormat)4, false);
			_bgTex.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.55f));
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
				fontSize = 12,
				fontStyle = (FontStyle)1
			};
			_labelStyle.normal.textColor = new Color(1f, 0.35f, 0.35f, 1f);
		}
	}
}
