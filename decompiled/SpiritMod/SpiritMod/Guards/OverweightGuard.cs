using Il2Cpp;
using MelonLoader;
using UnityEngine;

namespace SpiritMod.Guards;

public class OverweightGuard : IBotGuard
{
	public bool Evaluate(BotContext ctx)
	{
		if (ctx.Status.State == BotState.Reviving)
		{
			return false;
		}
		if (ctx.Config.EnableAutoStore && ctx.Status.State != BotState.Storing && ctx.Status.State != BotState.Selling && EvaluateStore(ctx))
		{
			return true;
		}
		if (ctx.Config.EnableAutoSell && ctx.Status.State != BotState.Selling && ctx.Status.State != BotState.Storing && EvaluateSell(ctx))
		{
			return true;
		}
		return false;
	}

	private static bool EvaluateStore(BotContext ctx)
	{
		ctx.Status.StoreCooldown -= ctx.DeltaTime;
		ctx.Status.StorePeriodicTimer -= ctx.DeltaTime;
		if (ctx.Status.StoreCooldown > 0f)
		{
			return false;
		}
		bool flag = false;
		string text = null;
		try
		{
			PlayerController player = ctx.Player;
			if ((Object)(object)player != (Object)null && Formula.IsOverweight(player))
			{
				flag = true;
				text = "overweight";
			}
		}
		catch
		{
		}
		if (!flag && ctx.Status.StorePeriodicTimer <= 0f)
		{
			flag = true;
			text = $"periodic ({30f}s)";
			ctx.Status.StorePeriodicTimer = 30f;
		}
		if (flag)
		{
			MelonLogger.Msg("[Bot] Auto-store triggered (" + text + ") → STORING");
			BotController.ClearTarget();
			BotController.TransitionTo(BotState.Storing);
			return true;
		}
		return false;
	}

	private static bool EvaluateSell(BotContext ctx)
	{
		ctx.Status.SellCooldown -= ctx.DeltaTime;
		ctx.Status.SellPeriodicTimer -= ctx.DeltaTime;
		if (ctx.Status.SellCooldown > 0f)
		{
			return false;
		}
		bool flag = false;
		string text = null;
		try
		{
			PlayerController player = ctx.Player;
			if ((Object)(object)player != (Object)null && Formula.IsOverweight(player))
			{
				flag = true;
				text = "overweight";
			}
		}
		catch
		{
		}
		if (!flag && ctx.Status.SellPeriodicTimer <= 0f)
		{
			flag = true;
			text = $"periodic ({60f}s)";
			ctx.Status.SellPeriodicTimer = 60f;
		}
		if (flag)
		{
			MelonLogger.Msg("[Bot] Auto-sell triggered (" + text + ") → SELLING");
			BotController.ClearTarget();
			BotController.TransitionTo(BotState.Selling);
			return true;
		}
		return false;
	}
}
