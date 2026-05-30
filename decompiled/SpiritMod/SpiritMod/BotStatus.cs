namespace SpiritMod;

public class BotStatus
{
	public BotState State;

	public string TargetName = string.Empty;

	public int TargetHealth;

	public int TargetMaxHp;

	public int PlayerHealth;

	public int PlayerMaxHp;

	public float PlayerHPNorm = 1f;

	public int KillCount;

	public int LootCount;

	public int SkillsCastCount;

	public int SellCount;

	public float ActionTimer;

	public float AttackTimer;

	public float SkillTimer;

	public float LootTimer;

	public float LootPhaseTimer;

	public bool IsPlayerDead;

	public float ReviveTimer;

	public bool WaitingForSceneLoad;

	public bool WaitingForFullResources;

	public string FarmingReturnMap;

	public string ReviveTargetMap;

	public float ZoneCheckTimer;

	public float ZoneTeleportCooldown;

	public bool ZonePendingTeleport;

	public float SellCooldown;

	public float SellPeriodicTimer;

	public int StoreCount;

	public float StoreCooldown;

	public float StorePeriodicTimer;

	public int HealCount;

	public float HealCooldown;

	public int AttackAttempts;

	public int AttackRequestsSent;

	public int SkillAttempts;

	public int SkillRequestsSent;

	public float AttackAttemptsPerSec;

	public float AttackRequestsPerSec;

	public float SkillAttemptsPerSec;

	public float SkillRequestsPerSec;

	private float _benchWindowTimer;

	private int _lastAttackAttempts;

	private int _lastAttackRequestsSent;

	private int _lastSkillAttempts;

	private int _lastSkillRequestsSent;

	public int StuckRecoveries;

	public float StuckSecondsObserved;

	public string LastRecoveryMessage = string.Empty;

	public string LastTargetPriorityMode = string.Empty;

	public float LastTargetDistance;

	public float LastLootDistance;

	public void Reset()
	{
		State = BotState.Disabled;
		TargetName = string.Empty;
		TargetHealth = 0;
		TargetMaxHp = 0;
		PlayerHealth = 0;
		PlayerMaxHp = 0;
		PlayerHPNorm = 1f;
		KillCount = 0;
		LootCount = 0;
		SkillsCastCount = 0;
		ActionTimer = 0f;
		AttackTimer = 0f;
		SkillTimer = 0f;
		LootTimer = 0f;
		LootPhaseTimer = 0f;
		IsPlayerDead = false;
		ReviveTimer = 0f;
		WaitingForSceneLoad = false;
		WaitingForFullResources = false;
		FarmingReturnMap = string.Empty;
		ReviveTargetMap = string.Empty;
		ZoneCheckTimer = 0f;
		ZoneTeleportCooldown = 0f;
		ZonePendingTeleport = false;
		SellCount = 0;
		SellCooldown = 0f;
		SellPeriodicTimer = 0f;
		StoreCount = 0;
		StoreCooldown = 0f;
		StorePeriodicTimer = 0f;
		HealCount = 0;
		HealCooldown = 0f;
		AttackAttempts = 0;
		AttackRequestsSent = 0;
		SkillAttempts = 0;
		SkillRequestsSent = 0;
		AttackAttemptsPerSec = 0f;
		AttackRequestsPerSec = 0f;
		SkillAttemptsPerSec = 0f;
		SkillRequestsPerSec = 0f;
		_benchWindowTimer = 0f;
		_lastAttackAttempts = 0;
		_lastAttackRequestsSent = 0;
		_lastSkillAttempts = 0;
		_lastSkillRequestsSent = 0;
		StuckRecoveries = 0;
		StuckSecondsObserved = 0f;
		LastRecoveryMessage = string.Empty;
		LastTargetPriorityMode = string.Empty;
		LastTargetDistance = 0f;
		LastLootDistance = 0f;
	}

	public void TickBenchmark(float dt)
	{
		_benchWindowTimer += dt;
		if (!(_benchWindowTimer < 1f))
		{
			float benchWindowTimer = _benchWindowTimer;
			AttackAttemptsPerSec = (float)(AttackAttempts - _lastAttackAttempts) / benchWindowTimer;
			AttackRequestsPerSec = (float)(AttackRequestsSent - _lastAttackRequestsSent) / benchWindowTimer;
			SkillAttemptsPerSec = (float)(SkillAttempts - _lastSkillAttempts) / benchWindowTimer;
			SkillRequestsPerSec = (float)(SkillRequestsSent - _lastSkillRequestsSent) / benchWindowTimer;
			_lastAttackAttempts = AttackAttempts;
			_lastAttackRequestsSent = AttackRequestsSent;
			_lastSkillAttempts = SkillAttempts;
			_lastSkillRequestsSent = SkillRequestsSent;
			_benchWindowTimer = 0f;
		}
	}
}
