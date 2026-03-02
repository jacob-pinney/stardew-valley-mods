using System;
using System.Collections.Generic;
using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Audio;

namespace ProductiveSpouses;

internal sealed class ObjectPatches
{
	public static bool PLAY_SOUNDS_AT_LOCATION = true;
	public static bool INTERCEPT_INVENTORY_ITEMS = false;
	public static List<Item> ITEMS_TO_ADD_TO_INVENTORY = new();
	private static IMonitor? _monitor;

	internal static void Initialize(IMonitor monitor, Harmony harmony)
	{
		_monitor = monitor;

		harmony.Patch(
			original: AccessTools.Method(typeof(GameLocation), nameof(GameLocation.playSound)),
			prefix: new HarmonyMethod(typeof(ObjectPatches), nameof(PlaySound_Prefix))
		);
		harmony.Patch(
			original: AccessTools.Method(typeof(DelayedAction), nameof(DelayedAction.playSoundAfterDelay)),
			prefix: new HarmonyMethod(typeof(ObjectPatches), nameof(PlaySoundAfterDelay_Prefix))
		);
		harmony.Patch(
			original: AccessTools.Method(typeof(Farmer), nameof(Farmer.addItemToInventoryBool)),
			prefix: new HarmonyMethod(typeof(ObjectPatches), nameof(AddItemToInventoryBool_Prefix))
		);
		harmony.Patch(
			original: AccessTools.Method(typeof(Game1), nameof(Game1.createItemDebris)),
			prefix: new HarmonyMethod(typeof(ObjectPatches), nameof(CreateItemDebris_Prefix))
		);
	}

	internal static bool PlaySound_Prefix(string audioName, Vector2? position = null, int? pitch = null, SoundContext context = SoundContext.Default)
	{
		try
		{
			return PLAY_SOUNDS_AT_LOCATION;
		}
		catch (Exception ex)
		{
			_monitor?.Log($"Failed in {nameof(PlaySound_Prefix)}:\n{ex}", LogLevel.Error);
			return true; // run original logic
		}
	}

	internal static bool PlaySoundAfterDelay_Prefix(string soundName, int delay, GameLocation? location = null, Vector2? position = null, int pitch = -1, bool local = false)
	{
		try
		{
			return PLAY_SOUNDS_AT_LOCATION;
		}
		catch (Exception ex)
		{
			_monitor?.Log($"Failed in {nameof(PlaySoundAfterDelay_Prefix)}:\n{ex}", LogLevel.Error);
			return true; // run original logic
		}
	}

	internal static bool AddItemToInventoryBool_Prefix(Farmer __instance, ref bool __result, Item item, bool makeActiveObject = false)
	{
		try
		{
			if (INTERCEPT_INVENTORY_ITEMS)
			{
				ITEMS_TO_ADD_TO_INVENTORY.Add(item);
				__result = true; // pretend like we successfully added the item to the inventory, even though we didn't, so that the game doesn't show that the inventory is full
				return false;
			}

			return true; // run original logic
		}
		catch (Exception ex)
		{
			_monitor?.Log($"Failed in {nameof(AddItemToInventoryBool_Prefix)}:\n{ex}", LogLevel.Error);
			return true; // run original logic
		}
	}

	internal static bool CreateItemDebris_Prefix(Item item, Vector2 pixelOrigin, int direction, GameLocation? location = null, int groundLevel = -1, bool flopFish = false)
	{
		try
		{
			if (INTERCEPT_INVENTORY_ITEMS)
			{
				ITEMS_TO_ADD_TO_INVENTORY.Add(item);
				return false; // skip original logic
			}
			return true; // run original logic
		}
		catch (Exception ex)
		{
			_monitor?.Log($"Failed in {nameof(AddItemToInventoryBool_Prefix)}:\n{ex}", LogLevel.Error);
			return true; // run original logic
		}
	}
}