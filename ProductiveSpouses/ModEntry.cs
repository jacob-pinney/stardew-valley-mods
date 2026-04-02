using System;
using System.Linq;
using HarmonyLib;
using Netcode;
using StardewModdingAPI;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Buildings;
using StardewValley.GameData.Crops;
using StardewValley.Network;
using StardewValley.TerrainFeatures;

namespace ProductiveSpouses;

internal sealed class ModEntry : Mod
{
	public override void Entry(IModHelper helper)
	{
		// Subscribe to the DayStarted event to perform chores at the start of each day
		helper.Events.GameLoop.DayStarted += OnDayStarted;

		// Initialize Harmony patches for intercepting game code
		var harmony = new Harmony(ModManifest.UniqueID);

		ObjectPatches.Initialize(Monitor, harmony); // Custom patches
	}

	private void OnDayStarted(object? sender, DayStartedEventArgs e)
	{
		try
		{
			PetAllAnimals();
			HarvestAllCrops();
			Monitor.Log("Finished all chores for the day", LogLevel.Info);
		}
		catch (Exception ex)
		{
			Monitor.Log($"Failed one or more operations: {ex}", LogLevel.Error);
		}
	}

	private void PetAllAnimals()
	{
		var farm = Game1.getFarm();
		var farmer = Game1.player;

		// Pet all of the normal animmals on the farm
		var farmAnimals = farm.getAllFarmAnimals();
		foreach (var farmAnimal in farmAnimals)
		{
			farmAnimal.pet(farmer); // can I pet that dawg?
		}

		// Pet the farm pet if there is one
		var hasPet = farmer.hasPet();
		if (hasPet)
		{
			var pet = farmer.getPet();
			if (pet is not null)
			{
				// Sometimes the pet can give you an item when you pet it, so we need to intercept that and add it to the dialogue
				ObjectPatches.INTERCEPT_INVENTORY_ITEMS = true;
				pet.checkAction(farmer, pet.currentLocation);
				ObjectPatches.INTERCEPT_INVENTORY_ITEMS = false;
				var itemsFromPet = GetItemDialogString();
				ObjectPatches.ITEMS_TO_ADD_TO_INVENTORY.Clear();

				// Add dialogue about petting the pet and any items it may have given you
				var dialogueToAdd = $"I woke up early to give {pet.getName()} some love!";
				if (!string.IsNullOrEmpty(itemsFromPet))
				{
					var petPronoun =
						pet.Gender == Gender.Male ? "He"
						: pet.Gender == Gender.Female ? "She"
						: "They";
					dialogueToAdd += $" {petPronoun} got this gift for you! {itemsFromPet}";
				}
				AddDialogueToSpouse($"{dialogueToAdd}$h");
				Monitor.Log($"Pet the farm pet.", LogLevel.Debug);
			}
		}

		AddDialogueToSpouse("I woke up early to give all the animals some love for you! $h");

		Monitor.Log($"Pet {farmAnimals.Count()} Farm animals", LogLevel.Debug);
	}

	private void HarvestAllCrops()
	{
		// Harvesting the crops causes a sound to play, so disable that and intercept the inventory items
		// so that the spouse can give it to the player instead
		ObjectPatches.PLAY_SOUNDS_AT_LOCATION = false;
		ObjectPatches.INTERCEPT_INVENTORY_ITEMS = true;

		try
		{
			var farm = Game1.getFarm();

			HarvestCrops(farm.terrainFeatures);

			// Buildings like greenhouses can also have crops in them, so we need to check those as well
			var greenHouses =
				farm.buildings.Where(x => x is GreenhouseBuilding) as GreenhouseBuilding[];
			if (greenHouses is not null)
			{
				foreach (var greenHouse in greenHouses)
				{
					if (greenHouse is null || greenHouse.isUnderConstruction())
					{
						continue;
					}

					HarvestCrops(greenHouse.GetIndoors().terrainFeatures);
				}
			}

			AddCropDialogueToSpouse();
		}
		finally
		{
			ObjectPatches.PLAY_SOUNDS_AT_LOCATION = true;
			ObjectPatches.INTERCEPT_INVENTORY_ITEMS = false;
			ObjectPatches.ITEMS_TO_ADD_TO_INVENTORY.Clear();
		}
	}

	private void HarvestCrops(
		NetVector2Dictionary<TerrainFeature, NetRef<TerrainFeature>> terrainFeatures
	)
	{
		var cropTiles = terrainFeatures
			.Pairs.Where(spot => spot.Value is HoeDirt hoeDirt && hoeDirt.readyForHarvest())
			.ToArray();

		foreach (var crop in cropTiles)
		{
			var cropLocation = crop.Key;
			var cropTile = crop.Value as HoeDirt;
			if (cropTile is null)
			{
				Monitor.Log($"Failed to get crop at {cropLocation}", LogLevel.Warn);
				continue;
			}

			// some crops are destroyed only when harvested, like yam
			// some crops are not, like anything on a trellis
			// keep track of whether the crop was harvested so that we know whether to destroy it or not
			var harvested = cropTile.crop.harvest(
				(int)cropLocation.X,
				(int)cropLocation.Y,
				cropTile
			);

			switch (cropTile.crop.GetHarvestMethod())
			{
				case HarvestMethod.Grab:
					// crops that you grab only get destroyed if they were "harvested" completely
					// meaning that it was something like a potato that can only be harvested once
					if (harvested)
					{
						cropTile.destroyCrop(showAnimation: false);
					}
					break;
				case HarvestMethod.Scythe:
					// all scythe crops disappear after harvesting
					cropTile.destroyCrop(showAnimation: false);
					break;
				default:
					// right now there are only two harvest methods, but if there are more in the future we should know about it so log an error
					Monitor.Log(
						$"Unknown harvest method for crop at {cropLocation}: {cropTile.crop.GetHarvestMethod()}",
						LogLevel.Error
					);
					break;
			}
		}
	}

	private void AddCropDialogueToSpouse()
	{
		// Take the intercepted inventory items and add it as a dialogue for the spouse
		var harvestToAddStringBuilder = GetItemDialogString();
		AddDialogueToSpouse(
			$"I woke up early and harvested all the crops for you! {harvestToAddStringBuilder}$h"
		);
		Monitor.Log(
			$"Harvested {ObjectPatches.ITEMS_TO_ADD_TO_INVENTORY.Count()} crops",
			LogLevel.Debug
		);
	}

	private string GetItemDialogString()
	{
		// Build a string of all of the item IDs so that we can give them to the player via dialogue
		var stringBuilder = new System.Text.StringBuilder();
		foreach (var item in ObjectPatches.ITEMS_TO_ADD_TO_INVENTORY)
		{
			for (int i = 0; i < item.Stack; i++)
			{
				stringBuilder.Append('[');
				stringBuilder.Append(item.QualifiedItemId);
				stringBuilder.Append(']');
			}
		}

		return stringBuilder.ToString();
	}

	private void AddDialogueToSpouse(string dialogue)
	{
		// Store the dialogue so that the spouse can tell the player what they did and give them the items
		ObjectPatches.SPOUSE_DIALOGUES.Add(dialogue);
	}
}
