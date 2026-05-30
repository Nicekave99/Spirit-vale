using System;
using Il2Cpp;
using MelonLoader;
using UnityEngine;

namespace SpiritMod.States;

public class RevivingState : IBotState
{
	public BotState Id => BotState.Reviving;

	public void Enter(BotContext ctx)
	{
		MelonLogger.Msg("[Bot] Entered Reviving state");
	}

	public void Tick(BotContext ctx)
	{
		PlayerController player = ctx.Player;
		if ((Object)(object)player == (Object)null)
		{
			ctx.Status.ReviveTimer -= ctx.DeltaTime;
			if (ctx.Status.ReviveTimer <= 0f)
			{
				ctx.Status.ReviveTimer = 1f;
				MelonLogger.Msg("[Bot] Reviving: waiting for player object...");
			}
		}
		else if (ctx.Status.WaitingForSceneLoad)
		{
			if (!CombatService.IsPlayerDead(player))
			{
				MelonLogger.Msg("[Bot] Player is alive at full HP (ReviveSelf 1.0f)");
				ctx.Status.WaitingForSceneLoad = false;
				ctx.Status.WaitingForFullResources = false;
				ctx.Status.ReviveTimer = ctx.Config.ReviveDelay;
				return;
			}
			ctx.Status.ReviveTimer -= ctx.DeltaTime;
			if (!(ctx.Status.ReviveTimer <= 0f))
			{
				return;
			}
			try
			{
				int num = -1;
				if (!string.IsNullOrEmpty(ctx.Status.FarmingReturnMap))
				{
					num = TeleporterService.GetMapId(ctx.Status.FarmingReturnMap);
					if (num > 0)
					{
						MelonLogger.Msg($"[Bot] ReviveSelf with teleport to '{ctx.Status.FarmingReturnMap}' (ID: {num})");
						ctx.Status.FarmingReturnMap = string.Empty;
					}
				}
				Cheats.ReviveSelf(num);
				MelonLogger.Msg("[Bot] Calling ReviveSelf(1.0f) — player HP is still 0");
			}
			catch (Exception ex)
			{
				MelonLogger.Warning("[Bot] ReviveSelf call failed: " + ex.Message);
			}
			ctx.Status.ReviveTimer = 2f;
		}
		else
		{
			if (!BotController.TryTickSummons(ctx.DeltaTime, "pre-teleport"))
			{
				return;
			}
			ctx.Status.ReviveTimer -= ctx.DeltaTime;
			if (ctx.Status.ReviveTimer > 0f)
			{
				return;
			}
			if (!string.IsNullOrEmpty(ctx.Status.ReviveTargetMap))
			{
				string currentMapName = TeleporterService.GetCurrentMapName();
				if (string.Equals(currentMapName, ctx.Status.ReviveTargetMap, StringComparison.OrdinalIgnoreCase))
				{
					MelonLogger.Msg("[Bot] Arrived on map: " + currentMapName);
				}
				else
				{
					MelonLogger.Warning($"[Bot] Expected map '{ctx.Status.ReviveTargetMap}' but on '{currentMapName}', proceeding anyway");
				}
				ctx.Status.ReviveTargetMap = string.Empty;
			}
			if (!string.IsNullOrEmpty(ctx.Status.FarmingReturnMap))
			{
				MelonLogger.Msg("[Bot] Teleporting back to farming map: " + ctx.Status.FarmingReturnMap);
				ctx.Status.ReviveTargetMap = ctx.Status.FarmingReturnMap;
				TeleporterService.WarpToMap(ctx.Status.FarmingReturnMap);
				ctx.Status.FarmingReturnMap = string.Empty;
				ctx.Status.ReviveTimer = ctx.Config.ReviveDelay;
			}
			else
			{
				MelonLogger.Msg("[Bot] Auto-revive complete, returning to IDLE");
				BotController.TransitionTo(BotState.Idle);
				ctx.Status.ActionTimer = 0.5f;
				ctx.Status.IsPlayerDead = false;
			}
		}
	}

	public void Exit(BotContext ctx)
	{
	}
}
