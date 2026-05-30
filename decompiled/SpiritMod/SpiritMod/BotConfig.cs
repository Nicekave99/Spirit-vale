using System;

namespace SpiritMod;

public class BotConfig
{
	public const int MaxSkillSlots = 20;

	public const int DefaultPriority = 50;

	public const int HealingPriorityBoost = 100;

	public const int DefaultHealThreshold = 90;

	public float ActionInterval = 1f;

	public float AttackInterval = 1.5f;

	public float SearchRange = 100f;

	public bool EnableLooting;

	public float LootDelay = 0.5f;

	public float LootRange = 20f;

	public bool EnableSkills = true;

	public float SkillInterval = 0.1f;

	public bool[] EnabledSkillSlots = CreateDefaultEnabled();

	public int[] SkillPriorities = new int[20];

	public bool[] TreatAsHealing = new bool[20];

	public int[] HealingThresholds = new int[20];

	public bool EnableBuffMaintenance = true;

	public bool[] TreatAsBuff = new bool[20];

	public bool[] EnabledBuffSlots = CreateDefaultEnabled();

	public float[] BuffRefreshLeadSeconds = CreateDefaultBuffRefreshLead();

	public bool EnableAutoDashEvade;

	public float AutoDashTriggerDistance = 8f;

	public float AutoDashCooldown = 2f;

	public float DodgeLeadTime = 0.35f;

	public float DodgeFallbackDelay = 0.5f;

	public bool DodgeSkipAttached = true;

	public bool DodgeCheckAOERadius = true;

	public bool EnableAfkLeech;

	public bool EnableAutoRevive;

	public int FarmingMapIndex;

	public string FarmingMapName = string.Empty;

	public float ReviveDelay = 1f;

	public bool EnableAutoSell;

	public bool EnableAutoStore;

	public bool EnableAutoLogin;

	public string AutoLoginServerName = "";

	private static bool[] CreateDefaultEnabled()
	{
		bool[] array = new bool[20];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = true;
		}
		return array;
	}

	private static float[] CreateDefaultBuffRefreshLead()
	{
		float[] array = new float[20];
		for (int i = 0; i < array.Length; i++)
		{
			array[i] = 2f;
		}
		return array;
	}

	public void EnsureArrays()
	{
		EnsureArray(ref EnabledSkillSlots, defaultValue: true);
		EnsureArray(ref SkillPriorities);
		EnsureArray(ref TreatAsHealing);
		EnsureArray(ref TreatAsBuff);
		EnsureArray(ref HealingThresholds);
		EnsureArray(ref EnabledBuffSlots, defaultValue: true);
		EnsureArray(ref BuffRefreshLeadSeconds, 2f);
	}

	private static void EnsureArray(ref bool[] arr, bool defaultValue = false)
	{
		if (arr != null && arr.Length == 20)
		{
			return;
		}
		bool[] array = new bool[20];
		if (defaultValue)
		{
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = true;
			}
		}
		if (arr != null)
		{
			Array.Copy(arr, array, Math.Min(arr.Length, array.Length));
		}
		arr = array;
	}

	private static void EnsureArray(ref int[] arr)
	{
		if (arr == null || arr.Length != 20)
		{
			int[] array = new int[20];
			if (arr != null)
			{
				Array.Copy(arr, array, Math.Min(arr.Length, array.Length));
			}
			arr = array;
		}
	}

	private static void EnsureArray(ref float[] arr, float defaultValue = 0f)
	{
		if (arr != null && arr.Length == 20)
		{
			return;
		}
		float[] array = new float[20];
		if (defaultValue != 0f)
		{
			for (int i = 0; i < array.Length; i++)
			{
				array[i] = defaultValue;
			}
		}
		if (arr != null)
		{
			Array.Copy(arr, array, Math.Min(arr.Length, array.Length));
		}
		arr = array;
	}
}
