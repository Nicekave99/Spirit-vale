using System;
using System.Collections.Generic;
using System.IO;
using Il2Cpp;
using Il2CppInterop.Runtime.InteropTypes;
using Il2CppSystem;
using Il2CppSystem.Collections.Generic;
using MelonLoader;
using UnityEngine;

namespace SpiritMod;

public static class MerchantService
{
	private static readonly RollingLog _saleLog = new RollingLog(Path.Combine("UserData", "SpiritMod"), "salelog.txt", "Merchant", 524288L);

	private static int _unknownLogCount;

	public static string StatusMessage { get; private set; } = string.Empty;

	public static int SellFilteredItems()
	{
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Expected O, but got Unknown
		try
		{
			PlayerController val = GameStateService.Player ?? App.Player;
			if ((Object)(object)val == (Object)null)
			{
				StatusMessage = "No player";
				MelonLogger.Warning("[Merchant] SellFilteredItems: player not found");
				return 0;
			}
			PlayerSave save = val.Save;
			if ((Object)(object)save == (Object)null)
			{
				StatusMessage = "No PlayerSave";
				MelonLogger.Warning("[Merchant] SellFilteredItems: PlayerSave is null");
				return 0;
			}
			CharacterData data = save.Data;
			if (data == null)
			{
				StatusMessage = "No CharacterData";
				MelonLogger.Warning("[Merchant] SellFilteredItems: CharacterData is null");
				return 0;
			}
			InventoryData inventoryDict = data.InventoryDict;
			if (inventoryDict == null)
			{
				StatusMessage = "No Inventory";
				MelonLogger.Warning("[Merchant] SellFilteredItems: InventoryDict is null");
				return 0;
			}
			if (!LootFilterService.SellFilterEnabled)
			{
				StatusMessage = "Sell filter disabled";
				MelonLogger.Msg("[Merchant] Sell filter is disabled — nothing to sell");
				return 0;
			}
			TransactionInventory val2 = new TransactionInventory();
			int num = 0;
			_unknownLogCount = 0;
			num += ProcessDict<ConsumableData>(val2, inventoryDict.Consumables, "Consumable");
			num += ProcessDict<EquipData>(val2, inventoryDict.Equips, "Equip");
			num += ProcessDict<CardData>(val2, inventoryDict.Cards, "Card");
			num += ProcessDict<ArtifactData>(val2, inventoryDict.Artifacts, "Artifact");
			num += ProcessDict<GemData>(val2, inventoryDict.Gems, "Gem");
			num += ProcessDict<JunkData>(val2, inventoryDict.Junks, "Junk");
			if (num == 0)
			{
				StatusMessage = "Nothing to sell";
				MelonLogger.Msg("[Merchant] No items match sell criteria");
				return 0;
			}
			Transaction transaction = val2.GetTransaction();
			if (transaction == null || transaction.IsEmpty)
			{
				StatusMessage = "Empty transaction";
				MelonLogger.Warning("[Merchant] Transaction was empty after building");
				return 0;
			}
			save.MerchantSell(transaction, (Action<CharacterData>)null);
			StatusMessage = $"Sold {num} stacks";
			MelonLogger.Msg($"[Merchant] Sold {num} item stacks via MerchantSell RPC");
			return num;
		}
		catch (Exception ex)
		{
			StatusMessage = "Error: " + ex.Message;
			MelonLogger.Warning("[Merchant] SellFilteredItems failed: " + ex.Message);
			return 0;
		}
	}

	private static int ProcessDict<T>(TransactionInventory transaction, Dictionary<string, T> items, string category) where T : InventoryItemData
	{
		if (items == null)
		{
			return 0;
		}
		int num = 0;
		try
		{
			List<T> list = new List<T>();
			Enumerator<string, T> enumerator = items.GetEnumerator();
			while (enumerator.MoveNext())
			{
				KeyValuePair<string, T> current = enumerator.Current;
				list.Add(current.Value);
			}
			foreach (T item in list)
			{
				try
				{
					if (item == null || ((InventoryItemData)item).Favorite)
					{
						continue;
					}
					try
					{
						GameServerRuntime serverRuntime = App.ServerRuntime;
						if (serverRuntime != null && serverRuntime.IsCharacterBound(((InventoryItemData)item).Id))
						{
							continue;
						}
					}
					catch
					{
					}
					string itemName = GetItemName((InventoryItemData)(object)item);
					if (string.IsNullOrEmpty(itemName))
					{
						continue;
					}
					string catalogName;
					LootFilterEntry lootFilterEntry = LootFilterService.FindCatalogEntry(itemName, out catalogName);
					if (lootFilterEntry == null)
					{
						if (_unknownLogCount < 5)
						{
							MelonLogger.Msg($"[Merchant] SKIP unknown item not in catalog: '{itemName}' ({category})");
							_unknownLogCount++;
						}
						continue;
					}
					int rarity = lootFilterEntry.Rarity;
					Dictionary<string, int> substats = LootFilterService.ExtractSubstats((InventoryItemData)(object)item);
					string statsInfo = LootFilterService.FormatSubstats(substats);
					var (flag, text) = LootFilterService.ShouldSellWithReason(catalogName, rarity, substats);
					if (!flag)
					{
						_saleLog.Append("KEPT", catalogName, 1, category, rarity, statsInfo, text);
						continue;
					}
					int count = InventoryExtensions.GetCount((InventoryItemData)(object)item);
					if (count > 0)
					{
						transaction.Add((InventoryItemData)(object)item, count, 0);
						num++;
						MelonLogger.Msg($"[Merchant] Selling: '{catalogName}' x{count} ({category}, rarity={rarity}) {text}");
						_saleLog.Append("SOLD", catalogName, count, category, rarity, statsInfo, text);
					}
				}
				catch (Exception ex)
				{
					MelonLogger.Warning("[Merchant] Error processing " + category + " item: " + ex.Message);
				}
			}
		}
		catch (Exception ex2)
		{
			MelonLogger.Warning("[Merchant] Error iterating " + category + " dict: " + ex2.Message);
		}
		return num;
	}

	private static string GetItemName(InventoryItemData item)
	{
		try
		{
			string id = item.Id;
			if (string.IsNullOrEmpty(id))
			{
				return null;
			}
			GameServerRuntime serverRuntime = App.ServerRuntime;
			if (serverRuntime == null)
			{
				return id;
			}
			try
			{
				if (((Il2CppObjectBase)item).TryCast<EquipData>() != null)
				{
					EquipConfig equip = serverRuntime.GetEquip(id);
					if ((Object)(object)equip != (Object)null)
					{
						string displayName = ((BaseConfig)equip).DisplayName;
						if (!string.IsNullOrEmpty(displayName))
						{
							return displayName;
						}
					}
					return id;
				}
			}
			catch
			{
			}
			try
			{
				if (((Il2CppObjectBase)item).TryCast<CardData>() != null)
				{
					CardConfig card = serverRuntime.GetCard(id);
					if ((Object)(object)card != (Object)null)
					{
						string displayName2 = ((BaseConfig)card).DisplayName;
						if (!string.IsNullOrEmpty(displayName2))
						{
							return displayName2;
						}
					}
					return id;
				}
			}
			catch
			{
			}
			try
			{
				if (((Il2CppObjectBase)item).TryCast<ArtifactData>() != null)
				{
					ArtifactSetConfig artifactSet = serverRuntime.GetArtifactSet(id);
					if ((Object)(object)artifactSet != (Object)null)
					{
						string displayName3 = ((BaseConfig)artifactSet).DisplayName;
						if (!string.IsNullOrEmpty(displayName3))
						{
							return displayName3;
						}
					}
					return id;
				}
			}
			catch
			{
			}
			try
			{
				if (((Il2CppObjectBase)item).TryCast<ConsumableData>() != null)
				{
					ConsumableConfig consumable = serverRuntime.GetConsumable(id);
					if ((Object)(object)consumable != (Object)null)
					{
						string displayName4 = ((BaseConfig)consumable).DisplayName;
						if (!string.IsNullOrEmpty(displayName4))
						{
							return displayName4;
						}
					}
					return id;
				}
			}
			catch
			{
			}
			try
			{
				if (((Il2CppObjectBase)item).TryCast<GemData>() != null)
				{
					GemConfig gem = serverRuntime.GetGem(id);
					if ((Object)(object)gem != (Object)null)
					{
						string displayName5 = ((BaseConfig)gem).DisplayName;
						if (!string.IsNullOrEmpty(displayName5))
						{
							return displayName5;
						}
					}
					return id;
				}
			}
			catch
			{
			}
			try
			{
				if (((Il2CppObjectBase)item).TryCast<JunkData>() != null)
				{
					JunkConfig junk = serverRuntime.GetJunk(id);
					if ((Object)(object)junk != (Object)null)
					{
						string displayName6 = ((BaseConfig)junk).DisplayName;
						if (!string.IsNullOrEmpty(displayName6))
						{
							return displayName6;
						}
					}
					return id;
				}
			}
			catch
			{
			}
			return id;
		}
		catch
		{
		}
		return null;
	}
}
