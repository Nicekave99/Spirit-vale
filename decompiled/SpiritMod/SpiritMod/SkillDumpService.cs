using System;
using System.IO;
using System.Reflection;
using System.Text;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppSystem.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace SpiritMod;

public static class SkillDumpService
{
	private const string Separator = ",";

	public static string DumpEquippedSkills()
	{
		//IL_045f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0469: Expected I4, but got Unknown
		//IL_047b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0485: Expected I4, but got Unknown
		//IL_0497: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a1: Expected I4, but got Unknown
		//IL_04b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_04bd: Expected I4, but got Unknown
		try
		{
			PlayerController player = GameStateService.Player;
			if ((Object)(object)player == (Object)null)
			{
				return "Error: No player found";
			}
			BaseUnitController val = ((Il2CppObjectBase)player).Cast<BaseUnitController>();
			SkillsComponent skills = val.Skills;
			if ((Object)(object)skills == (Object)null)
			{
				return "Error: Skills component null";
			}
			StatusComponent status = val.Status;
			Dictionary<string, StatusEffectState> displays = ((status != null) ? status.EffectDisplays_C : null);
			List<SkillData> assignedSkillList = CombatService.GetAssignedSkillList(player);
			if (assignedSkillList == null || assignedSkillList.Count == 0)
			{
				return "Error: No assigned skills";
			}
			StringBuilder stringBuilder = new StringBuilder();
			stringBuilder.AppendLine(string.Join(",", "Slot", "SkillId", "DisplayName", "Level", "SS_Cooldown", "SS_Cost", "SS_CastTime", "SS_Duration", "SS_Delay", "SS_Area", "SS_Hits", "SS_Autocast", "SS_IsOnCooldown", "SS_IsHealing", "SS_IsDamage", "SC_CastType", "SC_TargetType", "SC_DamageType", "SC_Element", "SC_Range", "SC_Bond", "SC_Attached", "SC_Teleport", "SC_Piercing", "SC_TriggerHit", "SC_TriggerAutocast", "SC_Hybrid", "SC_MaxLv", "Mod_IsBuff", "Mod_IsSummon", "Mod_IsBond", "Mod_IsMount", "Mod_IsPermanent", "StatusEffects", "SelfStatusEffects", "LiveEffects", "USER_IsBuff", "USER_IsPermanent", "USER_Notes"));
			int num = Math.Min(assignedSkillList.Count, 20);
			for (int i = 0; i < num; i++)
			{
				SkillData val2 = assignedSkillList[i];
				if (val2 == null || string.IsNullOrEmpty(val2.Id))
				{
					continue;
				}
				string id = val2.Id;
				SkillState val3 = null;
				try
				{
					val3 = skills.GetAnySkill(id);
				}
				catch
				{
				}
				SkillConfig val4 = null;
				try
				{
					val4 = ((val3 != null) ? val3.Config : null);
				}
				catch
				{
				}
				string s = "";
				try
				{
					s = ((val4 != null) ? ((BaseConfig)val4).DisplayName : null) ?? "";
				}
				catch
				{
				}
				stringBuilder.Append(i);
				stringBuilder.Append(",");
				stringBuilder.Append(Esc(id));
				stringBuilder.Append(",");
				stringBuilder.Append(Esc(s));
				stringBuilder.Append(",");
				stringBuilder.Append((val3 != null) ? val3.Level : val2.Level);
				stringBuilder.Append(",");
				if (val3 != null)
				{
					stringBuilder.Append(val3.Cooldown);
					stringBuilder.Append(",");
					stringBuilder.Append(val3.Cost);
					stringBuilder.Append(",");
					stringBuilder.Append(val3.CastTime);
					stringBuilder.Append(",");
					stringBuilder.Append(val3.Duration);
					stringBuilder.Append(",");
					stringBuilder.Append(val3.Delay);
					stringBuilder.Append(",");
					stringBuilder.Append(val3.Area);
					stringBuilder.Append(",");
					stringBuilder.Append(val3.Hits);
					stringBuilder.Append(",");
					stringBuilder.Append(val3.Autocast);
					stringBuilder.Append(",");
					stringBuilder.Append(val3.IsOnCooldown);
					stringBuilder.Append(",");
					stringBuilder.Append(val3.IsHealing);
					stringBuilder.Append(",");
					stringBuilder.Append(val3.IsDamage);
					stringBuilder.Append(",");
				}
				else
				{
					for (int j = 0; j < 11; j++)
					{
						stringBuilder.Append(",");
					}
				}
				if ((Object)(object)val4 != (Object)null)
				{
					stringBuilder.Append((int)val4.CastType);
					stringBuilder.Append(",");
					stringBuilder.Append((int)val4.TargetType);
					stringBuilder.Append(",");
					stringBuilder.Append((int)val4.DamageType);
					stringBuilder.Append(",");
					stringBuilder.Append((int)val4.Element);
					stringBuilder.Append(",");
					stringBuilder.Append(val4.Range);
					stringBuilder.Append(",");
					stringBuilder.Append(val4.Bond);
					stringBuilder.Append(",");
					stringBuilder.Append(val4.Attached);
					stringBuilder.Append(",");
					stringBuilder.Append(val4.Teleport);
					stringBuilder.Append(",");
					stringBuilder.Append(val4.Piercing);
					stringBuilder.Append(",");
					stringBuilder.Append(val4.TriggerHit);
					stringBuilder.Append(",");
					stringBuilder.Append(val4.TriggerAutocast);
					stringBuilder.Append(",");
					stringBuilder.Append(val4.Hybrid);
					stringBuilder.Append(",");
					stringBuilder.Append(((BaseSkillConfig)val4).MaxLv);
					stringBuilder.Append(",");
				}
				else
				{
					for (int k = 0; k < 13; k++)
					{
						stringBuilder.Append(",");
					}
				}
				stringBuilder.Append((Object)(object)val4 != (Object)null && CombatService.IsBuffSkill(val4));
				stringBuilder.Append(",");
				stringBuilder.Append((Object)(object)val4 != (Object)null && CombatService.IsSummonSkill(val4));
				stringBuilder.Append(",");
				stringBuilder.Append((Object)(object)val4 != (Object)null && CombatService.IsBondSkill(val4));
				stringBuilder.Append(",");
				stringBuilder.Append((Object)(object)val4 != (Object)null && CombatService.IsMountSkill(val4));
				stringBuilder.Append(",");
				stringBuilder.Append((Object)(object)val4 != (Object)null && CombatService.IsPermanentBuff(val4));
				stringBuilder.Append(",");
				stringBuilder.Append(Esc(FormatStatusList((val4 != null) ? val4.StatusEffects : null, (val3 == null) ? 1 : val3.Level)));
				stringBuilder.Append(",");
				stringBuilder.Append(Esc(FormatStatusList((val4 != null) ? val4.SelfStatusEffects : null, (val3 == null) ? 1 : val3.Level)));
				stringBuilder.Append(",");
				stringBuilder.Append(Esc(FormatLiveEffects(displays, val4)));
				stringBuilder.Append(",");
				stringBuilder.Append(",");
				stringBuilder.Append(",");
				stringBuilder.AppendLine();
			}
			string text = Path.Combine(Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? ".", "skill_dump.csv");
			File.WriteAllText(text, stringBuilder.ToString());
			MelonLogger.Msg("[SkillDump] Wrote " + text);
			return text;
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[SkillDump] Failed: " + ex.Message);
			return "Error: " + ex.Message;
		}
	}

	private static string FormatStatusList(List<SkillStatus> list, int level)
	{
		if (list == null || list.Count == 0)
		{
			return "";
		}
		StringBuilder stringBuilder = new StringBuilder();
		for (int i = 0; i < list.Count; i++)
		{
			SkillStatus val = list[i];
			if (val != null)
			{
				if (stringBuilder.Length > 0)
				{
					stringBuilder.Append(" | ");
				}
				float value = val.Duration + val.DurationLv * (float)level;
				float value2 = val.Chance + val.ChanceLv * (float)level;
				StringBuilder stringBuilder2 = stringBuilder;
				StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(43, 10, stringBuilder2);
				handler.AppendFormatted(val.Id);
				handler.AppendLiteral("(dur=");
				handler.AppendFormatted(val.Duration);
				handler.AppendLiteral("+");
				handler.AppendFormatted(val.DurationLv);
				handler.AppendLiteral("/lv=");
				handler.AppendFormatted(value, "F1");
				handler.AppendLiteral(" ");
				handler.AppendLiteral("chance=");
				handler.AppendFormatted(val.Chance);
				handler.AppendLiteral("+");
				handler.AppendFormatted(val.ChanceLv);
				handler.AppendLiteral("/lv=");
				handler.AppendFormatted(value2, "F1");
				handler.AppendLiteral(" ");
				handler.AppendLiteral("stacks=");
				handler.AppendFormatted(val.Stacks);
				handler.AppendLiteral("+");
				handler.AppendFormatted(val.StacksLv);
				handler.AppendLiteral("/lv ");
				handler.AppendLiteral("fixed=");
				handler.AppendFormatted(val.FixedDuration);
				handler.AppendLiteral(")");
				stringBuilder2.Append(ref handler);
			}
		}
		return stringBuilder.ToString();
	}

	private static string FormatLiveEffects(Dictionary<string, StatusEffectState> displays, SkillConfig cfg)
	{
		if (displays == null || (Object)(object)cfg == (Object)null)
		{
			return "";
		}
		StringBuilder sb = new StringBuilder();
		try
		{
			Check(cfg.StatusEffects, "SE");
		}
		catch
		{
		}
		try
		{
			Check(cfg.SelfStatusEffects, "Self");
		}
		catch
		{
		}
		return sb.ToString();
		void Check(List<SkillStatus> list, string tag)
		{
			if (list != null)
			{
				for (int i = 0; i < list.Count; i++)
				{
					SkillStatus val = list[i];
					if (val != null && !string.IsNullOrEmpty(val.Id) && displays.ContainsKey(val.Id))
					{
						StatusEffectState val2 = displays[val.Id];
						if (val2 != null)
						{
							if (sb.Length > 0)
							{
								sb.Append(" | ");
							}
							StringBuilder stringBuilder = sb;
							StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(26, 5, stringBuilder);
							handler.AppendFormatted(tag);
							handler.AppendLiteral(":");
							handler.AppendFormatted(val.Id);
							handler.AppendLiteral("(dur=");
							handler.AppendFormatted(val2.Duration, "F2");
							handler.AppendLiteral(" stacks=");
							handler.AppendFormatted(val2.Stacks);
							handler.AppendLiteral(" stackable=");
							handler.AppendFormatted(val2.Stackable);
							handler.AppendLiteral(")");
							stringBuilder.Append(ref handler);
						}
					}
				}
			}
		}
	}

	private static string Esc(string s)
	{
		if (string.IsNullOrEmpty(s))
		{
			return "";
		}
		if (s.Contains(",") || s.Contains("\"") || s.Contains("\n"))
		{
			return "\"" + s.Replace("\"", "\"\"") + "\"";
		}
		return s;
	}
}
