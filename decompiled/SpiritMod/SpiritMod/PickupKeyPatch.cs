using HarmonyLib;
using Il2Cpp;

namespace SpiritMod;

[HarmonyPatch(typeof(HotkeyManager), "GetKeyDown")]
internal static class PickupKeyPatch
{
	private static void Postfix(int __0, ref bool __result)
	{
		if (__0 == 47 && BotController._simulatePickup)
		{
			__result = true;
		}
	}
}
