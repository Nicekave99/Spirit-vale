namespace SpiritMod;

public class SkillSlotInfo
{
	public bool Assigned;

	public string Name = string.Empty;

	public int ManaCost;

	public bool IsOnCooldown;

	public int TargetType = -1;

	public bool IsHealing;

	public bool IsSummon;

	public bool IsBuff;

	public bool IsBond;

	public bool IsMount;
}
