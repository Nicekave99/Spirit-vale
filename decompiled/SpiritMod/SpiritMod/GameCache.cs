using Il2Cpp;
using Il2CppSystem.Collections.Generic;
using MelonLoader;

namespace SpiritMod;

public static class GameCache
{
	public static readonly CachedRef<PlayerController> PlayerController = new CachedRef<PlayerController>();

	public static readonly CachedRef<List<SkillData>> Skills = new CachedRef<List<SkillData>>();

	public static readonly CachedRef<UIManager> UIManager = new CachedRef<UIManager>();

	public static readonly CachedRef<List<CharacterData>> Characters = new CachedRef<List<CharacterData>>();

	public static void InvalidateAll()
	{
		PlayerController.Invalidate();
		Skills.Invalidate();
		UIManager.Invalidate();
		Characters.Invalidate();
		MelonLogger.Msg("[GameCache] All caches invalidated.");
	}
}
