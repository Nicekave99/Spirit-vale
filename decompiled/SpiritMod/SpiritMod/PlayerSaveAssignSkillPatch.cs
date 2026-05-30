using System;
using HarmonyLib;
using Il2Cpp;
using Il2CppSystem.Collections.Generic;
using MelonLoader;

namespace SpiritMod;

[HarmonyPatch(typeof(PlayerSave), "AssignSkill")]
internal static class PlayerSaveAssignSkillPatch
{
	private static void Postfix(PlayerSave __instance)
	{
		try
		{
			CharacterData data = __instance.Data;
			object obj;
			if (data == null)
			{
				obj = null;
			}
			else
			{
				SkillSystemData skills = data.Skills;
				obj = ((skills != null) ? skills.Assigned : null);
			}
			List<SkillData> val = (List<SkillData>)obj;
			if (val != null)
			{
				GameCache.Skills.Update(val);
				MelonLogger.Msg("[GameCache] Skills cache refreshed after AssignSkill.");
			}
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[Patch] PlayerSave.AssignSkill postfix error: " + ex.Message);
		}
	}
}
