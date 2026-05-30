using System;
using MelonLoader;

namespace SpiritMod.States;

public class SellingState : IBotState
{
	public BotState Id => BotState.Selling;

	public void Enter(BotContext ctx)
	{
	}

	public void Tick(BotContext ctx)
	{
		try
		{
			int num = MerchantService.SellFilteredItems();
			ctx.Status.SellCount += num;
			if (num > 0)
			{
				MelonLogger.Msg($"[Bot] Sold {num} item stacks");
			}
			else
			{
				MelonLogger.Msg("[Bot] No items to sell");
			}
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[Bot] TickSelling failed: " + ex.Message);
		}
		ctx.Status.SellCooldown = 5f;
		BotController.TransitionTo(BotState.Idle);
		ctx.Status.ActionTimer = 0.5f;
	}

	public void Exit(BotContext ctx)
	{
	}
}
