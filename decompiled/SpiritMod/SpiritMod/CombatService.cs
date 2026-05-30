using System;
using System.Collections.Generic;
using Il2Cpp;
using Il2CppFishNet.Object;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppSystem.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace SpiritMod;

public static class CombatService
{
	public enum DodgeResult
	{
		None,
		Pending,
		Executed
	}

	private struct SkillCandidate
	{
		public int Slot;

		public int EffectivePriority;

		public SkillState State;

		public int CastType;

		public int TargetType;
	}

	private static readonly List<SkillCandidate> _candidates = new List<SkillCandidate>();

	private static SkillSlotInfo[] _cachedSkillInfos;

	private static float _skillInfoCacheTime = -1f;

	private const float SkillInfoCacheDuration = 60f;

	private static readonly float[] _lastSkillCastTimes = new float[20];

	public static void ClickTarget(PlayerController player, BaseUnitController target)
	{
		try
		{
			InputInjector.QueueClickUnit(target);
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[Combat] ClickTarget failed: " + ex.Message);
		}
	}

	public static void ClickPosition(PlayerController player, Vector3 position)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			InputInjector.QueueClickPosition(position, -1);
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[Combat] ClickPosition failed: " + ex.Message);
		}
	}

	public static bool IsAlreadyEngaged(PlayerController player, BaseUnitController target)
	{
		try
		{
			CombatComponent combat = ((Il2CppObjectBase)player).Cast<BaseUnitController>().Combat;
			if ((Object)(object)combat == (Object)null)
			{
				return false;
			}
			BaseUnitController target2 = combat.Target;
			return (Object)(object)target2 != (Object)null && ((Il2CppObjectBase)target2).Pointer == ((Il2CppObjectBase)target).Pointer;
		}
		catch
		{
			return false;
		}
	}

	public static bool IsTargetAlive(BaseUnitController unit)
	{
		if ((Object)(object)unit == (Object)null)
		{
			return false;
		}
		try
		{
			HealthComponent health = unit.Health;
			return (Object)(object)health != (Object)null && health.IsAlive;
		}
		catch
		{
			return false;
		}
	}

	public static void ReadTargetHealth(BaseUnitController unit, out int health, out int maxHp)
	{
		health = 0;
		maxHp = 0;
		if ((Object)(object)unit == (Object)null)
		{
			return;
		}
		try
		{
			HealthComponent health2 = unit.Health;
			if (!((Object)(object)health2 == (Object)null))
			{
				health = health2.Health;
				maxHp = health2.MaxHealth;
			}
		}
		catch
		{
		}
	}

	public static float GetPlayerHPNormalised(PlayerController player)
	{
		try
		{
			HealthComponent health = ((Il2CppObjectBase)player).Cast<BaseUnitController>().Health;
			return ((Object)(object)health != (Object)null) ? health.HealthNormalised : 1f;
		}
		catch
		{
			return 1f;
		}
	}

	public static bool IsPlayerDead(PlayerController player)
	{
		if ((Object)(object)player == (Object)null)
		{
			return false;
		}
		try
		{
			HealthComponent health = ((Il2CppObjectBase)player).Cast<BaseUnitController>().Health;
			if ((Object)(object)health == (Object)null)
			{
				return false;
			}
			return !health.IsAlive || health.Health <= 0;
		}
		catch
		{
			return false;
		}
	}

	public static bool IsPlayerFullyRestored(PlayerController player)
	{
		if ((Object)(object)player == (Object)null)
		{
			return false;
		}
		try
		{
			BaseUnitController val = ((Il2CppObjectBase)player).Cast<BaseUnitController>();
			HealthComponent health = val.Health;
			if ((Object)(object)health == (Object)null)
			{
				return false;
			}
			if (health.Health < health.MaxHealth)
			{
				return false;
			}
			SkillsComponent skills = val.Skills;
			if ((Object)(object)skills == (Object)null)
			{
				return false;
			}
			if (skills.Mana < skills.MaxMana)
			{
				return false;
			}
			return true;
		}
		catch
		{
			return false;
		}
	}

	public static List<SkillData> GetAssignedSkillList(PlayerController player)
	{
		try
		{
			PlayerSave save = player.Save;
			if ((Object)(object)save == (Object)null)
			{
				return null;
			}
			CharacterData data = save.Data;
			if (data == null)
			{
				return null;
			}
			SkillSystemData skills = data.Skills;
			if (skills == null)
			{
				return null;
			}
			return skills.Assigned;
		}
		catch
		{
			return null;
		}
	}

	public static float GetHealThreshold(BotConfig cfg, int slot)
	{
		int num = cfg.HealingThresholds[slot];
		if (num <= 0)
		{
			num = 90;
		}
		return (float)num / 100f;
	}

	public static bool IsSummonSkill(SkillConfig cfg)
	{
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Invalid comparison between Unknown and I4
		if ((Object)(object)cfg == (Object)null)
		{
			return false;
		}
		if (IsMountSkill(cfg))
		{
			return false;
		}
		string id = ((BaseConfig)cfg).Id;
		if (!string.IsNullOrEmpty(id) && id.Contains("Summon"))
		{
			return true;
		}
		return (int)cfg.ExclusiveType == 4;
	}

	public static bool IsMountSkill(SkillConfig cfg)
	{
		if ((Object)(object)cfg == (Object)null)
		{
			return false;
		}
		string displayName = ((BaseConfig)cfg).DisplayName;
		if (!string.IsNullOrEmpty(displayName))
		{
			return displayName.Equals("Summon Mount", StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	public static bool IsBuffSkill(SkillConfig cfg)
	{
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Expected I4, but got Unknown
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Invalid comparison between Unknown and I4
		if ((Object)(object)cfg == (Object)null)
		{
			return false;
		}
		if (IsSummonSkill(cfg))
		{
			return false;
		}
		if (IsBondSkill(cfg))
		{
			return false;
		}
		return (int)cfg.CastType switch
		{
			3 => true, 
			0 => (int)cfg.TargetType == 3, 
			_ => false, 
		};
	}

	public static bool IsBondSkill(SkillConfig cfg)
	{
		if ((Object)(object)cfg == (Object)null)
		{
			return false;
		}
		return cfg.Bond;
	}

	public static BaseUnitController GetPrimarySummon(PlayerController player)
	{
		try
		{
			SummoningComponent summoning = ((Il2CppObjectBase)player).Cast<BaseUnitController>().Summoning;
			return (summoning != null) ? summoning.Primary : null;
		}
		catch
		{
			return null;
		}
	}

	public static bool IsBuffAlreadyApplied(PlayerController player, SkillState skillState)
	{
		try
		{
			StatusComponent status = ((Il2CppObjectBase)player).Cast<BaseUnitController>().Status;
			if ((Object)(object)status == (Object)null)
			{
				return false;
			}
			Dictionary<string, StatusEffectState> effectDisplays_C = status.EffectDisplays_C;
			if (effectDisplays_C == null)
			{
				return false;
			}
			SkillConfig config = skillState.Config;
			if ((Object)(object)config == (Object)null)
			{
				return false;
			}
			if (AnyEffectPresent(effectDisplays_C, config.StatusEffects))
			{
				return true;
			}
			if (AnyEffectPresent(effectDisplays_C, config.SelfStatusEffects))
			{
				return true;
			}
			return false;
		}
		catch
		{
			return false;
		}
	}

	private static bool AnyEffectPresent(Dictionary<string, StatusEffectState> displays, List<SkillStatus> effects)
	{
		if (effects == null || effects.Count == 0)
		{
			return false;
		}
		for (int i = 0; i < effects.Count; i++)
		{
			SkillStatus val = effects[i];
			if (val != null)
			{
				string id = val.Id;
				if (!string.IsNullOrEmpty(id) && displays.ContainsKey(id))
				{
					return true;
				}
			}
		}
		return false;
	}

	public static int GetEffectivePriority(BotConfig cfg, int slot, SkillState skillState, float playerHPNorm)
	{
		int num = cfg.SkillPriorities[slot];
		if (num <= 0)
		{
			num = 50;
		}
		if ((skillState.IsHealing || cfg.TreatAsHealing[slot]) && playerHPNorm < GetHealThreshold(cfg, slot))
		{
			return num + 100;
		}
		return num;
	}

	public static bool TryCastSkill(PlayerController player, BotConfig cfg, BotStatus status)
	{
		try
		{
			return TryCastSkillInternal(player, cfg, status, healingOnly: false);
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[Combat] TryCastSkill failed: " + ex.Message);
			return false;
		}
	}

	public static bool TryCastHealingSkills(PlayerController player, BotConfig cfg, BotStatus status)
	{
		try
		{
			return TryCastSkillInternal(player, cfg, status, healingOnly: true);
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[Combat] TryCastHealingSkills failed: " + ex.Message);
			return false;
		}
	}

	private static bool TryCastSkillInternal(PlayerController player, BotConfig cfg, BotStatus status, bool healingOnly)
	{
		//IL_0380: Unknown result type (might be due to invalid IL or missing references)
		//IL_017b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0182: Expected I4, but got Unknown
		//IL_0184: Unknown result type (might be due to invalid IL or missing references)
		//IL_018b: Expected I4, but got Unknown
		BaseUnitController val = ((Il2CppObjectBase)player).Cast<BaseUnitController>();
		SkillsComponent skills = val.Skills;
		if ((Object)(object)skills == (Object)null)
		{
			return false;
		}
		if (skills.IsCasting)
		{
			CombatTelemetryService.RecordBlocked("casting");
			return false;
		}
		if (!skills.CanCast((SkillState)null))
		{
			CombatTelemetryService.RecordBlocked("cant_cast");
			return false;
		}
		int mana = skills.Mana;
		List<SkillData> assignedSkillList = GetAssignedSkillList(player);
		if (assignedSkillList == null || assignedSkillList.Count == 0)
		{
			return false;
		}
		float playerHPNormalised = GetPlayerHPNormalised(player);
		_candidates.Clear();
		int num = Math.Min(assignedSkillList.Count, 20);
		for (int i = 0; i < num; i++)
		{
			if (!cfg.EnabledSkillSlots[i])
			{
				continue;
			}
			SkillData val2 = assignedSkillList[i];
			if (val2 == null)
			{
				continue;
			}
			string id = val2.Id;
			if (string.IsNullOrEmpty(id))
			{
				continue;
			}
			SkillState anySkill = skills.GetAnySkill(id);
			if (anySkill == null || anySkill.IsOnCooldown || anySkill.Cost > mana)
			{
				continue;
			}
			SkillConfig config = anySkill.Config;
			if ((Object)(object)config == (Object)null)
			{
				continue;
			}
			bool flag = anySkill.IsHealing || cfg.TreatAsHealing[i];
			if (healingOnly && !flag)
			{
				continue;
			}
			if (IsMountSkill(config))
			{
				SummoningComponent summoning = val.Summoning;
				if ((summoning != null && summoning.IsMounting) || !SummonService.HasAlivePrimarySummon(player))
				{
					continue;
				}
			}
			if ((!IsSummonSkill(config) || !SummonService.IsSlotSatisfied(player, cfg, i)) && (!IsManagedBuffSlot(cfg, i, config) || !ShouldSkipBuffCast(player, anySkill, cfg, i)))
			{
				int castType = (int)config.CastType;
				int targetType = (int)config.TargetType;
				if (!(!healingOnly && flag) || !(playerHPNormalised >= GetHealThreshold(cfg, i)))
				{
					int effectivePriority = GetEffectivePriority(cfg, i, anySkill, playerHPNormalised) + GetBuffPriorityBoost(player, cfg, i, anySkill);
					_candidates.Add(new SkillCandidate
					{
						Slot = i,
						EffectivePriority = effectivePriority,
						State = anySkill,
						CastType = castType,
						TargetType = targetType
					});
				}
			}
		}
		if (_candidates.Count == 0)
		{
			CombatTelemetryService.RecordBlocked("no_candidates");
			return false;
		}
		_candidates.Sort((SkillCandidate a, SkillCandidate b) => b.EffectivePriority.CompareTo(a.EffectivePriority));
		foreach (SkillCandidate candidate in _candidates)
		{
			CombatComponent combat = val.Combat;
			BaseUnitController val3 = ((combat != null) ? combat.Target : null);
			if (IsBondSkill(candidate.State.Config))
			{
				val3 = GetPrimarySummon(player);
				if ((Object)(object)val3 == (Object)null)
				{
					player.SkillReady = null;
					continue;
				}
			}
			else if (candidate.TargetType == 1 || candidate.TargetType == 3)
			{
				val3 = val;
			}
			player.SkillReady = candidate.State;
			if (candidate.CastType == 1)
			{
				if ((Object)(object)val3 == (Object)null)
				{
					CombatTelemetryService.RecordBlocked($"no_target:slot{candidate.Slot}");
					player.SkillReady = null;
					continue;
				}
				InputInjector.QueueClickUnit(val3, candidate.Slot);
			}
			else if (candidate.CastType == 2)
			{
				if ((Object)(object)val3 == (Object)null)
				{
					CombatTelemetryService.RecordBlocked($"no_ground_target:slot{candidate.Slot}");
					player.SkillReady = null;
					continue;
				}
				InputInjector.QueueClickPosition(val3.Position, candidate.Slot);
			}
			else
			{
				InputInjector.QueueSkillOnly(candidate.Slot);
				player.SkillReady = null;
			}
			SkillConfig config2 = candidate.State.Config;
			CombatTelemetryService.RecordSent(((config2 != null) ? ((BaseConfig)config2).DisplayName : null) ?? $"slot{candidate.Slot}");
			RecordSkillCastTime(candidate.Slot);
			status.SkillsCastCount++;
			if (status != null)
			{
				status.SkillRequestsSent++;
			}
			return true;
		}
		return false;
	}

	public static SkillSlotInfo[] GetSkillSlotInfos(PlayerController player)
	{
		float time = Time.time;
		if (_cachedSkillInfos != null && time - _skillInfoCacheTime < 60f)
		{
			return _cachedSkillInfos;
		}
		_cachedSkillInfos = QuerySkillSlotInfos(player);
		_skillInfoCacheTime = time;
		return _cachedSkillInfos;
	}

	public static void ForceRefreshSkillInfos()
	{
		_skillInfoCacheTime = -1f;
		_cachedSkillInfos = null;
	}

	private static SkillSlotInfo[] QuerySkillSlotInfos(PlayerController player)
	{
		//IL_0124: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Expected I4, but got Unknown
		SkillSlotInfo[] array = new SkillSlotInfo[20];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = new SkillSlotInfo();
		}
		if ((Object)(object)player == (Object)null)
		{
			player = GameStateService.Player;
		}
		if ((Object)(object)player == (Object)null)
		{
			return array;
		}
		try
		{
			List<SkillData> assignedSkillList = GetAssignedSkillList(player);
			if (assignedSkillList == null)
			{
				return array;
			}
			SkillsComponent skills = ((Il2CppObjectBase)player).Cast<BaseUnitController>().Skills;
			int num = Math.Min(assignedSkillList.Count, 20);
			for (int j = 0; j < num; j++)
			{
				SkillData val = assignedSkillList[j];
				if (val == null)
				{
					continue;
				}
				string id = val.Id;
				if (string.IsNullOrEmpty(id) || id == "0")
				{
					continue;
				}
				array[j].Assigned = true;
				array[j].Name = id;
				if ((Object)(object)skills == (Object)null)
				{
					continue;
				}
				try
				{
					SkillState anySkill = skills.GetAnySkill(id);
					if (anySkill == null)
					{
						continue;
					}
					array[j].ManaCost = anySkill.Cost;
					array[j].IsOnCooldown = anySkill.IsOnCooldown;
					array[j].IsHealing = anySkill.IsHealing;
					SkillConfig config = anySkill.Config;
					if ((Object)(object)config != (Object)null)
					{
						array[j].TargetType = (int)config.TargetType;
						array[j].IsSummon = IsSummonSkill(config);
						array[j].IsBuff = IsBuffSkill(config);
						array[j].IsBond = IsBondSkill(config);
						array[j].IsMount = IsMountSkill(config);
						string displayName = ((BaseConfig)config).DisplayName;
						if (!string.IsNullOrEmpty(displayName))
						{
							array[j].Name = displayName;
						}
					}
				}
				catch
				{
				}
			}
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[Combat] GetSkillSlotInfos failed: " + ex.Message);
		}
		return array;
	}

	private static float GetLastSkillCastTime(int slot)
	{
		if (slot < 0 || slot >= _lastSkillCastTimes.Length)
		{
			return -9999f;
		}
		return _lastSkillCastTimes[slot];
	}

	private static void RecordSkillCastTime(int slot)
	{
		if (slot >= 0 && slot < _lastSkillCastTimes.Length)
		{
			_lastSkillCastTimes[slot] = Time.time;
		}
	}

	public static float GetBuffRefreshLeadSeconds(BotConfig cfg, int slot)
	{
		if (cfg == null)
		{
			return 2f;
		}
		cfg.EnsureArrays();
		float num = cfg.BuffRefreshLeadSeconds[slot];
		if (!(num > 0f))
		{
			return 2f;
		}
		return num;
	}

	private static bool IsManagedBuffSlot(BotConfig cfg, int slot, SkillConfig config)
	{
		if (IsBuffSkill(config) || IsBondSkill(config))
		{
			return true;
		}
		if (cfg == null)
		{
			return false;
		}
		cfg.EnsureArrays();
		if (slot >= 0 && slot < cfg.TreatAsBuff.Length)
		{
			return cfg.TreatAsBuff[slot];
		}
		return false;
	}

	private static bool ShouldSkipBuffCast(PlayerController player, SkillState skillState, BotConfig cfg, int slot)
	{
		if (cfg == null || !cfg.EnableBuffMaintenance)
		{
			return IsBuffAlreadyApplied(player, skillState);
		}
		cfg.EnsureArrays();
		if (slot >= 0 && slot < cfg.EnabledBuffSlots.Length && !cfg.EnabledBuffSlots[slot])
		{
			return true;
		}
		float remainingSeconds;
		bool flag = TryGetBuffRemainingSeconds(player, skillState, out remainingSeconds);
		if (IsPermanentBuff(skillState.Config))
		{
			return flag;
		}
		if (!flag)
		{
			return false;
		}
		return remainingSeconds > GetBuffRefreshLeadSeconds(cfg, slot);
	}

	public static bool IsPermanentBuff(SkillConfig cfg)
	{
		if ((Object)(object)cfg == (Object)null)
		{
			return false;
		}
		if (!HasOnlyPermanentEffects(cfg.StatusEffects))
		{
			return HasOnlyPermanentEffects(cfg.SelfStatusEffects);
		}
		return true;
	}

	private static bool HasOnlyPermanentEffects(List<SkillStatus> effects)
	{
		if (effects == null || effects.Count == 0)
		{
			return false;
		}
		for (int i = 0; i < effects.Count; i++)
		{
			SkillStatus val = effects[i];
			if (val != null)
			{
				if (val.DurationLv > 0f)
				{
					return false;
				}
				if (val.Duration <= 0f)
				{
					return false;
				}
			}
		}
		return true;
	}

	private static int GetBuffPriorityBoost(PlayerController player, BotConfig cfg, int slot, SkillState skillState)
	{
		if (cfg == null || skillState == null)
		{
			return 0;
		}
		SkillConfig config = skillState.Config;
		if (!IsManagedBuffSlot(cfg, slot, config))
		{
			return 0;
		}
		float remainingSeconds;
		bool flag = TryGetBuffRemainingSeconds(player, skillState, out remainingSeconds);
		if (IsPermanentBuff(config))
		{
			if (!flag)
			{
				return 220;
			}
			return 0;
		}
		if (!flag)
		{
			return 220;
		}
		float buffRefreshLeadSeconds = GetBuffRefreshLeadSeconds(cfg, slot);
		if (remainingSeconds <= buffRefreshLeadSeconds)
		{
			return 180 + Mathf.Clamp((int)((buffRefreshLeadSeconds - remainingSeconds) * 10f), 0, 40);
		}
		return 0;
	}

	private static bool TryGetBuffRemainingSeconds(PlayerController player, SkillState skillState, out float remainingSeconds)
	{
		remainingSeconds = -1f;
		try
		{
			StatusComponent status = ((Il2CppObjectBase)player).Cast<BaseUnitController>().Status;
			if ((Object)(object)status == (Object)null)
			{
				return false;
			}
			Dictionary<string, StatusEffectState> effectDisplays_C = status.EffectDisplays_C;
			if (effectDisplays_C == null)
			{
				return false;
			}
			SkillConfig config = skillState.Config;
			if ((Object)(object)config == (Object)null)
			{
				return false;
			}
			bool foundAny = false;
			float maxRemaining = 0f;
			CheckEffectDurations(effectDisplays_C, config.StatusEffects, ref foundAny, ref maxRemaining);
			CheckEffectDurations(effectDisplays_C, config.SelfStatusEffects, ref foundAny, ref maxRemaining);
			if (!foundAny)
			{
				return false;
			}
			remainingSeconds = maxRemaining;
			return true;
		}
		catch
		{
			return false;
		}
	}

	private static void CheckEffectDurations(Dictionary<string, StatusEffectState> displays, List<SkillStatus> effects, ref bool foundAny, ref float maxRemaining)
	{
		if (effects == null || effects.Count == 0)
		{
			return;
		}
		for (int i = 0; i < effects.Count; i++)
		{
			SkillStatus val = effects[i];
			if (val == null)
			{
				continue;
			}
			string id = val.Id;
			if (string.IsNullOrEmpty(id) || !displays.ContainsKey(id))
			{
				continue;
			}
			foundAny = true;
			StatusEffectState val2 = displays[id];
			if (val2 != null)
			{
				float duration = val2.Duration;
				if (duration > maxRemaining)
				{
					maxRemaining = duration;
				}
			}
		}
	}

	public static bool TryGetBuffRemainingSecondsForSlot(PlayerController player, int slot, out float remainingSeconds)
	{
		remainingSeconds = -1f;
		try
		{
			if ((Object)(object)player == (Object)null || slot < 0 || slot >= 20)
			{
				return false;
			}
			List<SkillData> assignedSkillList = GetAssignedSkillList(player);
			SkillsComponent skills = ((Il2CppObjectBase)player).Cast<BaseUnitController>().Skills;
			if (assignedSkillList == null || (Object)(object)skills == (Object)null || slot >= assignedSkillList.Count)
			{
				return false;
			}
			SkillData val = assignedSkillList[slot];
			if (val == null || string.IsNullOrEmpty(val.Id))
			{
				return false;
			}
			SkillState anySkill = skills.GetAnySkill(val.Id);
			return anySkill != null && TryGetBuffRemainingSeconds(player, anySkill, out remainingSeconds);
		}
		catch
		{
			return false;
		}
	}

	public static DodgeResult TryAutoDashEvade(PlayerController player, BaseUnitController threatTarget, BotConfig cfg, BotStatus status)
	{
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b2: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			if ((Object)(object)player == (Object)null || (Object)(object)threatTarget == (Object)null || cfg == null || !cfg.EnableAutoDashEvade)
			{
				return DodgeResult.None;
			}
			BaseUnitController val = ((Il2CppObjectBase)player).Cast<BaseUnitController>();
			SkillsComponent skills = val.Skills;
			SkillsComponent skills2 = threatTarget.Skills;
			if ((Object)(object)skills == (Object)null || (Object)(object)skills2 == (Object)null)
			{
				return DodgeResult.None;
			}
			float num = 0f;
			float num2 = 0f;
			bool flag = false;
			try
			{
				num = skills2.CastTime;
				num2 = skills2.CastTimeMax;
				flag = num2 > 0f && num > 0f;
			}
			catch
			{
			}
			if (!flag)
			{
				try
				{
					flag = skills2.IsCasting;
				}
				catch
				{
				}
			}
			if (!flag)
			{
				return DodgeResult.None;
			}
			float num3 = Vector3.Distance(val.Position, threatTarget.Position);
			if (num3 > Mathf.Max(1f, cfg.AutoDashTriggerDistance))
			{
				return DodgeResult.None;
			}
			if (cfg.DodgeCheckAOERadius)
			{
				try
				{
					SkillCast skillCasting = skills2.SkillCasting;
					SkillState val2 = ((skillCasting != null) ? skillCasting.Skill : null);
					if (val2 != null)
					{
						float area = val2.Area;
						float num4 = 0f;
						try
						{
							SkillConfig config = val2.Config;
							num4 = ((config != null) ? config.Range : 0f);
						}
						catch
						{
						}
						float num5 = Mathf.Max(area, num4);
						if (num5 > 0f && num3 > num5 + 2f)
						{
							return DodgeResult.None;
						}
						if (cfg.DodgeSkipAttached)
						{
							try
							{
								SkillConfig config2 = val2.Config;
								if ((Object)(object)config2 != (Object)null && config2.Attached)
								{
									return DodgeResult.None;
								}
							}
							catch
							{
							}
						}
					}
				}
				catch
				{
				}
			}
			float num6 = Mathf.Max(0.05f, cfg.DodgeLeadTime);
			if (num2 > 0f && num > 0f && num > num6)
			{
				return DodgeResult.Pending;
			}
			if (skills.IsCasting || !skills.CanCast((SkillState)null))
			{
				return DodgeResult.Pending;
			}
			List<SkillData> assignedSkillList = GetAssignedSkillList(player);
			if (assignedSkillList != null && assignedSkillList.Count > 0)
			{
				int mana = skills.Mana;
				int num7 = Math.Min(assignedSkillList.Count, 20);
				for (int i = 0; i < num7; i++)
				{
					SkillData val3 = assignedSkillList[i];
					if (val3 == null || string.IsNullOrEmpty(val3.Id))
					{
						continue;
					}
					SkillState anySkill = skills.GetAnySkill(val3.Id);
					if (anySkill != null && !anySkill.IsOnCooldown && anySkill.Cost <= mana)
					{
						SkillConfig config3 = anySkill.Config;
						if (!((Object)(object)config3 == (Object)null) && IsDashLikeSkill(anySkill, config3) && SendDashSkill(player, val, threatTarget, anySkill, i, status))
						{
							return DodgeResult.Executed;
						}
					}
				}
			}
			if (TryFallbackDodgeRoll(val, threatTarget, status))
			{
				return DodgeResult.Executed;
			}
			return DodgeResult.Pending;
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[Combat] TryAutoDashEvade failed: " + ex.Message);
		}
		return DodgeResult.None;
	}

	private static bool TryFallbackDodgeRoll(BaseUnitController self, BaseUnitController threatTarget, BotStatus status)
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Expected O, but got Unknown
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			MoveComponent move = self.Move;
			if ((Object)(object)move == (Object)null || move.DodgeCooldown > 0f)
			{
				return false;
			}
			Vector3 position = self.Position;
			Vector3 val = position - threatTarget.Position;
			val.y = 0f;
			if (((Vector3)(ref val)).sqrMagnitude < 0.01f)
			{
				val = Vector3.right;
			}
			Vector3 normalized = ((Vector3)(ref val)).normalized;
			self.DodgeRoll(position, normalized);
			PlayerController player = GameStateService.Player;
			if ((Object)(object)player != (Object)null)
			{
				PlayerInputDto val2 = new PlayerInputDto();
				val2.DodgeStartPosition = Extensions.CompressV3(position);
				val2.DodgeDirection = Extensions.CompressV3(normalized);
				player.SendInputsToServer(val2);
			}
			if (status != null)
			{
				status.SkillsCastCount++;
			}
			CombatTelemetryService.RecordSent("dodge-roll");
			return true;
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[Combat] Fallback DodgeRoll failed: " + ex.Message);
			return false;
		}
	}

	private static bool IsDashLikeSkill(SkillState state, SkillConfig config)
	{
		string text = null;
		string text2 = null;
		try
		{
			text = ((BaseConfig)config).DisplayName;
		}
		catch
		{
		}
		try
		{
			text2 = ((BaseConfig)config).Id;
		}
		catch
		{
		}
		string text3 = (text + " " + text2).ToLowerInvariant();
		if (!text3.Contains("dash") && !text3.Contains("blink") && !text3.Contains("dodge") && !text3.Contains("evade") && !text3.Contains("roll"))
		{
			return text3.Contains("step");
		}
		return true;
	}

	private static bool SendDashSkill(PlayerController player, BaseUnitController self, BaseUnitController threatTarget, SkillState skillState, int slot, BotStatus status)
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Expected I4, but got Unknown
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Expected I4, but got Unknown
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_0178: Expected O, but got Unknown
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Expected O, but got Unknown
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0126: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0130: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Expected O, but got Unknown
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_014d: Unknown result type (might be due to invalid IL or missing references)
		SkillConfig config = skillState.Config;
		if ((Object)(object)config == (Object)null)
		{
			return false;
		}
		int num = (int)config.CastType;
		int num2 = (int)config.TargetType;
		player.SkillReady = skillState;
		switch (num)
		{
		case 1:
		{
			BaseUnitController val7 = ((num2 == 1 || num2 == 3) ? self : threatTarget);
			if ((Object)(object)val7 == (Object)null)
			{
				player.SkillReady = null;
				return false;
			}
			player.ProcessClickedUnit(val7);
			PlayerInputDto val8 = new PlayerInputDto();
			val8.Click = true;
			val8.UnitId = ((Il2CppObjectBase)val7).Cast<NetworkBehaviour>().ObjectId;
			val8.ClickSkillIndex = slot;
			player.SendInputsToServer(val8);
			player.SkillReady = null;
			break;
		}
		case 2:
		{
			Vector3 val2 = self.Position - threatTarget.Position;
			val2.y = 0f;
			if (((Vector3)(ref val2)).sqrMagnitude < 0.01f)
			{
				val2 = Vector3.right;
			}
			Vector3 normalized = ((Vector3)(ref val2)).normalized;
			Vector3 val3 = Vector3.Cross(Vector3.up, normalized);
			Vector3 val4 = ((Vector3)(ref val3)).normalized * ((Random.value < 0.5f) ? (-1f) : 1f);
			Vector3 val5 = self.Position + normalized * 6f + val4 * 2f;
			player.ProcessClickedPosition(val5);
			PlayerInputDto val6 = new PlayerInputDto();
			val6.Click = true;
			val6.ClickPosition = Extensions.CompressV3(val5);
			val6.ClickSkillIndex = slot;
			player.SendInputsToServer(val6);
			player.SkillReady = null;
			break;
		}
		default:
		{
			PlayerInputDto val = new PlayerInputDto();
			val.ClickSkillIndex = slot;
			player.SendInputsToServer(val);
			player.SkillReady = null;
			break;
		}
		}
		if (status != null)
		{
			status.SkillRequestsSent++;
			status.SkillsCastCount++;
		}
		RecordSkillCastTime(slot);
		CombatTelemetryService.RecordSent($"dash-slot={slot}");
		return true;
	}
}
