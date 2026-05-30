using System;
using System.Collections.Generic;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes.Arrays;
using MelonLoader;
using UnityEngine;

namespace SpiritMod;

public static class GameStateService
{
	private static List<MonsterInfo> _monsters = new List<MonsterInfo>();

	private static List<LootInfo> _loot = new List<LootInfo>();

	public static PlayerController Player
	{
		get
		{
			try
			{
				if (GameCache.PlayerController.IsValid())
				{
					return GameCache.PlayerController.Value;
				}
				Game game = App.Game;
				return (game != null) ? game.Player : null;
			}
			catch
			{
				return null;
			}
		}
	}

	public static List<MonsterInfo> Monsters => _monsters;

	public static List<LootInfo> Loot => _loot;

	public static void TryScanMonsters()
	{
		//IL_0091: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		_monsters.Clear();
		try
		{
			Il2CppArrayBase<MonsterController> val = Object.FindObjectsOfType<MonsterController>();
			if (val == null)
			{
				return;
			}
			for (int i = 0; i < val.Length; i++)
			{
				MonsterController val2 = val[i];
				if ((Object)(object)val2 == (Object)null)
				{
					continue;
				}
				SummoningComponent summoning = ((BaseUnitController)val2).Summoning;
				if (!((Object)(object)summoning != (Object)null) || !((Object)(object)summoning.Summoner != (Object)null))
				{
					HealthComponent health = ((BaseUnitController)val2).Health;
					if (!((Object)(object)health == (Object)null) && health.IsAlive)
					{
						_monsters.Add(new MonsterInfo
						{
							Controller = val2,
							Name = (((BaseUnitController)val2).DisplayName ?? "???"),
							Position = ((BaseUnitController)val2).Position
						});
					}
				}
			}
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[GameState] TryScanMonsters failed: " + ex.Message);
		}
	}

	public static void TryScanLoot(bool recordCatalog = true)
	{
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Expected I4, but got Unknown
		_loot.Clear();
		try
		{
			Il2CppArrayBase<LootDrop> val = Object.FindObjectsOfType<LootDrop>();
			if (val == null)
			{
				return;
			}
			for (int i = 0; i < val.Length; i++)
			{
				LootDrop val2 = val[i];
				if (!((Object)(object)val2 == (Object)null))
				{
					int rarity = 0;
					try
					{
						rarity = (int)val2.Dto.Value.Rarity;
					}
					catch
					{
					}
					string name = val2.DisplayName ?? "loot";
					_loot.Add(new LootInfo
					{
						Drop = val2,
						Name = name,
						Position = ((Component)val2).transform.position,
						Rarity = rarity
					});
					if (recordCatalog)
					{
						LootFilterService.RecordItem(name, rarity);
					}
				}
			}
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[GameState] TryScanLoot failed: " + ex.Message);
		}
	}

	public static BaseUnitController GetPlayerCombatTarget()
	{
		PlayerController player = Player;
		if ((Object)(object)player == (Object)null)
		{
			return null;
		}
		try
		{
			CombatComponent combat = ((BaseUnitController)player).Combat;
			return (combat != null) ? combat.Target : null;
		}
		catch
		{
			return null;
		}
	}

	public static void InvalidateAll()
	{
		_monsters.Clear();
		_loot.Clear();
	}
}
