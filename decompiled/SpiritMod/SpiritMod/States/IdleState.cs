using System;
using System.Collections.Generic;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes;
using MelonLoader;
using UnityEngine;

namespace SpiritMod.States;

public class IdleState : IBotState
{
	public static TargetPriorityMode TargetPriority { get; set; }

	public BotState Id => BotState.Idle;

	public void Enter(BotContext ctx)
	{
	}

	public void Tick(BotContext ctx)
	{
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0080: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		ctx.Status.ActionTimer -= ctx.DeltaTime;
		if (ctx.Status.ActionTimer > 0f)
		{
			return;
		}
		ctx.Status.ActionTimer = ctx.Config.ActionInterval;
		if (ctx.Config.EnableAfkLeech)
		{
			return;
		}
		GameStateService.TryScanMonsters();
		List<MonsterInfo> monsters = GameStateService.Monsters;
		if (monsters.Count == 0)
		{
			return;
		}
		PlayerController player = ctx.Player;
		if ((Object)(object)player == (Object)null)
		{
			return;
		}
		try
		{
			Vector3 position = ((Il2CppObjectBase)player).Cast<BaseUnitController>().Position;
			BaseUnitController val = null;
			float num = float.MaxValue;
			float num2 = float.MaxValue;
			string text = null;
			foreach (MonsterInfo item in monsters)
			{
				if (CombatService.IsTargetAlive((BaseUnitController)(object)item.Controller))
				{
					Vector3 val2 = position - item.Position;
					float sqrMagnitude = ((Vector3)(ref val2)).sqrMagnitude;
					CombatService.ReadTargetHealth((BaseUnitController)(object)item.Controller, out var health, out var maxHp);
					float hpPct = ((maxHp > 0) ? ((float)health / (float)maxHp) : 1f);
					float num3 = ScoreTarget(sqrMagnitude, health, hpPct);
					if (num3 < num)
					{
						num = num3;
						num2 = sqrMagnitude;
						val = (BaseUnitController)(object)item.Controller;
						text = item.Name;
					}
				}
			}
			if ((Object)(object)val == (Object)null)
			{
				return;
			}
			if (ctx.Config.EnableSkills)
			{
				List<int> missingSummonSlots = SummonService.GetMissingSummonSlots(player, ctx.Config);
				if (missingSummonSlots.Count > 0)
				{
					if (CombatService.TryCastSkill(player, ctx.Config, ctx.Status))
					{
						MelonLogger.Msg("[Bot] Summoning (missing slots: " + string.Join(",", missingSummonSlots) + ")");
					}
					return;
				}
			}
			CombatService.ClickTarget(player, val);
			BotController.SetTarget(val);
			ctx.Status.TargetName = text ?? "???";
			ctx.Status.LastTargetPriorityMode = TargetPriority.ToString();
			ctx.Status.LastTargetDistance = Mathf.Sqrt(num2);
			ctx.Status.AttackTimer = ctx.Config.AttackInterval;
			BotController.TransitionTo(BotState.Combat);
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[Bot] TickIdle failed: " + ex.Message);
		}
	}

	public void Exit(BotContext ctx)
	{
	}

	private static float ScoreTarget(float sqrDistance, int hp, float hpPct)
	{
		return TargetPriority switch
		{
			TargetPriorityMode.LowestHpPercent => hpPct * 100000f + sqrDistance * 0.001f, 
			TargetPriorityMode.LowestHp => (float)Math.Max(0, hp) * 10f + sqrDistance * 0.001f, 
			TargetPriorityMode.Hybrid => sqrDistance * 0.65f + hpPct * 35f, 
			_ => sqrDistance, 
		};
	}
}
