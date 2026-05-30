using System;
using HarmonyLib;
using Il2Cpp;
using MelonLoader;

namespace SpiritMod;

[HarmonyPatch(typeof(UIManager), "ShowLogin")]
internal static class UIManagerShowLoginPatch
{
	private static void Postfix(UIManager __instance)
	{
		try
		{
			GameCache.UIManager.Update(__instance);
			MelonLogger.Msg("[GameCache] UIManager cached (login screen).");
			if (BotController.Config.EnableAutoLogin)
			{
				AutoLoginService.ServerAutoConnect();
			}
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[Patch] UIManager.ShowLogin postfix error: " + ex.Message);
		}
	}
}
