using System.Collections.Generic;

namespace SpiritMod.Guards;

public class GuardPipeline
{
	private readonly List<IBotGuard> _guards = new List<IBotGuard>();

	public GuardPipeline Add(IBotGuard guard)
	{
		_guards.Add(guard);
		return this;
	}

	public bool Evaluate(BotContext ctx)
	{
		foreach (IBotGuard guard in _guards)
		{
			if (guard.Evaluate(ctx))
			{
				return true;
			}
		}
		return false;
	}
}
