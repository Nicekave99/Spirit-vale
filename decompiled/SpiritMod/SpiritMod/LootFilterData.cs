using System.Collections.Generic;

namespace SpiritMod;

public class LootFilterData
{
	public bool FilterEnabled { get; set; }

	public bool[] RarityEnabled { get; set; }

	public bool SellFilterEnabled { get; set; }

	public bool[] SellRarityEnabled { get; set; } = new bool[4] { true, true, false, false };

	public Dictionary<string, LootFilterEntry> Items { get; set; } = new Dictionary<string, LootFilterEntry>();

	public bool StatFilterEnabled { get; set; }

	public List<StatFilterRule> MainStatRules { get; set; } = new List<StatFilterRule>();

	public List<StatFilterRule> SecondaryStatRules { get; set; } = new List<StatFilterRule>();

	public int SecondaryMinMatch { get; set; } = 1;
}
