using System;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes;
using MelonLoader;
using UnityEngine;

namespace SpiritMod.States;

public class CombatState : IBotState
{
	private float _dashEvadeCooldownTimer;

	private float _fallbackCastStartTime;

	private bool _fallbackCastTracking;

	private float _safetyReClickTimer;

	public BotState Id => BotState.Combat;

	public void Enter(BotContext ctx)
	{
		_dashEvadeCooldownTimer = 0f;
		_fallbackCastStartTime = 0f;
		_fallbackCastTracking = false;
		_safetyReClickTimer = 0f;
	}

	public void Tick(BotContext ctx)
	{
		BaseUnitController currentTarget = BotController.CurrentTarget;
		if (!CombatService.IsTargetAlive(currentTarget))
		{
			ctx.Status.KillCount++;
			BotController.ClearTarget();
			ctx.Status.TargetName = string.Empty;
			ctx.Status.TargetHealth = 0;
			ctx.Status.TargetMaxHp = 0;
			if (ctx.Config.EnableLooting)
			{
				BotController.TransitionTo(BotState.Looting);
				ctx.Status.LootTimer = 0f;
				ctx.Status.LootPhaseTimer = 0f;
			}
			else
			{
				BotController.TransitionTo(BotState.Idle);
				ctx.Status.ActionTimer = 0.2f;
			}
			return;
		}
		CombatService.ReadTargetHealth(currentTarget, out ctx.Status.TargetHealth, out ctx.Status.TargetMaxHp);
		PlayerController player = ctx.Player;
		if ((Object)(object)player == (Object)null)
		{
			return;
		}
		try
		{
			CombatService.ReadTargetHealth(((Il2CppObjectBase)player).Cast<BaseUnitController>(), out ctx.Status.PlayerHealth, out ctx.Status.PlayerMaxHp);
			ctx.Status.PlayerHPNorm = CombatService.GetPlayerHPNormalised(player);
		}
		catch
		{
		}
		TryAutoDashEvade(ctx, player, currentTarget);
		if (ctx.Config.EnableSkills)
		{
			ctx.Status.SkillTimer -= ctx.DeltaTime;
			if (ctx.Status.SkillTimer <= 0f)
			{
				ctx.Status.SkillTimer = ctx.Config.SkillInterval;
				try
				{
					ctx.Status.SkillAttempts++;
					CombatService.TryCastSkill(player, ctx.Config, ctx.Status);
				}
				catch (Exception ex)
				{
					MelonLogger.Warning("[Bot] TryCastSkill error: " + ex.Message);
				}
			}
		}
		ctx.Status.AttackTimer -= ctx.DeltaTime;
		if (ctx.Status.AttackTimer > 0f)
		{
			return;
		}
		ctx.Status.AttackTimer = ctx.Config.AttackInterval;
		try
		{
			ctx.Status.AttackAttempts++;
			_safetyReClickTimer -= ctx.Config.AttackInterval;
			if (!CombatService.IsAlreadyEngaged(player, currentTarget) || _safetyReClickTimer <= 0f)
			{
				CombatService.ClickTarget(player, currentTarget);
				ctx.Status.AttackRequestsSent++;
				_safetyReClickTimer = 10f;
			}
		}
		catch (Exception ex2)
		{
			MelonLogger.Warning("[Bot] Re-click failed: " + ex2.Message);
		}
	}

	public void Exit(BotContext ctx)
	{
		_dashEvadeCooldownTimer = 0f;
		_fallbackCastTracking = false;
		_safetyReClickTimer = 0f;
	}

	private void TryAutoDashEvade(BotContext ctx, PlayerController player, BaseUnitController currentTarget)
	{
		if (ctx?.Config == null || !ctx.Config.EnableAutoDashEvade)
		{
			return;
		}
		_dashEvadeCooldownTimer -= ctx.DeltaTime;
		if (_dashEvadeCooldownTimer > 0f)
		{
			return;
		}
		bool flag = false;
		try
		{
			SkillsComponent val = ((currentTarget != null) ? currentTarget.Skills : null);
			if ((Object)(object)val != (Object)null)
			{
				float castTime = val.CastTime;
				flag = (val.CastTimeMax > 0f && castTime > 0f) || val.IsCasting;
			}
		}
		catch
		{
		}
		if (!flag)
		{
			_fallbackCastTracking = false;
			return;
		}
		if (!_fallbackCastTracking)
		{
			_fallbackCastTracking = true;
			_fallbackCastStartTime = Time.time;
		}
		_ = Time.time - _fallbackCastStartTime;
		Mathf.Max(0.1f, ctx.Config.DodgeFallbackDelay);
		switch (CombatService.TryAutoDashEvade(player, currentTarget, ctx.Config, ctx.Status))
		{
		case CombatService.DodgeResult.Executed:
			_dashEvadeCooldownTimer = Mathf.Max(0.5f, ctx.Config.AutoDashCooldown);
			_fallbackCastTracking = false;
			break;
		case CombatService.DodgeResult.None:
		case CombatService.DodgeResult.Pending:
			break;
		}
	}
}
