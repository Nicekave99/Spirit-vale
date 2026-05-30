using System;
using System.Collections.Generic;
using System.IO;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes;
using MelonLoader;
using UnityEngine;

namespace SpiritMod.States;

public class LootingState : IBotState
{
	private static readonly RollingLog _lootLog = new RollingLog(Path.Combine("UserData", "SpiritMod"), "lootlog.txt", "Bot", 524288L);

	public BotState Id => BotState.Looting;

	public void Enter(BotContext ctx)
	{
	}

	public void Tick(BotContext ctx)
	{
		ctx.Status.LootPhaseTimer += ctx.DeltaTime;
		if (ctx.Status.LootPhaseTimer > 3f)
		{
			BotController.TransitionTo(BotState.Idle);
			ctx.Status.ActionTimer = 0.2f;
			return;
		}
		ctx.Status.LootTimer -= ctx.DeltaTime;
		if (ctx.Status.LootTimer > 0f)
		{
			return;
		}
		BaseUnitController playerCombatTarget = GameStateService.GetPlayerCombatTarget();
		if ((Object)(object)playerCombatTarget != (Object)null)
		{
			PlayerController player = ctx.Player;
			if (!((Object)(object)player != (Object)null))
			{
				return;
			}
			try
			{
				string text = playerCombatTarget.DisplayName ?? "???";
				CombatService.ClickTarget(player, playerCombatTarget);
				BotController.SetTarget(playerCombatTarget);
				ctx.Status.TargetName = text;
				ctx.Status.AttackTimer = ctx.Config.AttackInterval;
				BotController.TransitionTo(BotState.Combat);
				MelonLogger.Msg("[Bot] Aggroed during looting → COMBAT: \"" + text + "\"");
				return;
			}
			catch (Exception ex)
			{
				MelonLogger.Warning("[Bot] Aggro handling failed: " + ex.Message);
				return;
			}
		}
		ctx.Status.LootTimer = ctx.Config.LootDelay;
		GameStateService.TryScanLoot();
		List<LootInfo> loot = GameStateService.Loot;
		if (loot.Count == 0)
		{
			BotController.TransitionTo(BotState.Idle);
			ctx.Status.ActionTimer = 0.2f;
			return;
		}
		PlayerController player2 = ctx.Player;
		if ((Object)(object)player2 == (Object)null)
		{
			return;
		}
		try
		{
			PickupClosestLoot(ctx, player2, loot);
		}
		catch (Exception ex2)
		{
			MelonLogger.Warning("[Bot] TickLooting failed: " + ex2.Message);
		}
	}

	public void Exit(BotContext ctx)
	{
	}

	private void PickupClosestLoot(BotContext ctx, PlayerController player, List<LootInfo> loot)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		Vector3 position = ((Il2CppObjectBase)player).Cast<BaseUnitController>().Position;
		LootDrop val = null;
		float num = ctx.Config.LootRange * ctx.Config.LootRange;
		string itemName = null;
		int rarity = 0;
		Vector3 position2 = default(Vector3);
		foreach (LootInfo item in loot)
		{
			if (!((Object)(object)item.Drop == (Object)null))
			{
				Vector3 val2 = position - item.Position;
				float sqrMagnitude = ((Vector3)(ref val2)).sqrMagnitude;
				if (sqrMagnitude < num)
				{
					num = sqrMagnitude;
					val = item.Drop;
					itemName = item.Name;
					rarity = item.Rarity;
					position2 = item.Position;
				}
			}
		}
		if ((Object)(object)val == (Object)null)
		{
			BotController.TransitionTo(BotState.Idle);
			ctx.Status.ActionTimer = 0.2f;
		}
		else if (Mathf.Sqrt(num) < 5f)
		{
			BotController.SimulatePickup();
			ctx.Status.LootCount++;
			_lootLog.Append("LOOTED", itemName, 1, "Drop", rarity);
		}
		else
		{
			CombatService.ClickPosition(player, position2);
		}
	}
}
