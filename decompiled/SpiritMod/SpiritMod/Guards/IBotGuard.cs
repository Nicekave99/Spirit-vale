namespace SpiritMod.Guards;

public interface IBotGuard
{
	bool Evaluate(BotContext ctx);
}
