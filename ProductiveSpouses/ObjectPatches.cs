using System;
using System.Collections.Generic;
using HarmonyLib;
using Microsoft.Xna.Framework;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Audio;
using StardewValley.Menus;

namespace ProductiveSpouses;

internal sealed class ObjectPatches
{
	public static bool PLAY_SOUNDS_AT_LOCATION = true;
	public static bool INTERCEPT_INVENTORY_ITEMS = false;
	public static List<string> SPOUSE_DIALOGUES = new();
	public static List<Item> ITEMS_TO_ADD_TO_INVENTORY = new();
	private static IMonitor? _monitor;
	private const bool SKIP_ORIGINAL_LOGIC = false;
	private const bool RUN_ORIGINAL_LOGIC = true;

	internal static void Initialize(IMonitor monitor, Harmony harmony)
	{
		_monitor = monitor;

		harmony.Patch(
			original: AccessTools.Method(typeof(GameLocation), nameof(GameLocation.playSound)),
			prefix: new HarmonyMethod(typeof(ObjectPatches), nameof(PlaySound_Prefix))
		);
		harmony.Patch(
			original: AccessTools.Method(
				typeof(DelayedAction),
				nameof(DelayedAction.playSoundAfterDelay)
			),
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
		harmony.Patch(
			original: AccessTools.Method(typeof(Game1), nameof(Game1.createMultipleItemDebris)),
			prefix: new HarmonyMethod(typeof(ObjectPatches), nameof(CreateItemDebris_Prefix))
		);
		harmony.Patch(
			original: AccessTools.Method(typeof(NPC), nameof(NPC.checkAction)),
			prefix: new HarmonyMethod(typeof(ObjectPatches), nameof(CheckAction_Prefix))
		);
	}

	internal static bool PlaySound_Prefix(
		string audioName,
		Vector2? position = null,
		int? pitch = null,
		SoundContext context = SoundContext.Default
	)
	{
		// Set PLAY_SOUNDS_AT_LOCATION to false to keep sounds from playing (i.e. during crop harvest)
		try
		{
			return PLAY_SOUNDS_AT_LOCATION ? RUN_ORIGINAL_LOGIC : SKIP_ORIGINAL_LOGIC;
		}
		catch (Exception ex)
		{
			_monitor?.Log($"Failed in {nameof(PlaySound_Prefix)}:\n{ex}", LogLevel.Error);
			return RUN_ORIGINAL_LOGIC;
		}
	}

	internal static bool PlaySoundAfterDelay_Prefix(
		string soundName,
		int delay,
		GameLocation? location = null,
		Vector2? position = null,
		int pitch = -1,
		bool local = false
	)
	{
		// Set PLAY_SOUNDS_AT_LOCATION to false to keep sounds from playing (i.e. during crop harvest)
		try
		{
			return PLAY_SOUNDS_AT_LOCATION ? RUN_ORIGINAL_LOGIC : SKIP_ORIGINAL_LOGIC;
		}
		catch (Exception ex)
		{
			_monitor?.Log($"Failed in {nameof(PlaySoundAfterDelay_Prefix)}:\n{ex}", LogLevel.Error);
			return RUN_ORIGINAL_LOGIC;
		}
	}

	internal static bool AddItemToInventoryBool_Prefix(
		Farmer __instance,
		ref bool __result,
		Item item,
		bool makeActiveObject = false
	)
	{
		// Set INTERCEPT_INVENTORY_ITEMS to true to make items go to ITEMS_TO_ADD_TO_INVENTORY instead of the player's inventory (i.e. during crop harvest or petting the pet)
		try
		{
			if (INTERCEPT_INVENTORY_ITEMS)
			{
				ITEMS_TO_ADD_TO_INVENTORY.Add(item);
				__result = true; // pretend like we successfully added the item to the inventory, even though we didn't, so that the game doesn't show that the inventory is full
				return SKIP_ORIGINAL_LOGIC;
			}

			return RUN_ORIGINAL_LOGIC;
		}
		catch (Exception ex)
		{
			_monitor?.Log(
				$"Failed in {nameof(AddItemToInventoryBool_Prefix)}:\n{ex}",
				LogLevel.Error
			);
			return RUN_ORIGINAL_LOGIC;
		}
	}

	internal static bool CreateItemDebris_Prefix(
		Item item,
		Vector2 pixelOrigin,
		int direction,
		GameLocation? location = null,
		int groundLevel = -1,
		bool flopFish = false
	)
	{
		// Set INTERCEPT_INVENTORY_ITEMS to true to make items go to ITEMS_TO_ADD_TO_INVENTORY instead of being created as debris in the world (i.e. during crop harvest or petting the pet)
		try
		{
			if (INTERCEPT_INVENTORY_ITEMS)
			{
				ITEMS_TO_ADD_TO_INVENTORY.Add(item);
				return SKIP_ORIGINAL_LOGIC;
			}
			return RUN_ORIGINAL_LOGIC;
		}
		catch (Exception ex)
		{
			_monitor?.Log(
				$"Failed in {nameof(AddItemToInventoryBool_Prefix)}:\n{ex}",
				LogLevel.Error
			);
			return RUN_ORIGINAL_LOGIC;
		}
	}

	internal static bool CreateMultipleItemDebris_Prefix(
		Item item,
		Vector2 pixelOrigin,
		int direction,
		GameLocation? location = null,
		int groundLevel = -1,
		bool flopFish = false
	)
	{
		// Set INTERCEPT_INVENTORY_ITEMS to true to make items go to ITEMS_TO_ADD_TO_INVENTORY instead of being created as debris in the world (i.e. during crop harvest or petting the pet)
		try
		{
			if (INTERCEPT_INVENTORY_ITEMS)
			{
				ITEMS_TO_ADD_TO_INVENTORY.Add(item);
				return SKIP_ORIGINAL_LOGIC;
			}
			return RUN_ORIGINAL_LOGIC;
		}
		catch (Exception ex)
		{
			_monitor?.Log(
				$"Failed in {nameof(AddItemToInventoryBool_Prefix)}:\n{ex}",
				LogLevel.Error
			);
			return RUN_ORIGINAL_LOGIC;
		}
	}

	internal static bool CheckAction_Prefix(NPC __instance, Farmer who, GameLocation location)
	{
		try
		{
			// Only intercept player action
			var actionIsFromPlayer = who != null && who.Equals(Game1.player);
			if (!actionIsFromPlayer)
			{
				return RUN_ORIGINAL_LOGIC;
			}

			// Make sure that the NPC is the player's spouse
			var spouse = Game1.player.getSpouse();
			var currentNPCIsSpouse = spouse != null && spouse.Equals(__instance);
			if (!currentNPCIsSpouse)
			{
				return RUN_ORIGINAL_LOGIC;
			}

			// If there are no dialogues to show, then don't intercept the action
			var hasCustomDialogues = SPOUSE_DIALOGUES.Count != 0;
			if (!hasCustomDialogues)
			{
				return RUN_ORIGINAL_LOGIC;
			}

			// Show the next custom dialogue if there are any
			var nextSpouseDialogue = SPOUSE_DIALOGUES[0];
			var dlg = new Dialogue(spouse, "", nextSpouseDialogue);
			Game1.currentLocation.playSound("smallSelect");
			Game1.activeClickableMenu = new DialogueBox(dlg);

			SPOUSE_DIALOGUES.RemoveAt(0);

			return SKIP_ORIGINAL_LOGIC;
		}
		catch (Exception ex)
		{
			_monitor?.Log($"Failed in {nameof(CheckAction_Prefix)}:\n{ex}", LogLevel.Error);
			return RUN_ORIGINAL_LOGIC;
		}
	}
}
