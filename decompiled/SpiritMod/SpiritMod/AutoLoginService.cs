using System;
using System.Collections;
using Il2Cpp;
using Il2CppSystem.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace SpiritMod;

public static class AutoLoginService
{
	public static readonly string[] ServerNames = new string[6] { "Star", "Sun", "Moon", "Luna", "Comet", "Aurora" };

	private static readonly string[] ServerInstanceIds = new string[6] { "hetzner-eu-1", "hetzner-us-1", "hetzner-sea-1", "ovh-sea-1", "wyze-sa-1", "ovh-aus-1" };

	public static string StatusMessage { get; private set; } = "";

	public static string GetInstanceId(string serverName)
	{
		for (int i = 0; i < ServerNames.Length; i++)
		{
			if (string.Equals(ServerNames[i], serverName, StringComparison.OrdinalIgnoreCase))
			{
				return ServerInstanceIds[i];
			}
		}
		return null;
	}

	public static void CharacterSelection(UIManager uiManager)
	{
		try
		{
			object obj;
			if (uiManager == null)
			{
				obj = null;
			}
			else
			{
				GameObject current = uiManager.Current;
				obj = ((current != null) ? current.GetComponent<UICharacterSelect>() : null);
			}
			UICharacterSelect val = (UICharacterSelect)obj;
			if ((Object)(object)val == (Object)null)
			{
				MelonLogger.Error("[AutoLogin] UICharacterSelect component not found.");
				StatusMessage = "Error: UICharacterSelect not found";
				return;
			}
			string characterName = ConfigService.CharacterName;
			if (string.IsNullOrEmpty(characterName))
			{
				MelonLogger.Warning("[AutoLogin] No character name configured.");
				StatusMessage = "No character name set";
				return;
			}
			CharacterData val2 = FindCharacterByName(characterName);
			if (val2 == null)
			{
				MelonLogger.Error("[AutoLogin] Character '" + characterName + "' not found.");
				StatusMessage = "Character '" + characterName + "' not found";
			}
			else
			{
				val.PlayCharacter(val2);
				MelonLogger.Msg("[AutoLogin] Selected character: " + val2.Name);
				StatusMessage = "Selected '" + val2.Name + "'";
			}
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[AutoLogin] CharacterSelection failed: " + ex.Message);
			StatusMessage = "Error: " + ex.Message;
		}
	}

	private static CharacterData FindCharacterByName(string name)
	{
		if (!GameCache.Characters.IsValid())
		{
			return null;
		}
		List<CharacterData> value = GameCache.Characters.Value;
		for (int i = 0; i < value.Count; i++)
		{
			CharacterData val = value[i];
			if (val != null && string.Equals(val.Name, name, StringComparison.OrdinalIgnoreCase))
			{
				return val;
			}
		}
		return null;
	}

	public static void ServerAutoConnect()
	{
		MelonCoroutines.Start(ServerAutoConnectCoroutine());
	}

	private static IEnumerator ServerAutoConnectCoroutine()
	{
		StatusMessage = "Waiting for server list...";
		MelonLogger.Msg("[AutoLogin] Waiting for server list to populate...");
		UILogin uiLogin = null;
		Dictionary<string, ServerUIEntry> serverMap = null;
		float elapsed = 0f;
		while (elapsed < 10f)
		{
			yield return (object)new WaitForSeconds(0.5f);
			elapsed += 0.5f;
			try
			{
				uiLogin = Object.FindObjectOfType<UILogin>();
				if ((Object)(object)uiLogin == (Object)null)
				{
					MelonLogger.Msg("[AutoLogin] UILogin disappeared, aborting.");
					StatusMessage = "";
					yield break;
				}
				serverMap = uiLogin.serverUIMap;
				if (serverMap != null && serverMap.Count > 0)
				{
					break;
				}
			}
			catch
			{
			}
		}
		if (serverMap == null || serverMap.Count == 0)
		{
			MelonLogger.Warning("[AutoLogin] Server list never populated.");
			StatusMessage = "Server list timeout";
			yield break;
		}
		try
		{
			string autoLoginServerName = BotController.Config.AutoLoginServerName;
			string text = GetInstanceId(autoLoginServerName);
			if (text == null)
			{
				Enumerator<string, ServerUIEntry> enumerator = serverMap.GetEnumerator();
				if (enumerator.MoveNext())
				{
					text = enumerator.Current.Key;
				}
				MelonLogger.Msg($"[AutoLogin] Server '{autoLoginServerName}' unknown, falling back to '{text}'.");
			}
			else
			{
				MelonLogger.Msg($"[AutoLogin] Selecting server '{autoLoginServerName}' (id: {text}).");
			}
			StatusMessage = "Connecting to '" + autoLoginServerName + "'...";
			uiLogin.SetSelected(text);
			uiLogin.Connect();
			MelonLogger.Msg("[AutoLogin] Connect called.");
			StatusMessage = "Connecting...";
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[AutoLogin] Server selection failed: " + ex.Message);
			StatusMessage = "Error: " + ex.Message;
		}
	}
}
