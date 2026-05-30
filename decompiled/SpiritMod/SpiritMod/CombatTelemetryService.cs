using System;
using System.Collections.Generic;

namespace SpiritMod;

public static class CombatTelemetryService
{
	private static readonly Dictionary<string, int> _counters = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

	private static readonly string[] _recent = new string[8];

	private static int _recentIndex;

	public static bool Enabled { get; set; } = true;

	public static string LastEvent { get; private set; } = "n/a";

	public static IReadOnlyDictionary<string, int> Counters => _counters;

	public static string[] Recent => _recent;

	public static void Reset()
	{
		LastEvent = "n/a";
		_recentIndex = 0;
		for (int i = 0; i < _recent.Length; i++)
		{
			_recent[i] = null;
		}
		_counters.Clear();
	}

	public static void RecordBlocked(string reason)
	{
		if (Enabled)
		{
			Record("BLOCK", reason);
		}
	}

	public static void RecordSent(string detail)
	{
		if (Enabled)
		{
			Record("SEND", detail);
		}
	}

	private static void Record(string kind, string detail)
	{
		string text = (LastEvent = kind + ":" + (detail ?? "unknown"));
		_counters.TryGetValue(text, out var value);
		_counters[text] = value + 1;
		_recent[_recentIndex] = $"{DateTime.Now:HH:mm:ss} {text}";
		_recentIndex = (_recentIndex + 1) % _recent.Length;
	}
}
