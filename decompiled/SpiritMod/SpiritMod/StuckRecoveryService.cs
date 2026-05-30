using System;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes;
using MelonLoader;
using UnityEngine;

namespace SpiritMod;

public static class StuckRecoveryService
{
	public static bool Enabled = true;

	public static float StuckSeconds = 4f;

	public static float CooldownSeconds = 5f;

	public static float MoveThreshold = 1.5f;

	private static Vector3 _lastPosition;

	private static float _stillTimer;

	private static float _cooldownTimer;

	private static bool _hasLastPosition;

	public static void Reset()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		_lastPosition = Vector3.zero;
		_stillTimer = 0f;
		_cooldownTimer = 0f;
		_hasLastPosition = false;
	}

	public static bool Tick(BotContext ctx)
	{
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0096: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Unknown result type (might be due to invalid IL or missing references)
		//IL_0135: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0153: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		//IL_0198: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b7: Unknown result type (might be due to invalid IL or missing references)
		if (!Enabled)
		{
			return false;
		}
		BotState state = ctx.Status.State;
		if (state == BotState.Reviving || state == BotState.Selling || state == BotState.Storing || state == BotState.Disabled)
		{
			return false;
		}
		PlayerController player = ctx.Player;
		if ((Object)(object)player == (Object)null)
		{
			return false;
		}
		Vector3 position;
		try
		{
			position = ((Il2CppObjectBase)player).Cast<BaseUnitController>().Position;
		}
		catch
		{
			return false;
		}
		float deltaTime = ctx.DeltaTime;
		if (_cooldownTimer > 0f)
		{
			_cooldownTimer -= deltaTime;
			_stillTimer = 0f;
			_lastPosition = position;
			return false;
		}
		if (!_hasLastPosition)
		{
			_lastPosition = position;
			_hasLastPosition = true;
			return false;
		}
		float num = Vector3.Distance(position, _lastPosition);
		_lastPosition = position;
		if (num >= MoveThreshold)
		{
			_stillTimer = 0f;
			return false;
		}
		_stillTimer += deltaTime;
		ctx.Status.StuckSecondsObserved = _stillTimer;
		if (_stillTimer < StuckSeconds)
		{
			return false;
		}
		_stillTimer = 0f;
		_cooldownTimer = CooldownSeconds;
		ctx.Status.StuckRecoveries++;
		try
		{
			BotController.ClearTarget();
			ctx.Status.TargetName = string.Empty;
			Vector2 val = Random.insideUnitCircle * 5f;
			Vector3 val2 = position + new Vector3(val.x, 0f, val.y);
			CombatService.ClickPosition(player, val2);
			ctx.Status.LastRecoveryMessage = $"[{DateTime.Now:HH:mm:ss}] Moved to ({val2.x:F0},{val2.z:F0})";
			BotController.TransitionTo(BotState.Idle);
			MelonLogger.Msg($"[StuckRecovery] Triggered after {StuckSeconds:F1}s still — moving to random point");
		}
		catch (Exception ex)
		{
			ctx.Status.LastRecoveryMessage = $"[{DateTime.Now:HH:mm:ss}] Error: {ex.Message}";
			MelonLogger.Warning("[StuckRecovery] Recovery failed: " + ex.Message);
		}
		return true;
	}
}
