using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes;
using MelonLoader;
using UnityEngine;

namespace SpiritMod;

public static class ConfigService
{
	private class SaveData
	{
		public float ActionInterval { get; set; }

		public float AttackInterval { get; set; }

		public float SearchRange { get; set; }

		public bool EnableLooting { get; set; }

		public float LootDelay { get; set; }

		public float LootRange { get; set; }

		public bool EnableSkills { get; set; }

		public float SkillInterval { get; set; }

		public bool[] EnabledSkillSlots { get; set; }

		public int[] SkillPriorities { get; set; }

		public bool[] TreatAsHealing { get; set; }

		public int[] HealingThresholds { get; set; }

		public bool EnableBuffMaintenance { get; set; }

		public bool[] TreatAsBuff { get; set; }

		public bool[] EnabledBuffSlots { get; set; }

		public float[] BuffRefreshLeadSeconds { get; set; }

		public bool EnableAutoDashEvade { get; set; }

		public float AutoDashTriggerDistance { get; set; }

		public float AutoDashCooldown { get; set; }

		public float DodgeLeadTime { get; set; }

		public float DodgeFallbackDelay { get; set; }

		public bool DodgeSkipAttached { get; set; }

		public bool DodgeCheckAOERadius { get; set; }

		public bool EnableAfkLeech { get; set; }

		public bool EnableAutoRevive { get; set; }

		public int FarmingMapIndex { get; set; }

		public string FarmingMapName { get; set; }

		public float ReviveDelay { get; set; }

		public bool EnableAutoSell { get; set; }

		public bool EnableAutoStore { get; set; }

		public bool SellFilterEnabled { get; set; }

		public bool[] SellRarityEnabled { get; set; }

		public bool EnableAutoLogin { get; set; }

		public string AutoLoginServerName { get; set; } = "";

		public bool BaseSpeedOverride { get; set; }

		public float BaseSpeed { get; set; }

		public bool EnableMonsterEsp { get; set; }

		public bool EnableLootEsp { get; set; }

		public bool EnableWorldMapOverlay { get; set; }

		public float WorldMapOpacity { get; set; } = 0.72f;
	}

	private class ConfigFile
	{
		public Dictionary<string, SaveData> Characters { get; set; } = new Dictionary<string, SaveData>();
	}

	private static readonly string _directory = Path.Combine("UserData", "SpiritMod");

	private static readonly string _filePath = Path.Combine(_directory, "config.json");

	public static string StatusMessage { get; private set; } = string.Empty;

	public static string CharacterName { get; set; } = string.Empty;

	public static void DetectCharacterName()
	{
		try
		{
			PlayerController val = GameStateService.Player ?? App.Player;
			if ((Object)(object)val != (Object)null)
			{
				string displayName = ((Il2CppObjectBase)val).Cast<BaseUnitController>().DisplayName;
				if (!string.IsNullOrEmpty(displayName))
				{
					CharacterName = displayName;
				}
			}
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[Config] Could not detect character name: " + ex.Message);
		}
	}

	public static void Save()
	{
		try
		{
			if (string.IsNullOrEmpty(CharacterName))
			{
				DetectCharacterName();
				if (string.IsNullOrEmpty(CharacterName))
				{
					StatusMessage = "Save failed: no character name.";
					return;
				}
			}
			BotConfig config = BotController.Config;
			SaveData value = new SaveData
			{
				ActionInterval = config.ActionInterval,
				AttackInterval = config.AttackInterval,
				SearchRange = config.SearchRange,
				EnableLooting = config.EnableLooting,
				LootDelay = config.LootDelay,
				LootRange = config.LootRange,
				EnableSkills = config.EnableSkills,
				SkillInterval = config.SkillInterval,
				EnabledSkillSlots = (bool[])config.EnabledSkillSlots.Clone(),
				SkillPriorities = (int[])config.SkillPriorities.Clone(),
				TreatAsHealing = (bool[])config.TreatAsHealing.Clone(),
				HealingThresholds = (int[])config.HealingThresholds.Clone(),
				EnableBuffMaintenance = config.EnableBuffMaintenance,
				TreatAsBuff = (bool[])config.TreatAsBuff.Clone(),
				EnabledBuffSlots = (bool[])config.EnabledBuffSlots.Clone(),
				BuffRefreshLeadSeconds = (float[])config.BuffRefreshLeadSeconds.Clone(),
				EnableAutoDashEvade = config.EnableAutoDashEvade,
				AutoDashTriggerDistance = config.AutoDashTriggerDistance,
				AutoDashCooldown = config.AutoDashCooldown,
				DodgeLeadTime = config.DodgeLeadTime,
				DodgeFallbackDelay = config.DodgeFallbackDelay,
				DodgeSkipAttached = config.DodgeSkipAttached,
				DodgeCheckAOERadius = config.DodgeCheckAOERadius,
				EnableMonsterEsp = MonsterEspService.Enabled,
				EnableLootEsp = LootEspService.Enabled,
				EnableWorldMapOverlay = WorldMapOverlayService.Enabled,
				WorldMapOpacity = WorldMapOverlayService.Opacity,
				EnableAfkLeech = config.EnableAfkLeech,
				EnableAutoRevive = config.EnableAutoRevive,
				FarmingMapIndex = config.FarmingMapIndex,
				FarmingMapName = (config.FarmingMapName ?? string.Empty),
				ReviveDelay = config.ReviveDelay,
				EnableAutoSell = config.EnableAutoSell,
				EnableAutoStore = config.EnableAutoStore,
				SellFilterEnabled = LootFilterService.SellFilterEnabled,
				SellRarityEnabled = (bool[])LootFilterService.SellRarityEnabled.Clone(),
				EnableAutoLogin = config.EnableAutoLogin,
				AutoLoginServerName = config.AutoLoginServerName,
				BaseSpeedOverride = Cheats.BaseSpeedOverride,
				BaseSpeed = Cheats.BaseSpeed
			};
			ConfigFile obj = LoadConfigFile() ?? new ConfigFile();
			obj.Characters[CharacterName] = value;
			Directory.CreateDirectory(_directory);
			JsonSerializerOptions options = new JsonSerializerOptions
			{
				WriteIndented = true
			};
			string contents = JsonSerializer.Serialize(obj, options);
			File.WriteAllText(_filePath, contents);
			StatusMessage = "Saved (" + CharacterName + ")";
			MelonLogger.Msg("[Config] Saved '" + CharacterName + "' to " + _filePath);
		}
		catch (Exception ex)
		{
			StatusMessage = "Save failed: " + ex.Message;
			MelonLogger.Warning("[Config] Save failed: " + ex.Message);
		}
	}

	public static void Load()
	{
		try
		{
			if (string.IsNullOrEmpty(CharacterName))
			{
				DetectCharacterName();
				if (string.IsNullOrEmpty(CharacterName))
				{
					StatusMessage = "Load failed: no character name.";
					return;
				}
			}
			ConfigFile configFile = LoadConfigFile();
			if (configFile == null)
			{
				StatusMessage = "No config file found.";
				return;
			}
			if (!configFile.Characters.TryGetValue(CharacterName, out var value))
			{
				StatusMessage = "No config for '" + CharacterName + "'.";
				MelonLogger.Warning("[Config] No saved config for character '" + CharacterName + "'");
				return;
			}
			BotConfig config = BotController.Config;
			config.ActionInterval = value.ActionInterval;
			config.AttackInterval = value.AttackInterval;
			config.SearchRange = value.SearchRange;
			config.EnableLooting = value.EnableLooting;
			config.LootDelay = value.LootDelay;
			config.LootRange = value.LootRange;
			config.EnableSkills = value.EnableSkills;
			config.SkillInterval = value.SkillInterval;
			if (value.EnabledSkillSlots != null)
			{
				Array.Copy(value.EnabledSkillSlots, config.EnabledSkillSlots, Math.Min(value.EnabledSkillSlots.Length, config.EnabledSkillSlots.Length));
			}
			if (value.SkillPriorities != null)
			{
				Array.Copy(value.SkillPriorities, config.SkillPriorities, Math.Min(value.SkillPriorities.Length, config.SkillPriorities.Length));
			}
			if (value.TreatAsHealing != null)
			{
				Array.Copy(value.TreatAsHealing, config.TreatAsHealing, Math.Min(value.TreatAsHealing.Length, config.TreatAsHealing.Length));
			}
			if (value.HealingThresholds != null)
			{
				Array.Copy(value.HealingThresholds, config.HealingThresholds, Math.Min(value.HealingThresholds.Length, config.HealingThresholds.Length));
			}
			config.EnableBuffMaintenance = value.EnableBuffMaintenance;
			if (value.TreatAsBuff != null)
			{
				Array.Copy(value.TreatAsBuff, config.TreatAsBuff, Math.Min(value.TreatAsBuff.Length, config.TreatAsBuff.Length));
			}
			if (value.EnabledBuffSlots != null)
			{
				Array.Copy(value.EnabledBuffSlots, config.EnabledBuffSlots, Math.Min(value.EnabledBuffSlots.Length, config.EnabledBuffSlots.Length));
			}
			if (value.BuffRefreshLeadSeconds != null)
			{
				Array.Copy(value.BuffRefreshLeadSeconds, config.BuffRefreshLeadSeconds, Math.Min(value.BuffRefreshLeadSeconds.Length, config.BuffRefreshLeadSeconds.Length));
			}
			config.EnableAutoDashEvade = value.EnableAutoDashEvade;
			config.AutoDashTriggerDistance = ((value.AutoDashTriggerDistance > 0f) ? value.AutoDashTriggerDistance : 8f);
			config.AutoDashCooldown = ((value.AutoDashCooldown > 0f) ? value.AutoDashCooldown : 2f);
			config.DodgeLeadTime = ((value.DodgeLeadTime > 0f) ? value.DodgeLeadTime : 0.35f);
			config.DodgeFallbackDelay = ((value.DodgeFallbackDelay > 0f) ? value.DodgeFallbackDelay : 0.5f);
			config.DodgeSkipAttached = value.DodgeSkipAttached;
			config.DodgeCheckAOERadius = value.DodgeCheckAOERadius;
			MonsterEspService.Enabled = value.EnableMonsterEsp;
			LootEspService.Enabled = value.EnableLootEsp;
			WorldMapOverlayService.Enabled = value.EnableWorldMapOverlay;
			WorldMapOverlayService.Opacity = ((value.WorldMapOpacity > 0f) ? value.WorldMapOpacity : 0.72f);
			config.EnableAfkLeech = value.EnableAfkLeech;
			config.EnableAutoRevive = value.EnableAutoRevive;
			config.FarmingMapIndex = value.FarmingMapIndex;
			config.FarmingMapName = value.FarmingMapName ?? string.Empty;
			config.ReviveDelay = ((value.ReviveDelay > 0f) ? value.ReviveDelay : 3f);
			config.EnableAutoSell = value.EnableAutoSell;
			config.EnableAutoStore = value.EnableAutoStore;
			LootFilterService.SellFilterEnabled = value.SellFilterEnabled;
			if (value.SellRarityEnabled != null && value.SellRarityEnabled.Length >= 4)
			{
				bool[] sellRarityEnabled = LootFilterService.SellRarityEnabled;
				Array.Copy(value.SellRarityEnabled, sellRarityEnabled, Math.Min(value.SellRarityEnabled.Length, sellRarityEnabled.Length));
			}
			config.EnableAutoLogin = value.EnableAutoLogin;
			config.AutoLoginServerName = value.AutoLoginServerName ?? "";
			Cheats.BaseSpeedOverride = value.BaseSpeedOverride;
			Cheats.BaseSpeed = value.BaseSpeed;
			StatusMessage = "Loaded (" + CharacterName + ")";
			MelonLogger.Msg("[Config] Loaded '" + CharacterName + "' from " + _filePath);
		}
		catch (Exception ex)
		{
			StatusMessage = "Load failed: " + ex.Message;
			MelonLogger.Warning("[Config] Load failed: " + ex.Message);
		}
	}

	public static List<string> GetSavedCharacters()
	{
		try
		{
			ConfigFile configFile = LoadConfigFile();
			if (configFile != null)
			{
				return new List<string>(configFile.Characters.Keys);
			}
		}
		catch
		{
		}
		return new List<string>();
	}

	private static ConfigFile LoadConfigFile()
	{
		try
		{
			if (!File.Exists(_filePath))
			{
				return null;
			}
			return JsonSerializer.Deserialize<ConfigFile>(File.ReadAllText(_filePath));
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[Config] Failed to read config file: " + ex.Message);
			return null;
		}
	}
}
