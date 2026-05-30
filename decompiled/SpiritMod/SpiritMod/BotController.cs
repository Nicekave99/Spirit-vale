using System;
using System.Collections.Generic;
using Il2Cpp;
using MelonLoader;
using SpiritMod.Guards;
using SpiritMod.States;
using UnityEngine;

namespace SpiritMod;

public static class BotController
{
	internal static bool _simulatePickup;

	private static readonly BotConfig _config = new BotConfig();

	private static readonly BotStatus _status = new BotStatus();

	private static BaseUnitController _currentTarget;

	private static readonly GuardPipeline _guards = new GuardPipeline().Add(new DeathGuard()).Add(new ZoneGuard()).Add(new OverweightGuard());

	private static readonly Dictionary<BotState, IBotState> _states = new Dictionary<BotState, IBotState>
	{
		{
			BotState.Idle,
			new IdleState()
		},
		{
			BotState.Combat,
			new CombatState()
		},
		{
			BotState.Looting,
			new LootingState()
		},
		{
			BotState.Reviving,
			new RevivingState()
		},
		{
			BotState.Selling,
			new SellingState()
		},
		{
			BotState.Storing,
			new StoringState()
		}
	};

	private static IBotState _activeState;

	private static BotContext _ctx;

	public static BotConfig Config => _config;

	public static BotStatus Status => _status;

	public static BaseUnitController CurrentTarget => _currentTarget;

	public static bool IsEnabled => _status.State != BotState.Disabled;

	public static void Enable()
	{
		if (_status.State == BotState.Disabled)
		{
			if (GameStateService.Monsters.Count == 0)
			{
				GameStateService.TryScanMonsters();
			}
			_currentTarget = null;
			_status.Reset();
			StuckRecoveryService.Reset();
			TransitionTo(BotState.Idle);
			_status.ActionTimer = 0f;
			MelonLogger.Msg("[Bot] Enabled");
		}
	}

	public static void Disable()
	{
		_simulatePickup = false;
		_currentTarget = null;
		_activeState = null;
		_status.Reset();
		StuckRecoveryService.Reset();
		MelonLogger.Msg("[Bot] Disabled");
	}

	public static void Toggle()
	{
		if (IsEnabled)
		{
			Disable();
		}
		else
		{
			Enable();
		}
	}

	public static void SetTarget(BaseUnitController target)
	{
		_currentTarget = target;
	}

	public static void ClearTarget()
	{
		_currentTarget = null;
	}

	public static void SimulatePickup()
	{
		_simulatePickup = true;
	}

	public static void TransitionTo(BotState newState)
	{
		if (_ctx != null)
		{
			_activeState?.Exit(_ctx);
		}
		_status.State = newState;
		if (_states.TryGetValue(newState, out var value))
		{
			_activeState = value;
			if (_ctx != null)
			{
				_activeState.Enter(_ctx);
			}
		}
		else
		{
			_activeState = null;
		}
	}

	public static bool TryTickSummons(float deltaTime, string context)
	{
		if (!_config.EnableSkills)
		{
			return true;
		}
		PlayerController player = GameStateService.Player;
		if ((Object)(object)player == (Object)null)
		{
			return true;
		}
		if (SummonService.AllSummonsSatisfied(player, _config))
		{
			return true;
		}
		_status.SkillTimer -= deltaTime;
		if (_status.SkillTimer <= 0f)
		{
			_status.SkillTimer = _config.SkillInterval;
			try
			{
				if (CombatService.TryCastSkill(player, _config, _status))
				{
					List<int> missingSummonSlots = SummonService.GetMissingSummonSlots(player, _config);
					MelonLogger.Msg($"[Bot] {context}: summoning (missing slots: {string.Join(",", missingSummonSlots)})");
				}
			}
			catch (Exception ex)
			{
				MelonLogger.Warning("[Bot] " + context + ": summon failed: " + ex.Message);
			}
		}
		return false;
	}

	public static void Tick(float deltaTime)
	{
		if (_status.State != BotState.Disabled)
		{
			_simulatePickup = false;
			_config.EnsureArrays();
			_ctx = new BotContext
			{
				Player = GameStateService.Player,
				Config = _config,
				Status = _status,
				DeltaTime = deltaTime
			};
			if (_guards.Evaluate(_ctx))
			{
				_status.TickBenchmark(deltaTime);
				return;
			}
			if (StuckRecoveryService.Tick(_ctx))
			{
				_status.TickBenchmark(deltaTime);
				return;
			}
			_activeState?.Tick(_ctx);
			_status.TickBenchmark(deltaTime);
		}
	}
}
