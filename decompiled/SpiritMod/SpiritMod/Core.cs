using MelonLoader;
using UnityEngine;

namespace SpiritMod;

public class Core : MelonMod
{
	public const string Version = "2.1.0";

	public override void OnInitializeMelon()
	{
		((MelonBase)this).LoggerInstance.Msg("Initialized.");
		LootFilterService.Load();
	}

	public override void OnUpdate()
	{
		HandleKeybinds();
		Cheats.Tick();
		float deltaTime = Time.deltaTime;
		BotController.Tick(deltaTime);
		LootFilterService.TickAutosave(deltaTime);
		MonsterEspService.Tick(deltaTime);
		LootEspService.Tick(deltaTime);
		WorldMapOverlayService.Tick(deltaTime);
	}

	public override void OnGUI()
	{
		ModUI.Draw();
		MonsterEspService.Draw();
		LootEspService.Draw();
		WorldMapOverlayService.Draw();
	}

	public override void OnSceneWasInitialized(int buildIndex, string sceneName)
	{
		Cheats.InvalidateCache();
		GameStateService.InvalidateAll();
		GameCache.InvalidateAll();
		((MelonBase)this).LoggerInstance.Msg("Scene loaded: " + sceneName);
	}

	private void HandleKeybinds()
	{
		if (Input.GetKeyDown((KeyCode)277))
		{
			BotController.Toggle();
			((MelonBase)this).LoggerInstance.Msg("Bot: " + (BotController.IsEnabled ? "ENABLED" : "DISABLED"));
		}
		if (Input.GetKeyDown((KeyCode)9))
		{
			ModUI.Toggle();
			((MelonBase)this).LoggerInstance.Msg("Menu: " + (ModUI.Visible ? "VISIBLE" : "HIDDEN"));
		}
	}
}
