using System;
using System.Collections.Generic;
using Il2Cpp;
using Il2CppSystem.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace SpiritMod;

public static class TeleporterService
{
	private static List<string> _mapKeys;

	private static List<string> _mapDisplayNames;

	private static bool _mapsCached;

	public static List<string> GetMapNames()
	{
		if (_mapsCached && _mapKeys != null)
		{
			return _mapKeys;
		}
		CacheMaps();
		return _mapKeys ?? new List<string>();
	}

	public static List<string> GetMapDisplayNames()
	{
		if (_mapsCached && _mapDisplayNames != null)
		{
			return _mapDisplayNames;
		}
		CacheMaps();
		return _mapDisplayNames ?? new List<string>();
	}

	public static string GetMapKeyByIndex(int index)
	{
		List<string> mapNames = GetMapNames();
		if (index >= 0 && index < mapNames.Count)
		{
			return mapNames[index];
		}
		return null;
	}

	public static int GetMapId(string mapKey)
	{
		if (string.IsNullOrEmpty(mapKey))
		{
			return -1;
		}
		List<string> mapNames = GetMapNames();
		if (mapNames == null)
		{
			return -1;
		}
		int num = mapNames.IndexOf(mapKey);
		if (num >= 0)
		{
			return num + 1;
		}
		return -1;
	}

	private static void CacheMaps()
	{
		try
		{
			Game game = App.Game;
			if ((Object)(object)game == (Object)null)
			{
				MelonLogger.Warning("[Teleporter] App.Game is null");
				return;
			}
			MapManager map = game.Map;
			if ((Object)(object)map == (Object)null)
			{
				MelonLogger.Warning("[Teleporter] App.Game.Map is null");
				return;
			}
			Dictionary<string, Map> mapDictionary = map.MapDictionary;
			if (mapDictionary == null)
			{
				MelonLogger.Warning("[Teleporter] MapDictionary is null");
				return;
			}
			_mapKeys = new List<string>();
			_mapDisplayNames = new List<string>();
			Enumerator<string, Map> enumerator = mapDictionary.GetEnumerator();
			while (enumerator.MoveNext())
			{
				KeyValuePair<string, Map> current = enumerator.Current;
				string key = current.Key;
				if (string.IsNullOrEmpty(key))
				{
					continue;
				}
				_mapKeys.Add(key);
				string item = key;
				try
				{
					Map value = current.Value;
					if ((Object)(object)value != (Object)null && (Object)(object)value.Config != (Object)null)
					{
						string displayName = ((BaseConfig)value.Config).DisplayName;
						if (!string.IsNullOrEmpty(displayName))
						{
							item = displayName;
						}
					}
				}
				catch
				{
				}
				_mapDisplayNames.Add(item);
			}
			_mapsCached = true;
			MelonLogger.Msg($"[Teleporter] Cached {_mapKeys.Count} maps");
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[Teleporter] CacheMaps failed: " + ex.Message);
		}
	}

	public static void WarpToMap(string mapKey)
	{
		try
		{
			List<string> mapNames = GetMapNames();
			if (mapNames == null || mapNames.Count == 0)
			{
				MelonLogger.Warning("[Teleporter] No maps available");
				return;
			}
			int num = mapNames.IndexOf(mapKey);
			if (num < 0)
			{
				MelonLogger.Warning("[Teleporter] Map '" + mapKey + "' not found in dictionary");
				return;
			}
			int num2 = num + 1;
			PlayerController player = GameStateService.Player;
			if ((Object)(object)player == (Object)null)
			{
				MelonLogger.Warning("[Teleporter] Cannot warp: player not found");
				return;
			}
			PlayerSave save = player.Save;
			if ((Object)(object)save == (Object)null)
			{
				MelonLogger.Warning("[Teleporter] Cannot warp: PlayerSave is null");
				return;
			}
			save.WarpWaypoint_S(num2);
			MelonLogger.Msg($"[Teleporter] Warped to '{mapKey}' (ID: {num2})");
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[Teleporter] WarpToMap failed: " + ex.Message);
		}
	}

	public static string GetCurrentMapName()
	{
		try
		{
			Game game = App.Game;
			if ((Object)(object)game == (Object)null)
			{
				return null;
			}
			MapManager map = game.Map;
			if ((Object)(object)map == (Object)null)
			{
				return null;
			}
			Map currentMap = map.CurrentMap;
			if ((Object)(object)currentMap == (Object)null)
			{
				return null;
			}
			return ((Object)currentMap).name;
		}
		catch
		{
			return null;
		}
	}

	public static void InvalidateCache()
	{
		_mapsCached = false;
		_mapKeys = null;
		_mapDisplayNames = null;
	}
}
