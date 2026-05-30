using System;
using System.Collections.Generic;
using Il2Cpp;
using MelonLoader;
using SpiritMod.States;
using UnityEngine;

namespace SpiritMod;

public static class ModUI
{
	private static bool _visible;

	private static CursorLockMode _savedLockState;

	private static bool _savedCursorVisible;

	private static bool _cursorCached;

	private static Rect _windowRect = new Rect(100f, 100f, 1050f, 1000f);

	private static int _currentTab;

	private static float[] _tabScrollY = new float[7];

	private static bool _showServerDropdown;

	private static float _filterItemScrollY = 0f;

	private static string _filterSearch = "";

	private static bool _searchFocused = false;

	private static string _openDropdownTag = null;

	private static string _lastDumpResult = null;

	private static int _openDropdownIdx = -1;

	private static int _dragScrollId = 0;

	private static int _nextScrollId = 1;

	private static readonly string[] TabLabels = new string[7] { "Cheats", "Teleporter", "Bot", "Skill Config", "Loot Filter", "Visuals", "Settings" };

	private static int _selectedMapIndex = 0;

	private static bool _dropdownOpen = false;

	private static float _dropdownScrollY = 0f;

	private static Texture2D _windowBgTex;

	private static Texture2D _barBgTex;

	private static Texture2D _barHpTex;

	private static Texture2D _barTargetTex;

	private static Texture2D _scrollbarBgTex;

	private static Texture2D _scrollbarThumbTex;

	private static GUIStyle _headerStyle;

	private static GUIStyle _richLabel;

	private static GUIStyle _sectionStyle;

	private static bool _stylesReady;

	public static bool Visible => _visible;

	public static void Toggle()
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		_visible = !_visible;
		if (_visible)
		{
			_savedLockState = Cursor.lockState;
			_savedCursorVisible = Cursor.visible;
			_cursorCached = true;
		}
		else if (_cursorCached)
		{
			Cursor.lockState = _savedLockState;
			Cursor.visible = _savedCursorVisible;
			_cursorCached = false;
		}
	}

	public static void Draw()
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		if (_visible)
		{
			Cursor.lockState = (CursorLockMode)0;
			Cursor.visible = true;
			EnsureResources();
			_windowRect = GUI.Window(98765, _windowRect, WindowFunction.op_Implicit((Action<int>)DrawWindowContent), "SpiritMod");
		}
	}

	private static void DrawWindowContent(int windowId)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_020d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_0248: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			_nextScrollId = 1;
			GUI.DrawTexture(new Rect(0f, 0f, ((Rect)(ref _windowRect)).width, ((Rect)(ref _windowRect)).height), (Texture)(object)_windowBgTex);
			GUI.Label(new Rect(20f, 30f, 400f, 40f), "SpiritBot 2.1.0 By CVSeason");
			if (GUI.Button(new Rect(20f, 75f, 100f, 35f), "Cheats"))
			{
				_currentTab = 0;
			}
			if (GUI.Button(new Rect(130f, 75f, 110f, 35f), "Teleporter"))
			{
				_currentTab = 1;
			}
			if (GUI.Button(new Rect(250f, 75f, 70f, 35f), "Bot"))
			{
				_currentTab = 2;
			}
			if (GUI.Button(new Rect(330f, 75f, 120f, 35f), "Skill Config"))
			{
				_currentTab = 3;
			}
			if (GUI.Button(new Rect(460f, 75f, 110f, 35f), "Loot Filter"))
			{
				_currentTab = 4;
			}
			if (GUI.Button(new Rect(580f, 75f, 100f, 35f), "Visuals"))
			{
				_currentTab = 5;
			}
			if (GUI.Button(new Rect(690f, 75f, 100f, 35f), "Settings"))
			{
				_currentTab = 6;
			}
			float startY = 120f;
			if (_currentTab == 0)
			{
				DrawCheatsTab(startY);
			}
			else if (_currentTab == 1)
			{
				DrawTeleporterTab(startY);
			}
			else if (_currentTab == 2)
			{
				DrawBotTabManual(startY);
			}
			else if (_currentTab == 3)
			{
				DrawSkillConfigTab(startY);
			}
			else if (_currentTab == 4)
			{
				DrawLootFilterTab(startY);
			}
			else if (_currentTab == 5)
			{
				DrawVisualsTab(startY);
			}
			else if (_currentTab == 6)
			{
				DrawSettingsTab(startY);
			}
		}
		catch (Exception ex)
		{
			GUI.Label(new Rect(20f, 30f, 850f, 200f), "UI Error: " + ex.Message + "\n" + ex.StackTrace);
		}
		GUI.DragWindow(new Rect(0f, 0f, 10000f, 30f));
	}

	private static float BeginScrollRegion(ref float scrollY, float startY, float contentHeight, float regionX = 20f, float regionWidth = 820f)
	{
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00aa: Unknown result type (might be due to invalid IL or missing references)
		int scrollId = _nextScrollId++;
		float num = ((Rect)(ref _windowRect)).height - startY - 20f;
		if (num < 100f)
		{
			num = 100f;
		}
		float num2 = regionX + regionWidth;
		float num3 = 30f;
		GUI.DrawTexture(new Rect(num2, startY, num3, num), (Texture)(object)_scrollbarBgTex);
		if (contentHeight > num)
		{
			float num4 = contentHeight - num;
			float num5 = Mathf.Max(30f, num * (num / contentHeight));
			float num6 = startY + scrollY / num4 * (num - num5);
			GUI.DrawTexture(new Rect(num2, num6, num3, num5), (Texture)(object)_scrollbarThumbTex);
			HandleScrollInput(ref scrollY, scrollId, num4, num5, num2, num3, startY, num, regionX, regionWidth);
		}
		else
		{
			scrollY = 0f;
		}
		GUI.BeginGroup(new Rect(regionX, startY, regionWidth, num));
		return 0f - scrollY;
	}

	private static void EndScrollRegion()
	{
		GUI.EndGroup();
	}

	private static void HandleScrollInput(ref float scrollY, int scrollId, float maxScroll, float thumbH, float scrollbarX, float scrollbarW, float startY, float viewportHeight, float regionX, float regionWidth)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Invalid comparison between Unknown and I4
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Invalid comparison between Unknown and I4
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Invalid comparison between Unknown and I4
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		Event current = Event.current;
		if ((int)current.type == 6)
		{
			Rect val = new Rect(regionX, startY, regionWidth + scrollbarW, viewportHeight);
			if (((Rect)(ref val)).Contains(current.mousePosition))
			{
				scrollY += current.delta.y * 30f;
				scrollY = Mathf.Clamp(scrollY, 0f, maxScroll);
				current.Use();
			}
		}
		Rect val2 = default(Rect);
		((Rect)(ref val2))._002Ector(scrollbarX, startY, scrollbarW, viewportHeight);
		if ((int)current.type == 0 && current.button == 0 && ((Rect)(ref val2)).Contains(current.mousePosition))
		{
			_dragScrollId = scrollId;
			float num = Mathf.Clamp01((current.mousePosition.y - startY - thumbH / 2f) / (viewportHeight - thumbH));
			scrollY = num * maxScroll;
			current.Use();
		}
		if (_dragScrollId == scrollId && (int)current.type == 3 && current.button == 0)
		{
			float num2 = Mathf.Clamp01((current.mousePosition.y - startY - thumbH / 2f) / (viewportHeight - thumbH));
			scrollY = num2 * maxScroll;
			current.Use();
		}
		if (_dragScrollId == scrollId && (int)current.type == 1 && current.button == 0)
		{
			_dragScrollId = 0;
		}
	}

	private static void DrawCheatsTab(float startY)
	{
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_017e: Unknown result type (might be due to invalid IL or missing references)
		//IL_019d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_0235: Unknown result type (might be due to invalid IL or missing references)
		//IL_0327: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_026f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0364: Unknown result type (might be due to invalid IL or missing references)
		//IL_042f: Unknown result type (might be due to invalid IL or missing references)
		//IL_049f: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e1: Unknown result type (might be due to invalid IL or missing references)
		float contentHeight = CalculateCheatsContentHeight();
		float y = BeginScrollRegion(ref _tabScrollY[0], startY, contentHeight);
		SectionHeaderManual(ref y, "CHEATS");
		Cheats.BaseSpeedOverride = GUI.Toggle(new Rect(0f, y, 300f, 30f), Cheats.BaseSpeedOverride, "Base Speed Override");
		y += 40f;
		if (Cheats.BaseSpeedOverride)
		{
			GUI.Label(new Rect(0f, y, 150f, 30f), "Base Speed:");
			Cheats.BaseSpeed = GUI.HorizontalSlider(new Rect(160f, y + 10f, 250f, 20f), Cheats.BaseSpeed, 1f, 30f);
			GUI.Label(new Rect(420f, y, 100f, 30f), $"{Cheats.BaseSpeed:F1}");
			y += 40f;
		}
		if (GUI.Button(new Rect(0f, y, 250f, 35f), "Unlock All Waypoints"))
		{
			Cheats.UnlockAllWaypoints();
		}
		y += 40f;
		if (GUI.Button(new Rect(0f, y, 250f, 35f), "Warp Home"))
		{
			Cheats.WarpHome();
		}
		y += 55f;
		SectionHeaderManual(ref y, "CONFIGURATION");
		string characterName = ConfigService.CharacterName;
		GUI.Label(new Rect(0f, y, 120f, 30f), "Character:");
		GUI.Label(new Rect(125f, y, 250f, 30f), string.IsNullOrEmpty(characterName) ? "<none>" : characterName);
		if (GUI.Button(new Rect(400f, y, 120f, 30f), "Detect"))
		{
			ConfigService.DetectCharacterName();
		}
		y += 40f;
		if (GUI.Button(new Rect(0f, y, 180f, 35f), "Save Config"))
		{
			ConfigService.Save();
		}
		y += 40f;
		List<string> savedCharacters = ConfigService.GetSavedCharacters();
		if (savedCharacters.Count > 0)
		{
			GUI.Label(new Rect(0f, y, 200f, 30f), "Load Character:");
			y += 35f;
			foreach (string item in savedCharacters)
			{
				if (GUI.Button(new Rect(0f, y, 350f, 30f), item))
				{
					ConfigService.CharacterName = item;
					ConfigService.Load();
				}
				y += 35f;
			}
		}
		else
		{
			GUI.Label(new Rect(0f, y, 400f, 30f), "No saved configs yet.");
			y += 35f;
		}
		if (!string.IsNullOrEmpty(ConfigService.StatusMessage))
		{
			GUI.Label(new Rect(0f, y, 500f, 30f), ConfigService.StatusMessage);
		}
		y += 40f;
		SectionHeaderManual(ref y, "AUTO-LOGIN");
		BotConfig config = BotController.Config;
		GUI.Label(new Rect(0f, y, 80f, 30f), "Server:");
		string text = (string.IsNullOrEmpty(config.AutoLoginServerName) ? "(select server)" : config.AutoLoginServerName);
		if (GUI.Button(new Rect(80f, y, 200f, 30f), text))
		{
			_showServerDropdown = !_showServerDropdown;
		}
		y += 35f;
		if (_showServerDropdown)
		{
			string[] serverNames = AutoLoginService.ServerNames;
			foreach (string text2 in serverNames)
			{
				string text3 = (string.Equals(text2, config.AutoLoginServerName, StringComparison.OrdinalIgnoreCase) ? ("▸ " + text2) : ("   " + text2));
				if (GUI.Button(new Rect(20f, y, 260f, 25f), text3))
				{
					config.AutoLoginServerName = text2;
					_showServerDropdown = false;
				}
				y += 28f;
			}
		}
		bool enableAutoLogin = config.EnableAutoLogin;
		config.EnableAutoLogin = GUI.Toggle(new Rect(0f, y, 300f, 30f), config.EnableAutoLogin, "Enable Auto-Login");
		y += 35f;
		if (config.EnableAutoLogin && !enableAutoLogin)
		{
			UILogin val = Object.FindObjectOfType<UILogin>();
			if ((Object)(object)val != (Object)null && ((Component)val).gameObject.activeInHierarchy)
			{
				AutoLoginService.ServerAutoConnect();
			}
		}
		if (!string.IsNullOrEmpty(AutoLoginService.StatusMessage))
		{
			GUI.Label(new Rect(0f, y, 500f, 30f), "Status: " + AutoLoginService.StatusMessage);
			y += 30f;
		}
		EndScrollRegion();
	}

	private static float CalculateCheatsContentHeight()
	{
		float num = 0f;
		num += 45f;
		num += 40f;
		if (Cheats.BaseSpeedOverride)
		{
			num += 40f;
		}
		num += 40f;
		num += 55f;
		num += 45f;
		num += 40f;
		num += 40f;
		List<string> savedCharacters = ConfigService.GetSavedCharacters();
		if (savedCharacters.Count > 0)
		{
			num += 35f;
			num += (float)(savedCharacters.Count * 35);
		}
		else
		{
			num += 35f;
		}
		num += 40f;
		num += 45f;
		num += 35f;
		if (_showServerDropdown)
		{
			num += (float)(AutoLoginService.ServerNames.Length * 28);
		}
		num += 35f;
		if (!string.IsNullOrEmpty(AutoLoginService.StatusMessage))
		{
			num += 30f;
		}
		return num;
	}

	private static void DrawTeleporterTab(float startY)
	{
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0344: Unknown result type (might be due to invalid IL or missing references)
		//IL_0135: Unknown result type (might be due to invalid IL or missing references)
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0170: Invalid comparison between Unknown and I4
		//IL_037c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0185: Unknown result type (might be due to invalid IL or missing references)
		//IL_040b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_0234: Unknown result type (might be due to invalid IL or missing references)
		//IL_0245: Unknown result type (might be due to invalid IL or missing references)
		//IL_024b: Invalid comparison between Unknown and I4
		//IL_0198: Unknown result type (might be due to invalid IL or missing references)
		//IL_047b: Unknown result type (might be due to invalid IL or missing references)
		//IL_04cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_026c: Unknown result type (might be due to invalid IL or missing references)
		//IL_027a: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ee: Unknown result type (might be due to invalid IL or missing references)
		float contentHeight = CalculateTeleporterContentHeight();
		float y = BeginScrollRegion(ref _tabScrollY[1], startY, contentHeight);
		SectionHeaderManual(ref y, "TELEPORTER");
		List<string> mapDisplayNames = TeleporterService.GetMapDisplayNames();
		TeleporterService.GetMapNames();
		if (mapDisplayNames == null || mapDisplayNames.Count == 0)
		{
			GUI.Label(new Rect(0f, y, 500f, 35f), "No maps available (App.Game.Map.MapDictionary not ready)");
			EndScrollRegion();
			return;
		}
		if (_selectedMapIndex < 0 || _selectedMapIndex >= mapDisplayNames.Count)
		{
			_selectedMapIndex = 0;
		}
		GUI.Label(new Rect(0f, y, 150f, 35f), "Selected Map:");
		y += 40f;
		string text = mapDisplayNames[_selectedMapIndex];
		if (GUI.Button(new Rect(0f, y, 400f, 35f), text + " ▼"))
		{
			_dropdownOpen = !_dropdownOpen;
		}
		y += 40f;
		if (_dropdownOpen)
		{
			float num = 0f;
			float num2 = y;
			float num3 = 400f;
			float num4 = (float)mapDisplayNames.Count * 35f;
			float num5 = Mathf.Min(num4, 400f);
			GUI.Box(new Rect(num, num2, num3, num5), "");
			float num6 = num + num3 - 20f;
			float num7 = num3 - 20f - 5f;
			Event current = Event.current;
			if ((int)current.type == 6)
			{
				Rect val = default(Rect);
				((Rect)(ref val))._002Ector(num, num2, num3, num5);
				if (((Rect)(ref val)).Contains(current.mousePosition))
				{
					_dropdownScrollY += current.delta.y * 10f;
					_dropdownScrollY = Mathf.Clamp(_dropdownScrollY, 0f, Mathf.Max(0f, num4 - num5));
					current.Use();
				}
			}
			if (num4 > num5)
			{
				GUI.DrawTexture(new Rect(num6, num2, 20f, num5), (Texture)(object)_scrollbarBgTex);
				float num8 = Mathf.Max(30f, num5 * (num5 / num4));
				float num9 = num4 - num5;
				float num10 = num2 + _dropdownScrollY / num9 * (num5 - num8);
				GUI.DrawTexture(new Rect(num6, num10, 20f, num8), (Texture)(object)_scrollbarThumbTex);
				if ((int)current.type == 3 && current.button == 0)
				{
					Rect val2 = default(Rect);
					((Rect)(ref val2))._002Ector(num6, num2, 20f, num5);
					if (((Rect)(ref val2)).Contains(current.mousePosition))
					{
						_dropdownScrollY = Mathf.Clamp((current.mousePosition.y - num2 - num8 / 2f) / (num5 - num8) * num9, 0f, num9);
						current.Use();
					}
				}
			}
			float num11 = num2 - _dropdownScrollY;
			for (int i = 0; i < mapDisplayNames.Count; i++)
			{
				float num12 = num11 + (float)i * 35f;
				if (num12 + 35f >= num2 && num12 < num2 + num5 && GUI.Button(new Rect(num, num12, num7, 35f), mapDisplayNames[i]))
				{
					_selectedMapIndex = i;
					_dropdownOpen = false;
					_dropdownScrollY = 0f;
				}
			}
			y += num5 + 10f;
		}
		if (GUI.Button(new Rect(0f, y, 200f, 35f), "Teleport"))
		{
			string mapKeyByIndex = TeleporterService.GetMapKeyByIndex(_selectedMapIndex);
			if (mapKeyByIndex != null)
			{
				TeleporterService.WarpToMap(mapKeyByIndex);
			}
		}
		if (GUI.Button(new Rect(210f, y, 200f, 35f), "Set Farming Map"))
		{
			BotConfig config = BotController.Config;
			config.FarmingMapIndex = _selectedMapIndex;
			string mapKeyByIndex2 = TeleporterService.GetMapKeyByIndex(_selectedMapIndex);
			config.FarmingMapName = mapKeyByIndex2 ?? mapDisplayNames[_selectedMapIndex];
			MelonLogger.Msg("[AutoRevive] Farming map set to '" + mapDisplayNames[_selectedMapIndex] + "'");
		}
		y += 45f;
		SectionHeaderManual(ref y, "AUTO-REVIVE");
		BotConfig config2 = BotController.Config;
		config2.EnableAutoRevive = GUI.Toggle(new Rect(0f, y, 300f, 30f), config2.EnableAutoRevive, "Enable Auto-Revive");
		y += 35f;
		string text2 = "(none)";
		if (!string.IsNullOrEmpty(config2.FarmingMapName) && config2.FarmingMapIndex >= 0 && config2.FarmingMapIndex < mapDisplayNames.Count)
		{
			text2 = mapDisplayNames[config2.FarmingMapIndex];
		}
		GUI.Label(new Rect(0f, y, 500f, 30f), "Farming Map: " + text2);
		y += 35f;
		LabeledSliderManual(ref y, "Revive Delay", ref config2.ReviveDelay, 1f, 10f, "s");
		GUI.Label(new Rect(20f, y, 600f, 25f), "Increase if the bot gets stuck in a teleport loop after reviving.");
		y += 30f;
		EndScrollRegion();
	}

	private static float CalculateTeleporterContentHeight()
	{
		float num = 0f;
		num += 45f;
		List<string> mapDisplayNames = TeleporterService.GetMapDisplayNames();
		if (mapDisplayNames == null || mapDisplayNames.Count == 0)
		{
			return num + 35f;
		}
		num += 40f;
		num += 40f;
		if (_dropdownOpen)
		{
			float num2 = (float)mapDisplayNames.Count * 35f;
			num += Mathf.Min(num2, 400f) + 10f;
		}
		num += 45f;
		num += 45f;
		num += 35f;
		num += 35f;
		num += 35f;
		return num + 30f;
	}

	private static void DrawBotTabManual(float startY)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_0517: Unknown result type (might be due to invalid IL or missing references)
		//IL_05c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0654: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01df: Unknown result type (might be due to invalid IL or missing references)
		//IL_0736: Unknown result type (might be due to invalid IL or missing references)
		//IL_069f: Unknown result type (might be due to invalid IL or missing references)
		//IL_07b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_077a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0285: Unknown result type (might be due to invalid IL or missing references)
		//IL_0321: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0893: Unknown result type (might be due to invalid IL or missing references)
		//IL_07fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_090e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0964: Unknown result type (might be due to invalid IL or missing references)
		//IL_099a: Unknown result type (might be due to invalid IL or missing references)
		//IL_09ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_08d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a03: Unknown result type (might be due to invalid IL or missing references)
		BotConfig config = BotController.Config;
		BotStatus status = BotController.Status;
		bool isEnabled = BotController.IsEnabled;
		Color backgroundColor = GUI.backgroundColor;
		GUI.backgroundColor = (isEnabled ? new Color(0.8f, 0.2f, 0.2f) : new Color(0.2f, 0.7f, 0.2f));
		if (GUI.Button(new Rect(20f, startY, 200f, 40f), isEnabled ? "Disable Bot" : "Enable Bot"))
		{
			BotController.Toggle();
		}
		GUI.backgroundColor = backgroundColor;
		float startY2 = startY + 50f;
		float contentHeight = CalculateBotContentHeight(status);
		float y = BeginScrollRegion(ref _tabScrollY[2], startY2, contentHeight);
		SectionHeaderManual(ref y, "STATUS");
		GUI.Label(new Rect(0f, y, 120f, 30f), "State:");
		GUI.Label(new Rect(130f, y, 300f, 30f), StateString(status.State));
		y += 35f;
		if (status.State != BotState.Disabled)
		{
			if (status.PlayerMaxHp > 0)
			{
				float pct = (float)status.PlayerHealth / (float)status.PlayerMaxHp;
				string overlay = $"{status.PlayerHealth} / {status.PlayerMaxHp} ({status.PlayerHPNorm * 100f:F1}%)";
				ProgressBarManual(ref y, "Player HP", pct, overlay, _barHpTex);
			}
			GUI.Label(new Rect(0f, y, 120f, 30f), "Target:");
			GUI.Label(new Rect(130f, y, 500f, 30f), string.IsNullOrEmpty(status.TargetName) ? "<none>" : status.TargetName);
			y += 35f;
			if (status.TargetMaxHp > 0)
			{
				float pct2 = (float)status.TargetHealth / (float)status.TargetMaxHp;
				string overlay2 = $"{status.TargetHealth} / {status.TargetMaxHp}";
				ProgressBarManual(ref y, "Target HP", pct2, overlay2, _barTargetTex);
			}
			GUI.Label(new Rect(0f, y, 800f, 30f), $"Action: {status.ActionTimer:F2}s  Attack: {status.AttackTimer:F2}s  Skill: {status.SkillTimer:F2}s");
			y += 35f;
			GUI.Label(new Rect(0f, y, 800f, 30f), $"Kills: {status.KillCount}  Looted: {status.LootCount}  Skills Cast: {status.SkillsCastCount}  Stored: {status.StoreCount}  Sold: {status.SellCount}");
			y += 35f;
			GUI.Label(new Rect(0f, y, 820f, 30f), $"Atk req {status.AttackRequestsSent}/{status.AttackAttempts} ({status.AttackRequestsPerSec:F1}/{status.AttackAttemptsPerSec:F1} s)   Skill req {status.SkillRequestsSent}/{status.SkillAttempts} ({status.SkillRequestsPerSec:F1}/{status.SkillAttemptsPerSec:F1} s)");
			y += 40f;
		}
		else
		{
			y += 15f;
		}
		SectionHeaderManual(ref y, "CONFIGURATION");
		config.EnableAfkLeech = GUI.Toggle(new Rect(20f, y, 300f, 30f), config.EnableAfkLeech, "AFK Mode (no combat but still revive)");
		y += 35f;
		LabeledSliderManual(ref y, "Action Interval", ref config.ActionInterval, 0.3f, 5f, "s");
		LabeledSliderManual(ref y, "Attack Interval", ref config.AttackInterval, 0.5f, 5f, "s");
		LabeledSliderManual(ref y, "Search Range", ref config.SearchRange, 0f, 200f, "");
		y += 15f;
		SectionHeaderManual(ref y, "LOOTING");
		config.EnableLooting = GUI.Toggle(new Rect(20f, y, 300f, 30f), config.EnableLooting, "Enable Looting");
		y += 35f;
		LabeledSliderManual(ref y, "Loot Delay", ref config.LootDelay, 0.1f, 3f, "s");
		LabeledSliderManual(ref y, "Loot Range", ref config.LootRange, 5f, 50f, "");
		y += 15f;
		SectionHeaderManual(ref y, "AUTO-STORE");
		config.EnableAutoStore = GUI.Toggle(new Rect(0f, y, 300f, 30f), config.EnableAutoStore, "Enable Auto-Store");
		y += 35f;
		if (config.EnableAutoStore && status.State != BotState.Disabled)
		{
			GUI.Label(new Rect(0f, y, 600f, 30f), $"Stacks Stored: {status.StoreCount}    Cooldown: {status.StoreCooldown:F1}s    Timer: {status.StorePeriodicTimer:F0}s");
			y += 35f;
		}
		if (GUI.Button(new Rect(0f, y, 200f, 30f), "Store Now"))
		{
			int num = StorageService.StoreFilteredItems();
			status.StoreCount += num;
		}
		if (!string.IsNullOrEmpty(StorageService.StatusMessage))
		{
			GUI.Label(new Rect(210f, y, 400f, 30f), StorageService.StatusMessage);
		}
		y += 40f;
		SectionHeaderManual(ref y, "AUTO-SELL");
		config.EnableAutoSell = GUI.Toggle(new Rect(0f, y, 300f, 30f), config.EnableAutoSell, "Enable Auto-Sell");
		y += 35f;
		if (config.EnableAutoSell && status.State != BotState.Disabled)
		{
			GUI.Label(new Rect(0f, y, 600f, 30f), $"Stacks Sold: {status.SellCount}    Cooldown: {status.SellCooldown:F1}s    Timer: {status.SellPeriodicTimer:F0}s");
			y += 35f;
		}
		if (GUI.Button(new Rect(0f, y, 200f, 30f), "Sell Now"))
		{
			int num2 = MerchantService.SellFilteredItems();
			status.SellCount += num2;
		}
		if (!string.IsNullOrEmpty(MerchantService.StatusMessage))
		{
			GUI.Label(new Rect(210f, y, 400f, 30f), MerchantService.StatusMessage);
		}
		y += 40f;
		SectionHeaderManual(ref y, "SKILLS");
		config.EnableSkills = GUI.Toggle(new Rect(0f, y, 300f, 30f), config.EnableSkills, "Enable Auto-Skills");
		y += 35f;
		LabeledSliderManual(ref y, "Skill Interval", ref config.SkillInterval, 0.1f, 5f, "s");
		GUI.Label(new Rect(0f, y, 600f, 30f), "→ Configure skills in the Skill Config tab");
		y += 35f;
		SectionHeaderManual(ref y, "BOT AI");
		GUI.Label(new Rect(0f, y, 140f, 25f), "Target Priority:");
		if (GUI.Button(new Rect(150f, y, 140f, 25f), IdleState.TargetPriority.ToString()))
		{
			IdleState.TargetPriority = (TargetPriorityMode)((int)(IdleState.TargetPriority + 1) % 4);
		}
		y += 30f;
		GUI.Label(new Rect(0f, y, 780f, 25f), "Modes: Nearest → LowestHpPercent → LowestHp → Hybrid");
		y += 35f;
		EndScrollRegion();
	}

	private static void DrawSkillConfigTab(float startY)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0155: Unknown result type (might be due to invalid IL or missing references)
		//IL_017f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_021d: Unknown result type (might be due to invalid IL or missing references)
		//IL_05b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_05e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0646: Unknown result type (might be due to invalid IL or missing references)
		//IL_066b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0690: Unknown result type (might be due to invalid IL or missing references)
		//IL_06b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_06e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0617: Unknown result type (might be due to invalid IL or missing references)
		//IL_07bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_07e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0375: Unknown result type (might be due to invalid IL or missing references)
		//IL_039c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0824: Unknown result type (might be due to invalid IL or missing references)
		//IL_0853: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0412: Unknown result type (might be due to invalid IL or missing references)
		//IL_0906: Unknown result type (might be due to invalid IL or missing references)
		//IL_08af: Unknown result type (might be due to invalid IL or missing references)
		//IL_048e: Unknown result type (might be due to invalid IL or missing references)
		//IL_045c: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0514: Unknown result type (might be due to invalid IL or missing references)
		//IL_0545: Unknown result type (might be due to invalid IL or missing references)
		BotConfig config = BotController.Config;
		SkillSlotInfo[] skillSlotInfos = CombatService.GetSkillSlotInfos(GameStateService.Player);
		if (GUI.Button(new Rect(720f, startY, 130f, 22f), "⟳ Refresh Skills"))
		{
			CombatService.ForceRefreshSkillInfos();
		}
		if (GUI.Button(new Rect(570f, startY, 140f, 22f), "\ud83d\udccb Dump CSV"))
		{
			_lastDumpResult = SkillDumpService.DumpEquippedSkills();
		}
		if (!string.IsNullOrEmpty(_lastDumpResult))
		{
			GUI.Label(new Rect(20f, startY, 540f, 22f), _lastDumpResult);
		}
		startY += 26f;
		int num = 0;
		int num2 = 0;
		config.EnsureArrays();
		for (int i = 0; i < 20; i++)
		{
			if (skillSlotInfos[i].Assigned)
			{
				num++;
				if (skillSlotInfos[i].IsBuff || skillSlotInfos[i].IsBond || config.TreatAsBuff[i])
				{
					num2++;
				}
			}
		}
		float num3 = 75f + (float)num * 35f;
		num3 += 110f;
		num3 = ((num2 != 0) ? (num3 + (float)(33 + num2 * 35)) : (num3 + 30f));
		num3 += 40f;
		float num4 = BeginScrollRegion(ref _tabScrollY[3], startY, num3);
		GUI.Label(new Rect(0f, num4, 600f, 30f), "Skill Slots  (toggle, priority, healing)");
		num4 += 40f;
		GUI.Label(new Rect(0f, num4, 350f, 25f), "Slot / Skill", _headerStyle);
		GUI.Label(new Rect(360f, num4, 100f, 25f), "Priority", _headerStyle);
		GUI.Label(new Rect(580f, num4, 80f, 25f), "Heal", _headerStyle);
		GUI.Label(new Rect(665f, num4, 150f, 25f), "Heal Threshold", _headerStyle);
		num4 += 30f;
		GUI.DrawTexture(new Rect(0f, num4, 810f, 1f), (Texture)(object)_barBgTex);
		num4 += 5f;
		for (int j = 0; j < 20; j++)
		{
			SkillSlotInfo skillSlotInfo = skillSlotInfos[j];
			if (!skillSlotInfo.Assigned)
			{
				continue;
			}
			string text = "";
			if (skillSlotInfo.IsSummon)
			{
				text += "[SUM]";
			}
			if (skillSlotInfo.IsBuff)
			{
				text += "[BUF]";
			}
			if (skillSlotInfo.IsBond)
			{
				text += "[BND]";
			}
			if (skillSlotInfo.IsMount)
			{
				text += "[MNT]";
			}
			if (skillSlotInfo.IsHealing || config.TreatAsHealing[j])
			{
				text += "[HEAL]";
			}
			if (skillSlotInfo.IsOnCooldown)
			{
				text += "[CD]";
			}
			string text2 = $"[{j}] {skillSlotInfo.Name} ({skillSlotInfo.ManaCost}MP){text}";
			config.EnabledSkillSlots[j] = GUI.Toggle(new Rect(0f, num4, 350f, 30f), config.EnabledSkillSlots[j], text2);
			GUI.Label(new Rect(360f, num4, 50f, 30f), "Prio:");
			if (config.SkillPriorities[j] <= 0)
			{
				config.SkillPriorities[j] = 50;
			}
			config.SkillPriorities[j] = (int)GUI.HorizontalSlider(new Rect(415f, num4 + 10f, 100f, 20f), (float)config.SkillPriorities[j], 1f, 100f);
			GUI.Label(new Rect(525f, num4, 50f, 30f), $"{config.SkillPriorities[j]}");
			if (skillSlotInfo.IsHealing)
			{
				GUI.enabled = false;
				GUI.Toggle(new Rect(580f, num4, 80f, 30f), true, "Heal");
				GUI.enabled = true;
			}
			else
			{
				config.TreatAsHealing[j] = GUI.Toggle(new Rect(580f, num4, 80f, 30f), config.TreatAsHealing[j], "Heal");
			}
			if (skillSlotInfo.IsHealing || config.TreatAsHealing[j])
			{
				if (config.HealingThresholds[j] <= 0)
				{
					config.HealingThresholds[j] = 90;
				}
				GUI.Label(new Rect(665f, num4, 50f, 30f), "HP<");
				config.HealingThresholds[j] = (int)GUI.HorizontalSlider(new Rect(720f, num4 + 10f, 80f, 20f), (float)config.HealingThresholds[j], 10f, 100f);
				GUI.Label(new Rect(810f, num4, 60f, 30f), $"{config.HealingThresholds[j]}%");
			}
			num4 += 35f;
		}
		SectionHeaderManual(ref num4, "BUFF MAINTENANCE");
		config.EnableBuffMaintenance = GUI.Toggle(new Rect(0f, num4, 350f, 30f), config.EnableBuffMaintenance, "Enable Auto Buff Maintenance");
		num4 += 35f;
		GUI.Label(new Rect(0f, num4, 780f, 25f), "Buffs will not recast while active. If remaining duration is readable, they refresh near expiry.");
		num4 += 30f;
		SkillSlotInfo[] array = skillSlotInfos;
		if (num2 == 0)
		{
			GUI.Label(new Rect(0f, num4, 780f, 25f), "No buff/bond skills detected in assigned slots.");
			num4 += 30f;
		}
		else
		{
			GUI.Label(new Rect(0f, num4, 420f, 25f), "Slot / Buff Skill", _headerStyle);
			GUI.Label(new Rect(430f, num4, 80f, 25f), "Auto", _headerStyle);
			GUI.Label(new Rect(520f, num4, 220f, 25f), "Refresh Before End", _headerStyle);
			GUI.Label(new Rect(745f, num4, 70f, 25f), "State", _headerStyle);
			num4 += 28f;
			GUI.DrawTexture(new Rect(0f, num4, 810f, 1f), (Texture)(object)_barBgTex);
			num4 += 5f;
			for (int k = 0; k < 20; k++)
			{
				SkillSlotInfo skillSlotInfo2 = array[k];
				if (skillSlotInfo2.Assigned && (skillSlotInfo2.IsBuff || skillSlotInfo2.IsBond || config.TreatAsBuff[k]))
				{
					string text3 = $"[{k}] {skillSlotInfo2.Name}";
					if (config.TreatAsBuff[k] && !skillSlotInfo2.IsBuff && !skillSlotInfo2.IsBond)
					{
						text3 += " [manual]";
					}
					config.EnabledBuffSlots[k] = GUI.Toggle(new Rect(0f, num4, 420f, 30f), config.EnabledBuffSlots[k], text3);
					GUI.Label(new Rect(430f, num4, 40f, 25f), config.EnabledBuffSlots[k] ? "ON" : "OFF");
					config.BuffRefreshLeadSeconds[k] = GUI.HorizontalSlider(new Rect(520f, num4 + 10f, 160f, 20f), config.BuffRefreshLeadSeconds[k], 0.5f, 10f);
					GUI.Label(new Rect(685f, num4, 55f, 25f), $"{config.BuffRefreshLeadSeconds[k]:F1}s");
					if (CombatService.TryGetBuffRemainingSecondsForSlot(GameStateService.Player, k, out var remainingSeconds))
					{
						GUI.Label(new Rect(745f, num4, 70f, 25f), (remainingSeconds >= 0f) ? $"{remainingSeconds:F1}s" : "Active");
					}
					else
					{
						GUI.Label(new Rect(745f, num4, 70f, 25f), "Missing");
					}
					num4 += 35f;
				}
			}
		}
		EndScrollRegion();
	}

	private static void DrawLootFilterTab(float startY)
	{
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_013b: Unknown result type (might be due to invalid IL or missing references)
		//IL_019f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0208: Unknown result type (might be due to invalid IL or missing references)
		//IL_0428: Unknown result type (might be due to invalid IL or missing references)
		//IL_0243: Unknown result type (might be due to invalid IL or missing references)
		//IL_044e: Unknown result type (might be due to invalid IL or missing references)
		//IL_02cc: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_030f: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0480: Unknown result type (might be due to invalid IL or missing references)
		//IL_033c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0364: Unknown result type (might be due to invalid IL or missing references)
		//IL_03fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_051c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0538: Unknown result type (might be due to invalid IL or missing references)
		//IL_0578: Unknown result type (might be due to invalid IL or missing references)
		//IL_0667: Unknown result type (might be due to invalid IL or missing references)
		//IL_068b: Unknown result type (might be due to invalid IL or missing references)
		//IL_06af: Unknown result type (might be due to invalid IL or missing references)
		//IL_06d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_06ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_05a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ae: Invalid comparison between Unknown and I4
		//IL_05b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_05bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_05bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_05c2: Invalid comparison between Unknown and I4
		//IL_05f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_05fd: Invalid comparison between Unknown and I4
		//IL_05ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0603: Invalid comparison between Unknown and I4
		//IL_0895: Unknown result type (might be due to invalid IL or missing references)
		//IL_089b: Invalid comparison between Unknown and I4
		//IL_0810: Unknown result type (might be due to invalid IL or missing references)
		//IL_084e: Unknown result type (might be due to invalid IL or missing references)
		//IL_08dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_08ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_08b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_08b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0953: Unknown result type (might be due to invalid IL or missing references)
		//IL_0958: Unknown result type (might be due to invalid IL or missing references)
		//IL_098a: Unknown result type (might be due to invalid IL or missing references)
		//IL_098c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0991: Unknown result type (might be due to invalid IL or missing references)
		//IL_09a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_096b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0970: Unknown result type (might be due to invalid IL or missing references)
		//IL_09c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_09db: Unknown result type (might be due to invalid IL or missing references)
		//IL_09f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0983: Unknown result type (might be due to invalid IL or missing references)
		//IL_0988: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a04: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a29: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a5f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a0e: Unknown result type (might be due to invalid IL or missing references)
		float contentHeight = CalculateLootFilterContentHeight();
		float y = BeginScrollRegion(ref _tabScrollY[4], startY, contentHeight);
		string[] array = new string[4] { "Common", "Rare", "Unique", "Legendary" };
		Color[] array2 = (Color[])(object)new Color[4]
		{
			new Color(0.7f, 0.7f, 0.7f),
			new Color(0.3f, 0.6f, 1f),
			new Color(0.8f, 0.4f, 1f),
			new Color(1f, 0.7f, 0.2f)
		};
		SectionHeaderManual(ref y, "SELL FILTER");
		LootFilterService.SellFilterEnabled = GUI.Toggle(new Rect(0f, y, 300f, 30f), LootFilterService.SellFilterEnabled, "Enable Sell Filter");
		y += 40f;
		bool[] sellRarityEnabled = LootFilterService.SellRarityEnabled;
		for (int i = 0; i < 4; i++)
		{
			float num = i * 200;
			Color contentColor = GUI.contentColor;
			GUI.contentColor = array2[i];
			bool flag = sellRarityEnabled[i];
			sellRarityEnabled[i] = GUI.Toggle(new Rect(num, y, 180f, 30f), sellRarityEnabled[i], "Sell " + array[i]);
			if (sellRarityEnabled[i] != flag)
			{
				LootFilterService.MarkDirty();
			}
			GUI.contentColor = contentColor;
		}
		y += 40f;
		int value = LootFilterService.SellOverrideCount(SellOverride.AlwaysSell);
		int value2 = LootFilterService.SellOverrideCount(SellOverride.NeverSell);
		GUI.Label(new Rect(0f, y, 800f, 30f), $"Always Sell: {value}    Never Sell: {value2}");
		y += 40f;
		SectionHeaderManual(ref y, "STAT FILTER");
		LootFilterService.StatFilterEnabled = GUI.Toggle(new Rect(0f, y, 350f, 30f), LootFilterService.StatFilterEnabled, "Enable Stat Filter (Equipment & Artifacts)");
		y += 40f;
		if (LootFilterService.StatFilterEnabled)
		{
			GUI.Label(new Rect(0f, y, 700f, 25f), "MAIN STAT  (any rule matches = keep)", _sectionStyle);
			y += 30f;
			DrawStatRuleGroup(ref y, "main", LootFilterService.MainStatRules, LootFilterService.MainStatTypes, 3, delegate
			{
				LootFilterService.AddMainStatRule();
			}, delegate(int index)
			{
				LootFilterService.RemoveMainStatRule(index);
			});
			y += 10f;
			GUI.Label(new Rect(0f, y, 500f, 25f), "SECONDARY STATS  (at least N must match)", _sectionStyle);
			GUI.Label(new Rect(520f, y, 100f, 25f), "Min Match:");
			if (GUI.Button(new Rect(625f, y, 28f, 25f), "-"))
			{
				LootFilterService.SecondaryMinMatch--;
			}
			GUI.Label(new Rect(658f, y, 30f, 25f), LootFilterService.SecondaryMinMatch.ToString());
			if (GUI.Button(new Rect(693f, y, 28f, 25f), "+"))
			{
				LootFilterService.SecondaryMinMatch++;
			}
			y += 30f;
			DrawStatRuleGroup(ref y, "sec", LootFilterService.SecondaryStatRules, LootFilterService.SecondaryStatTypes, 200, delegate
			{
				LootFilterService.AddSecondaryStatRule();
			}, delegate(int index)
			{
				LootFilterService.RemoveSecondaryStatRule(index);
			});
			y += 10f;
			if (GUI.Button(new Rect(300f, y, 200f, 30f), "Clear All Rules"))
			{
				LootFilterService.ClearAllStatRules();
			}
			y += 40f;
		}
		if (GUI.Button(new Rect(0f, y, 140f, 30f), "Save Filter"))
		{
			LootFilterService.Save();
		}
		if (GUI.Button(new Rect(150f, y, 160f, 30f), "Reset Sell"))
		{
			LootFilterService.ResetAllSellOverrides();
		}
		if (!string.IsNullOrEmpty(LootFilterService.StatusMessage))
		{
			GUI.Label(new Rect(320f, y, 300f, 30f), LootFilterService.StatusMessage);
		}
		y += 40f;
		GUI.Label(new Rect(0f, y, 60f, 30f), "Search:");
		GUI.DrawTexture(new Rect(65f, y, 300f, 25f), (Texture)(object)(_searchFocused ? _scrollbarThumbTex : _barBgTex));
		string text = ((_filterSearch.Length > 0) ? _filterSearch : (_searchFocused ? "_" : "(click to type)"));
		GUI.Label(new Rect(70f, y, 280f, 25f), text);
		if (GUI.Button(new Rect(65f, y, 300f, 25f), GUIContent.none, GUIStyle.none))
		{
			_searchFocused = !_searchFocused;
		}
		if (_filterSearch.Length > 0 && GUI.Button(new Rect(370f, y, 25f, 25f), "X"))
		{
			_filterSearch = "";
			_searchFocused = false;
		}
		if (_searchFocused && (int)Event.current.type == 4)
		{
			KeyCode keyCode = Event.current.keyCode;
			if ((int)keyCode == 8 && _filterSearch.Length > 0)
			{
				_filterSearch = _filterSearch.Substring(0, _filterSearch.Length - 1);
				Event.current.Use();
			}
			else if ((int)keyCode == 27 || (int)keyCode == 13)
			{
				_searchFocused = false;
				Event.current.Use();
			}
			else
			{
				char character = Event.current.character;
				if (character >= ' ' && character < '\u007f')
				{
					_filterSearch += character;
					Event.current.Use();
				}
			}
		}
		y += 35f;
		GUI.Label(new Rect(5f, y, 80f, 25f), "Sell", _headerStyle);
		GUI.Label(new Rect(90f, y, 350f, 25f), "Item Name", _headerStyle);
		GUI.Label(new Rect(445f, y, 60f, 25f), "Rarity", _headerStyle);
		GUI.Label(new Rect(515f, y, 80f, 25f), "Seen", _headerStyle);
		y += 28f;
		GUI.DrawTexture(new Rect(0f, y, 810f, 1f), (Texture)(object)_barBgTex);
		y += 5f;
		float num2 = y;
		float num3 = 400f;
		List<LootFilterEntry> list = new List<LootFilterEntry>();
		string text2 = (_filterSearch ?? "").Trim();
		foreach (KeyValuePair<string, LootFilterEntry> item in LootFilterService.Items)
		{
			if (text2.Length <= 0 || item.Key.IndexOf(text2, StringComparison.OrdinalIgnoreCase) >= 0)
			{
				list.Add(item.Value);
			}
		}
		list.Sort(delegate(LootFilterEntry a, LootFilterEntry b)
		{
			int num12 = b.Rarity.CompareTo(a.Rarity);
			return (num12 == 0) ? string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase) : num12;
		});
		float num4 = (float)list.Count * 30f;
		float num5 = Mathf.Max(0f, num4 - num3);
		_filterItemScrollY = Mathf.Clamp(_filterItemScrollY, 0f, num5);
		if (num4 > num3)
		{
			float num6 = 790f;
			float num7 = 20f;
			GUI.DrawTexture(new Rect(num6, num2, num7, num3), (Texture)(object)_scrollbarBgTex);
			float num8 = Mathf.Max(30f, num3 * (num3 / num4));
			float num9 = num2 + _filterItemScrollY / num5 * (num3 - num8);
			GUI.DrawTexture(new Rect(num6, num9, num7, num8), (Texture)(object)_scrollbarThumbTex);
			HandleScrollInput(ref _filterItemScrollY, _nextScrollId++, num5, num8, num6, num7, num2, num3, 0f, 810f);
		}
		else if ((int)Event.current.type == 6)
		{
			Rect val = new Rect(0f, num2, 810f, num3);
			if (((Rect)(ref val)).Contains(Event.current.mousePosition))
			{
				Event.current.Use();
			}
		}
		GUI.BeginGroup(new Rect(0f, num2, 810f, num3));
		for (int num10 = 0; num10 < list.Count; num10++)
		{
			float num11 = (float)num10 * 30f - _filterItemScrollY;
			if (!(num11 + 30f < 0f) && !(num11 > num3))
			{
				LootFilterEntry lootFilterEntry = list[num10];
				int sellOverride = lootFilterEntry.SellOverride;
				string text3 = LootFilterService.SellOverrideLabel(sellOverride);
				_003F backgroundColor = sellOverride switch
				{
					1 => new Color(1f, 0.6f, 0.2f), 
					2 => new Color(0.2f, 0.5f, 0.8f), 
					_ => new Color(0.5f, 0.5f, 0.5f), 
				};
				Color backgroundColor2 = GUI.backgroundColor;
				GUI.backgroundColor = (Color)backgroundColor;
				if (GUI.Button(new Rect(5f, num11, 75f, 28f), text3))
				{
					LootFilterService.CycleSellOverride(lootFilterEntry.Name);
				}
				GUI.backgroundColor = backgroundColor2;
				GUI.Label(new Rect(90f, num11, 350f, 30f), lootFilterEntry.Name);
				int rarity = lootFilterEntry.Rarity;
				Color contentColor2 = GUI.contentColor;
				GUI.contentColor = ((rarity >= 0 && rarity < 4) ? array2[rarity] : Color.white);
				GUI.Label(new Rect(445f, num11, 60f, 30f), "[" + LootFilterService.RarityName(rarity) + "]");
				GUI.contentColor = contentColor2;
				GUI.Label(new Rect(515f, num11, 100f, 30f), $"({lootFilterEntry.TimesSeen}x)");
			}
		}
		GUI.EndGroup();
		EndScrollRegion();
	}

	private static float CalculateLootFilterContentHeight()
	{
		float num = 0f;
		num += 45f;
		num += 40f;
		num += 40f;
		num += 40f;
		num += 45f;
		num += 40f;
		if (LootFilterService.StatFilterEnabled)
		{
			num += 30f;
			num += (float)(LootFilterService.MainStatRules.Count * 35);
			num += 35f;
			num += 10f;
			num += 30f;
			num += (float)(LootFilterService.SecondaryStatRules.Count * 35);
			num += 35f;
			num += 10f;
			num += 40f;
		}
		num += 40f;
		num += 35f;
		num += 33f;
		return num + 400f;
	}

	private static void DrawStatRuleGroup(ref float y, string groupTag, List<StatFilterRule> rules, string[] statTypes, int sliderMax, Action addRule, Action<int> removeRule)
	{
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_034a: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_019a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0241: Unknown result type (might be due to invalid IL or missing references)
		//IL_0258: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b7: Unknown result type (might be due to invalid IL or missing references)
		int num = -1;
		for (int i = 0; i < rules.Count; i++)
		{
			StatFilterRule statFilterRule = rules[i];
			float num2 = 0f;
			string text = $"{groupTag}_{i}";
			int num3 = LootFilterService.FindStatIndex(statTypes, statFilterRule.StatType);
			if (GUI.Button(new Rect(num2, y, 100f, 28f), "▼ " + statFilterRule.StatType))
			{
				if (_openDropdownTag == text)
				{
					_openDropdownTag = null;
					_openDropdownIdx = -1;
				}
				else
				{
					_openDropdownTag = text;
					_openDropdownIdx = i;
				}
			}
			num2 += 105f;
			GUI.Label(new Rect(num2, y, 25f, 28f), "≥");
			num2 += 28f;
			if (GUI.Button(new Rect(num2, y, 28f, 28f), "-"))
			{
				statFilterRule.Value = Math.Max(0, statFilterRule.Value - 1);
				LootFilterService.MarkDirty();
			}
			num2 += 30f;
			GUI.Label(new Rect(num2, y, 45f, 28f), statFilterRule.Value.ToString());
			num2 += 48f;
			if (GUI.Button(new Rect(num2, y, 28f, 28f), "+"))
			{
				statFilterRule.Value = Math.Min(sliderMax, statFilterRule.Value + 1);
				LootFilterService.MarkDirty();
			}
			num2 += 32f;
			int value = statFilterRule.Value;
			statFilterRule.Value = (int)GUI.HorizontalSlider(new Rect(num2, y + 10f, 250f, 20f), (float)statFilterRule.Value, 0f, (float)sliderMax);
			if (statFilterRule.Value != value)
			{
				LootFilterService.MarkDirty();
			}
			num2 += 260f;
			if (GUI.Button(new Rect(num2, y, 28f, 28f), "✕"))
			{
				num = i;
			}
			y += 35f;
			if (!(_openDropdownTag == text))
			{
				continue;
			}
			float num4 = 0f;
			float num5 = 120f;
			float num6 = 25f;
			float num7 = (float)statTypes.Length * num6;
			if (num7 > 300f)
			{
				num7 = 300f;
			}
			GUI.DrawTexture(new Rect(num4, y, num5, num7), (Texture)(object)_windowBgTex);
			GUI.Box(new Rect(num4, y, num5, num7), "");
			for (int j = 0; j < statTypes.Length; j++)
			{
				float num8 = y + (float)j * num6;
				if (!(num8 + num6 < y) && !(num8 > y + num7))
				{
					string text2 = ((j == num3) ? ("▸ " + statTypes[j]) : ("   " + statTypes[j]));
					if (GUI.Button(new Rect(num4, num8, num5, num6), text2))
					{
						statFilterRule.StatType = statTypes[j];
						_openDropdownTag = null;
						_openDropdownIdx = -1;
						LootFilterService.MarkDirty();
					}
				}
			}
			y += num7 + 5f;
		}
		if (num >= 0)
		{
			removeRule(num);
			if (_openDropdownTag != null && _openDropdownTag.StartsWith(groupTag))
			{
				_openDropdownTag = null;
				_openDropdownIdx = -1;
			}
		}
		if (GUI.Button(new Rect(0f, y, 180f, 28f), "+ Add Rule"))
		{
			addRule();
		}
		y += 35f;
	}

	private static void SectionHeaderManual(ref float y, string text)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		GUI.Label(new Rect(0f, y, 800f, 30f), text, _headerStyle);
		y += 35f;
		GUI.DrawTexture(new Rect(0f, y, 800f, 2f), (Texture)(object)_barBgTex);
		y += 10f;
	}

	private static void LabeledSliderManual(ref float y, string label, ref float value, float min, float max, string suffix)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		GUI.Label(new Rect(0f, y, 180f, 30f), label);
		value = GUI.HorizontalSlider(new Rect(190f, y + 10f, 250f, 20f), value, min, max);
		GUI.Label(new Rect(450f, y, 120f, 30f), $"{value:F1}{suffix}");
		y += 35f;
	}

	private static void ProgressBarManual(ref float y, string label, float pct, string overlay, Texture2D fgTex)
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		pct = Mathf.Clamp01(pct);
		GUI.Label(new Rect(0f, y, 120f, 30f), label);
		Rect val = default(Rect);
		((Rect)(ref val))._002Ector(130f, y, 500f, 25f);
		GUI.DrawTexture(val, (Texture)(object)_barBgTex);
		GUI.DrawTexture(new Rect(((Rect)(ref val)).x, ((Rect)(ref val)).y, ((Rect)(ref val)).width * pct, ((Rect)(ref val)).height), (Texture)(object)fgTex);
		TextAnchor alignment = GUI.skin.label.alignment;
		GUI.skin.label.alignment = (TextAnchor)4;
		GUI.Label(val, overlay);
		GUI.skin.label.alignment = alignment;
		y += 35f;
	}

	private static float CalculateBotContentHeight(BotStatus status)
	{
		BotConfig config = BotController.Config;
		float num = 0f;
		num += 45f;
		num += 35f;
		if (status.State != BotState.Disabled)
		{
			if (status.PlayerMaxHp > 0)
			{
				num += 35f;
			}
			num += 35f;
			if (status.TargetMaxHp > 0)
			{
				num += 35f;
			}
			num += 35f;
			num += 40f;
		}
		else
		{
			num += 15f;
		}
		num += 45f;
		num += 35f;
		num += 105f;
		num += 15f;
		num += 45f;
		num += 35f;
		num += 70f;
		num += 15f;
		num += 45f;
		num += 35f;
		if (config.EnableAutoStore && status.State != BotState.Disabled)
		{
			num += 35f;
		}
		num += 40f;
		num += 45f;
		num += 35f;
		if (config.EnableAutoSell && status.State != BotState.Disabled)
		{
			num += 35f;
		}
		num += 40f;
		num += 45f;
		num += 35f;
		num += 35f;
		return num + 35f;
	}

	private static string StateString(BotState s)
	{
		return s switch
		{
			BotState.Disabled => "Disabled", 
			BotState.Idle => "Idle", 
			BotState.Combat => "Combat", 
			BotState.Looting => "Looting", 
			BotState.Reviving => "Reviving", 
			BotState.Selling => "Selling", 
			BotState.Storing => "Storing", 
			_ => "Unknown", 
		};
	}

	private static void DrawVisualsTab(float startY)
	{
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		float contentHeight = 400f;
		float y = BeginScrollRegion(ref _tabScrollY[5], startY, contentHeight);
		SectionHeaderManual(ref y, "ESP / OVERLAYS");
		MonsterEspService.Enabled = GUI.Toggle(new Rect(0f, y, 300f, 30f), MonsterEspService.Enabled, "Monster ESP");
		LootEspService.Enabled = GUI.Toggle(new Rect(310f, y, 300f, 30f), LootEspService.Enabled, "Loot ESP");
		y += 35f;
		WorldMapOverlayService.Enabled = GUI.Toggle(new Rect(0f, y, 300f, 30f), WorldMapOverlayService.Enabled, "World Map Overlay");
		y += 35f;
		if (WorldMapOverlayService.Enabled)
		{
			float value = WorldMapOverlayService.Opacity;
			LabeledSliderManual(ref y, "Map Opacity", ref value, 0.1f, 1f, "");
			WorldMapOverlayService.Opacity = value;
		}
		EndScrollRegion();
	}

	private static void DrawSettingsTab(float startY)
	{
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_021d: Unknown result type (might be due to invalid IL or missing references)
		//IL_024b: Unknown result type (might be due to invalid IL or missing references)
		//IL_028e: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		//IL_0189: Unknown result type (might be due to invalid IL or missing references)
		//IL_04bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_033c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0512: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0469: Unknown result type (might be due to invalid IL or missing references)
		//IL_0564: Unknown result type (might be due to invalid IL or missing references)
		//IL_060e: Unknown result type (might be due to invalid IL or missing references)
		//IL_05df: Unknown result type (might be due to invalid IL or missing references)
		//IL_0661: Unknown result type (might be due to invalid IL or missing references)
		float contentHeight = 1200f;
		float y = BeginScrollRegion(ref _tabScrollY[6], startY, contentHeight);
		SectionHeaderManual(ref y, "AUTO DASH EVADE");
		BotConfig config = BotController.Config;
		config.EnableAutoDashEvade = GUI.Toggle(new Rect(0f, y, 380f, 30f), config.EnableAutoDashEvade, "Auto Dash Evade (smart cast-time dodge)");
		y += 35f;
		if (config.EnableAutoDashEvade)
		{
			LabeledSliderManual(ref y, "Dash Trigger Dist", ref config.AutoDashTriggerDistance, 3f, 20f, "m");
			LabeledSliderManual(ref y, "Dash Cooldown", ref config.AutoDashCooldown, 0.5f, 8f, "s");
			LabeledSliderManual(ref y, "Dodge Lead Time", ref config.DodgeLeadTime, 0.05f, 1f, "s");
			GUI.Label(new Rect(0f, y, 780f, 25f), "  ↳ Fire dodge this many seconds before enemy cast finishes.");
			y += 28f;
			LabeledSliderManual(ref y, "Fallback Delay", ref config.DodgeFallbackDelay, 0.1f, 2f, "s");
			GUI.Label(new Rect(0f, y, 780f, 25f), "  ↳ Delay before dodging when cast duration is unknown.");
			y += 28f;
			config.DodgeSkipAttached = GUI.Toggle(new Rect(0f, y, 380f, 30f), config.DodgeSkipAttached, "Skip Attached/Tracking Skills");
			y += 35f;
			config.DodgeCheckAOERadius = GUI.Toggle(new Rect(0f, y, 380f, 30f), config.DodgeCheckAOERadius, "Check AOE Radius (skip if safely out of range)");
			y += 35f;
		}
		SectionHeaderManual(ref y, "STUCK RECOVERY");
		StuckRecoveryService.Enabled = GUI.Toggle(new Rect(0f, y, 300f, 30f), StuckRecoveryService.Enabled, "Stuck Recovery");
		y += 35f;
		GUI.Label(new Rect(0f, y, 110f, 25f), "Stuck Sec:");
		StuckRecoveryService.StuckSeconds = GUI.HorizontalSlider(new Rect(110f, y + 10f, 200f, 20f), StuckRecoveryService.StuckSeconds, 2f, 10f);
		GUI.Label(new Rect(320f, y, 60f, 25f), $"{StuckRecoveryService.StuckSeconds:F1}");
		y += 30f;
		GUI.Label(new Rect(0f, y, 150f, 25f), "Recovery Cooldown:");
		StuckRecoveryService.CooldownSeconds = GUI.HorizontalSlider(new Rect(150f, y + 10f, 200f, 20f), StuckRecoveryService.CooldownSeconds, 1f, 12f);
		GUI.Label(new Rect(360f, y, 60f, 25f), $"{StuckRecoveryService.CooldownSeconds:F1}");
		y += 40f;
		SectionHeaderManual(ref y, "STATUS");
		BotStatus status = BotController.Status;
		if (status != null)
		{
			GUI.Label(new Rect(0f, y, 780f, 25f), $"Target Mode: {(string.IsNullOrEmpty(status.LastTargetPriorityMode) ? IdleState.TargetPriority.ToString() : status.LastTargetPriorityMode)}  LastTargetDist: {status.LastTargetDistance:F1}m");
			y += 28f;
			GUI.Label(new Rect(0f, y, 780f, 25f), $"LastLootDist: {status.LastLootDistance:F1}m  StuckSeen: {status.StuckSecondsObserved:F1}s  Recoveries: {status.StuckRecoveries}");
			y += 28f;
			GUI.Label(new Rect(0f, y, 780f, 25f), "LastRecovery: " + (string.IsNullOrEmpty(status.LastRecoveryMessage) ? "-" : status.LastRecoveryMessage));
			y += 35f;
		}
		SectionHeaderManual(ref y, "COMBAT TELEMETRY");
		CombatTelemetryService.Enabled = GUI.Toggle(new Rect(0f, y, 280f, 30f), CombatTelemetryService.Enabled, "Enable Combat Telemetry");
		if (GUI.Button(new Rect(300f, y, 120f, 28f), "Reset Telemetry"))
		{
			CombatTelemetryService.Reset();
		}
		y += 35f;
		GUI.Label(new Rect(0f, y, 780f, 25f), "Last Event: " + CombatTelemetryService.LastEvent);
		y += 30f;
		int num = 0;
		foreach (KeyValuePair<string, int> counter in CombatTelemetryService.Counters)
		{
			if (num >= 8)
			{
				break;
			}
			GUI.Label(new Rect(0f, y, 780f, 22f), $"{counter.Key} = {counter.Value}");
			y += 24f;
			num++;
		}
		if (num == 0)
		{
			GUI.Label(new Rect(0f, y, 780f, 22f), "No telemetry yet.");
			y += 24f;
		}
		y += 10f;
		GUI.Label(new Rect(0f, y, 780f, 25f), "Recent:");
		y += 25f;
		string[] recent = CombatTelemetryService.Recent;
		for (int i = 0; i < recent.Length; i++)
		{
			int num2 = (recent.Length + i - 1) % recent.Length;
			string text = recent[num2];
			if (!string.IsNullOrEmpty(text))
			{
				GUI.Label(new Rect(0f, y, 800f, 22f), text);
				y += 22f;
			}
		}
		EndScrollRegion();
	}

	private static void EnsureResources()
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_012a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Expected O, but got Unknown
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_0183: Expected O, but got Unknown
		//IL_01b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c7: Expected O, but got Unknown
		//IL_0202: Unknown result type (might be due to invalid IL or missing references)
		if ((Object)(object)_windowBgTex == (Object)null)
		{
			_windowBgTex = MakeTex(new Color(0.25f, 0.25f, 0.25f, 1f));
		}
		if ((Object)(object)_barBgTex == (Object)null)
		{
			_barBgTex = MakeTex(new Color(0.15f, 0.15f, 0.15f, 0.95f));
		}
		if ((Object)(object)_barHpTex == (Object)null)
		{
			_barHpTex = MakeTex(new Color(0.2f, 0.7f, 0.2f, 0.9f));
		}
		if ((Object)(object)_barTargetTex == (Object)null)
		{
			_barTargetTex = MakeTex(new Color(0.8f, 0.3f, 0.3f, 0.9f));
		}
		if ((Object)(object)_scrollbarBgTex == (Object)null)
		{
			_scrollbarBgTex = MakeTex(new Color(0.2f, 0.2f, 0.2f, 0.5f));
		}
		if ((Object)(object)_scrollbarThumbTex == (Object)null)
		{
			_scrollbarThumbTex = MakeTex(new Color(0.5f, 0.5f, 0.5f, 0.8f));
		}
		if (!_stylesReady)
		{
			_headerStyle = new GUIStyle();
			_headerStyle.fontSize = 18;
			_headerStyle.fontStyle = (FontStyle)1;
			_headerStyle.richText = true;
			_headerStyle.normal.textColor = GUI.skin.label.normal.textColor;
			_richLabel = new GUIStyle();
			_richLabel.fontSize = 14;
			_richLabel.richText = true;
			_richLabel.normal.textColor = GUI.skin.label.normal.textColor;
			_sectionStyle = new GUIStyle();
			_sectionStyle.fontSize = 16;
			_sectionStyle.fontStyle = (FontStyle)1;
			_sectionStyle.richText = true;
			_sectionStyle.normal.textColor = GUI.skin.label.normal.textColor;
			_stylesReady = true;
		}
	}

	private static Texture2D MakeTex(Color col)
	{
		//IL_0004: Unknown result type (might be due to invalid IL or missing references)
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Expected O, but got Unknown
		Texture2D val = new Texture2D(1, 1, (TextureFormat)4, false);
		val.SetPixel(0, 0, col);
		val.Apply();
		return val;
	}
}
