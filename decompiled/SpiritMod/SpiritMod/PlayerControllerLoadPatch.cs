using System;
using HarmonyLib;
using Il2Cpp;
using Il2CppSystem.Collections.Generic;
using MelonLoader;

namespace SpiritMod;

[HarmonyPatch(typeof(PlayerController), "Load")]
internal static class PlayerControllerLoadPatch
{
	private static void Postfix(PlayerController __instance, CharacterUpdateType __1)
	{
		try
		{
			if (GameCache.PlayerController.IsValid())
			{
				return;
			}
			GameCache.PlayerController.Update(__instance);
			MelonLogger.Msg("[GameCache] PlayerController cached.");
			PlayerSave save = __instance.Save;
			object obj;
			if (save == null)
			{
				obj = null;
			}
			else
			{
				CharacterData data = save.Data;
				if (data == null)
				{
					obj = null;
				}
				else
				{
					SkillSystemData skills = data.Skills;
					obj = ((skills != null) ? skills.Assigned : null);
				}
			}
			List<SkillData> val = (List<SkillData>)obj;
			if (val != null)
			{
				GameCache.Skills.Update(val);
				MelonLogger.Msg($"[GameCache] Skills cached ({val.Count} slots).");
			}
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[Patch] PlayerController.Load postfix error: " + ex.Message);
		}
	}
}
