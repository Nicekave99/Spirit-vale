using System;
using System.Collections.Generic;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppSystem.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace SpiritMod;

public static class SummonService
{
	private static Dictionary<string, int> _cachedSummons;

	private static int _cachedFrame = -1;

	private static readonly List<int> _missingSlots = new List<int>();

	public static bool AllSummonsSatisfied(PlayerController player, BotConfig cfg)
	{
		return GetMissingSummonSlots(player, cfg).Count == 0;
	}

	public static List<int> GetMissingSummonSlots(PlayerController player, BotConfig cfg)
	{
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Invalid comparison between Unknown and I4
		_missingSlots.Clear();
		try
		{
			Dictionary<string, int> cachedSummons = GetCachedSummons(player);
			List<SkillData> assignedSkillList = CombatService.GetAssignedSkillList(player);
			if (assignedSkillList == null)
			{
				return _missingSlots;
			}
			SkillsComponent skills = ((Il2CppObjectBase)player).Cast<BaseUnitController>().Skills;
			if ((Object)(object)skills == (Object)null)
			{
				return _missingSlots;
			}
			bool flag = false;
			int num = Math.Min(assignedSkillList.Count, 20);
			for (int i = 0; i < num; i++)
			{
				if (!cfg.EnabledSkillSlots[i])
				{
					continue;
				}
				SkillData val = assignedSkillList[i];
				if (val == null)
				{
					continue;
				}
				string id = val.Id;
				if (string.IsNullOrEmpty(id))
				{
					continue;
				}
				SkillState anySkill = skills.GetAnySkill(id);
				if (anySkill == null)
				{
					continue;
				}
				SkillConfig config = anySkill.Config;
				if ((Object)(object)config == (Object)null || !CombatService.IsSummonSkill(config))
				{
					continue;
				}
				if ((int)config.ExclusiveType == 4)
				{
					if (!flag)
					{
						flag = true;
						if (!HasAlivePrimarySummon(player))
						{
							_missingSlots.Add(i);
						}
					}
				}
				else
				{
					string monsterKey = ExtractMonsterKey(((BaseConfig)config).DisplayName);
					int num2 = Math.Max(1, anySkill.BaseLevel);
					if (CountMatchingSummons(cachedSummons, monsterKey) < num2)
					{
						_missingSlots.Add(i);
					}
				}
			}
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[Summon] GetMissingSummonSlots error: " + ex.Message);
		}
		return _missingSlots;
	}

	public static bool IsSlotSatisfied(PlayerController player, BotConfig cfg, int slotIndex)
	{
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Invalid comparison between Unknown and I4
		try
		{
			List<SkillData> assignedSkillList = CombatService.GetAssignedSkillList(player);
			if (assignedSkillList == null || slotIndex >= assignedSkillList.Count)
			{
				return true;
			}
			SkillData val = assignedSkillList[slotIndex];
			if (val == null)
			{
				return true;
			}
			SkillsComponent skills = ((Il2CppObjectBase)player).Cast<BaseUnitController>().Skills;
			if ((Object)(object)skills == (Object)null)
			{
				return true;
			}
			SkillState anySkill = skills.GetAnySkill(val.Id);
			if (anySkill == null)
			{
				return true;
			}
			SkillConfig config = anySkill.Config;
			if ((Object)(object)config == (Object)null || !CombatService.IsSummonSkill(config))
			{
				return true;
			}
			if ((int)config.ExclusiveType == 4)
			{
				return HasAlivePrimarySummon(player);
			}
			Dictionary<string, int> cachedSummons = GetCachedSummons(player);
			string monsterKey = ExtractMonsterKey(((BaseConfig)config).DisplayName);
			int num = Math.Max(1, anySkill.BaseLevel);
			return CountMatchingSummons(cachedSummons, monsterKey) >= num;
		}
		catch
		{
			return true;
		}
	}

	public static void InvalidateCache()
	{
		_cachedFrame = -1;
		_cachedSummons = null;
	}

	public static bool HasAlivePrimarySummon(PlayerController player)
	{
		try
		{
			BaseUnitController primarySummon = CombatService.GetPrimarySummon(player);
			return (Object)(object)primarySummon != (Object)null && CombatService.IsTargetAlive(primarySummon);
		}
		catch
		{
			return false;
		}
	}

	private static Dictionary<string, int> GetCachedSummons(PlayerController player)
	{
		int frameCount = Time.frameCount;
		if (frameCount == _cachedFrame && _cachedSummons != null)
		{
			return _cachedSummons;
		}
		_cachedSummons = ScanPlayerSummons(player);
		_cachedFrame = frameCount;
		return _cachedSummons;
	}

	private static Dictionary<string, int> ScanPlayerSummons(PlayerController player)
	{
		Dictionary<string, int> dictionary = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		try
		{
			BaseUnitController val = ((Il2CppObjectBase)player).Cast<BaseUnitController>();
			Il2CppArrayBase<MonsterController> val2 = Object.FindObjectsOfType<MonsterController>();
			if (val2 == null)
			{
				return dictionary;
			}
			for (int i = 0; i < val2.Length; i++)
			{
				try
				{
					MonsterController val3 = val2[i];
					if ((Object)(object)val3 == (Object)null)
					{
						continue;
					}
					SummoningComponent summoning = ((BaseUnitController)val3).Summoning;
					if ((Object)(object)summoning == (Object)null)
					{
						continue;
					}
					BaseUnitController summoner = summoning.Summoner;
					if (!((Object)(object)summoner == (Object)null) && ((Object)summoner).GetInstanceID() == ((Object)val).GetInstanceID() && CombatService.IsTargetAlive(((Il2CppObjectBase)val3).Cast<BaseUnitController>()))
					{
						string key = ((BaseUnitController)val3).DisplayName ?? "???";
						if (dictionary.ContainsKey(key))
						{
							dictionary[key]++;
						}
						else
						{
							dictionary[key] = 1;
						}
					}
				}
				catch
				{
				}
			}
		}
		catch
		{
		}
		return dictionary;
	}

	private static string ExtractMonsterKey(string skillDisplayName)
	{
		if (string.IsNullOrEmpty(skillDisplayName))
		{
			return "";
		}
		if (skillDisplayName.StartsWith("Summon ", StringComparison.OrdinalIgnoreCase))
		{
			return skillDisplayName.Substring("Summon ".Length).Trim();
		}
		return skillDisplayName;
	}

	private static int CountMatchingSummons(Dictionary<string, int> liveSummons, string monsterKey)
	{
		if (string.IsNullOrEmpty(monsterKey))
		{
			return 0;
		}
		int num = 0;
		foreach (KeyValuePair<string, int> liveSummon in liveSummons)
		{
			if (liveSummon.Key.IndexOf(monsterKey, StringComparison.OrdinalIgnoreCase) >= 0 || monsterKey.IndexOf(liveSummon.Key, StringComparison.OrdinalIgnoreCase) >= 0)
			{
				num += liveSummon.Value;
			}
		}
		return num;
	}
}
