using Il2Cpp;

namespace SpiritMod;

public sealed class BotContext
{
	public PlayerController Player { get; init; }

	public BotConfig Config { get; init; }

	public BotStatus Status { get; init; }

	public float DeltaTime { get; init; }
}
