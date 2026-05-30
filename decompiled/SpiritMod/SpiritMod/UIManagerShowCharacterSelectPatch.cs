using System;
using HarmonyLib;
using Il2Cpp;
using Il2CppSystem.Collections.Generic;
using MelonLoader;

namespace SpiritMod;

[HarmonyPatch(typeof(UIManager), "ShowCharacterSelect")]
internal static class UIManagerShowCharacterSelectPatch
{
	private static void Postfix(UIManager __instance, List<CharacterData> __0)
	{
		try
		{
			GameCache.UIManager.Update(__instance);
			MelonLogger.Msg("[GameCache] UIManager cached.");
			if (__0 != null)
			{
				GameCache.Characters.Update(__0);
				MelonLogger.Msg($"[GameCache] Characters cached ({__0.Count} characters).");
			}
			if (BotController.Config.EnableAutoLogin)
			{
				AutoLoginService.CharacterSelection(__instance);
			}
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[Patch] UIManager.ShowCharacterSelect postfix error: " + ex.Message);
		}
	}
}
