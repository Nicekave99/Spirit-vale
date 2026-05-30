using System;
using System.IO;
using MelonLoader;

namespace SpiritMod;

public class RollingLog
{
	private readonly string _logPath;

	private readonly string _logPathOld;

	private readonly long _maxSizeBytes;

	private readonly string _tag;

	public RollingLog(string directory, string fileName, string tag, long maxSizeBytes = 524288L)
	{
		_tag = tag;
		_maxSizeBytes = maxSizeBytes;
		string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
		string extension = Path.GetExtension(fileName);
		_logPath = Path.Combine(directory, fileName);
		_logPathOld = Path.Combine(directory, fileNameWithoutExtension + "_old" + extension);
	}

	public void Append(string action, string itemName, int count, string category, int rarity, string statsInfo = null, string reason = null)
	{
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(_logPath));
			if (File.Exists(_logPath) && new FileInfo(_logPath).Length >= _maxSizeBytes)
			{
				if (File.Exists(_logPathOld))
				{
					File.Delete(_logPathOld);
				}
				File.Move(_logPath, _logPathOld);
			}
			string value = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
			string value2 = LootFilterService.RarityName(rarity);
			string value3 = (string.IsNullOrEmpty(reason) ? "" : (" reason=" + reason));
			string value4 = (string.IsNullOrEmpty(statsInfo) ? "" : (" [" + statsInfo + "]"));
			string contents = $"[{value}] {action}: {itemName} x{count} ({category}/{value2}){value3}{value4}\n";
			File.AppendAllText(_logPath, contents);
		}
		catch (Exception ex)
		{
			MelonLogger.Warning("[" + _tag + "] Log write failed: " + ex.Message);
		}
	}
}
