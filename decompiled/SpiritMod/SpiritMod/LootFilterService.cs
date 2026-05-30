using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppSystem.Collections.Generic;
using MelonLoader;

namespace SpiritMod;

public static class LootFilterService
{
	private static readonly string _directory = Path.Combine("UserData", "SpiritMod");

	private static readonly string _filePath = Path.Combine(_directory, "lootfilter.json");

	private static LootFilterData _data = new LootFilterData();

	private static bool _dirty;

	private static float _autosaveTimer;

	private const float AutosaveDelay = 5f;

	public static readonly string[] MainStatTypes = new string[6] { "STR", "VIT", "AGI", "DEX", "INT", "LUK" };

	public static readonly string[] SecondaryStatTypes = new string[24]
	{
		"Atk", "MAtk", "Def", "MDef", "Hit", "Flee", "Crit", "CritDmg", "AtkSpd", "CastSpd",
		"HP", "MP", "HPRegen", "MPRegen", "FireAtk", "IceAtk", "LightAtk", "DarkAtk", "FireDef", "IceDef",
		"LightDef", "DarkDef", "MoveSpd", "ExpBonus"
	};

	public static IReadOnlyDictionary<string, LootFilterEntry> Items => _data.Items;

	public static int ItemCount => _data.Items.Count;

	public static bool SellFilterEnabled
	{
		get
		{
			return _data.SellFilterEnabled;
		}
		set
		{
			if (_data.SellFilterEnabled != value)
			{
				_data.SellFilterEnabled = value;
				MarkDirty();
			}
		}
	}

	public static bool[] SellRarityEnabled => _data.SellRarityEnabled;

	public static bool StatFilterEnabled
	{
		get
		{
			return _data.StatFilterEnabled;
		}
		set
		{
			if (_data.StatFilterEnabled != value)
			{
				_data.StatFilterEnabled = value;
				MarkDirty();
			}
		}
	}

	public static int SecondaryMinMatch
	{
		get
		{
			return _data.SecondaryMinMatch;
		}
		set
		{
			int num = Math.Max(1, value);
			if (_data.SecondaryMinMatch != num)
			{
				_data.SecondaryMinMatch = num;
				MarkDirty();
			}
		}
	}

	public static List<StatFilterRule> MainStatRules => _data.MainStatRules;

	public static List<StatFilterRule> SecondaryStatRules => _data.SecondaryStatRules;

	public static string StatusMessage { get; private set; } = "";

	public static void MarkDirty()
	{
		_dirty = true;
		_autosaveTimer = 5f;
	}

	public static void TickAutosave(float dt)
	{
		if (_dirty)
		{
			_autosaveTimer -= dt;
			if (!(_autosaveTimer > 0f))
			{
				_dirty = false;
				Save();
			}
		}
	}

	public static bool ShouldSell(string name, int rarity)
	{
		if (!_data.SellFilterEnabled)
		{
			return false;
		}
		if (_data.Items.TryGetValue(name, out var value))
		{
			if (value.SellOverride == 1)
			{
				return true;
			}
			if (value.SellOverride == 2)
			{
				return false;
			}
		}
		if (rarity >= 0 && rarity < _data.SellRarityEnabled.Length)
		{
			return _data.SellRarityEnabled[rarity];
		}
		return false;
	}

	public static (bool sell, string reason) ShouldSellWithReason(string name, int rarity, Dictionary<string, int> substats)
	{
		if (!_data.SellFilterEnabled)
		{
			return (sell: false, reason: "sell-filter-off");
		}
		if (_data.Items.TryGetValue(name, out var value))
		{
			if (value.SellOverride == 1)
			{
				return (sell: true, reason: "override:AlwaysSell");
			}
			if (value.SellOverride == 2)
			{
				return (sell: false, reason: "override:NeverSell");
			}
		}
		bool flag = false;
		string text = RarityName(rarity);
		if (rarity >= 0 && rarity < _data.SellRarityEnabled.Length)
		{
			flag = _data.SellRarityEnabled[rarity];
		}
		if (!flag)
		{
			return (sell: false, reason: "rarity:" + text + "/KEEP");
		}
		if (_data.StatFilterEnabled && substats != null && substats.Count > 0 && PassesStatFilter(substats))
		{
			string text2 = FormatSubstats(substats);
			return (sell: false, reason: "stat-filter:KEEP [" + text2 + "]");
		}
		return (sell: true, reason: "rarity:" + text + "/SELL");
	}

	public static LootFilterEntry FindCatalogEntry(string itemName, out string catalogName)
	{
		catalogName = null;
		if (_data.Items.TryGetValue(itemName, out var value))
		{
			catalogName = itemName;
			return value;
		}
		foreach (KeyValuePair<string, LootFilterEntry> item in _data.Items)
		{
			if (item.Key.IndexOf(itemName, StringComparison.OrdinalIgnoreCase) >= 0)
			{
				catalogName = item.Key;
				return item.Value;
			}
		}
		return null;
	}

	public static void RecordItem(string name, int rarity)
	{
		if (string.IsNullOrEmpty(name))
		{
			return;
		}
		if (_data.Items.TryGetValue(name, out var value))
		{
			value.TimesSeen++;
			if (value.Rarity == 0 && rarity > 0)
			{
				value.Rarity = rarity;
			}
		}
		else
		{
			_data.Items[name] = new LootFilterEntry
			{
				Name = name,
				Rarity = rarity,
				TimesSeen = 1
			};
			MarkDirty();
		}
	}

	public static void CycleSellOverride(string name)
	{
		if (_data.Items.TryGetValue(name, out var value))
		{
			LootFilterEntry lootFilterEntry = value;
			lootFilterEntry.SellOverride = value.SellOverride switch
			{
				0 => 1, 
				1 => 2, 
				2 => 0, 
				_ => 0, 
			};
			MarkDirty();
		}
	}

	public static void ResetAllSellOverrides()
	{
		foreach (KeyValuePair<string, LootFilterEntry> item in _data.Items)
		{
			item.Value.SellOverride = 0;
		}
		MarkDirty();
	}

	public static int SellOverrideCount(SellOverride type)
	{
		int num = 0;
		foreach (KeyValuePair<string, LootFilterEntry> item in _data.Items)
		{
			if (item.Value.SellOverride == (int)type)
			{
				num++;
			}
		}
		return num;
	}

	public static void Save()
	{
		try
		{
			Directory.CreateDirectory(_directory);
			JsonSerializerOptions options = new JsonSerializerOptions
			{
				WriteIndented = true
			};
			string contents = JsonSerializer.Serialize(_data, options);
			File.WriteAllText(_filePath, contents);
			StatusMessage = "Saved";
			MelonLogger.Msg($"[LootFilter] Saved {_data.Items.Count} items to {_filePath}");
		}
		catch (Exception ex)
		{
			StatusMessage = "Save failed: " + ex.Message;
			MelonLogger.Warning("[LootFilter] Save failed: " + ex.Message);
		}
	}

	public static void Load()
	{
		try
		{
			if (!File.Exists(_filePath))
			{
				StatusMessage = "No filter file";
				return;
			}
			LootFilterData lootFilterData = JsonSerializer.Deserialize<LootFilterData>(File.ReadAllText(_filePath));
			if (lootFilterData != null)
			{
				_data = lootFilterData;
				if (_data.SellRarityEnabled == null || _data.SellRarityEnabled.Length < 4)
				{
					_data.SellRarityEnabled = new bool[4] { true, true, false, false };
				}
				if (_data.Items == null)
				{
					_data.Items = new Dictionary<string, LootFilterEntry>();
				}
				if (_data.MainStatRules == null)
				{
					_data.MainStatRules = new List<StatFilterRule>();
				}
				if (_data.SecondaryStatRules == null)
				{
					_data.SecondaryStatRules = new List<StatFilterRule>();
				}
				if (_data.SecondaryMinMatch < 1)
				{
					_data.SecondaryMinMatch = 1;
				}
				StatusMessage = $"Loaded ({_data.Items.Count} items)";
				MelonLogger.Msg($"[LootFilter] Loaded {_data.Items.Count} items from {_filePath}");
			}
		}
		catch (Exception ex)
		{
			StatusMessage = "Load failed: " + ex.Message;
			MelonLogger.Warning("[LootFilter] Load failed: " + ex.Message);
		}
	}

	public static bool PassesStatFilter(Dictionary<string, int> substats)
	{
		if (!_data.StatFilterEnabled)
		{
			return true;
		}
		if (substats == null || substats.Count == 0)
		{
			if (_data.MainStatRules.Count == 0)
			{
				return _data.SecondaryStatRules.Count == 0;
			}
			return false;
		}
		if (_data.MainStatRules.Count > 0)
		{
			bool flag = false;
			foreach (StatFilterRule mainStatRule in _data.MainStatRules)
			{
				if (substats.TryGetValue(mainStatRule.StatType, out var value) && value >= mainStatRule.Value)
				{
					flag = true;
					break;
				}
			}
			if (!flag)
			{
				return false;
			}
		}
		if (_data.SecondaryStatRules.Count > 0)
		{
			int num = 0;
			foreach (StatFilterRule secondaryStatRule in _data.SecondaryStatRules)
			{
				if (substats.TryGetValue(secondaryStatRule.StatType, out var value2) && value2 >= secondaryStatRule.Value)
				{
					num++;
				}
			}
			if (num < _data.SecondaryMinMatch)
			{
				return false;
			}
		}
		return true;
	}

	public static string FormatSubstats(Dictionary<string, int> substats)
	{
		if (substats == null || substats.Count == 0)
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder();
		foreach (KeyValuePair<string, int> substat in substats)
		{
			if (stringBuilder.Length > 0)
			{
				stringBuilder.Append(' ');
			}
			stringBuilder.Append(substat.Key).Append(':').Append(substat.Value);
		}
		return stringBuilder.ToString();
	}

	public static void AddMainStatRule()
	{
		_data.MainStatRules.Add(new StatFilterRule
		{
			StatType = MainStatTypes[0],
			Condition = 0,
			Value = 1
		});
		MarkDirty();
	}

	public static void RemoveMainStatRule(int index)
	{
		if (index >= 0 && index < _data.MainStatRules.Count)
		{
			_data.MainStatRules.RemoveAt(index);
			MarkDirty();
		}
	}

	public static void AddSecondaryStatRule()
	{
		_data.SecondaryStatRules.Add(new StatFilterRule
		{
			StatType = SecondaryStatTypes[0],
			Condition = 0,
			Value = 1
		});
		MarkDirty();
	}

	public static void RemoveSecondaryStatRule(int index)
	{
		if (index >= 0 && index < _data.SecondaryStatRules.Count)
		{
			_data.SecondaryStatRules.RemoveAt(index);
			MarkDirty();
		}
	}

	public static void ClearAllStatRules()
	{
		_data.MainStatRules.Clear();
		_data.SecondaryStatRules.Clear();
		MarkDirty();
	}

	public static int FindStatIndex(string[] statTypes, string statType)
	{
		for (int i = 0; i < statTypes.Length; i++)
		{
			if (statTypes[i] == statType)
			{
				return i;
			}
		}
		return 0;
	}

	private unsafe static string StatTypeToDisplayName(StatType st)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Expected I4, but got Unknown
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Invalid comparison between Unknown and I4
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Expected I4, but got Unknown
		switch ((int)st)
		{
		default:
			if ((int)st != 52)
			{
				return (st - 59) switch
				{
					4 => "AtkSpd", 
					5 => "CastSpd", 
					0 => "HPRegen", 
					2 => "MPRegen", 
					6 => "MoveSpd", 
					_ => ((object)(*(StatType*)(&st))/*cast due to .constrained prefix*/).ToString(), 
				};
			}
			return "CritDmg";
		case 0:
			return "STR";
		case 1:
			return "VIT";
		case 2:
			return "AGI";
		case 3:
			return "DEX";
		case 4:
			return "INT";
		case 5:
			return "LUK";
		case 9:
			return "Atk";
		case 10:
			return "MAtk";
		case 11:
			return "Def";
		case 12:
			return "MDef";
		case 13:
			return "Hit";
		case 14:
			return "Flee";
		case 15:
			return "Crit";
		case 7:
			return "HP";
		case 8:
			return "MP";
		case 6:
			return "AllStats";
		}
	}

	public static Dictionary<string, int> ExtractSubstats(InventoryItemData item)
	{
		if (item == null)
		{
			return null;
		}
		try
		{
			EquipData val = ((Il2CppObjectBase)item).TryCast<EquipData>();
			if (val != null)
			{
				return ReadStatValueList(Formula.GetSubstats(val));
			}
			ArtifactData val2 = ((Il2CppObjectBase)item).TryCast<ArtifactData>();
			if (val2 != null)
			{
				return ReadStatValueList(Formula.GetSubstats(val2));
			}
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[LootFilter] ExtractSubstats failed: " + ex.Message);
		}
		return null;
	}

	private static Dictionary<string, int> ReadStatValueList(List<StatValue> statList)
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		if (statList == null || statList.Count == 0)
		{
			return null;
		}
		Dictionary<string, int> dictionary = new Dictionary<string, int>();
		for (int i = 0; i < statList.Count; i++)
		{
			try
			{
				StatValue val = statList[i];
				if (val != null)
				{
					string key = StatTypeToDisplayName(val.Type);
					int num = ((val.Value != null) ? ((int)Math.Round(val.Value.Value)) : 0);
					if (num != 0)
					{
						dictionary[key] = num;
					}
				}
			}
			catch
			{
			}
		}
		if (dictionary.Count <= 0)
		{
			return null;
		}
		return dictionary;
	}

	public static string RarityName(int rarity)
	{
		return rarity switch
		{
			0 => "COM", 
			1 => "RAR", 
			2 => "UNQ", 
			3 => "LEG", 
			_ => "???", 
		};
	}

	public static string SellOverrideLabel(int ov)
	{
		return ov switch
		{
			1 => "Sell", 
			2 => "Keep", 
			_ => "Default", 
		};
	}
}
