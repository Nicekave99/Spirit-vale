using System;
using HarmonyLib;
using Il2Cpp;
using Il2CppFishNet.Object;
using Il2CppInterop.Runtime.InteropTypes;
using MelonLoader;
using UnityEngine;

namespace SpiritMod;

[HarmonyPatch(typeof(PlayerController), "CaptureInputs")]
internal static class InputInjector
{
	private static bool _hasPendingAction;

	private static int _pendingUnitId;

	private static int _pendingClickSkillIndex = -1;

	private static Vector3? _pendingClickPosition;

	private static BaseUnitController _pendingTarget;

	public static void QueueClickUnit(BaseUnitController target, int clickSkillIndex = -1)
	{
		_hasPendingAction = true;
		_pendingUnitId = ((Il2CppObjectBase)target).Cast<NetworkBehaviour>().ObjectId;
		_pendingClickSkillIndex = clickSkillIndex;
		_pendingClickPosition = null;
		_pendingTarget = target;
	}

	public static void QueueClickPosition(Vector3 position, int clickSkillIndex)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		_hasPendingAction = true;
		_pendingUnitId = 0;
		_pendingClickSkillIndex = clickSkillIndex;
		_pendingClickPosition = position;
		_pendingTarget = null;
	}

	public static void QueueSkillOnly(int clickSkillIndex)
	{
		_hasPendingAction = true;
		_pendingUnitId = 0;
		_pendingClickSkillIndex = clickSkillIndex;
		_pendingClickPosition = null;
		_pendingTarget = null;
	}

	public static void Clear()
	{
		_hasPendingAction = false;
		_pendingTarget = null;
	}

	private static void Postfix(PlayerController __instance, ref bool __result)
	{
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		if (!_hasPendingAction)
		{
			return;
		}
		try
		{
			_hasPendingAction = false;
			PlayerInputDto inputs = __instance.Inputs;
			inputs.Click = true;
			inputs.UnitId = _pendingUnitId;
			inputs.ClickSkillIndex = _pendingClickSkillIndex;
			if (_pendingClickPosition.HasValue)
			{
				inputs.ClickPosition = Extensions.CompressV3(_pendingClickPosition.Value);
			}
			__instance.Inputs = inputs;
			if ((Object)(object)_pendingTarget != (Object)null)
			{
				__instance.ProcessClickedUnit(_pendingTarget);
				_pendingTarget = null;
			}
			else if (_pendingClickPosition.HasValue)
			{
				__instance.ProcessClickedPosition(_pendingClickPosition.Value);
			}
			__result = true;
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[InputInjector] Postfix error: " + ex.Message);
			_pendingTarget = null;
		}
	}
}
