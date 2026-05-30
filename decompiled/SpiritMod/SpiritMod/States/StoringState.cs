using System;
using MelonLoader;

namespace SpiritMod.States;

public class StoringState : IBotState
{
	public BotState Id => BotState.Storing;

	public void Enter(BotContext ctx)
	{
	}

	public void Tick(BotContext ctx)
	{
		try
		{
			int num = StorageService.StoreFilteredItems();
			ctx.Status.StoreCount += num;
			if (num > 0)
			{
				MelonLogger.Msg($"[Bot] Stored {num} item stacks");
			}
			else
			{
				MelonLogger.Msg("[Bot] No items to store");
			}
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[Bot] TickStoring failed: " + ex.Message);
		}
		ctx.Status.StoreCooldown = 5f;
		BotController.TransitionTo(BotState.Idle);
		ctx.Status.ActionTimer = 0.5f;
	}

	public void Exit(BotContext ctx)
	{
	}
}
