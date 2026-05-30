namespace SpiritMod.States;

public interface IBotState
{
	BotState Id { get; }

	void Enter(BotContext ctx);

	void Tick(BotContext ctx);

	void Exit(BotContext ctx);
}
