using System;
using MelonLoader;

namespace SpiritMod.Guards;

public class ZoneGuard : IBotGuard
{
	public bool Evaluate(BotContext ctx)
	{
		if (!ctx.Config.EnableAutoRevive)
		{
			return false;
		}
		if (ctx.Status.State == BotState.Reviving)
		{
			return false;
		}
		if (string.IsNullOrEmpty(ctx.Config.FarmingMapName))
		{
			return false;
		}
		if (ctx.Status.ZonePendingTeleport)
		{
			if (!BotController.TryTickSummons(ctx.DeltaTime, "zone-guard"))
			{
				return true;
			}
			MelonLogger.Msg("[Bot] Summons ready, teleporting to '" + ctx.Config.FarmingMapName + "'");
			TeleporterService.WarpToMap(ctx.Config.FarmingMapName);
			ctx.Status.ZoneTeleportCooldown = 10f;
			ctx.Status.ZonePendingTeleport = false;
			BotController.TransitionTo(BotState.Idle);
			ctx.Status.ActionTimer = 3f;
			return true;
		}
		ctx.Status.ZoneTeleportCooldown -= ctx.DeltaTime;
		ctx.Status.ZoneCheckTimer -= ctx.DeltaTime;
		if (ctx.Status.ZoneCheckTimer > 0f)
		{
			return false;
		}
		ctx.Status.ZoneCheckTimer = 3f;
		if (ctx.Status.ZoneTeleportCooldown > 0f)
		{
			return false;
		}
		try
		{
			string currentMapName = TeleporterService.GetCurrentMapName();
			if (currentMapName != null && currentMapName != ctx.Config.FarmingMapName)
			{
				MelonLogger.Msg($"[Bot] Wrong zone detected: '{currentMapName}' — summoning before teleport to '{ctx.Config.FarmingMapName}'");
				BotController.ClearTarget();
				ctx.Status.ZonePendingTeleport = true;
				ctx.Status.SkillTimer = 0f;
				return true;
			}
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[Bot] Zone check failed: " + ex.Message);
		}
		return false;
	}
}
