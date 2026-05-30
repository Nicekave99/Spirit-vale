using System;
using Il2Cpp;
using MelonLoader;
using UnityEngine;

namespace SpiritMod;

public static class Cheats
{
	public static bool BaseSpeedOverride = false;

	public static float BaseSpeed = 25f;

	private static float _originalBaseSpeed;

	private static bool _baseSpeedSaved;

	private static float _antiIdleTimer;

	private const float AntiIdleInterval = 60f;

	public static void Tick()
	{
		try
		{
			TickAntiIdle();
			PlayerController player = GameStateService.Player;
			if (!((Object)(object)player == (Object)null))
			{
				TickSpeedOverride(player);
			}
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[Cheats] " + ex.Message);
		}
	}

	private static void TickSpeedOverride(PlayerController player)
	{
		MoveComponent move = ((BaseUnitController)player).Move;
		if ((Object)(object)move == (Object)null)
		{
			return;
		}
		if (BaseSpeedOverride)
		{
			if (!_baseSpeedSaved)
			{
				_originalBaseSpeed = move.BaseSpeed;
				_baseSpeedSaved = true;
			}
			move.BaseSpeed = BaseSpeed;
		}
		else if (_baseSpeedSaved)
		{
			move.BaseSpeed = _originalBaseSpeed;
			_baseSpeedSaved = false;
		}
	}

	private static void TickAntiIdle()
	{
		_antiIdleTimer -= Time.deltaTime;
		if (!(_antiIdleTimer > 0f))
		{
			_antiIdleTimer = 60f;
			PlayerController player = GameStateService.Player;
			if (!((Object)(object)player == (Object)null))
			{
				player.idleLastActivityTime = Time.time;
				MelonLogger.Msg("[Cheats] Anti-idle: reset idle timer");
			}
		}
	}

	public static void UnlockAllWaypoints()
	{
		try
		{
			PlayerController player = GameStateService.Player;
			if ((Object)(object)player == (Object)null)
			{
				MelonLogger.Warning("[Cheats] Cannot unlock waypoints: player not found");
				return;
			}
			PlayerSave save = player.Save;
			if ((Object)(object)save == (Object)null)
			{
				MelonLogger.Warning("[Cheats] Cannot unlock waypoints: PlayerSave is null");
				return;
			}
			save.UnlockAllWaypoints_S();
			MelonLogger.Msg("[Cheats] Unlocked all waypoints");
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[Cheats] UnlockAllWaypoints failed: " + ex.Message);
		}
	}

	public static void ReviveSelf(int mapId = -1)
	{
		try
		{
			PlayerController val = GameStateService.Player ?? App.Player;
			if ((Object)(object)val == (Object)null)
			{
				MelonLogger.Warning("[Cheats] ReviveSelf: player not found");
				return;
			}
			val.ReviveSelf(1f, mapId);
			MelonLogger.Msg($"[Cheats] ReviveSelf(1.0f, {mapId}) RPC sent");
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[Cheats] ReviveSelf failed: " + ex.Message);
		}
	}

	public static void WarpHome()
	{
		try
		{
			PlayerController player = GameStateService.Player;
			if ((Object)(object)player == (Object)null)
			{
				MelonLogger.Warning("[Cheats] WarpHome: player not found");
				return;
			}
			player.WarpHome_Rpc();
			MelonLogger.Msg("[Cheats] WarpHome RPC invoked");
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[Cheats] WarpHome failed: " + ex.Message);
		}
	}

	public static void FullHeal()
	{
		try
		{
			PlayerController player = GameStateService.Player;
			if ((Object)(object)player == (Object)null)
			{
				MelonLogger.Warning("[Cheats] FullHeal: player not found");
				return;
			}
			player.RpcWriter___FullHeal___2166136261();
			MelonLogger.Msg("[Cheats] FullHeal RPC invoked");
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[Cheats] FullHeal failed: " + ex.Message);
		}
	}

	public static void InvalidateCache()
	{
		_baseSpeedSaved = false;
		_originalBaseSpeed = 0f;
	}
}
